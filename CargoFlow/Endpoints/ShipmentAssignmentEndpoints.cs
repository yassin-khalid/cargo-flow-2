using System.Security.Claims;
using CargoFlow.Domain.Entities;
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
        group
            .MapPatch("/{shipmentId:int}/assignments/status", ChangeShipmentAssignmentStatus)
            .RequireAuthorization(policy => policy.RequireRole("Company"));
        group.MapGet("/{shipmentId:int}/assignment", GetAssignment).RequireAuthorization();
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

    private static ShipmentAssignmentDto ToDto(ShipmentAssignment shipmentAssignment) =>
        new(
            shipmentAssignment.Id,
            shipmentAssignment.ShipmentId,
            shipmentAssignment.OfferId,
            shipmentAssignment.CompanyId,
            shipmentAssignment.AssignedByCustomerId,
            shipmentAssignment.Status.ToString(),
            shipmentAssignment.Notes
        );

    private static async Task<Ok<ShipmentAssignmentDto>> GetAssignment(
        int shipmentId,
        ClaimsPrincipal user,
        IAuthService authService,
        IShipmentAssignmentService shipmentAssignmentService,
        CancellationToken cancellationToken = default
    )
    {
        var (userType, userId) = authService.GetCurrentUser(user);

        var shipmentAssignment = userType switch
        {
            UserType.Company => await shipmentAssignmentService.GetCompanyShipmentAssignmentAsync(
                shipmentId,
                userId,
                cancellationToken
            ),
            UserType.Customer => await shipmentAssignmentService.GetCustomerShipmentAssignmentAsync(
                shipmentId,
                userId,
                cancellationToken
            ),
            _ => throw new UnauthorizedAccessException($"Invalid user type '{userType}'"),
        };

        return TypedResults.Ok(ToDto(shipmentAssignment));
    }
}
