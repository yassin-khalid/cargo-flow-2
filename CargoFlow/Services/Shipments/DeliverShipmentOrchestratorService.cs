using System.Security.Claims;
using CargoFlow.Data;
using CargoFlow.Domain.Enums;
using CargoFlow.Services.ShipmentAssignmentServices;

namespace CargoFlow.Services.Shipments;

public interface IDeliverShipmentOrchestratorService
{
    Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    );
}

public class DeliverShipmentOrchestratorService(
    IAuthService authService,
    IShipmentStatusChangeService shipmentStatusChangeService,
    IShipmentAssignmentService shipmentAssignmentService,
    IChangeAssignmentServices changeAssignmentServices,
    IShipmentStatusService shipmentStatusService,
    IShipmentService shipmentService,
    CargoFlowDbContext db
) : IDeliverShipmentOrchestratorService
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

        var deliveredStatus = await shipmentStatusService.GetShipmentStatusAsync(
            ShipmentStatusName.Delivered,
            cancellationToken
        );

        shipmentStatusChangeService.Execute(shipment, deliveredStatus);
        changeAssignmentServices.Execute(assignment, ShipmentAssignmentStatus.Completed);

        await db.SaveChangesAsync(cancellationToken);
    }
}
