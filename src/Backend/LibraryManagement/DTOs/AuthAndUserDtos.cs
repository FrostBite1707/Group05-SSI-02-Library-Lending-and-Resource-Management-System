using System.ComponentModel.DataAnnotations;
using LibraryManagement.Models;

namespace LibraryManagement.DTOs;

public class LoginRequest
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class CreateUserRequest
{
    [Required]
    public RoleName RoleName { get; set; }

    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [PasswordComplexity]
    public string Password { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;
}

public class UpdateUserRequest
{
    [MaxLength(120)]
    public string? FullName { get; set; }

    [EmailAddress]
    [MaxLength(150)]
    public string? Email { get; set; }

    public RoleName? RoleName { get; set; }

    public bool? IsActive { get; set; }
}

public class UpdateUserRoleRequest : IValidatableObject
{
    public RoleName? RoleName { get; set; }

    [MaxLength(40)]
    public string? Role { get; set; }

    public RoleName? ResolveRoleName()
    {
        if (RoleName.HasValue)
        {
            return RoleName.Value;
        }

        if (string.IsNullOrWhiteSpace(Role))
        {
            return null;
        }

        return Role.Trim().ToUpperInvariant().Replace(" ", "_").Replace("-", "_") switch
        {
            "ADMINISTRATOR" or "ADMIN" => Models.RoleName.ADMINISTRATOR,
            "LIBRARIAN" => Models.RoleName.LIBRARIAN,
            "READER" => Models.RoleName.READER,
            "LIBRARY_MANAGER" or "LIBRARYMANAGER" or "MANAGER" => Models.RoleName.LIBRARY_MANAGER,
            _ => null
        };
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ResolveRoleName() is null)
        {
            yield return new ValidationResult(
                "A valid role (ADMINISTRATOR, LIBRARIAN, READER, or LIBRARY_MANAGER) is required.",
                [nameof(RoleName), nameof(Role)]);
        }
    }
}

public class UpdateUserStatusRequest
{
    [Required]
    public bool? IsActive { get; set; }
}

public class RegisterAccountRequest
{
    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [PasswordComplexity]
    public string Password { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [RegularExpression(@"^[+0-9\s\-().]{7,20}$", ErrorMessage = "Phone number format is invalid.")]
    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(255)]
    public string? Address { get; set; }

    [PastDate]
    public DateOnly? DateOfBirth { get; set; }
}

public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string Token => AccessToken;
    public string TokenType { get; set; } = "Bearer";
    public long ExpiresIn { get; set; }
    public UserResponse User { get; set; } = null!;
}

public class UserResponse
{
    public long UserId { get; set; }
    public long Id => UserId;
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string Role => RoleName;
    public long? ReaderId { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

