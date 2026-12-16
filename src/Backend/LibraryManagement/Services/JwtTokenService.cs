using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LibraryManagement.Models;
using Microsoft.IdentityModel.Tokens;

namespace LibraryManagement.Services;

public interface IJwtTokenService
{
    (string Token, long ExpiresInSeconds) GenerateToken(User user, long? readerId);
}

public class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public (string Token, long ExpiresInSeconds) GenerateToken(User user, long? readerId)
    {
        var issuer = _configuration["Jwt:Issuer"] ?? "LibraryManagementApi";
        var audience = _configuration["Jwt:Audience"] ?? "LibraryManagementClient";
        var secretKey = ResolveSecret(_configuration);
        var expirationMinutes = _configuration.GetValue<int?>("Jwt:ExpirationMinutes") ?? 480;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, user.Username),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role.RoleName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (readerId.HasValue)
        {
            claims.Add(new Claim("reader_id", readerId.Value.ToString()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddMinutes(expirationMinutes);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expirationMinutes * 60L);
    }

    public static string ResolveSecret(IConfiguration configuration)
    {
        var secret = configuration["Jwt:Secret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            secret = configuration["Jwt:SecretKey"];
        }

        if (string.IsNullOrWhiteSpace(secret))
        {
            secret = Environment.GetEnvironmentVariable("JWT_SECRET");
        }

        if (string.IsNullOrWhiteSpace(secret)
            || secret.Length < 32
            || secret.StartsWith("ReplaceWith", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "JWT secret ('Jwt:Secret', 'Jwt:SecretKey', or 'JWT_SECRET') must be configured, at least 32 characters long, and not a placeholder.");
        }

        return secret;
    }
}

