using System.Security.Claims;
using CargoFlow.Domain.Enums;
using CargoFlow.Services.ShipmentAssignmentServices;

namespace CargoFlow.Services.Shipments;

public interface IDeliverShipmentService
{
    Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    );
}

public class DeliverShipmentService(
    IAuthService authService,
    IShipmentStatusChangeService shipmentStatusChangeService,
    IShipmentAssignmentService shipmentAssignmentService,
    IShipmentStatusService shipmentStatusService
) : IDeliverShipmentService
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

        var deliverStatus = await shipmentStatusService.GetShipmentStatusAsync(
            ShipmentStatusName.Delivered,
            cancellationToken
        );

        await shipmentStatusChangeService.ExecuteAsync(
            shipmentId,
            deliverStatus,
            cancellationToken
        );
    }
}
