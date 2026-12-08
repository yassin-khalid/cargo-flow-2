using CargoFlow.Domain.Enums;

namespace CargoFlow.Helpers;

public static class ShipmentStatuses
{
    public static readonly Dictionary<ShipmentStatusName, List<ShipmentStatusName>> TransitionMap =
        new()
        {
            [ShipmentStatusName.Draft] =
            [
                ShipmentStatusName.OpenForOffers,
                ShipmentStatusName.Cancelled,
            ],
            [ShipmentStatusName.OpenForOffers] =
            [
                ShipmentStatusName.OffersReceived,
                ShipmentStatusName.Cancelled,
            ],
            [ShipmentStatusName.OffersReceived] = [ShipmentStatusName.Cancelled],
            [ShipmentStatusName.Awarded] =
            [
                ShipmentStatusName.InTransit,
                ShipmentStatusName.Cancelled,
            ],
            [ShipmentStatusName.InTransit] =
            [
                ShipmentStatusName.Delivered,
                ShipmentStatusName.Cancelled,
            ],
            [ShipmentStatusName.Delivered] = [ShipmentStatusName.Completed],
        };

    public static List<ShipmentStatusName> GetAllowedTransitions(ShipmentStatusName statusName)
    {
        if (!TransitionMap.TryGetValue(statusName, out var transitions))
        {
            return [];
        }
        return transitions;
    }

    public static bool IsAvailableForOffers(this ShipmentStatusName statusName) =>
        statusName is ShipmentStatusName.OpenForOffers or ShipmentStatusName.OffersReceived;

    public static bool CanBeTransitionTo(
        this ShipmentStatusName statusName,
        ShipmentStatusName targetStatusName
    ) => GetAllowedTransitions(statusName).Contains(targetStatusName);
}
