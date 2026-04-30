using System.Text.Json.Serialization;
using System.Xml.Serialization;

namespace OrderFlow.Console.Models;

[XmlRoot("zamowienie")]
public class Order
{
    // json: custom name, xml: attribute
    [JsonPropertyName("identyfikator")]
    [XmlAttribute("id")]
    public int Id { get; set; }

    // xml: custom element
    [XmlElement("daneKlienta")]
    public Customer Customer { get; set; } = null!;
    
    public DateTime OrderDate { get; set; }
    public OrderStatus Status { get; set; }
    public List<OrderItem> Items { get; set; } = new();

    // ignorujemy w plikach bo to wlasciwosc wyliczana
    [JsonIgnore]
    [XmlIgnore]
    public decimal TotalAmount => Items.Sum(i => i.TotalPrice);
}