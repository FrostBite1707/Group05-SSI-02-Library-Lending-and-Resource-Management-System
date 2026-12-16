using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace LibraryManagement.DTOs;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed partial class Isbn13Attribute : ValidationAttribute
{
    [GeneratedRegex(@"^[0-9]{13}$")]
    private static partial Regex Isbn13Pattern();

    public Isbn13Attribute()
        : base("ISBN must be exactly 13 digits with a valid ISBN-13 checksum.")
    {
    }

    public static string NormalizeIsbn(string isbn) =>
        isbn.Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Trim();

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is not string rawIsbn)
        {
            return new ValidationResult(ErrorMessage, [validationContext.MemberName ?? "Isbn"]);
        }

        var isbn = NormalizeIsbn(rawIsbn);
        if (!Isbn13Pattern().IsMatch(isbn))
        {
            return new ValidationResult(ErrorMessage, [validationContext.MemberName ?? "Isbn"]);
        }

        var sum = 0;
        for (var i = 0; i < 12; i++)
        {
            var digit = isbn[i] - '0';
            sum += i % 2 == 0 ? digit : digit * 3;
        }

        var expectedCheckDigit = (10 - (sum % 10)) % 10;
        var actualCheckDigit = isbn[12] - '0';

        return actualCheckDigit == expectedCheckDigit
            ? ValidationResult.Success
            : new ValidationResult(ErrorMessage, [validationContext.MemberName ?? "Isbn"]);
    }
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class PasswordComplexityAttribute : ValidationAttribute
{
    public PasswordComplexityAttribute()
        : base("Password must be at least 8 characters and include uppercase, lowercase, a digit, and a special character.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is not string password || password.Length < 8)
        {
            return new ValidationResult(ErrorMessage, [validationContext.MemberName ?? "Password"]);
        }

        var hasUpper = password.Any(char.IsUpper);
        var hasLower = password.Any(char.IsLower);
        var hasDigit = password.Any(char.IsDigit);
        var hasSpecial = password.Any(c => !char.IsLetterOrDigit(c));

        return hasUpper && hasLower && hasDigit && hasSpecial
            ? ValidationResult.Success
            : new ValidationResult(ErrorMessage, [validationContext.MemberName ?? "Password"]);
    }
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class NotInFutureDateAttribute : ValidationAttribute
{
    public NotInFutureDateAttribute()
        : base("Date cannot be in the future.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is DateOnly date && date <= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult(ErrorMessage, [validationContext.MemberName ?? string.Empty]);
    }
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class PastDateAttribute : ValidationAttribute
{
    public PastDateAttribute()
        : base("Date must be in the past.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is DateOnly date && date < DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult(ErrorMessage, [validationContext.MemberName ?? string.Empty]);
    }
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class PublicationYearRangeAttribute : ValidationAttribute
{
    public PublicationYearRangeAttribute()
        : base("Publication year must be between 1000 and next year.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        var maxYear = DateTime.UtcNow.Year + 1;
        var year = Convert.ToInt32(value);

        return year >= 1000 && year <= maxYear
            ? ValidationResult.Success
            : new ValidationResult($"Publication year must be between 1000 and {maxYear}.", [validationContext.MemberName ?? "PublicationYear"]);
    }
}

