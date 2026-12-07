using System.ComponentModel.DataAnnotations;

namespace CargoFlow.Domain.Entities;

public class Offer
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public Shipment Shipment { get; set; } = null!;
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public DateTimeOffset SubmittedDate { get; set; }

    [Required]
    [Range(1, double.MaxValue, ErrorMessage = "Price must be greater than zero")]
    public decimal Price { get; set; }
    public int OfferStateId { get; set; }
    public OfferState OfferState { get; set; } = null!;
    public bool HasWon { get; set; }
    public DateTimeOffset ExpirationDate { get; set; }

    public List<ShipmentAssignment> Assignments { get; set; } = null!;

    [Timestamp]
    public byte[] RowVersion { get; set; }
}
