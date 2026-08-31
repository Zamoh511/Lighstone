using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrdersInventory.Api.Models;

public enum OrderStatus
{
    Pending = 0,
    Accepted = 1,
    Rejected = 2
}

public class Order
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(300)]
    public string ExternalOrderId { get; set; } = null!;

    public DateTime PlacedAt { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<OrderItem> Items { get; set; } = new();
}
