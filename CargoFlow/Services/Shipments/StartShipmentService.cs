using System.Security.Claims;
using CargoFlow.Data;
using CargoFlow.Domain.Enums;
using CargoFlow.Services.ShipmentAssignmentServices;

namespace CargoFlow.Services.Shipments;

public interface IStartShipmentOrchestratorService
{
    Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    );
}

public sealed class StartShipmentOrchestratorService(
    IAuthService authService,
    IShipmentStatusChangeService shipmentStatusChangeService,
    IShipmentAssignmentService shipmentAssignmentService,
    IChangeAssignmentServices changeAssignmentServices,
    IShipmentService shipmentService,
    IShipmentStatusService shipmentStatusService,
    CargoFlowDbContext db
) : IStartShipmentOrchestratorService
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

        var startStatus = await shipmentStatusService.GetShipmentStatusAsync(
            ShipmentStatusName.InTransit,
            cancellationToken
        );

        shipmentStatusChangeService.Execute(shipment, startStatus);
        changeAssignmentServices.Execute(assignment, ShipmentAssignmentStatus.InProgress);

        await db.SaveChangesAsync(cancellationToken);
    }
}
