using CargoFlow.Data;
using CargoFlow.Domain.Entities;
using CargoFlow.Domain.Enums;
using CargoFlow.Helpers;
using Microsoft.EntityFrameworkCore;

namespace CargoFlow.Services.ShipmentAssignmentServices;

public interface IShipmentAssignmentService
{
    Task<ShipmentAssignment> AssignAsync(
        Shipment shipment,
        Offer offer,
        string? notes = null,
        CancellationToken cancellationToken = default
    );

    Task EnsureShipmentIsAssignableAsync(
        int shipmentId,
        CancellationToken cancellationToken = default
    );

    Task EnsureCompanyHasActiveAssignmentAsync(
        int shipmentId,
        int companyId,
        CancellationToken cancellationToken = default
    );

    Task<ShipmentAssignment> GetShipmentActiveAssignmentForCompanyAsync(
        int shipmentId,
        int companyId,
        CancellationToken cancellationToken = default
    );

    Task<ShipmentAssignment> GetShipmentActiveAssignmentForCustomerAsync(
        int shipmentId,
        int customerId,
        CancellationToken cancellationToken = default
    );

    Task<ShipmentAssignment> GetShipmentLastAssignmentForCompanyAsync(
        int shipmentId,
        int companyId,
        CancellationToken cancellationToken = default
    );
    Task<ShipmentAssignment> GetShipmentLastAssignmentForCustomerAsync(
        int shipmentId,
        int customerId,
        CancellationToken cancellationToken = default
    );

    ShipmentAssignment Assign(Shipment shipment, Offer offer, string? notes = null);
}

public class ShipmentAssignmentService(TimeProvider timeProvider, CargoFlowDbContext db)
    : IShipmentAssignmentService
{
    private const string ActiveAssignmentIndexName = "IX_ShipmentAssignments_ShipmentId";

    public ShipmentAssignment Assign(Shipment shipment, Offer offer, string? notes = null)
    {
        var assignment = new ShipmentAssignment()
        {
            ShipmentId = shipment.Id,
            AssignedByCustomerId = shipment.CustomerId,
            Status = ShipmentAssignmentStatus.Assigned,
            CreatedAtUtc = timeProvider.GetUtcNow(),
            OfferId = offer.Id,
            CompanyId = offer.CompanyId,
            Notes = notes,
        };

        db.ShipmentAssignments.Add(assignment);

        return assignment;
    }

    public async Task<ShipmentAssignment> AssignAsync(
        Shipment shipment,
        Offer offer,
        string? notes = null,
        CancellationToken cancellationToken = default
    )
    {
        var assignment = Assign(shipment, offer, notes);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return assignment;
        }
        catch (DbUpdateException ex)
            when (ExceptionsHelpers.IsUniqueConstraintViolation(ex, ActiveAssignmentIndexName))
        {
            throw new InvalidOperationException(
                $"Shipment {shipment.Id} already has an active assignment",
                ex
            );
        }
    }

    public async Task EnsureCompanyHasActiveAssignmentAsync(
        int shipmentId,
        int companyId,
        CancellationToken cancellationToken = default
    )
    {
        var assignment =
            await db.ShipmentAssignments.FirstOrDefaultAsync(
                a => a.ShipmentId == shipmentId && a.Status.IsActive(),
                cancellationToken
            ) ?? throw new KeyNotFoundException($"Shipment {shipmentId} has no active assignment");

        if (assignment.CompanyId != companyId)
        {
            throw new UnauthorizedAccessException(
                $"Shipment {shipmentId} is assigned to another company"
            );
        }
    }

    public async Task EnsureShipmentIsAssignableAsync(
        int shipmentId,
        CancellationToken cancellationToken = default
    )
    {
        var currentlyAssigned = await db.ShipmentAssignments.AnyAsync(
            a => a.ShipmentId == shipmentId && a.Status.IsActive(),
            cancellationToken
        );

        if (currentlyAssigned)
        {
            throw new InvalidOperationException(
                $"Shipment {shipmentId} already has an active assignment and cannot be assigned"
            );
        }
    }

    public async Task<ShipmentAssignment> GetShipmentActiveAssignmentForCustomerAsync(
        int shipmentId,
        int customerId,
        CancellationToken cancellationToken = default
    )
    {
        var assignment =
            await db.ShipmentAssignments.FirstOrDefaultAsync(
                a => a.ShipmentId == shipmentId && a.Status.IsActive(),
                cancellationToken
            )
            ?? throw new KeyNotFoundException(
                $"No assignment found for Customer {customerId} in Shipment {shipmentId}"
            );

        if (assignment.AssignedByCustomerId != customerId)
        {
            throw new UnauthorizedAccessException(
                $"Shipment {shipmentId} does not belong to Customer {customerId}"
            );
        }

        return assignment;
    }

    public async Task<ShipmentAssignment> GetShipmentActiveAssignmentForCompanyAsync(
        int shipmentId,
        int companyId,
        CancellationToken cancellationToken = default
    )
    {
        var assignment =
            await db.ShipmentAssignments.FirstOrDefaultAsync(
                a => a.ShipmentId == shipmentId && a.Status.IsActive(),
                cancellationToken
            ) ?? throw new KeyNotFoundException($"Shipment {shipmentId} has no active assignment");

        if (assignment.CompanyId != companyId)
        {
            throw new UnauthorizedAccessException(
                $"Shipment {shipmentId} is assigned to another company"
            );
        }
        return assignment;
    }

    public async Task<ShipmentAssignment> GetShipmentLastAssignmentForCompanyAsync(
        int shipmentId,
        int companyId,
        CancellationToken cancellationToken = default
    )
    {
        return await db
                .ShipmentAssignments.OrderByDescending(a => a.CreatedAtUtc)
                .ThenByDescending(a => a.Id)
                .FirstOrDefaultAsync(
                    a => a.CompanyId == companyId && a.ShipmentId == shipmentId,
                    cancellationToken
                )
            ?? throw new KeyNotFoundException(
                $"No assignment found for Company {companyId} in Shipment {shipmentId}"
            );
    }

    public async Task<ShipmentAssignment> GetShipmentLastAssignmentForCustomerAsync(
        int shipmentId,
        int customerId,
        CancellationToken cancellationToken = default
    )
    {
        return await db
                .ShipmentAssignments.OrderByDescending(a => a.CreatedAtUtc)
                .ThenByDescending(a => a.Id)
                .FirstOrDefaultAsync(
                    a => a.AssignedByCustomerId == customerId && a.ShipmentId == shipmentId,
                    cancellationToken
                )
            ?? throw new KeyNotFoundException(
                $"No assignment found for Company {customerId} in Shipment {shipmentId}"
            );
    }
}
