namespace OrderFlow.Console.Models;

public class Order
{
    public int Id { get; set; }
    
    // klucz obcy
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    
    public DateTime OrderDate { get; set; }
    public OrderStatus Status { get; set; }
    
    // nowe pole z lab 4
    public string? Notes { get; set; }
    
    // nawigacja
    public List<OrderItem> Items { get; set; } = new();

    public decimal TotalAmount => Items.Sum(i => i.TotalPrice);
}