using System.Collections.Concurrent;
using System.Text.Json;

using OrderFlow.Console.Models;

namespace OrderFlow.Console.Services;

public class CurrencyService : ICurrencyService
{
    private readonly HttpClient http; // nie chce mi sie pisac dlugiej nazwy

    // prosty cache kursow zeby nie pytac api w kolko
    private readonly ConcurrentDictionary<string, Task<decimal?>> cache = new();

    public CurrencyService(HttpClient httpClient)
    {
        http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public async Task<decimal?> GetRateAsync(string currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
            throw new ArgumentException("currencyCode jest wymagane", nameof(currencyCode)); // jak ktos da pusty kod to niech ma wyjatek

        var norm = NormalizeCurrencyCode(currencyCode); // robimy duze litery itd

        if (norm == "PLN")
            return 1.0m; // pln to 1 i po sprawie

        var task = cache.GetOrAdd(norm, FetchRateFromApiAsync); // jak nie ma w slowniku to leci do nbp
        return await task.ConfigureAwait(false);
    }

    public async Task<decimal> ConvertAsync(decimal amount, string fromCurrencyCode, string toCurrencyCode)
    {
        var fromNorm = NormalizeCurrencyCode(fromCurrencyCode);
        var toNorm = NormalizeCurrencyCode(toCurrencyCode);

        var fromRate = await GetRateAsync(fromNorm).ConfigureAwait(false);
        var toRate = await GetRateAsync(toNorm).ConfigureAwait(false);

        if (fromRate is null)
            throw new CurrencyServiceException($"Brak stawki dla waluty {fromNorm} (from)."); // wykladowca prosil o wyjatki
        if (toRate is null)
            throw new CurrencyServiceException($"Brak stawki dla waluty {toNorm} (to).");

        var pln = amount * fromRate.Value; // najpierw z from do pln
        return pln / toRate.Value; // a potem z pln do docelowej
    }

    private async Task<decimal?> FetchRateFromApiAsync(string currencyCode)
    {
        var url = $"https://api.nbp.pl/api/exchangerates/rates/A/{currencyCode}/?format=json"; // url z tresci zadania

        using var resp = await http.GetAsync(url).ConfigureAwait(false);

        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null; // brak kursu to null i tyle

        if ((int)resp.StatusCode >= 500)
            throw new CurrencyServiceException($"Blad API NBP dla waluty {currencyCode}. Status: {(int)resp.StatusCode}"); // serwer sie obraza

        resp.EnsureSuccessStatusCode(); // jak nie 2xx to niech wyskoczy

        var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);

        var opt = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var parsed = JsonSerializer.Deserialize<NbpRatesResponse>(body, opt);
        var mid = parsed?.Rates?.FirstOrDefault()?.Mid; // nbp daje liste ale bierzemy pierwszy
        return mid;
    }

    private static string NormalizeCurrencyCode(string currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
            throw new ArgumentException("currencyCode jest wymagane", nameof(currencyCode));

        return currencyCode.Trim().ToUpperInvariant(); // przycinka spacji i na duze litery
    }

    private sealed class NbpRatesResponse
    {
        public List<NbpRate> Rates { get; set; } = new();
    }

    private sealed class NbpRate
    {
        public string Code { get; set; } = string.Empty;
        public decimal Mid { get; set; }
    }
}

