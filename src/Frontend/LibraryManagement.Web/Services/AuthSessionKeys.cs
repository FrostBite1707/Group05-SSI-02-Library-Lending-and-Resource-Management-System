namespace LibraryManagement.Web.Services;

/// <summary>
/// Session keys used to store the authenticated user context and JWT token.
/// </summary>
public static class AuthSessionKeys
{
    public const string JwtToken = "Auth.JwtToken";
    public const string UserId = "Auth.UserId";
    public const string Username = "Auth.Username";
    public const string Email = "Auth.Email";
    public const string Role = "Auth.Role";
    public const string ReaderId = "Auth.ReaderId";

    public static void Clear(ISession session)
    {
        session.Remove(JwtToken);
        session.Remove(UserId);
        session.Remove(Username);
        session.Remove(Email);
        session.Remove(Role);
        session.Remove(ReaderId);
    }
}
