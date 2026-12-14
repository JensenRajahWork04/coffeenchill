using System.Net;
using System.Text.Json;
using CoffeeNChill.Gateway.Middleware;
using CoffeeNChill.Gateway.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CoffeeNChill.Gateway.Tests;

public class GlobalExceptionMiddlewareTests
{
    private static async Task<(int Status, string ContentType, JsonElement Body)> RunAsync(Exception toThrow)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().BuildServiceProvider()
        };
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();

        var middleware = new GlobalExceptionMiddleware(_ => throw toThrow, NullLogger<GlobalExceptionMiddleware>.Instance);
        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await JsonDocument.ParseAsync(context.Response.Body);
        return (context.Response.StatusCode, context.Response.ContentType ?? "", body.RootElement.Clone());
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, 400)]
    [InlineData(HttpStatusCode.NotFound, 404)]
    [InlineData(HttpStatusCode.Conflict, 409)]
    public async Task FunctionsClientErrors_AboutTheRequest_PassThrough(HttpStatusCode upstream, int expected)
    {
        var (status, _, body) = await RunAsync(new FunctionsApiException(upstream, "Something specific"));

        Assert.Equal(expected, status);
        Assert.Equal("Something specific", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task FunctionsServerError_BecomesBadGateway_WithoutLeakingTheMessage()
    {
        var (status, _, body) = await RunAsync(new FunctionsApiException(HttpStatusCode.InternalServerError, "secret stack detail"));

        Assert.Equal(502, status);
        Assert.DoesNotContain("secret", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task UnreachableFunctionsApp_BecomesBadGateway()
    {
        var (status, _, _) = await RunAsync(new HttpRequestException("connection refused"));
        Assert.Equal(502, status);
    }

    [Fact]
    public async Task Timeout_BecomesGatewayTimeout()
    {
        var (status, _, _) = await RunAsync(new TaskCanceledException("timed out"));
        Assert.Equal(504, status);
    }

    [Fact]
    public async Task UnexpectedException_BecomesGeneric500_AndIsReturnedAsProblemJson()
    {
        var (status, contentType, body) = await RunAsync(new InvalidOperationException("internal detail"));

        Assert.Equal(500, status);
        Assert.StartsWith("application/problem+json", contentType);
        Assert.DoesNotContain("internal detail", body.GetProperty("detail").GetString());
        Assert.True(body.TryGetProperty("traceId", out _));
    }
}
