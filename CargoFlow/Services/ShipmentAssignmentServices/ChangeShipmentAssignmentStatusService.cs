using System.Security.Claims;
using CargoFlow.Data;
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
}

public class ChangeAssignmentServices(
    IAuthService authService,
    IShipmentAssignmentService shipmentAssignmentService,
    CargoFlowDbContext db
) : IChangeAssignmentServices
{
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

        assignment.EnusreIsActive();
        assignment.EnsureCanBeTransitionTo(targetStatus);

        assignment.Status = targetStatus;

        await db.SaveChangesAsync(cancellationToken);
    }
}
