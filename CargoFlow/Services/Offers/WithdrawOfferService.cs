using System.Security.Claims;
using CargoFlow.Domain.Enums;

namespace CargoFlow.Services.Offers;

public interface IWithdrawOfferService
{
    Task ExecuteAsync(
        int offerId,
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    );
}

public class WithdrawOfferService(
    IOfferService offerService,
    IOfferStateService offerStateService,
    IAuthService authService
) : IWithdrawOfferService
{
    public async Task ExecuteAsync(
        int offerId,
        int shipmentId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default
    )
    {
        var currentUser = authService.GetCurrentUser(user);

        if (currentUser.UserType is not UserType.Company)
        {
            throw new UnauthorizedAccessException("Only 'Compnay' role can withdraw offer");
        }

        var companyId = currentUser.UserId;

        var offer = await offerService.GetShipmentOfferAsync(
            offerId,
            shipmentId,
            cancellationToken
        );

        offerService.EnsureBelongsToCompany(offer, companyId);
        offerService.EnsureOfferAwardableOrWithdrawable(offer);

        var withdrawnStateId = await offerStateService.GetOfferStateId(
            OfferStateName.Withdrawn,
            cancellationToken
        );

        await offerService.ChangeOfferStateAsync(offer, withdrawnStateId, cancellationToken);
    }
}
