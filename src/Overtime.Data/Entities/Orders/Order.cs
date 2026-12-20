using Overtime.Data.Entities.Users;
using Overtime.Data.Entities.Payments;

namespace Overtime.Data.Entities.Orders;

public enum ShippingMethod { ExpressPost, Tipax }

public class Order
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = "";
    public Guid CartId { get; set; }
    public DateTime CreatedAt { get; set; }
    public long Total { get; set; }
    public OrderStatus Status { get; set; }
    public ShippingMethod? ShippingMethod { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public int? AddressId { get; set; }
    public int? UserId { get; set; }

    public List<OrderItem> Items { get; set; } = [];
    public Address? Address { get; set; }
    public User? User { get; set; }
}
