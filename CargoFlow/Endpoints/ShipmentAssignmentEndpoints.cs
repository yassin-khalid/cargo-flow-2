using System.Security.Claims;
using CargoFlow.Domain.Enums;
using CargoFlow.Dtos;
using CargoFlow.Services;
using CargoFlow.Services.ShipmentAssignmentServices;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CargoFlow.Endpoints;

public static class ShipmentAssignmentEndpoints
{
    public static RouteGroupBuilder MapShipmentAssignmentEndpoints(this RouteGroupBuilder group)
    {
        group.MapPatch("/{shipmentId:int}/assignments/status", ChangeShipmentAssignmentStatus);
        group.MapGet("/{shipmentId:int}/assignment", GetComapnyActiveAssignment);
        return group;
    }

    private static async Task<NoContent> ChangeShipmentAssignmentStatus(
        int shipmentId,
        ShipmentAssignmentStatus targetStatus,
        ClaimsPrincipal user,
        IChangeAssignmentServices changeAssignmentServices,
        CancellationToken cancellationToken = default
    )
    {
        await changeAssignmentServices.ExecuteAsync(
            shipmentId,
            user,
            targetStatus,
            cancellationToken
        );

        return TypedResults.NoContent();
    }

    private static async Task<Ok<ShipmentAssignmentDto>> GetComapnyActiveAssignment(
        int shipmentId,
        ClaimsPrincipal user,
        IAuthService authService,
        IShipmentAssignmentService shipmentAssignmentService,
        CancellationToken cancellationToken = default
    )
    {
        var (_, companyId) = authService.GetCurrentUser(user);

        var shipmentAssignment =
            await shipmentAssignmentService.GetShipmentActiveAssignmentForCompanyAsync(
                shipmentId,
                companyId,
                cancellationToken
            );

        return TypedResults.Ok(
            new ShipmentAssignmentDto(
                shipmentAssignment.Id,
                shipmentAssignment.ShipmentId,
                shipmentAssignment.OfferId,
                shipmentAssignment.CompanyId,
                shipmentAssignment.AssignedByCustomerId,
                shipmentAssignment.Status.ToString(),
                shipmentAssignment.Notes
            )
        );
    }
}
