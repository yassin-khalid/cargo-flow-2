using System.ComponentModel.DataAnnotations;

namespace CargoFlow.Domain;

public class Shipment
{
    public int Id { get; set; }

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    [Required]
    [MaxLength(250, ErrorMessage = "Description must have 250 characters maximum")]
    public string Description { get; set; } = null!;

    public int PickupId { get; set; }
    public Address Pickup { get; set; } = null!;
    public int DestinationId { get; set; }
    public Address Destination { get; set; } = null!;

    [Required]
    [Range(1, double.MaxValue, ErrorMessage = "Weight must be greater than zero")]
    public decimal Weight { get; set; }
    public int WeightTypeId { get; set; }
    public WeightType WeightType { get; set; } = null!;

    public int ShipmentStatusId { get; set; }
    public ShipmentStatus ShipmentStatus { get; set; } = null!;

    public List<Offer> Offers { get; set; } = [];
    public List<ShipmentStatusHistory> ShipmentStatusHistories { get; set; } = [];
    public List<Notification> Notifications { get; set; } = [];
    public List<ShipmentDocument> Documents { get; set; } = [];
    public List<ShipmentTrackingEvent> ShipmentTrackingEvents { get; set; } = [];

    public int? AssignedCompanyId { get; set; }
    public Company? AssignedCompany { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; }
}
