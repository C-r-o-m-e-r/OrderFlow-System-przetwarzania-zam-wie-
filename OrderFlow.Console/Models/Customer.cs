namespace OrderFlow.Console.Models;

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public bool IsVip { get; set; }
    
    // nowe pola z lab 4
    public string? Email { get; set; }
    
    // nawigacja ef
    public List<Order> Orders { get; set; } = new();
}