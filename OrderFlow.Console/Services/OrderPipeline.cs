using System.Diagnostics;
using OrderFlow.Console.Events;
using OrderFlow.Console.Models;

namespace OrderFlow.Console.Services;

public class OrderPipeline
{
    // zdarzenia z lab 2
    public event EventHandler<OrderStatusChangedEventArgs>? StatusChanged;
    public event EventHandler<OrderValidationEventArgs>? ValidationCompleted;

    private readonly OrderValidator _validator = new();
    private readonly ExternalServiceSimulator _externalServices = new();

    // --- zadanie 1: zdarzenia ---
    public void ProcessOrder(Order order)
    {
        var errors = _validator.ValidateAll(order);
        bool isValid = errors.Count == 0;
        
        ValidationCompleted?.Invoke(this, new OrderValidationEventArgs 
        { 
            Order = order, IsValid = isValid, Errors = errors 
        });

        if (!isValid) 
        {
            ChangeStatus(order, OrderStatus.Cancelled);
            return;
        }

        ChangeStatus(order, OrderStatus.Validated);
        ChangeStatus(order, OrderStatus.Processing);
        ChangeStatus(order, OrderStatus.Completed);
    }

    private void ChangeStatus(Order order, OrderStatus newStatus)
    {
        var oldStatus = order.Status;
        order.Status = newStatus;
        
        StatusChanged?.Invoke(this, new OrderStatusChangedEventArgs
        {
            Order = order,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            Timestamp = DateTime.Now
        });
    }

    // --- zadanie 2: asynchronicznosc ---
    public async Task ProcessOrderAsync(Order order)
    {
        var sw = Stopwatch.StartNew();
        
        // odpalamy wszystkie taski na raz (rownolegle)
        var inventoryTask = _externalServices.CheckInventoryAsync(order.Items.FirstOrDefault()?.Product ?? new Product());
        var paymentTask = _externalServices.ValidatePaymentAsync(order);
        var shippingTask = _externalServices.CalculateShippingAsync(order);

        await Task.WhenAll(inventoryTask, paymentTask, shippingTask);
        
        sw.Stop();
        System.Console.WriteLine($"[async] zamowienie {order.Id} ogarniete w {sw.ElapsedMilliseconds} ms");
    }

    public async Task ProcessMultipleOrdersAsync(List<Order> orders)
    {
        // max 3 na raz zeby nie zajechac pamieci
        using var semaphore = new SemaphoreSlim(3);
        int processedCount = 0;

        var tasks = orders.Select(async order => 
        {
            await semaphore.WaitAsync();
            try
            {
                await ProcessOrderAsync(order);
                int current = Interlocked.Increment(ref processedCount);
                System.Console.WriteLine($"[postep] przetworzono {current}/{orders.Count} zamowien.");
            }
            finally
            {
                semaphore.Release();
            }
        });

        await Task.WhenAll(tasks);
    }
}