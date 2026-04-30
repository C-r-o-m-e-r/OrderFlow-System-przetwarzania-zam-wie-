using Microsoft.EntityFrameworkCore;
using OrderFlow.Console.Data;

namespace OrderFlow.Console.Persistence;

public class DatabaseSeeder
{
    public async Task SeedAsync(OrderFlowContext db)
    {
        // sprawdzamy czy baza jest pusta
        if (await db.Customers.AnyAsync()) return;

        // bierzemy dane z lab 1 i dodajemy do bazy
        var customers = SampleData.Customers;
        // ustawiamy domyslny stock dla produktow
        var products = SampleData.Products;
        foreach (var p in products) p.Stock = 10; 
        
        var orders = SampleData.Orders;

        await db.Customers.AddRangeAsync(customers);
        await db.Products.AddRangeAsync(products);
        await db.Orders.AddRangeAsync(orders);

        await db.SaveChangesAsync();
        System.Console.WriteLine("[seeder] baza zapelniona danymi testowymi.");
    }
}