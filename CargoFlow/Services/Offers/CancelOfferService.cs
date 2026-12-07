using System.Security.Claims;
using CargoFlow.Domain.Enums;
using CargoFlow.Services.Shipments;

namespace CargoFlow.Services.Offers;

public interface ICancelOfferService
{
    Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    );
}

public sealed class CancelOfferService(
    IAuthService authService,
    IShipmentStatusChangeService shipmentStatusChangeService,
    IShipmentService shipmentService,
    IShipmentStatusService shipmentStatusService
) : ICancelOfferService
{
    public async Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        var currentUser = authService.GetCurrentUser(user);

        var shipment = await shipmentService.GetCustomerShipmentAsync(
            shipmentId,
            currentUser.UserId,
            cancellationToken
        );
        var cancelStatus = await shipmentStatusService.GetShipmentStatusAsync(
            ShipmentStatusName.Cancelled,
            cancellationToken
        );

        await shipmentStatusChangeService.ExecuteAsync(shipment, cancelStatus, cancellationToken);
    }
}
