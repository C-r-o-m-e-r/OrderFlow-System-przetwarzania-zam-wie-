namespace OrderFlow.Console.Models;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Price { get; set; }
    
    // nowe pole z lab 4 (do transakcji)
    public int Stock { get; set; } 
}