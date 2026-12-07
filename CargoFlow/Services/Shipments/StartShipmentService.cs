using System.Security.Claims;
using CargoFlow.Domain.Enums;
using CargoFlow.Services.ShipmentAssignmentServices;

namespace CargoFlow.Services.Shipments;

public interface IStartShipmentService
{
    Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    );
}

public sealed class StartShipmentService(
    IAuthService authService,
    IShipmentStatusChangeService shipmentStatusChangeService,
    IShipmentAssignmentService shipmentAssignmentService,
    IShipmentStatusService shipmentStatusService
) : IStartShipmentService
{
    public async Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        var (_, companyId) = authService.GetCurrentUser(user);

        await shipmentAssignmentService.EnsureCompanyHasActiveAssignmentAsync(
            shipmentId,
            companyId,
            cancellationToken
        );

        var startStatus = await shipmentStatusService.GetShipmentStatusAsync(
            ShipmentStatusName.InTransit,
            cancellationToken
        );

        await shipmentStatusChangeService.ExecuteAsync(shipmentId, startStatus, cancellationToken);
    }
}
