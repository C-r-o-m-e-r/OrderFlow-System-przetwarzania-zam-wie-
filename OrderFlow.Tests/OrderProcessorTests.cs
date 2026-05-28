using OrderFlow.Console.Models;
using OrderFlow.Console.Services;

namespace OrderFlow.Tests;

public class OrderProcessorTests
{
    private static Order CreateOrder(int id, bool isVip, decimal totalAmount)
    {
        var customer = new Customer
        {
            Id = id,
            Name = $"Customer{id}",
            City = "Warszawa",
            IsVip = isVip
        };

        var order = new Order
        {
            Id = id,
            CustomerId = customer.Id,
            Customer = customer,
            OrderDate = DateTime.Now.AddDays(-1),
            Status = OrderStatus.New
        };

        var product = new Product
        {
            Id = id,
            Name = $"Product{id}",
            Category = "Cat",
            Price = totalAmount,
            Stock = 10
        };

        order.Items.Add(new OrderItem
        {
            Id = id,
            OrderId = id,
            Order = order,
            ProductId = product.Id,
            Product = product,
            Quantity = 1
        });

        return order;
    }

    [Fact]
    public void FilterOrders_ReturnsOnlyOrdersMatchingPredicate()
    {
        // Przygotowanie
        var orders = new[]
        {
            CreateOrder(1, isVip: false, totalAmount: 50m),
            CreateOrder(2, isVip: true, totalAmount: 1500m),
            CreateOrder(3, isVip: false, totalAmount: 2000m)
        };

        var processor = new OrderProcessor(orders);
        Predicate<Order> predicate = o => o.TotalAmount > 1000m;

        // Dzialanie
        var result = processor.FilterOrders(predicate).ToList();

        // Sprawdzenie
        Assert.Equal(2, result.Count);
        Assert.Collection(result, o => Assert.Equal(2, o.Id), o => Assert.Equal(3, o.Id));
    }

    [Fact]
    public void ProjectOrders_ReturnsProjectedValuesUsingFunc()
    {
        // Przygotowanie
        var orders = new[]
        {
            CreateOrder(1, isVip: false, totalAmount: 50m),
            CreateOrder(2, isVip: true, totalAmount: 1500m)
        };

        var processor = new OrderProcessor(orders);

        // Dzialanie
        var projected = processor.ProjectOrders(o => new
        {
            o.Id,
            o.Customer.Name
        }).ToList();

        // Sprawdzenie
        Assert.Equal(2, projected.Count);
        Assert.Equal(1, projected[0].Id);
        Assert.Equal("Customer1", projected[0].Name);
        Assert.Equal(2, projected[1].Id);
        Assert.Equal("Customer2", projected[1].Name);
    }

    [Fact]
    public void AggregateOrders_ReturnsSumUsingAggregatorFunc()
    {
        // Przygotowanie
        var orders = new[]
        {
            CreateOrder(1, isVip: false, totalAmount: 10m),
            CreateOrder(2, isVip: true, totalAmount: 20m),
            CreateOrder(3, isVip: false, totalAmount: 30m)
        };

        var processor = new OrderProcessor(orders);

        // Dzialanie
        var sum = processor.AggregateOrders(list => list.Sum(o => o.TotalAmount));

        // Sprawdzenie
        Assert.Equal(60m, sum);
    }
}

