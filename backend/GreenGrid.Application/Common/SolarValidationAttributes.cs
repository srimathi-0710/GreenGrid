using System.ComponentModel.DataAnnotations;
using GreenGrid.Domain.Enums;

namespace GreenGrid.Application.Common;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidRoofDirectionAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return new ValidationResult("Roof direction is required.");
        }

        if (value is RoofDirection dir)
        {
            return Enum.IsDefined(typeof(RoofDirection), dir)
                ? ValidationResult.Success
                : new ValidationResult("Invalid roof direction value.");
        }

        if (value is string str && Enum.TryParse<RoofDirection>(str, true, out var parsed) && Enum.IsDefined(typeof(RoofDirection), parsed))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult("Roof direction must be one of: North, South, East, West, SouthEast, SouthWest, Flat.");
    }
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class FutureOrTodayDateAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is DateTime dt)
        {
            if (dt.Date < DateTime.UtcNow.Date)
            {
                return new ValidationResult("Scheduled date cannot be in the past.");
            }
            return ValidationResult.Success;
        }

        return new ValidationResult("Invalid date value.");
    }
}
