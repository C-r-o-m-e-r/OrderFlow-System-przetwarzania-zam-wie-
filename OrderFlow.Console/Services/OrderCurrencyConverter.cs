using OrderFlow.Console.Models;

namespace OrderFlow.Console.Services;

public class OrderCurrencyConverter
{
    private readonly ICurrencyService _currencyService;

    public OrderCurrencyConverter(ICurrencyService currencyService)
    {
        _currencyService = currencyService ?? throw new ArgumentNullException(nameof(currencyService));
    }

    public async Task<decimal> ConvertOrderTotalAsync(Order order, string targetCurrency)
    {
        if (order is null) throw new ArgumentNullException(nameof(order));
        if (string.IsNullOrWhiteSpace(targetCurrency))
            throw new ArgumentException("targetCurrency jest wymagane", nameof(targetCurrency));

        var normalizedTarget = targetCurrency.Trim().ToUpperInvariant();

        // Suma zamowienia w PLN (lab zaklada podstawowa walute jako PLN)
        return await _currencyService
            .ConvertAsync(order.TotalAmount, "PLN", normalizedTarget)
            .ConfigureAwait(false);
    }
}

