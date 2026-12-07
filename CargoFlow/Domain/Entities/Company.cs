using System.ComponentModel.DataAnnotations;

namespace CargoFlow.Domain.Entities;

public class Company : UserProfile
{
    [Required]
    [MaxLength(40, ErrorMessage = "Name must have maximum 40 characters")]
    public string Name { get; set; } = null!;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    [MaxLength(15, ErrorMessage = "TaxId must have maximum 15 characters")]
    public string TaxID { get; set; } = null!;

    public List<Driver> Drivers { get; set; } = [];
    public List<Offer> Offers { get; set; } = [];
    public List<Vehicle> Vehicles { get; set; } = [];
    public List<ShipmentAssignment> Assignments { get; set; } = [];
}
