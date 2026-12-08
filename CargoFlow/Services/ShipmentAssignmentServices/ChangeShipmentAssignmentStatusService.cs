using System.Security.Claims;
using CargoFlow.Data;
using CargoFlow.Domain.Entities;
using CargoFlow.Domain.Enums;

namespace CargoFlow.Services.ShipmentAssignmentServices;

public interface IChangeAssignmentServices
{
    Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        ShipmentAssignmentStatus targetStatus,
        CancellationToken cancellationToken = default
    );

    void Execute(ShipmentAssignment assignment, ShipmentAssignmentStatus targetStatus);
}

public sealed class ChangeAssignmentServices(
    IAuthService authService,
    IShipmentAssignmentService shipmentAssignmentService,
    CargoFlowDbContext db
) : IChangeAssignmentServices
{
    public void Execute(ShipmentAssignment assignment, ShipmentAssignmentStatus targetStatus)
    {
        assignment.EnsureIsActive();
        assignment.EnsureCanBeTransitionTo(targetStatus);

        assignment.Status = targetStatus;
    }

    public async Task ExecuteAsync(
        int shipmentId,
        ClaimsPrincipal user,
        ShipmentAssignmentStatus targetStatus,
        CancellationToken cancellationToken = default
    )
    {
        var (_, companyId) = authService.GetCurrentUser(user);
        var assignment = await shipmentAssignmentService.GetShipmentActiveAssignmentForCompanyAsync(
            shipmentId,
            companyId,
            cancellationToken
        );

        Execute(assignment, targetStatus);
        await db.SaveChangesAsync(cancellationToken);
    }
}
