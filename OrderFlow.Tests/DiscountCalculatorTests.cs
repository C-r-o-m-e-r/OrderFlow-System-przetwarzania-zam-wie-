using OrderFlow.Console.Models;
using OrderFlow.Console.Services;

namespace OrderFlow.Tests;

public class DiscountCalculatorTests
{
    private static Order CreateOrder(bool isVip, decimal orderTotalPln)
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
            OrderDate = DateTime.Now,
            Status = OrderStatus.New
        };

        var product = new Product
        {
            Id = 1,
            Name = "Produkt",
            Category = "Cat",
            Price = orderTotalPln,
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
    public void StandardCustomer_OrderBelowOrEqual1000_DiscountIsZero()
    {
        var calc = new DiscountCalculator(); // zwykly klient, powinno byc bez rabatu
        var order = CreateOrder(isVip: false, orderTotalPln: 999m);

        var discount = calc.CalculateDiscountAmount(order);

        Assert.Equal(0m, discount);
    }

    [Fact]
    public void VipCustomer_OrderBelowOrEqual1000_DiscountIsTenPercent()
    {
        var calc = new DiscountCalculator();
        var order = CreateOrder(isVip: true, orderTotalPln: 1000m);

        var discount = calc.CalculateDiscountAmount(order);

        Assert.Equal(100m, discount);
    }

    [Fact]
    public void StandardCustomer_OrderAbove1000_DiscountIsFivePercent()
    {
        var calc = new DiscountCalculator();
        var order = CreateOrder(isVip: false, orderTotalPln: 1500m);

        var discount = calc.CalculateDiscountAmount(order);

        Assert.Equal(75m, discount);
    }

    [Fact]
    public void VipCustomer_OrderAbove1000_DiscountIsFifteenPercent()
    {
        var calc = new DiscountCalculator();
        var order = CreateOrder(isVip: true, orderTotalPln: 2000m);

        var discount = calc.CalculateDiscountAmount(order);

        Assert.Equal(300m, discount);
    }

    [Fact]
    public void VipCustomer_OrderAbove5000_DiscountIsTwentyPercent()
    {
        var calc = new DiscountCalculator();
        var order = CreateOrder(isVip: true, orderTotalPln: 6000m);

        var discount = calc.CalculateDiscountAmount(order);

        Assert.Equal(1200m, discount);
    }

    [Fact]
    public void DiscountIsCappedAtMaxLimit_MaxDiscountRateNotExceeded()
    {
        var calc = new DiscountCalculator();
        var order = CreateOrder(isVip: true, orderTotalPln: 1000000m);

        var discount = calc.CalculateDiscountAmount(order);
        var maxAllowed = order.TotalAmount * DiscountCalculator.maxRate;

        Assert.True(discount <= maxAllowed); // jak cos przekroczy limit to test krzyczy
    }

    [Fact]
    public void OrderExactly1000_DoesNotTriggerExtraOrderDiscount()
    {
        var calc = new DiscountCalculator();
        var order = CreateOrder(isVip: false, orderTotalPln: 1000m);

        var discount = calc.CalculateDiscountAmount(order);

        Assert.Equal(0m, discount);
    }

    [Fact]
    public void VipOrderExactly5000_DoesNotTriggerVipOver5000Extra()
    {
        var calc = new DiscountCalculator();
        var order = CreateOrder(isVip: true, orderTotalPln: 5000m);

        var discount = calc.CalculateDiscountAmount(order);

        // vip 10% + extra 5% tylko za > 1000, ale bez dodatkowego progu > 5000
        Assert.Equal(750m, discount);
    }
}

