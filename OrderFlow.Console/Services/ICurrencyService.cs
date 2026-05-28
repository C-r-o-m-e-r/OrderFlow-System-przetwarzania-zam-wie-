using System.Threading.Tasks;

using OrderFlow.Console.Models;

namespace OrderFlow.Console.Services;

public interface ICurrencyService
{
    Task<decimal?> GetRateAsync(string currencyCode);

    Task<decimal> ConvertAsync(decimal amount, string fromCurrencyCode, string toCurrencyCode);
}

