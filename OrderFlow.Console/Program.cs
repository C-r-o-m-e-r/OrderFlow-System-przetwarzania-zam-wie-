using OrderFlow.Console.Data;
using OrderFlow.Console.Models;
using OrderFlow.Console.Persistence;
using OrderFlow.Console.Services;
using OrderFlow.Console.Watchers;

System.Console.WriteLine("=== orderflow lab 3 ===\n");

var orders = SampleData.Orders;
var pipeline = new OrderPipeline();
var repo = new OrderRepository();
var reportBuilder = new XmlReportBuilder();

// podpinamy event z lab 2 zeby pokazac ze dziala z plikami z lab 3
pipeline.StatusChanged += (sender, args) => 
    System.Console.WriteLine($"[pipeline] zamowienie {args.Order.Id} zmienilo status na: {args.NewStatus}");

string dataDir = "data";
string inboxDir = "inbox";

#region zadanie 1
System.Console.WriteLine("--- zad 1: json i xml (zapis i odczyt) ---");

string jsonPath = Path.Combine(dataDir, "orders.json");
string xmlPath = Path.Combine(dataDir, "orders.xml");

// zapis
await repo.SaveToJsonAsync(orders, jsonPath);
await repo.SaveToXmlAsync(orders, xmlPath);

// odczyt
var loadedJson = await repo.LoadFromJsonAsync(jsonPath);
var loadedXml = await repo.LoadFromXmlAsync(xmlPath);

System.Console.WriteLine($"oryginal z pamieci: {orders.Count} sztuk");
System.Console.WriteLine($"wczytane z json: {loadedJson.Count} sztuk");
System.Console.WriteLine($"wczytane z xml: {loadedXml.Count} sztuk");
#endregion

#region zadanie 2
System.Console.WriteLine("\n--- zad 2: raport linq to xml ---");

string reportPath = Path.Combine(dataDir, "report.xml");
var report = reportBuilder.BuildReport(orders);
await reportBuilder.SaveReportAsync(report, reportPath);
System.Console.WriteLine("raport wygenerowany z linq to xml i zapisany.");

var highValueIds = await reportBuilder.FindHighValueOrderIdsAsync(reportPath, 1000m);
System.Console.WriteLine($"id zamowien powyzej 1000 pln (prosto z pliku xml): {string.Join(", ", highValueIds)}");
#endregion

#region zadanie 3
System.Console.WriteLine("\n--- zad 3: watcher folderu inbox ---");

using var watcher = new InboxWatcher(inboxDir, pipeline);
System.Console.WriteLine("watcher wlaczony. za 2 sekundy symulujemy wrzucenie pliku...");

await Task.Delay(2000);

// sztucznie tworzymy plik w inboxie zeby watcher go zlapal
string dropPath = Path.Combine(inboxDir, "nowe_zamowienia.json");
await repo.SaveToJsonAsync(orders.Take(2), dropPath);

// dajemy czas watcherowi na przepalenie i przetworzenie (zobaczymy logi z pipeline)
await Task.Delay(4000);

System.Console.WriteLine("\nkoniec dzialania lab 3.");
#endregion