using System.Security.Claims;
using CargoFlow.Data;
using CargoFlow.Domain.Enums;
using CargoFlow.Services.Shipments;

namespace CargoFlow.Services.ShipmentAssignmentServices;

public interface ICancelShipmentAssignmentOrchestratorService
{
    Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    );
}

public class CancelShipmentAssignmentOrchestratorService(
    IAuthService authService,
    IShipmentAssignmentService shipmentAssignmentService,
    IShipmentStatusChangeService shipmentStatusChangeService,
    IShipmentService shipmentService,
    IShipmentStatusService shipmentStatusService,
    IChangeAssignmentServices changeAssignmentServices,
    CargoFlowDbContext db
) : ICancelShipmentAssignmentOrchestratorService
{
    public async Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        var (_, companyId) = authService.GetCurrentUser(user);

        var assignment = await shipmentAssignmentService.GetShipmentActiveAssignmentForCompanyAsync(
            shipmentId,
            companyId,
            cancellationToken
        );

        var shipment = await shipmentService.GetShipmentAsync(shipmentId, cancellationToken);

        var cancelledStatus = await shipmentStatusService.GetShipmentStatusAsync(
            ShipmentStatusName.Cancelled,
            cancellationToken
        );

        shipmentStatusChangeService.Execute(shipment, cancelledStatus);
        changeAssignmentServices.Execute(assignment, ShipmentAssignmentStatus.Cancelled);

        await db.SaveChangesAsync(cancellationToken);
    }
}
