using CargoFlow.Data;
using CargoFlow.Domain.Entities;
using CargoFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CargoFlow.Services;

public interface IShipmentStatusService
{
    Task<int> GetShipmentStatusIdAsync(
        ShipmentStatusName statusName,
        CancellationToken cancellationToken = default
    );
    Task<ShipmentStatusName> GetShipmentStatusNameAsync(
        int id,
        CancellationToken cancellationToken = default
    );
    Task<ShipmentStatus> GetShipmentStatusAsync(
        int id,
        CancellationToken cancellationToken = default
    );
    Task<ShipmentStatus> GetShipmentStatusAsync(
        ShipmentStatusName statusName,
        CancellationToken cancellationToken = default
    );
    Task EnsureShipmentStatusExistAsync(int id, CancellationToken cancellationToken = default);
}

public class ShipmentStatusService(CargoFlowDbContext db) : IShipmentStatusService
{
    public async Task EnsureShipmentStatusExistAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        var isExists = await db.ShipmentStatuses.AnyAsync(ss => ss.Id == id, cancellationToken);

        if (!isExists)
        {
            throw new KeyNotFoundException($"Shipment Status {id} not found");
        }
    }

    public async Task<ShipmentStatus> GetShipmentStatusAsync(
        int id,
        CancellationToken cancellationToken = default
    )
    {
        return await db.ShipmentStatuses.FirstOrDefaultAsync(ss => ss.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Shipment Status {id} not found");
    }

    public async Task<ShipmentStatus> GetShipmentStatusAsync(
        ShipmentStatusName statusName,
        CancellationToken cancellationToken = default
    )
    {
        return await db.ShipmentStatuses.SingleOrDefaultAsync(
                ss => ss.Name == statusName,
                cancellationToken
            ) ?? throw new KeyNotFoundException($"Shipment Status Name '{statusName}' not found");
    }

    public async Task<int> GetShipmentStatusIdAsync(
        ShipmentStatusName statusName,
        CancellationToken cancellationToken = default
    ) =>
        await db
            .ShipmentStatuses.AsNoTracking()
            .Where(ss => ss.Name == statusName)
            .Select(ss => (int?)ss.Id)
            .SingleOrDefaultAsync(cancellationToken) switch
        {
            { } value => value,
            _ => throw new KeyNotFoundException($"Shipment Status '{statusName}' not found"),
        };

    public async Task<ShipmentStatusName> GetShipmentStatusNameAsync(
        int id,
        CancellationToken cancellationToken = default
    ) =>
        await db
            .ShipmentStatuses.AsNoTracking()
            .Where(ss => ss.Id == id)
            .Select(ss => (ShipmentStatusName?)ss.Name)
            .SingleOrDefaultAsync(cancellationToken) switch
        {
            { } name => name,
            _ => throw new KeyNotFoundException($"Shipment Status {id} not found"),
        };
}
