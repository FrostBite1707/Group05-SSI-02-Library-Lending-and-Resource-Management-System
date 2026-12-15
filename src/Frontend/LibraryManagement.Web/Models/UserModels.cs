using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Web.Models;

public class UserDto
{
    public long Id { get; set; }
    public long UserId { get => Id; set { if (value > 0) Id = value; } }

    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public string RoleName { get; set; } = string.Empty;
    public string Role
    {
        get => RoleName;
        set { if (!string.IsNullOrWhiteSpace(value)) RoleName = value; }
    }

    public long? ReaderId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

public class CreateUserModel
{
    [Required(ErrorMessage = "Username is required.")]
    [StringLength(50, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required.")]
    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [MinLength(8)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).{8,}$",
        ErrorMessage = "Password must be >=8 chars with upper, lower, digit, and special char.")]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string RoleName { get; set; } = "LIBRARIAN";
}

public class UserListViewModel
{
    public PagedResult<UserDto> Result { get; set; } = new();
    public List<UserDto> Users { get; set; } = new();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public long CurrentUserId { get; set; }
    public string? ErrorMessage { get; set; }
}
