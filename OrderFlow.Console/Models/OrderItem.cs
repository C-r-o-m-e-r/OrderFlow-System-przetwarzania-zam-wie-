namespace OrderFlow.Console.Models;

public class OrderItem
{
    // klucz glowny dla ef
    public int Id { get; set; }
    
    // klucze obce
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    
    public int Quantity { get; set; }

    public decimal TotalPrice => Product != null ? Product.Price * Quantity : 0;
}