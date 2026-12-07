using System.Security.Claims;
using CargoFlow.Domain.Enums;

namespace CargoFlow.Services.Shipments;

public interface IOpenForOffersService
{
    Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    );
}

public class OpenForOffersService(
    IAuthService authService,
    IShipmentStatusChangeService shipmentStatusChangeService,
    IShipmentService shipmentService,
    IShipmentStatusService shipmentStatusService
) : IOpenForOffersService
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
        var openStatus = await shipmentStatusService.GetShipmentStatusAsync(
            ShipmentStatusName.OpenForOffers,
            cancellationToken
        );

        await shipmentStatusChangeService.ExecuteAsync(shipment, openStatus, cancellationToken);
    }
}
