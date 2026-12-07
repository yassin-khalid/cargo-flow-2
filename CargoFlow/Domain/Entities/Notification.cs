using System.ComponentModel.DataAnnotations;
using CargoFlow.Domain.Enums;

namespace CargoFlow.Domain.Entities;

public class Notification
{
    public int Id { get; set; }

    public int RecipientId { get; set; }
    public UserProfile Recipient { get; set; } = null!;

    public int ShipmentId { get; set; }
    public Shipment Shipment { get; set; } = null!;

    public NotificationType Type { get; set; }

    [Required]
    [MaxLength(25, ErrorMessage = "Title must have 25 characters maximum")]
    public string Title { get; set; } = null!;

    [Required]
    [MaxLength(100, ErrorMessage = "Message must have 100 characters maximum")]
    public string Message { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}
