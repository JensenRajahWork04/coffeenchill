using System.ComponentModel.DataAnnotations;
using CoffeeNChill.Gateway.Dtos;
using Xunit;

namespace CoffeeNChill.Gateway.Tests;

public class RequestValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void Register_WithValidInput_Passes()
    {
        var request = new RegisterRequest { Email = "jane@example.com", Password = "a-long-password-123", FullName = "Jane" };
        Assert.Empty(Validate(request));
    }

    [Fact]
    public void Register_WithShortPassword_Fails()
    {
        var request = new RegisterRequest { Email = "jane@example.com", Password = "short", FullName = "Jane" };
        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void Register_WithBadEmail_Fails()
    {
        var request = new RegisterRequest { Email = "not-an-email", Password = "a-long-password-123", FullName = "Jane" };
        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void Register_TrimsSurroundingSpacesFromEmail()
    {
        var request = new RegisterRequest { Email = "  jane@example.com  " };
        Assert.Equal("jane@example.com", request.Email);
    }

    [Theory]
    [InlineData("Staff", true)]
    [InlineData("Admin", true)]
    [InlineData("Customer", false)]
    [InlineData("Manager", false)]
    public void RegisterStaff_OnlyAllowsStaffOrAdminRole(string role, bool valid)
    {
        var request = new RegisterStaffRequest
        {
            Email = "sam@example.com", Password = "a-long-password-123", FullName = "Sam", Role = role
        };
        Assert.Equal(valid, Validate(request).Count == 0);
    }

    [Fact]
    public void PlaceOrder_WithNoItems_Fails()
    {
        var request = new PlaceOrderRequest { CustomerName = "Jane", SelectedItemSKUs = [], TotalPrice = 10 };
        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void PlaceOrder_WithNegativePrice_Fails()
    {
        var request = new PlaceOrderRequest { CustomerName = "Jane", SelectedItemSKUs = ["COF-001"], TotalPrice = -1 };
        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void CreateMenuItem_WithValidInput_Passes()
    {
        var request = new CreateMenuItemRequest { Category = "Coffee", Sku = "COF-001", Name = "Flat White", Price = 35 };
        Assert.Empty(Validate(request));
    }
}
