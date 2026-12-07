using CargoFlow.Domain.Enums;

namespace CargoFlow.Helpers;

public static class ShipmentAssignmentStatuses
{
    public static readonly ShipmentAssignmentStatus[] ActiveStatuses =
    [
        ShipmentAssignmentStatus.Accepted,
        ShipmentAssignmentStatus.Assigned,
        ShipmentAssignmentStatus.InProgress,
    ];

    private static readonly Dictionary<
        ShipmentAssignmentStatus,
        ShipmentAssignmentStatus[]
    > ShipmentAssignmentStatusMap = new()
    {
        [ShipmentAssignmentStatus.Assigned] =
        [
            ShipmentAssignmentStatus.Accepted,
            ShipmentAssignmentStatus.Cancelled,
        ],
        [ShipmentAssignmentStatus.Accepted] =
        [
            ShipmentAssignmentStatus.InProgress,
            ShipmentAssignmentStatus.Cancelled,
        ],
        [ShipmentAssignmentStatus.InProgress] =
        [
            ShipmentAssignmentStatus.Completed,
            ShipmentAssignmentStatus.Cancelled,
        ],
    };

    public static bool IsActive(this ShipmentAssignmentStatus status)
    {
        return status
            is ShipmentAssignmentStatus.Accepted
                or ShipmentAssignmentStatus.Assigned
                or ShipmentAssignmentStatus.InProgress;
    }

    public static ShipmentAssignmentStatus[] GetAllowedTransitions(
        this ShipmentAssignmentStatus status
    )
    {
        if (!ShipmentAssignmentStatusMap.TryGetValue(status, out var allowedTransitions))
        {
            return [];
        }
        return allowedTransitions;
    }

    public static bool CanBeTransitionTo(
        this ShipmentAssignmentStatus currentStatus,
        ShipmentAssignmentStatus targetStatus
    ) => GetAllowedTransitions(currentStatus).Contains(targetStatus);

    public static bool IsTermianlStatus(this ShipmentAssignmentStatus status) =>
        status is ShipmentAssignmentStatus.Cancelled or ShipmentAssignmentStatus.Completed;
}
