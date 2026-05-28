using Microsoft.EntityFrameworkCore;
using System.Net.Http;
using OrderFlow.Console.Models;
using OrderFlow.Console.Persistence;
using OrderFlow.Console.Services;

System.Console.WriteLine("=== orderflow lab 4 (ef core) ===\n");

using var db = new OrderFlowContext();

// 1. migracje i seed
System.Console.WriteLine("tworzenie bazy i seedowanie...");
await db.Database.MigrateAsync();
var seeder = new DatabaseSeeder();
await seeder.SeedAsync(db);

#region zadanie 2 - crud
System.Console.WriteLine("\n--- zad 2: crud na bazie ---");

// create
var firstCustomer = await db.Customers.FirstAsync();
var firstProduct = await db.Products.FirstAsync();
var newOrder = new Order 
{ 
    Customer = firstCustomer, OrderDate = DateTime.Now, Status = OrderStatus.New, Notes = "szybka wysylka"
};
newOrder.Items.Add(new OrderItem { Product = firstProduct, Quantity = 2 });
db.Orders.Add(newOrder);
await db.SaveChangesAsync();
System.Console.WriteLine($"[create] dodano zamowienie #{newOrder.Id} z 1 pozycja.");

// read
var orderToRead = await db.Orders.Include(o => o.Customer).Include(o => o.Items).ThenInclude(i => i.Product).FirstAsync(o => o.Id == newOrder.Id);
System.Console.WriteLine($"[read] pobrano: zamowienie {orderToRead.Id}, klient: {orderToRead.Customer.Name}, kwota: {orderToRead.TotalAmount}");

// update
orderToRead.Status = OrderStatus.Processing;
orderToRead.Notes = "zmieniono status";
await db.SaveChangesAsync();
System.Console.WriteLine($"[update] zmieniono status zamowienia {orderToRead.Id} na {orderToRead.Status}.");

// delete (szukamy anulowanego, jak nie ma to trudno)
var orderToDelete = await db.Orders.FirstOrDefaultAsync(o => o.Status == OrderStatus.Cancelled);
if (orderToDelete != null)
{
    db.Orders.Remove(orderToDelete);
    await db.SaveChangesAsync();
    System.Console.WriteLine($"[delete] usunieto zamowienie {orderToDelete.Id}.");
}
#endregion

#region zadanie 3 - linq i transakcje
System.Console.WriteLine("\n--- zad 3: zapytania linq ---");

// 1. vip > kwota
var vipOrders = await db.Orders
    .Include(o => o.Customer).Include(o => o.Items).ThenInclude(i => i.Product)
    .Where(o => o.Customer.IsVip && o.Items.Sum(i => i.Product.Price * i.Quantity) > 100m)
    .ToListAsync();
System.Console.WriteLine($"1. zamowienia vip > 100: {vipOrders.Count}");

// 2. ranking klientow
var ranking = await db.Orders
    .Include(o => o.Customer).Include(o => o.Items).ThenInclude(i => i.Product)
    .GroupBy(o => o.Customer.Name)
    .Select(g => new { Name = g.Key, Total = g.Sum(o => o.Items.Sum(i => i.Product.Price * i.Quantity)) })
    .OrderByDescending(x => x.Total)
    .ToListAsync();
System.Console.WriteLine($"2. top klient: {ranking.FirstOrDefault()?.Name} ({ranking.FirstOrDefault()?.Total})");

// 3. srednia per miasto
var avgByCity = await db.Orders
    .Include(o => o.Customer).Include(o => o.Items).ThenInclude(i => i.Product)
    .GroupBy(o => o.Customer.City)
    .Select(g => new { City = g.Key, Avg = g.Average(o => o.Items.Sum(i => i.Product.Price * i.Quantity)) })
    .ToListAsync();
System.Console.WriteLine($"3. miasto {avgByCity.FirstOrDefault()?.City} srednio wydaje: {avgByCity.FirstOrDefault()?.Avg}");

// 4. produkty nigdy nie zamowione (anti-join)
var unsold = await db.Products.Where(p => !db.OrderItems.Any(i => i.ProductId == p.Id)).ToListAsync();
System.Console.WriteLine($"4. ile produktow nie schodzi: {unsold.Count}");

// 5. dynamiczne zapytanie
OrderStatus? filterStatus = OrderStatus.New;
decimal minKwota = 50m;
var query = db.Orders.Include(o => o.Items).ThenInclude(i => i.Product).AsQueryable();
if (filterStatus.HasValue) query = query.Where(o => o.Status == filterStatus.Value);
var dynamicResult = await query.ToListAsync();
// filtrujemy kwote w pamieci bo zignorowalismy totalamount w db
int passedDynamic = dynamicResult.Count(o => o.TotalAmount > minKwota);
System.Console.WriteLine($"5. dynamiczne filtry (status new, min 50 pln): {passedDynamic}");

System.Console.WriteLine("\n--- zad 3: transakcja ---");
async Task ProcessOrderAsync(OrderFlowContext ctx, int orderId)
{
    using var transaction = await ctx.Database.BeginTransactionAsync();
    try
    {
        var order = await ctx.Orders.Include(o => o.Items).ThenInclude(i => i.Product).FirstAsync(o => o.Id == orderId);
        order.Status = OrderStatus.Processing;
        await ctx.SaveChangesAsync();

        foreach (var item in order.Items)
        {
            if (item.Product.Stock < item.Quantity) throw new Exception($"brak towaru: {item.Product.Name}");
            item.Product.Stock -= item.Quantity;
        }

        order.Status = OrderStatus.Completed;
        await ctx.SaveChangesAsync();
        await transaction.CommitAsync();
        System.Console.WriteLine($"[transakcja] sukces: zamowienie {orderId} zrealizowane.");
    }
    catch (Exception ex)
    {
        await transaction.RollbackAsync();
        System.Console.WriteLine($"[transakcja] rollback! {ex.Message}");
    }
}

// test sukcesu
await ProcessOrderAsync(db, newOrder.Id);

// test rollbacku (ustawiamy stock na 0)
var p = await db.Products.FirstAsync();
p.Stock = 0;
await db.SaveChangesAsync();
await ProcessOrderAsync(db, newOrder.Id); // to zrzuci wyjatek
#endregion

System.Console.WriteLine("\n--- konwersja sum PLN do USD i EUR ---");

using var httpClient = new HttpClient();
var currencyService = new CurrencyService(httpClient);
var currencyConverter = new OrderCurrencyConverter(currencyService);

var ordersForTotals = await db.Orders
    .Include(o => o.Customer)
    .Include(o => o.Items)
    .ThenInclude(i => i.Product)
    .ToListAsync();

foreach (var order in ordersForTotals)
{
    var totalUsd = await currencyConverter.ConvertOrderTotalAsync(order, "USD");
    var totalEur = await currencyConverter.ConvertOrderTotalAsync(order, "EUR");
    System.Console.WriteLine(
        $"Zamowienie #{order.Id}: PLN={order.TotalAmount}, USD={totalUsd}, EUR={totalEur}");
}

System.Console.WriteLine("\nkoniec dema lab 4.");