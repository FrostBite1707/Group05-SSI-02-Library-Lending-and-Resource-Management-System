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
        var issuer = _configuration["Jwt:Issuer"] ?? "LibraryManagement";
        var audience = _configuration["Jwt:Audience"] ?? "LibraryManagementClients";
        var secretKey = _configuration["Jwt:SecretKey"]
            ?? throw new InvalidOperationException("JWT SecretKey is not configured.");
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
}

