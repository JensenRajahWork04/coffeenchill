using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CoffeeNChill.Gateway;
using CoffeeNChill.Gateway.Models;
using CoffeeNChill.Gateway.Services;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace CoffeeNChill.Gateway.Tests;

public class JwtTokenServiceTests
{
    private const string Key = "unit-test-signing-key-that-is-at-least-32-bytes-long";

    private static JwtTokenService CreateService() =>
        new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)), "TestIssuer", "TestAudience");

    private static CoffeeNChillUser Staff() => new()
    {
        PartitionKey = Roles.Staff,
        RowKey = "sam@coffeenchill.test",
        FullName = "Sam Staff"
    };

    [Fact]
    public void CreateToken_ContainsNameEmailAndRoleClaims()
    {
        var response = CreateService().CreateToken(Staff());

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(response.AccessToken);
        Assert.Equal("Sam Staff", jwt.Claims.First(c => c.Type == ClaimTypes.Name).Value);
        Assert.Equal("sam@coffeenchill.test", jwt.Claims.First(c => c.Type == ClaimTypes.Email).Value);
        Assert.Equal(Roles.Staff, jwt.Claims.First(c => c.Type == ClaimTypes.Role).Value);
    }

    [Fact]
    public void CreateToken_ExpiresInAboutThirtyMinutes()
    {
        var response = CreateService().CreateToken(Staff());

        var minutes = (response.ExpiresAtUtc - DateTime.UtcNow).TotalMinutes;
        Assert.InRange(minutes, 28, 31);
    }

    [Fact]
    public void CreateToken_ReturnsTheUsersRoleInTheResponse()
    {
        Assert.Equal(Roles.Staff, CreateService().CreateToken(Staff()).Role);
    }

    [Fact]
    public void CreateToken_IsAcceptedByValidationWithTheSameKeyAndRejectedWithAnother()
    {
        var token = CreateService().CreateToken(Staff()).AccessToken;
        var handler = new JwtSecurityTokenHandler();

        TokenValidationParameters Parameters(string key) => new()
        {
            ValidIssuer = "TestIssuer",
            ValidAudience = "TestAudience",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        };

        handler.ValidateToken(token, Parameters(Key), out var validated);
        Assert.NotNull(validated);

        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(token, Parameters("a-completely-different-signing-key-0123456789"), out _));
    }
}
