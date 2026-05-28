using OrderFlow.Console.Models;

namespace OrderFlow.Console.Services;

public class DiscountCalculator
{
    private const decimal vipBase = 0.10m;
    private const decimal extraOver1k = 0.05m;
    private const decimal extraVipOver5k = 0.05m;

    private const decimal over1kPln = 1000m;
    private const decimal over5kPln = 5000m;

    public const decimal maxRate = 0.25m;

    public decimal CalculateDiscountAmount(Order order)
    {
        if (order is null) throw new ArgumentNullException(nameof(order)); // wykladowca chcial wyjatek wiec jest

        var kwota = order.TotalAmount; // kwota zamowienia w pln
        var rate = 0m; // tu zbieram rabaty

        if (order.Customer.IsVip)
            rate += vipBase; // vip ma staly rabat

        if (kwota > over1kPln)
            rate += extraOver1k; // powyzej 1000 dostaje dodatkowe 5

        if (order.Customer.IsVip && kwota > over5kPln)
            rate += extraVipOver5k; // bogaty vip ma jeszcze wiecej

        if (rate > maxRate)
            rate = maxRate; // limit z zadania, dalej juz nie liczymy

        return kwota * rate; // zwracamy rabat jako kwote
    }
}

