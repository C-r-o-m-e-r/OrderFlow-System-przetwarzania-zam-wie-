using System.Diagnostics;
using OrderFlow.Console.Data;
using OrderFlow.Console.Models;
using OrderFlow.Console.Services;

System.Console.WriteLine("=== orderflow lab 2 ===\n");

var orders = SampleData.Orders; 
var pipeline = new OrderPipeline();

// zad 1 - eventy
System.Console.WriteLine("--- zad 1: zdarzenia ---");

// podpinamy subskrybentow
pipeline.StatusChanged += (sender, args) => 
    System.Console.WriteLine($"[log] status zamowienia {args.Order.Id} zmienil sie na {args.NewStatus}");

pipeline.ValidationCompleted += (sender, args) => {
    if (!args.IsValid) 
        System.Console.WriteLine($"[mail] anulowano zamowienie {args.Order.Id} (bledy)");
};

// przepuszczamy 2 zamowienia zeby pokazac ze dziala
pipeline.ProcessOrder(orders[0]); // to pojdzie gladko
pipeline.ProcessOrder(orders[4]); // to wywali blad

// zad 2 - async i await
System.Console.WriteLine("\n--- zad 2: task.whenall i czasy ---");
var sw = Stopwatch.StartNew();

// test sekwencyjny (jedno po drugim)
System.Console.WriteLine("leci sekwencyjnie...");
foreach (var o in orders) 
{
    await pipeline.ProcessOrderAsync(o);
}
sw.Stop();
var timeSeq = sw.ElapsedMilliseconds;

sw.Restart();

// test rownolegly (z semaforem max 3)
System.Console.WriteLine("\nleci rownolegle...");
await pipeline.ProcessMultipleOrdersAsync(orders);
sw.Stop();
var timePar = sw.ElapsedMilliseconds;

System.Console.WriteLine($"\nwynik -> sekwencyjnie: {timeSeq}ms, rownolegle: {timePar}ms");

// zad 3 - thread safety
System.Console.WriteLine("\n--- zad 3: wyscigi i locki ---");
var stats = new OrderStatistics();

// robimy sztuczny tlum 5k zamowien zeby wymusic wyscigi
var bigList = new List<Order>();
for (int i = 0; i < 5000; i++) bigList.Add(orders[0]);

// wersja zepsuta - wywali wyjatek na slowniku albo zle policzy
try 
{
    Parallel.ForEach(bigList, o => stats.AddUnsafe(o, false));
} 
catch 
{
    System.Console.WriteLine("[blad] wyscig watkow wysypal slownik (zgodnie z planem)");
}
System.Console.WriteLine($"policzone bez lockow: {stats.UnsafeTotalProcessed} / 5000 (prawie nigdy nie dobija do maxa)");

// wersja ogarnieta - wszystko policzy co do sztuki
Parallel.ForEach(bigList, o => stats.AddSafe(o, false));
System.Console.WriteLine($"policzone z lockami i interlocked: {stats.SafeTotalProcessed} / 5000 (zawsze rowne)");
System.Console.WriteLine($"kasa obliczona bezpiecznie: {stats.SafeTotalRevenue}");