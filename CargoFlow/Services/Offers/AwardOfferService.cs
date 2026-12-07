using System.Security.Claims;
using CargoFlow.Data;
using CargoFlow.Domain.Enums;
using CargoFlow.Services.ShipmentAssignmentServices;
using CargoFlow.Services.Shipments;
using Microsoft.EntityFrameworkCore;

namespace CargoFlow.Services.Offers;

public interface IAwardOfferService
{
    Task ExecuteAsync(
        int offerId,
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    );
}

public sealed class AwardOfferService(
    CargoFlowDbContext db,
    IShipmentService shipmentService,
    IOfferService offerService,
    IOfferStateService offerStateService,
    IAuthService authService,
    IShipmentAssignmentService shipmentAssignmentService,
    IShipmentStatusChangeService shipmentStatusChangeService,
    IShipmentStatusService shipmentStatusService
) : IAwardOfferService
{
    public async Task ExecuteAsync(
        int offerId,
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        var currentUser = authService.GetCurrentUser(user);

        if (currentUser.UserType is not UserType.Customer)
        {
            throw new UnauthorizedAccessException($"Only 'Customer' role can award offer");
        }
        var customerId = currentUser.UserId;

        var shipment = await shipmentService.GetCustomerShipmentAsync(
            shipmentId,
            customerId,
            cancellationToken
        );

        shipmentService.EnsureCanAwardOrAcceptOffer(shipment);

        var offer = await offerService.GetShipmentOfferAsync(
            offerId,
            shipmentId,
            cancellationToken
        );

        offerService.EnsureOfferAwardableOrWithdrawable(offer);

        await shipmentAssignmentService.EnsureShipmentIsAssignableAsync(
            shipment.Id,
            cancellationToken
        );

        var targetStatus = await shipmentStatusService.GetShipmentStatusAsync(
            ShipmentStatusName.Awarded,
            cancellationToken
        );

        var acceptedStateId = await offerStateService.GetOfferStateId(
            OfferStateName.Accepted,
            cancellationToken
        );

        var rejectedStateId = await offerStateService.GetOfferStateId(
            OfferStateName.Rejected,
            cancellationToken
        );
        var offers = await shipmentService.GetCustomerShipmentOffersAsync(
            shipmentId,
            customerId,
            cancellationToken
        );

        offerService.ChangeOfferState(offer, acceptedStateId);

        // Reject other offers
        foreach (var o in offers.Where(o => o.Id != offer.Id))
        {
            offerService.ChangeOfferState(o, rejectedStateId);
        }

        shipmentAssignmentService.Assign(shipment, offer);

        shipmentStatusChangeService.Execute(shipment, targetStatus);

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
}
