using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Web.Models;

public class LoginRequestModel
{
    [Required(ErrorMessage = "Username is required.")]
    [MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

public class RegisterRequestModel
{
    [Required(ErrorMessage = "Username is required.")]
    [MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    [MaxLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d]).{8,}$",
        ErrorMessage = "Password must be at least 8 characters and include uppercase, lowercase, a digit, and a special character.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required.")]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [MaxLength(20)]
    public string Phone { get; set; } = string.Empty;
}

public class AuthResponseModel
{
    public string Token { get; set; } = string.Empty;
    public UserInfoModel User { get; set; } = new();
}

public class UserInfoModel
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? ReaderId { get; set; }
}

public class CurrentUserInfo
{
    public bool IsAuthenticated { get; init; }
    public int UserId { get; init; }
    public string Username { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public int? ReaderId { get; init; }
}

/// <summary>
/// View model for the authenticated user's profile page.
/// </summary>
public class ProfileViewModel
{
    public UserDto? User { get; set; }
    public ReaderDto? Reader { get; set; }
    public CurrentUserInfo SessionUser { get; set; } = new();
    public string? ErrorMessage { get; set; }
}
