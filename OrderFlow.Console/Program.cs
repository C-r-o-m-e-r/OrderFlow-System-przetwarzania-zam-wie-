using OrderFlow.Console.Data;
using OrderFlow.Console.Models;
using OrderFlow.Console.Services;

Console.WriteLine("=== ORDER FLOW SYSTEM ===\n");

#region task 2 - validation
Console.WriteLine("--- TASK 2: VALIDATION ---");
var validator = new OrderValidator();

var validOrder = SampleData.Orders[0]; // legit vip
var invalidOrder = SampleData.Orders[5]; // limit broken
var emptyFutureOrder = SampleData.Orders[4]; // future bs

void PrintValidation(Order order)
{
    var errors = validator.ValidateAll(order);
    Console.WriteLine($"validating order id: {order.Id} (client: {order.Customer.Name}):");
    if (errors.Count == 0)
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("  -> order is fine.");
        Console.ResetColor();
    else
    {
        Console.ForegroundColor = ConsoleColor.Red;
        errors.ForEach(e => Console.WriteLine($"  -> FAIL: {e}"));
        Console.ResetColor();
    }
}

PrintValidation(validOrder);
PrintValidation(invalidOrder); 
PrintValidation(emptyFutureOrder); 
#endregion

#region task 3 - delegates n stuff
Console.WriteLine("\n--- TASK 3: DELEGATES IN ACTION ---");
var processor = new OrderProcessor(SampleData.Orders);

// 3.1 predicates
Predicate<Order> isCompleted = o => o.Status == OrderStatus.Completed;
Predicate<Order> isHighValue = o => o.TotalAmount > 1000m;
Predicate<Order> isWarsawCustomer = o => o.Customer.City == "Warszawa";

// 3.2 actions
Action<Order> printAction = o => Console.WriteLine($"[action] order {o.Id}: {o.TotalAmount:C}");
Action<Order> markAsProcessing = o => { if (o.Status == OrderStatus.New) o.Status = OrderStatus.Processing; };

// 3.3 func anon projection
var projected = processor.ProjectOrders(o => new { o.Id, CustomerName = o.Customer.Name, o.TotalAmount });
Console.WriteLine("projected orders (top 2):");
foreach (var p in projected.Take(2)) Console.WriteLine($"  -> {p}");

// 3.4 aggregations
decimal totalRevenue = processor.AggregateOrders(orders => orders.Sum(o => o.TotalAmount));
decimal avgOrder = processor.AggregateOrders(orders => orders.Average(o => o.TotalAmount));
decimal maxOrder = processor.AggregateOrders(orders => orders.Max(o => o.TotalAmount));

Console.WriteLine($"aggregations -> sum: {totalRevenue:C}, avg: {avgOrder:C}, max: {maxOrder:C}");

// 3.5 chain: filter -> sort -> top n -> print
Console.WriteLine("\nchain processing (high value -> sort desc -> top 2 -> print):");
var filteredOrders = processor.FilterOrders(isHighValue)
                              .OrderByDescending(o => o.TotalAmount)
                              .Take(2);
processor.ExecuteOnOrders(filteredOrders, printAction);
#endregion

#region task 4 - linq
Console.WriteLine("\n--- TASK 4: LINQ STUFF ---");
var orders = SampleData.Orders;
var customers = SampleData.Customers;

// 1. join (query syntax) 
// why query? idk looks like sql so it's fine for joins
var ordersByCityQuery = 
    from o in orders
    join c in customers on o.Customer.Id equals c.Id
    group o by c.City into cityGroup
    select new { City = cityGroup.Key, OrdersCount = cityGroup.Count() };

Console.WriteLine("1. orders by city:");
foreach (var item in ordersByCityQuery) Console.WriteLine($"  {item.City}: {item.OrdersCount}");

// 2. flatten with selectmany (method syntax)
// why method? selectmany is just faster to type than double 'from'
var allSoldProducts = orders
    .SelectMany(o => o.Items)
    .Select(i => i.Product.Name)
    .Distinct();

Console.WriteLine("2. unique sold products:");
Console.WriteLine($"  {string.Join(", ", allSoldProducts)}");

// 3. groupby with agg (method syntax)
// why method? chaining methods is smooth here
var avgByCategory = orders
    .SelectMany(o => o.Items)
    .GroupBy(i => i.Product.Category)
    .Select(g => new { Category = g.Key, AvgValue = g.Average(i => i.TotalPrice) });

Console.WriteLine("3. avg value per category:");
foreach (var item in avgByCategory) Console.WriteLine($"  {item.Category}: {item.AvgValue:C}");

// 4. groupjoin - left join pattern (query syntax)
// why query? 'join into' is the only way to left join without pain
var customerOrdersGroupJoin = 
    from c in customers
    join o in orders on c.Id equals o.Customer.Id into customerOrders
    select new { c.Name, OrderCount = customerOrders.Count() };

Console.WriteLine("4. clients and their order counts (left join):");
foreach (var item in customerOrdersGroupJoin) Console.WriteLine($"  {item.Name}: {item.OrderCount}");

// 5. mixed syntax - fav category per customer
// why mixed? query for the messy join, method for the final grouping
var favoriteCategoryPerCustomer = 
    (from o in orders
     from i in o.Items
     group i by new { o.Customer.Name, i.Product.Category } into g
     select new { 
         CustomerName = g.Key.Name, 
         Category = g.Key.Category, 
         Count = g.Sum(x => x.Quantity) 
     })
    .GroupBy(x => x.CustomerName)
    .Select(g => new { 
        CustomerName = g.Key, 
        TopCategory = g.OrderByDescending(x => x.Count).First().Category 
    });

Console.WriteLine("5. fav category per client:");
foreach (var item in favoriteCategoryPerCustomer) Console.WriteLine($"  {item.CustomerName}: {item.TopCategory}");

// 6. top customers by spent (method syntax)
// why method? group by and order by are just cleaner this way
var topCustomers = orders
    .GroupBy(o => o.Customer.Name)
    .Select(g => new { Name = g.Key, TotalSpent = g.Sum(o => o.TotalAmount) })
    .OrderByDescending(x => x.TotalSpent);

Console.WriteLine("6. top clients by cash spent:");
foreach (var item in topCustomers) Console.WriteLine($"  {item.Name}: {item.TotalSpent:C}");
#endregion