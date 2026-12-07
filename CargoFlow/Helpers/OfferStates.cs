using CargoFlow.Domain.Enums;

namespace CargoFlow.Helpers;

public static class OfferStates
{
    public static readonly OfferStateName[] ActiveOfferStates =
    [
        OfferStateName.Submitted,
        OfferStateName.UnderReview,
    ];

    public static bool IsActive(this OfferStateName offerState) =>
        ActiveOfferStates.Contains(offerState);
}
