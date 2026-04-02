using OrderFlow.Console.Models;

namespace OrderFlow.Console.Events;

public class OrderStatusChangedEventArgs : EventArgs
{
    public Order Order { get; set; } = null!;
    public OrderStatus OldStatus { get; set; }
    public OrderStatus NewStatus { get; set; }
    public DateTime Timestamp { get; set; }
}