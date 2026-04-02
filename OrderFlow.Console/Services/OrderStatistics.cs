using System.Collections.Concurrent;
using OrderFlow.Console.Models;

namespace OrderFlow.Console.Services;

public class OrderStatistics
{
    // --- wersja zepsuta (brak synchronizacji) ---
    public int UnsafeTotalProcessed = 0;
    public decimal UnsafeTotalRevenue = 0;
    public Dictionary<OrderStatus, int> UnsafeOrdersPerStatus = new();
    public List<string> UnsafeProcessingErrors = new();

    public void AddUnsafe(Order order, bool hasErrors)
    {
        UnsafeTotalProcessed++;
        UnsafeTotalRevenue += order.TotalAmount;
        
        if (!UnsafeOrdersPerStatus.ContainsKey(order.Status))
            UnsafeOrdersPerStatus[order.Status] = 0;
        UnsafeOrdersPerStatus[order.Status]++;

        if (hasErrors)
            UnsafeProcessingErrors.Add($"blad w zamowieniu {order.Id}");
    }

    // --- wersja naprawiona (thread safety) ---
    private int _safeTotalProcessed = 0;
    private decimal _safeTotalRevenue = 0;
    private readonly ConcurrentDictionary<OrderStatus, int> _safeOrdersPerStatus = new();
    private readonly List<string> _safeProcessingErrors = new();
    private readonly object _lockObj = new();

    // wlasciwosci zeby mozna bylo to czytac
    public int SafeTotalProcessed => _safeTotalProcessed;
    public decimal SafeTotalRevenue => _safeTotalRevenue;
    public IReadOnlyDictionary<OrderStatus, int> SafeOrdersPerStatus => _safeOrdersPerStatus;
    public int SafeErrorsCount => _safeProcessingErrors.Count;

    public void AddSafe(Order order, bool hasErrors)
    {
        // interlocked dla inta
        Interlocked.Increment(ref _safeTotalProcessed);

        // lock dla kasy i listy
        lock (_lockObj)
        {
            _safeTotalRevenue += order.TotalAmount;
            if (hasErrors)
                _safeProcessingErrors.Add($"blad w zamowieniu {order.Id}");
        }

        // concurrentdictionary dla slownika
        _safeOrdersPerStatus.AddOrUpdate(order.Status, 1, (_, count) => count + 1);
    }
}