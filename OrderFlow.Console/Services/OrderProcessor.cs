using OrderFlow.Console.Models;

namespace OrderFlow.Console.Services;

public class OrderProcessor
{
    private readonly IEnumerable<Order> _orders;

    public OrderProcessor(IEnumerable<Order> orders)
    {
        _orders = orders;
    }

    // filtering with predicate
    public IEnumerable<Order> FilterOrders(Predicate<Order> predicate)
    {
        foreach (var order in _orders)
        {
            if (predicate(order))
                yield return order;
        }
    }

    // doing things with action
    public void ExecuteOnOrders(IEnumerable<Order> orders, Action<Order> action)
    {
        foreach (var order in orders)
        {
            action(order);
        }
    }

    // projecting stuff using func
    public IEnumerable<T> ProjectOrders<T>(Func<Order, T> projection)
    {
        foreach (var order in _orders)
        {
            yield return projection(order);
        }
    }

    // some weird aggregation func
    public decimal AggregateOrders(Func<IEnumerable<Order>, decimal> aggregator)
    {
        return aggregator(_orders);
    }
}