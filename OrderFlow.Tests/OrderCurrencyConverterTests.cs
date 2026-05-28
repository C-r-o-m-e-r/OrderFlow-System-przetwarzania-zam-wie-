using Moq;
using OrderFlow.Console.Models;
using OrderFlow.Console.Services;

namespace OrderFlow.Tests;

public class OrderCurrencyConverterTests
{
    private static Order CreateOrderWithTotal(decimal totalPln)
    {
        var customer = new Customer
        {
            Id = 1,
            Name = "Test",
            City = "Warszawa",
            IsVip = false
        };

        var order = new Order
        {
            Id = 1,
            CustomerId = customer.Id,
            Customer = customer,
            OrderDate = DateTime.Now,
            Status = OrderStatus.New
        };

        var product = new Product
        {
            Id = 1,
            Name = "Produkt",
            Category = "Cat",
            Price = totalPln,
            Stock = 10
        };

        order.Items.Add(new OrderItem
        {
            Id = 1,
            OrderId = 1,
            Order = order,
            ProductId = 1,
            Product = product,
            Quantity = 1
        });

        return order;
    }

    [Fact]
    public async Task ConvertOrderTotalAsync_ReturnsValueFromCurrencyService()
    {
        // Przygotowanie
        var order = CreateOrderWithTotal(100m);

        var currencyServiceMock = new Mock<ICurrencyService>(MockBehavior.Strict);
        currencyServiceMock
            .Setup(s => s.ConvertAsync(100m, "PLN", "USD"))
            .ReturnsAsync(123.45m);

        var converter = new OrderCurrencyConverter(currencyServiceMock.Object);

        // Dzialanie
        var result = await converter.ConvertOrderTotalAsync(order, "USD");

        // Sprawdzenie
        Assert.Equal(123.45m, result);
        currencyServiceMock.Verify(s => s.ConvertAsync(100m, "PLN", "USD"), Times.Once);
    }

    [Fact]
    public async Task ConvertOrderTotalAsync_NormalizesTargetCurrency()
    {
        // Przygotowanie
        var order = CreateOrderWithTotal(100m);

        var currencyServiceMock = new Mock<ICurrencyService>(MockBehavior.Strict);
        currencyServiceMock
            .Setup(s => s.ConvertAsync(100m, "PLN", "EUR"))
            .ReturnsAsync(10m);

        var converter = new OrderCurrencyConverter(currencyServiceMock.Object);

        // Dzialanie
        var result = await converter.ConvertOrderTotalAsync(order, "eur");

        // Sprawdzenie
        Assert.Equal(10m, result);
        currencyServiceMock.Verify(s => s.ConvertAsync(100m, "PLN", "EUR"), Times.Once);
    }
}

