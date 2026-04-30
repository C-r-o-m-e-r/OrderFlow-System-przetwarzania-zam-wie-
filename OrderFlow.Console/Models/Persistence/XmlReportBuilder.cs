using System.Xml.Linq;
using OrderFlow.Console.Models;

namespace OrderFlow.Console.Persistence;

public class XmlReportBuilder
{
    public XDocument BuildReport(IEnumerable<Order> orders)
    {
        return new XDocument(
            new XElement("report",
                new XAttribute("generated", DateTime.Now.ToString("s")),
                
                new XElement("summary",
                    new XAttribute("totalOrders", orders.Count()),
                    new XAttribute("totalRevenue", orders.Sum(o => o.TotalAmount))
                ),

                new XElement("byStatus",
                    orders.GroupBy(o => o.Status).Select(g => 
                        new XElement("status",
                            new XAttribute("name", g.Key.ToString()),
                            new XAttribute("count", g.Count()),
                            new XAttribute("revenue", g.Sum(x => x.TotalAmount))
                        )
                    )
                ),

                new XElement("byCustomer",
                    orders.GroupBy(o => o.Customer).Select(g =>
                        new XElement("customer",
                            new XAttribute("id", g.Key.Id),
                            new XAttribute("name", g.Key.Name),
                            new XAttribute("isVip", g.Key.IsVip.ToString().ToLower()),
                            new XElement("orderCount", g.Count()),
                            new XElement("totalSpent", g.Sum(x => x.TotalAmount)),
                            new XElement("orders",
                                g.Select(o => 
                                    new XElement("orderRef",
                                        new XAttribute("id", o.Id),
                                        new XAttribute("total", o.TotalAmount)
                                    )
                                )
                            )
                        )
                    )
                )
            )
        );
    }

    public async Task SaveReportAsync(XDocument report, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        await report.SaveAsync(fs, SaveOptions.None, CancellationToken.None);
    }

    public async Task<IEnumerable<int>> FindHighValueOrderIdsAsync(string reportPath, decimal threshold)
    {
        if (!File.Exists(reportPath)) return Enumerable.Empty<int>();

        await using var fs = new FileStream(reportPath, FileMode.Open, FileAccess.Read);
        var doc = await XDocument.LoadAsync(fs, LoadOptions.None, CancellationToken.None);

        // czytamy xml bez ladowania do pamieci jako obiekty
        return doc.Descendants("orderRef")
            .Where(x => (decimal)x.Attribute("total")! > threshold)
            .Select(x => (int)x.Attribute("id")!);
    }
}