namespace CargoFlow.Dtos;

public record ShipmentAssignmentDto(
    int Id,
    int ShipmentId,
    int OfferId,
    int CompanyId,
    int CustomerId,
    string Status,
    string? Notes
);
