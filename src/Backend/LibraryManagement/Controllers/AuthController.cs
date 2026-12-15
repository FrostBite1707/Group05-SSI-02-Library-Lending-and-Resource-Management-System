using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Models;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Controllers;

[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly LibraryDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IReaderService _readerService;

    public AuthController(
        LibraryDbContext db,
        IPasswordHasher<User> passwordHasher,
        IJwtTokenService jwtTokenService,
        IReaderService readerService)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _readerService = readerService;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoginResponse>> Register(
        [FromBody] RegisterAccountRequest request,
        CancellationToken ct)
    {
        var (user, readerId) = await _readerService.RegisterAccountAsync(request, ct);
        var (token, expiresIn) = _jwtTokenService.GenerateToken(user, readerId);

        var response = new LoginResponse
        {
            AccessToken = token,
            TokenType = "Bearer",
            ExpiresIn = expiresIn,
            User = MappingHelpers.ToUserResponseWithReaderId(user, readerId)
        };

        return CreatedAtAction(nameof(GetCurrentUser), response);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var user = await _db.Users
            .Include(u => u.Role)
            .Include(u => u.Reader)
            .FirstOrDefaultAsync(u => u.Username == request.Username.Trim(), ct);

        if (user is null)
        {
            throw ApiException.Unauthorized("INVALID_CREDENTIALS", "Invalid username or password.");
        }

        if (!user.IsActive)
        {
            throw ApiException.Unauthorized("ACCOUNT_DISABLED", "This user account is disabled.");
        }

        var verifyResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verifyResult == PasswordVerificationResult.Failed)
        {
            throw ApiException.Unauthorized("INVALID_CREDENTIALS", "Invalid username or password.");
        }

        if (verifyResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var (token, expiresIn) = _jwtTokenService.GenerateToken(user, user.Reader?.ReaderId);

        return Ok(new LoginResponse
        {
            AccessToken = token,
            TokenType = "Bearer",
            ExpiresIn = expiresIn,
            User = MappingHelpers.ToUserResponse(user)
        });
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserResponse>> GetCurrentUser(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .Include(u => u.Reader)
            .FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw ApiException.NotFound("USER_NOT_FOUND", "Authenticated user not found.");

        return Ok(MappingHelpers.ToUserResponse(user));
    }
}

