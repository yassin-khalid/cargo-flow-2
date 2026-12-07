using System.Security.Claims;

namespace CargoFlow.Services;

public enum UserType
{
    Customer,
    Company,
}

public readonly record struct CurrentUser(UserType UserType, int UserId);

public interface IAuthService
{
    CurrentUser GetCurrentUser(ClaimsPrincipal user);
}

public class AuthService : IAuthService
{
    public CurrentUser GetCurrentUser(ClaimsPrincipal user)
    {
        var type =
            user.FindFirst("user_type")?.Value
            ?? throw new UnauthorizedAccessException("Couldn't detect current user type");
        if (!Enum.TryParse<UserType>(type, ignoreCase: true, out var userType))
        {
            throw new UnauthorizedAccessException($"Unknown user type '{type}'");
        }

        return userType switch
        {
            UserType.Customer
                when int.TryParse(user.FindFirst("customer_id")?.Value, out var customerId) => new(
                userType,
                customerId
            ),
            UserType.Company
                when int.TryParse(user.FindFirst("company_id")?.Value, out var companyId) => new(
                userType,
                companyId
            ),
            _ => throw new UnauthorizedAccessException($"Couldn't get ID of the current user"),
        };
    }
}
