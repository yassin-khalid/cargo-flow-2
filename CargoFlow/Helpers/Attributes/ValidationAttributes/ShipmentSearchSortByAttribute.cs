using System.ComponentModel.DataAnnotations;

namespace CargoFlow.Helpers.Attributes.ValidationAttributes;

public sealed class ShipmentSearchSortByAttribute : ValidationAttribute
{
    private static readonly HashSet<string> AllowedMap = new(StringComparer.OrdinalIgnoreCase)
    {
        "created_at",
        "weight",
        "destination",
        "origin",
    };

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not IEnumerable<string> fields)
        {
            return ValidationResult.Success;
        }

        var bad = fields.Where(f => !AllowedMap.Contains(f)).Distinct().ToList();
        if (bad.Count > 0)
        {
            return new ValidationResult(
                ErrorMessage ?? $"Unsupported SortBy values: {string.Join(',', bad)}",
                [validationContext.MemberName ?? "SortBy"]
            );
        }

        return ValidationResult.Success;
    }
}
