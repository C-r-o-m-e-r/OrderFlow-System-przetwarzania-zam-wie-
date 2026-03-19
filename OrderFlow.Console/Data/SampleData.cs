using OrderFlow.Console.Models;

namespace OrderFlow.Console.Data;

public static class SampleData
{
    public static List<Customer> Customers { get; }
    public static List<Product> Products { get; }
    public static List<Order> Orders { get; }

    static SampleData()
    {
        Customers = new List<Customer>
        {
            new() { Id = 1, Name = "Jan Kowalski", City = "Warszawa", IsVip = false },
            new() { Id = 2, Name = "Anna Nowak", City = "Kraków", IsVip = true }, // vip dude
            new() { Id = 3, Name = "Piotr Wiśniewski", City = "Warszawa", IsVip = false },
            new() { Id = 4, Name = "Maria Wójcik", City = "Gdańsk", IsVip = true } // another vip
        };

        Products = new List<Product>
        {
            new() { Id = 1, Name = "Laptop Dell", Category = "Elektronika", Price = 4500m },
            new() { Id = 2, Name = "Myszka Logitech", Category = "Elektronika", Price = 150m },
            new() { Id = 3, Name = "Kawa Arabica", Category = "Spożywcze", Price = 60m },
            new() { Id = 4, Name = "Kubek termiczny", Category = "Akcesoria", Price = 80m },
            new() { Id = 5, Name = "Monitor LG", Category = "Elektronika", Price = 1200m }
        };

        Orders = new List<Order>
        {
            // legit vip order
            new() { Id = 101, Customer = Customers[1], OrderDate = DateTime.Now.AddDays(-2), Status = OrderStatus.New,
                Items = { new() { Product = Products[0], Quantity = 1 }, new() { Product = Products[1], Quantity = 2 } } },
            
            // normal fine order
            new() { Id = 102, Customer = Customers[0], OrderDate = DateTime.Now.AddDays(-5), Status = OrderStatus.Completed,
                Items = { new() { Product = Products[2], Quantity = 5 } } },
            
            // empty order gonna fail validation lul
            new() { Id = 103, Customer = Customers[2], OrderDate = DateTime.Now.AddDays(-1), Status = OrderStatus.New, 
                Items = new List<OrderItem>() },
            
            // dead order
            new() { Id = 104, Customer = Customers[3], OrderDate = DateTime.Now.AddDays(-10), Status = OrderStatus.Cancelled,
                Items = { new() { Product = Products[4], Quantity = 1 } } },
            
            // from the future, will fail func
            new() { Id = 105, Customer = Customers[0], OrderDate = DateTime.Now.AddDays(2), Status = OrderStatus.New,
                Items = { new() { Product = Products[3], Quantity = 1 } } },
            
            // way too expensive for a non-vip
            new() { Id = 106, Customer = Customers[2], OrderDate = DateTime.Now, Status = OrderStatus.New,
                Items = { new() { Product = Products[0], Quantity = 5 } } } 
        };
    }
}