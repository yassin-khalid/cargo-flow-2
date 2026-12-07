using CargoFlow.Data;
using CargoFlow.Domain.Entities;
using CargoFlow.Domain.Enums;

namespace CargoFlow.Services;

public interface INotificationService
{
    Task<Notification> CreateShipmentStatusChangedNotificationAsync(
        int shipmentId,
        int customerId,
        ShipmentStatusName shipmentStatusName,
        CancellationToken ct = default
    );
    Task<Notification> CreateOfferSubmittedNotificationAsync(
        int shipmentId,
        int customerId,
        CancellationToken ct = default
    );
    Task<Notification> CreateOfferAwardedNotificationAsync(
        int shipmentId,
        int companyId,
        int offerId,
        CancellationToken ct = default
    );

    Notification CreateShipmentStatusChangedNotification(
        int shipmentId,
        int customerId,
        ShipmentStatusName shipmentStatusName
    );
}

public class NotificationService(CargoFlowDbContext db, TimeProvider timeProvider)
    : INotificationService
{
    public async Task<Notification> CreateShipmentStatusChangedNotificationAsync(
        int shipmentId,
        int customerId,
        ShipmentStatusName shipmentStatusName,
        CancellationToken ct = default
    )
    {
        var notification = CreateShipmentStatusChangedNotification(
            shipmentId,
            customerId,
            shipmentStatusName
        );
        await db.SaveChangesAsync(ct);
        return notification;
    }

    public async Task<Notification> CreateOfferSubmittedNotificationAsync(
        int shipmentId,
        int customerId,
        CancellationToken ct = default
    )
    {
        var notification = new Notification()
        {
            Title = "Offer Submitted",
            Message = $"New offer has been submitted successfully for shipment #{shipmentId}",
            ShipmentId = shipmentId,
            Type = NotificationType.OfferSubmitted,
            RecipientId = customerId,
            CreatedAt = timeProvider.GetUtcNow(),
        };
        db.Notifications.Add(notification);
        await db.SaveChangesAsync(ct);
        return notification;
    }

    public async Task<Notification> CreateOfferAwardedNotificationAsync(
        int shipmentId,
        int companyId,
        int offerId,
        CancellationToken ct = default
    )
    {
        var notification = new Notification()
        {
            Title = "Offer Awarded",
            Message = $"Offer #{offerId} for shipment {shipmentId} has been awarded",
            RecipientId = companyId,
            ShipmentId = shipmentId,
            Type = NotificationType.OfferAwarded,
            CreatedAt = timeProvider.GetUtcNow(),
        };
        db.Notifications.Add(notification);
        await db.SaveChangesAsync(ct);
        return notification;
    }

    public Notification CreateShipmentStatusChangedNotification(
        int shipmentId,
        int customerId,
        ShipmentStatusName shipmentStatusName
    )
    {
        var notification = new Notification()
        {
            Title = "Shipment Status Changed",
            Message = $"Shipment #{shipmentId} status has been changed to {shipmentStatusName}",
            RecipientId = customerId,
            ShipmentId = shipmentId,
            Type = NotificationType.ShipmentStatusChanged,
            CreatedAt = timeProvider.GetUtcNow(),
        };
        db.Notifications.Add(notification);
        return notification;
    }
}
