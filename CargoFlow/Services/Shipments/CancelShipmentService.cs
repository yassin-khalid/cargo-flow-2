using System.Security.Claims;
using CargoFlow.Domain.Enums;

namespace CargoFlow.Services.Shipments;

public interface ICancelShipmentService
{
    Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    );
}

public sealed class CancelShipmentService(
    IAuthService authService,
    IShipmentStatusChangeService shipmentStatusChangeService,
    IShipmentService shipmentService,
    IShipmentStatusService shipmentStatusService
) : ICancelShipmentService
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
