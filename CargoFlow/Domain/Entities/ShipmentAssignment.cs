using System.ComponentModel.DataAnnotations;
using CargoFlow.Domain.Enums;
using CargoFlow.Helpers;

namespace CargoFlow.Domain.Entities;

public class ShipmentAssignment
{
    public int Id { get; set; }

    public int ShipmentId { get; set; }
    public Shipment Shipment { get; set; } = null!;

    public int OfferId { get; set; }
    public Offer Offer { get; set; } = null!;

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    [Required]
    public DateTimeOffset CreatedAtUtc { get; set; }

    public int AssignedByCustomerId { get; set; }
    public Customer AssignedByCustomer { get; set; } = null!;

    public ShipmentAssignmentStatus Status { get; set; }
    public string? Notes { get; set; }

    public void EnusreIsActive()
    {
        if (Status.IsTermianlStatus())
        {
            throw new InvalidOperationException($"Shipment Assignment {Id} is in terminal status");
        }
    }

    public void EnsureCanBeTransitionTo(ShipmentAssignmentStatus status)
    {
        if (!Status.CanBeTransitionTo(status))
        {
            throw new InvalidOperationException(
                $"Shipment Assignment {Id} currently has '{Status}' and can not be switched to '{status}'"
            );
        }
    }
}
