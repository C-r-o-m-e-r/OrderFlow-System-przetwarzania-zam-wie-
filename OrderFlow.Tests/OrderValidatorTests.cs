using OrderFlow.Console.Models;
using OrderFlow.Console.Services;

namespace OrderFlow.Tests;

public class OrderValidatorTests
{
    private static DateTime NowMinusSeconds(int seconds) => DateTime.Now.AddSeconds(-seconds);

    private static Order CreateOrder(
        bool isVip,
        OrderStatus status,
        DateTime orderDate,
        decimal totalAmount,
        int quantity = 1,
        bool includeItems = true)
    {
        var customer = new Customer
        {
            Id = 1,
            Name = "Test",
            City = "Warszawa",
            IsVip = isVip
        };

        var order = new Order
        {
            Id = 1,
            CustomerId = customer.Id,
            Customer = customer,
            OrderDate = orderDate,
            Status = status
        };

        if (includeItems)
        {
            var unitPrice = quantity == 0 ? 0m : totalAmount / quantity;
            var product = new Product
            {
                Id = 1,
                Name = "Produkt",
                Category = "Kategoria",
                Price = unitPrice,
                Stock = 10
            };

            order.Items.Add(new OrderItem
            {
                Id = 1,
                OrderId = order.Id,
                Order = order,
                ProductId = product.Id,
                Product = product,
                Quantity = quantity
            });
        }

        return order;
    }

    [Fact]
    public void ValidateAll_ReturnsError_WhenItemsCollectionIsEmpty()
    {
        // Przygotowanie
        var validator = new OrderValidator();
        var order = CreateOrder(
            isVip: false,
            status: OrderStatus.New,
            orderDate: NowMinusSeconds(10),
            totalAmount: 0m,
            includeItems: false);

        // Dzialanie
        var errors = validator.ValidateAll(order);

        // Sprawdzenie
        Assert.Single(errors);
    }

    [Theory]
    [InlineData(false, 9999, 0)]
    [InlineData(false, 10001, 1)]
    [InlineData(true, 50000, 0)]
    [InlineData(true, 50001, 1)]
    public void ValidateAll_AmountLimitRule_UsesVipAndNonVipLimits(bool isVip, int totalAmountPln, int expectedErrorCount)
    {
        // Przygotowanie
        var validator = new OrderValidator();
        var order = CreateOrder(
            isVip: isVip,
            status: OrderStatus.New,
            orderDate: NowMinusSeconds(10),
            totalAmount: totalAmountPln,
            quantity: 1,
            includeItems: true);

        // Dzialanie
        var errors = validator.ValidateAll(order);

        // Sprawdzenie
        Assert.Equal(expectedErrorCount, errors.Count);
    }

    [Fact]
    public void ValidateAll_ReturnsError_WhenOrderDateIsInTheFuture()
    {
        // Przygotowanie
        var validator = new OrderValidator();
        var order = CreateOrder(
            isVip: false,
            status: OrderStatus.New,
            orderDate: DateTime.Now.AddDays(1),
            totalAmount: 100m);

        // Dzialanie
        var errors = validator.ValidateAll(order);

        // Sprawdzenie
        Assert.Single(errors);
    }

    [Fact]
    public void ValidateAll_ReturnsError_WhenOrderIsCancelled()
    {
        // Przygotowanie
        var validator = new OrderValidator();
        var order = CreateOrder(
            isVip: false,
            status: OrderStatus.Cancelled,
            orderDate: NowMinusSeconds(10),
            totalAmount: 100m);

        // Dzialanie
        var errors = validator.ValidateAll(order);

        // Sprawdzenie
        Assert.Single(errors);
    }

    [Fact]
    public void ValidateAll_ReturnsError_WhenQuantityIsNotPositive()
    {
        // Przygotowanie
        var validator = new OrderValidator();
        // quantity=0 => TotalAmount=0 => regule limitu przechodzi, ale regule dodatniej ilosci nie
        var order = CreateOrder(
            isVip: false,
            status: OrderStatus.New,
            orderDate: NowMinusSeconds(10),
            totalAmount: 0m,
            quantity: 0);

        // Dzialanie
        var errors = validator.ValidateAll(order);

        // Sprawdzenie
        Assert.Single(errors);
    }

    [Fact]
    public void ValidateAll_ReturnsMultipleErrors_WhenMultipleRulesFail()
    {
        // Przygotowanie
        var validator = new OrderValidator();
        // quantity=0 => regule dodatniej ilosci nie przechodzi
        // data w przyszlosci => regule daty nie przechodzi
        // status Cancelled => regule anulowania nie przechodzi
        var order = CreateOrder(
            isVip: true,
            status: OrderStatus.Cancelled,
            orderDate: DateTime.Now.AddDays(1),
            totalAmount: 0m,
            quantity: 0);

        // Dzialanie
        var errors = validator.ValidateAll(order);

        // Sprawdzenie
        Assert.Equal(3, errors.Count);
    }

    [Fact]
    public void ValidateAll_ReturnsEmptyList_ForValidOrder()
    {
        // Przygotowanie
        var validator = new OrderValidator();
        var order = CreateOrder(
            isVip: false,
            status: OrderStatus.New,
            orderDate: NowMinusSeconds(10),
            totalAmount: 500m);

        // Dzialanie
        var errors = validator.ValidateAll(order);

        // Sprawdzenie
        Assert.Empty(errors);
    }
}

