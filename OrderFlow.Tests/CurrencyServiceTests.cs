using System.Net;
using System.Net.Http;
using System.Text;
using OrderFlow.Console.Services;

namespace OrderFlow.Tests;

public class CurrencyServiceTests
{
    private static CurrencyService CreateService(TestHttpMessageHandler handler)
    {
        var http = new HttpClient(handler); // tutaj podpinamy nasz testowy handler
        return new CurrencyService(http);
    }

    private static StringContent JsonContent(string json)
        => new(json, Encoding.UTF8, "application/json");

    private static string BuildNbpResponse(string code, decimal mid)
    {
        return $@"{{
  ""table"": ""A"",
  ""rates"": [
    {{ ""currency"": ""Test-{code}"", ""code"": ""{code}"", ""mid"": {mid.ToString(System.Globalization.CultureInfo.InvariantCulture)} }}
  ]
}}";
    }

    [Fact]
    public async Task GetRateAsync_HappyPath_ReturnsRate()
    {
        var handler = new TestHttpMessageHandler((req, ct) =>
        {
            var json = BuildNbpResponse("USD", 4.2m); // udajemy ze nbp zwraca 4.2
            var resp = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent(json)
            };
            return Task.FromResult(resp);
        });

        var service = CreateService(handler); // tworzymy serwis z fejkowym http

        var rate = await service.GetRateAsync("USD");

        Assert.Equal(4.2m, rate);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task GetRateAsync_Pln_ReturnsOneWithoutApiCall()
    {
        var handler = new TestHttpMessageHandler((req, ct) =>
        {
            throw new Exception("Nie powinno byc wywolania API dla PLN.");
        });

        var service = CreateService(handler);

        var rate = await service.GetRateAsync("pln");

        Assert.Equal(1.0m, rate);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task GetRateAsync_UnknownCurrency_ReturnsNullFor404()
    {
        var handler = new TestHttpMessageHandler((req, ct) =>
        {
            var resp = new HttpResponseMessage(HttpStatusCode.NotFound);
            return Task.FromResult(resp);
        });

        var service = CreateService(handler);

        var rate = await service.GetRateAsync("ZZZ");

        Assert.Null(rate);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task GetRateAsync_ServerError_ThrowsCurrencyServiceExceptionFor500()
    {
        var handler = new TestHttpMessageHandler((req, ct) =>
        {
            var resp = new HttpResponseMessage(HttpStatusCode.InternalServerError);
            return Task.FromResult(resp);
        });

        var service = CreateService(handler);

        await Assert.ThrowsAsync<CurrencyServiceException>(() => service.GetRateAsync("USD"));
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task ConvertAsync_ReturnsConvertedValue()
    {
        var handler = new TestHttpMessageHandler((req, ct) =>
        {
            var uri = req.RequestUri!.ToString();

            decimal mid = uri.Contains("/USD/") ? 4m : uri.Contains("/EUR/") ? 5m : 0m;
            if (mid == 0m)
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

            var json = BuildNbpResponse(uri.Contains("/USD/") ? "USD" : "EUR", mid);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent(json)
            });
        });

        var service = CreateService(handler);

        var converted = await service.ConvertAsync(10m, "USD", "EUR");

        // wzor: amount * fromRate / toRate = 10 * 4 / 5 = 8
        Assert.Equal(8m, converted);
        Assert.Equal(2, handler.CallCount);
    }

    [Fact]
    public async Task GetRateAsync_BuildsCorrectUrl()
    {
        var expectedUrl = "https://api.nbp.pl/api/exchangerates/rates/A/USD/?format=json";

        var handler = new TestHttpMessageHandler((req, ct) =>
        {
            Assert.NotNull(req.RequestUri);
            Assert.Equal(expectedUrl, req.RequestUri!.ToString());

            var json = BuildNbpResponse("USD", 4.2m);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent(json)
            });
        });

        var service = CreateService(handler);

        var rate = await service.GetRateAsync("usd");

        Assert.Equal(4.2m, rate);
        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task GetRateAsync_CachesResponses_ForSameCurrency()
    {
        var handler = new TestHttpMessageHandler((req, ct) =>
        {
            var json = BuildNbpResponse("USD", 4.2m);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent(json)
            });
        });

        var service = CreateService(handler);

        var rate1 = await service.GetRateAsync("USD");
        var rate2 = await service.GetRateAsync("USD");

        Assert.Equal(4.2m, rate1);
        Assert.Equal(4.2m, rate2);
        Assert.Equal(1, handler.CallCount);
    }
}

