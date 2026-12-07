using CargoFlow.Data;
using CargoFlow.Domain.Entities;

namespace CargoFlow.Services;

public interface IShipmentStatusHistoryService
{
    Task<ShipmentStatusHistory> CreateShipmentStatusHistoryAsync(
        int shipmentId,
        int shipmentStatusId,
        CancellationToken ct = default
    );
    ShipmentStatusHistory CreateShipmentStatusHistory(int shipmentId, int shipmentStatusId);
}

public class ShipmentStatusHistoryService(TimeProvider timeProvider, CargoFlowDbContext db)
    : IShipmentStatusHistoryService
{
    public ShipmentStatusHistory CreateShipmentStatusHistory(int shipmentId, int shipmentStatusId)
    {
        var shipmentStatusHistory = new ShipmentStatusHistory
        {
            ShipmentId = shipmentId,
            ShipmentStatusId = shipmentStatusId,
            DateTime = timeProvider.GetUtcNow(),
        };

        db.ShipmentStatusHistories.Add(shipmentStatusHistory);

        return shipmentStatusHistory;
    }

    public async Task<ShipmentStatusHistory> CreateShipmentStatusHistoryAsync(
        int shipmentId,
        int shipmentStatusId,
        CancellationToken ct = default
    )
    {
        var shipmentStatusHistory = CreateShipmentStatusHistory(shipmentId, shipmentStatusId);
        return shipmentStatusHistory;
    }
}
