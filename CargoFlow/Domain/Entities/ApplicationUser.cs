using Microsoft.AspNetCore.Identity;

namespace CargoFlow.Domain.Entities;

public class ApplicationUser : IdentityUser
{
    public UserProfile? UserProfile { get; set; }
}
