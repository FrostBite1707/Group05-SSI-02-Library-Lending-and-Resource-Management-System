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
[Route("api/users")]
[Authorize(Roles = "ADMINISTRATOR,LIBRARY_MANAGER")]
public class UsersController : ControllerBase
{
    private readonly LibraryDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;

    public UsersController(LibraryDbContext db, IPasswordHasher<User> passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<UserResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<UserResponse>>> GetAll([FromQuery] PagedRequest paging, CancellationToken ct)
    {
        var query = _db.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .Include(u => u.Reader);

        var total = await query.LongCountAsync(ct);
        var users = await query
            .OrderBy(u => u.UserId)
            .Skip(paging.Page * paging.Size)
            .Take(paging.Size)
            .ToListAsync(ct);

        var items = users.Select(u => MappingHelpers.ToUserResponse(u)).ToArray();
        return Ok(MappingHelpers.ToPagedResponse(items, paging.Page, paging.Size, total));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GetById(long id, CancellationToken ct)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .Include(u => u.Reader)
            .FirstOrDefaultAsync(u => u.UserId == id, ct)
            ?? throw ApiException.NotFound("USER_NOT_FOUND", $"User {id} was not found.");

        return Ok(MappingHelpers.ToUserResponse(user));
    }

    [HttpPost]
    [Authorize(Roles = "ADMINISTRATOR")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        var username = request.Username.Trim();
        var email = request.Email.Trim();

        if (await _db.Users.AnyAsync(u => u.Username == username, ct))
        {
            throw ApiException.Conflict("DUPLICATE_USERNAME", $"Username '{username}' is already taken.");
        }

        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
        {
            throw ApiException.Conflict("DUPLICATE_EMAIL", $"Email '{email}' is already registered.");
        }

        var roleName = request.RoleName.ToString();
        var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == roleName, ct)
            ?? throw ApiException.NotFound("ROLE_NOT_FOUND", $"Role '{roleName}' was not found.");

        var user = new User
        {
            RoleId = role.RoleId,
            Username = username,
            FullName = request.FullName.Trim(),
            Email = email,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        user.Role = role;
        var response = MappingHelpers.ToUserResponse(user);
        return CreatedAtAction(nameof(GetById), new { id = user.UserId }, response);
    }

    [HttpPatch("{id:long}")]
    [HttpPut("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserResponse>> Update(long id, [FromBody] UpdateUserRequest request, CancellationToken ct)
    {
        var user = await _db.Users
            .Include(u => u.Role)
            .Include(u => u.Reader)
            .FirstOrDefaultAsync(u => u.UserId == id, ct)
            ?? throw ApiException.NotFound("USER_NOT_FOUND", $"User {id} was not found.");

        if (!string.IsNullOrWhiteSpace(request.FullName))
        {
            user.FullName = request.FullName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var email = request.Email.Trim();
            if (email != user.Email && await _db.Users.AnyAsync(u => u.Email == email && u.UserId != id, ct))
            {
                throw ApiException.Conflict("DUPLICATE_EMAIL", $"Email '{email}' is already registered.");
            }
            user.Email = email;
        }

        if (request.RoleName.HasValue)
        {
            var roleName = request.RoleName.Value.ToString();
            var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == roleName, ct)
                ?? throw ApiException.NotFound("ROLE_NOT_FOUND", $"Role '{roleName}' was not found.");
            user.RoleId = role.RoleId;
            user.Role = role;
        }

        if (request.IsActive.HasValue)
        {
            user.IsActive = request.IsActive.Value;
        }

        await _db.SaveChangesAsync(ct);
        return Ok(MappingHelpers.ToUserResponse(user));
    }
    // Chuyen sang Deactive user in list ids
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.UserId == id, ct)
            ?? throw ApiException.NotFound("USER_NOT_FOUND", $"User {id} was not found.");

        var hasReferences =
            await _db.Books.AnyAsync(b => b.CreatedBy == id, ct) ||
            await _db.Loans.AnyAsync(l => l.IssuedBy == id, ct) ||
            await _db.Returns.AnyAsync(r => r.ReceivedBy == id, ct) ||
            await _db.Renewals.AnyAsync(r => r.ProcessedBy == id, ct) ||
            await _db.Payments.AnyAsync(p => p.ReceivedBy == id, ct) ||
            await _db.Penalties.AnyAsync(p => p.WaivedBy == id, ct) ||
            await _db.Readers.AnyAsync(r => r.UserId == id || r.RegisteredBy == id, ct);

        if (hasReferences)
        {
            user.IsActive = false;
            await _db.SaveChangesAsync(ct);
            throw ApiException.Conflict("USER_IN_USE", "User cannot be deleted because audit or reader records reference it; account is deactivated.");
        }
        else
        {
            _db.Users.Remove(user);
        }
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

