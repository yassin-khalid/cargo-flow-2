using System.Security.Claims;
using CargoFlow.Data;
using CargoFlow.Domain.Entities;
using CargoFlow.Domain.Enums;
using CargoFlow.Services.Shipments;
using Microsoft.EntityFrameworkCore;

namespace CargoFlow.Services.Offers;

public interface ISubmitOfferService
{
    Task<Offer> ExecuteAsync(
        int shipmentId,
        decimal price,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    );
}

public sealed class SubmitOfferService(
    CargoFlowDbContext db,
    IOfferService offerService,
    IOfferStateService offerStateService,
    IShipmentStatusService shipmentStatusService,
    INotificationService notificationService,
    IShipmentStatusChangeService shipmentStatusChangeService,
    IAuthService authService,
    IShipmentService shipmentService
) : ISubmitOfferService
{
    public async Task<Offer> ExecuteAsync(
        int shipmentId,
        decimal price,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        if (price <= 0)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price, nameof(price));
        }

        var currentUser = authService.GetCurrentUser(user);
        if (currentUser.UserType is not UserType.Company)
        {
            throw new UnauthorizedAccessException($"Only 'Company' role can submit offer");
        }
        var companyId = currentUser.UserId;

        // Ensure shipment exists and available for offers submitting
        var shipment = await shipmentService.GetShipmentAsync(shipmentId, cancellationToken);
        shipmentService.EnsureCanAwardOrAcceptOffer(shipment);

        await offerService.EnsureCompanyCanSubmitOffer(companyId, shipmentId, cancellationToken);

        var submittedStateId = await offerStateService.GetOfferStateId(
            OfferStateName.Submitted,
            cancellationToken
        );
        var receivedStatus = await shipmentStatusService.GetShipmentStatusAsync(
            ShipmentStatusName.OffersReceived,
            cancellationToken
        );

        var offer = await offerService.CreateOfferAsync(
            companyId,
            shipmentId,
            submittedStateId,
            price,
            cancellationToken
        );

        await notificationService.CreateOfferSubmittedNotificationAsync(
            shipmentId,
            shipment.CustomerId,
            cancellationToken
        );

        if (shipment.ShipmentStatus.Name == ShipmentStatusName.OpenForOffers)
        {
            shipmentStatusChangeService.Execute(shipment, receivedStatus);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return offer;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException($"Shipment was modified by another request");
        }
        catch
        {
            throw;
        }
    }
}
