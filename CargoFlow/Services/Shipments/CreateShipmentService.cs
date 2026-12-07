using System.Security.Claims;
using CargoFlow.Domain.Entities;
using CargoFlow.Domain.Enums;
using CargoFlow.Dtos;

namespace CargoFlow.Services.Shipments;

public interface ICreateShipmentService
{
    Task<Shipment> ExecuteAsync(
        CreateShipmentRequestDto dto,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    );
}

public class CreateShipmentService(
    IAuthService authService,
    IAddressService addressService,
    ICustomerService customerService,
    IShipmentStatusService shipmentStatusService,
    IShipmentService shipmentService,
    IWeightTypeService weightTypeService
) : ICreateShipmentService
{
    public async Task<Shipment> ExecuteAsync(
        CreateShipmentRequestDto dto,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        var currentUser = authService.GetCurrentUser(user);

        if (currentUser.UserType is not UserType.Customer)
        {
            throw new UnauthorizedAccessException($"Only 'Customer' role can create shipment");
        }

        await addressService.EnsureAddressExistsAsync(dto.PickupId, cancellationToken);
        await addressService.EnsureAddressExistsAsync(dto.DestinationId, cancellationToken);
        await customerService.EnsureCustomerExistsAsync(currentUser.UserId, cancellationToken);
        await weightTypeService.EnsureWeightTypeExistsAsync(dto.WeightTypeId, cancellationToken);

        var draftStatusId = await shipmentStatusService.GetShipmentStatusIdAsync(
            ShipmentStatusName.Draft,
            cancellationToken
        );
        var shipment = await shipmentService.CreateShipmentAsync(
            currentUser.UserId,
            dto,
            draftStatusId,
            cancellationToken
        );

        return shipment;
    }
}
