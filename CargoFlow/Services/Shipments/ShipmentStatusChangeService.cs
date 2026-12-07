using CargoFlow.Data;
using CargoFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CargoFlow.Services.Shipments;

public interface IShipmentStatusChangeService
{
    Task ExecuteAsync(
        Shipment shipment,
        ShipmentStatus targetStatus,
        CancellationToken cancellationToken = default
    );

    Task ExecuteAsync(
        int id,
        ShipmentStatus targetStatus,
        CancellationToken cancellationToken = default
    );
    void Execute(Shipment shipment, ShipmentStatus targetStatus);
}

public sealed class ShipmentStatusChangeService(
    CargoFlowDbContext db,
    INotificationService notificationService,
    IShipmentService shipmentService,
    IShipmentStatusHistoryService shipmentStatusHistoryService
) : IShipmentStatusChangeService
{
    public void Execute(Shipment shipment, ShipmentStatus targetStatus)
    {
        shipment.EnsureCanBeTransitionTo(targetStatus.Name);

        shipmentService.ChangeShipmentStatus(shipment, targetStatus);
        notificationService.CreateShipmentStatusChangedNotification(
            shipment.Id,
            shipment.CustomerId,
            targetStatus.Name
        );
        shipmentStatusHistoryService.CreateShipmentStatusHistory(shipment.Id, targetStatus.Id);
    }

    public async Task ExecuteAsync(
        Shipment shipment,
        ShipmentStatus targetStatus,
        CancellationToken cancellationToken = default
    )
    {
        Execute(shipment, targetStatus);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException(
                $"Shipment {shipment.Id} was modified by another request"
            );
        }
        catch
        {
            throw;
        }
    }

    public async Task ExecuteAsync(
        int id,
        ShipmentStatus targetStatus,
        CancellationToken cancellationToken = default
    )
    {
        var shipment = await shipmentService.GetShipmentAsync(id, cancellationToken);
        await ExecuteAsync(shipment, targetStatus, cancellationToken);
    }
}
