using System.Text.Encodings.Web;
using System.Text.Json;
using System.Xml.Serialization;
using OrderFlow.Console.Models;

namespace OrderFlow.Console.Persistence;

public class OrderRepository
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true, // wciecia
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, // camelcase
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // polskie znaki bez ucieczki
    };

    public async Task SaveToJsonAsync(IEnumerable<Order> orders, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        await JsonSerializer.SerializeAsync(fs, orders, _jsonOptions);
    }

    public async Task<List<Order>> LoadFromJsonAsync(string path)
    {
        if (!File.Exists(path)) return new List<Order>(); // obsluga braku pliku
        
        await using var fs = new FileStream(path, FileMode.Open, FileAccess.Read);
        return await JsonSerializer.DeserializeAsync<List<Order>>(fs, _jsonOptions) ?? new List<Order>();
    }

    public async Task SaveToXmlAsync(IEnumerable<Order> orders, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var serializer = new XmlSerializer(typeof(List<Order>));
        
        await using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        await Task.Run(() => serializer.Serialize(fs, orders.ToList()));
    }

    public async Task<List<Order>> LoadFromXmlAsync(string path)
    {
        if (!File.Exists(path)) return new List<Order>();

        var serializer = new XmlSerializer(typeof(List<Order>));
        await using var fs = new FileStream(path, FileMode.Open, FileAccess.Read);
        return await Task.Run(() => (List<Order>?)serializer.Deserialize(fs) ?? new List<Order>());
    }
}