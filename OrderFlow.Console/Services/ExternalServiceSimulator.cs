using OrderFlow.Console.Models;

namespace OrderFlow.Console.Services;

public class ExternalServiceSimulator
{
    // opoznienia zeby symulowac prawdziwe api
    public async Task CheckInventoryAsync(Product product)
    {
        int delay = Random.Shared.Next(500, 1500);
        await Task.Delay(delay);
    }

    public async Task ValidatePaymentAsync(Order order)
    {
        int delay = Random.Shared.Next(1000, 2000);
        await Task.Delay(delay);
    }

    public async Task CalculateShippingAsync(Order order)
    {
        int delay = Random.Shared.Next(300, 800);
        await Task.Delay(delay);
    }
}