namespace CargoFlow.Domain.Entities;

public class ShipmentStatusHistory
{
    public int Id { get; set; }
    public int ShipmentStatusId { get; set; }
    public ShipmentStatus ShipmentStatus { get; set; } = null!;
    public int ShipmentId { get; set; }
    public Shipment Shipment { get; set; } = null!;
    public DateTimeOffset DateTime { get; set; }
}
