namespace OrderFlow.Console.Models;

public class OrderItem
{
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }

    // calculated prop or whatever
    public decimal TotalPrice => Product.Price * Quantity;
}