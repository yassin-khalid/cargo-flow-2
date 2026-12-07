using System.ComponentModel.DataAnnotations;

namespace CargoFlow.Domain.Entities;

public class Customer : UserProfile
{
    [Required]
    [MaxLength(25, ErrorMessage = "Name must have 25 character maximum")]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(10, ErrorMessage = "NationalId must have 10 characters maximum")]
    public string NationalId { get; set; } = null!;

    public List<Shipment> Shipments { get; set; } = [];
    public List<ShipmentAssignment> Assignments { get; set; } = [];
}
