using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Controllers;

[ApiController]
[Route("api/membership-types")]
[Authorize(Roles = "ADMINISTRATOR,LIBRARY_MANAGER,LIBRARIAN")]
public class MembershipTypesController : ControllerBase
{
    private readonly LibraryDbContext _db;

    public MembershipTypesController(LibraryDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MembershipTypeResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MembershipTypeResponse>>> GetAll(CancellationToken ct)
    {
        var items = await _db.MembershipTypes
            .AsNoTracking()
            .OrderBy(mt => mt.MembershipTypeId)
            .Select(mt => ToResponse(mt))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MembershipTypeResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MembershipTypeResponse>> GetById(short id, CancellationToken ct)
    {
        var mt = await _db.MembershipTypes.AsNoTracking().FirstOrDefaultAsync(x => x.MembershipTypeId == id, ct)
            ?? throw ApiException.NotFound("MEMBERSHIP_TYPE_NOT_FOUND", $"Membership type {id} was not found.");

        return Ok(ToResponse(mt));
    }

    [HttpPost]
    [Authorize(Roles = "ADMINISTRATOR")]
    [ProducesResponseType(typeof(MembershipTypeResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<MembershipTypeResponse>> Create([FromBody] MembershipTypeRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (await _db.MembershipTypes.AnyAsync(mt => mt.Name == name, ct))
        {
            throw ApiException.Conflict("DUPLICATE_MEMBERSHIP_TYPE", $"Membership type '{name}' already exists.");
        }

        var entity = new MembershipType
        {
            Name = name,
            MaxActiveLoans = request.MaxActiveLoans,
            LoanDays = request.LoanDays,
            MaxRenewals = request.MaxRenewals,
            RenewalDays = request.RenewalDays,
            MaxReservations = request.MaxReservations,
            FinePerDay = request.FinePerDay,
            MaxFinePerLoan = request.MaxFinePerLoan,
            AnnualFee = request.AnnualFee,
            BlockThreshold = request.BlockThreshold
        };

        _db.MembershipTypes.Add(entity);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = entity.MembershipTypeId }, ToResponse(entity));
    }

    [HttpPut("{id:int}")]
    [HttpPatch("{id:int}")]
    [Authorize(Roles = "ADMINISTRATOR")]
    [ProducesResponseType(typeof(MembershipTypeResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MembershipTypeResponse>> Update(short id, [FromBody] MembershipTypeRequest request, CancellationToken ct)
    {
        var entity = await _db.MembershipTypes.FirstOrDefaultAsync(mt => mt.MembershipTypeId == id, ct)
            ?? throw ApiException.NotFound("MEMBERSHIP_TYPE_NOT_FOUND", $"Membership type {id} was not found.");

        var name = request.Name.Trim();
        if (name != entity.Name && await _db.MembershipTypes.AnyAsync(mt => mt.Name == name && mt.MembershipTypeId != id, ct))
        {
            throw ApiException.Conflict("DUPLICATE_MEMBERSHIP_TYPE", $"Membership type '{name}' already exists.");
        }

        entity.Name = name;
        entity.MaxActiveLoans = request.MaxActiveLoans;
        entity.LoanDays = request.LoanDays;
        entity.MaxRenewals = request.MaxRenewals;
        entity.RenewalDays = request.RenewalDays;
        entity.MaxReservations = request.MaxReservations;
        entity.FinePerDay = request.FinePerDay;
        entity.MaxFinePerLoan = request.MaxFinePerLoan;
        entity.AnnualFee = request.AnnualFee;
        entity.BlockThreshold = request.BlockThreshold;

        await _db.SaveChangesAsync(ct);
        return Ok(ToResponse(entity));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "ADMINISTRATOR")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(short id, CancellationToken ct)
    {
        var entity = await _db.MembershipTypes.FirstOrDefaultAsync(mt => mt.MembershipTypeId == id, ct)
            ?? throw ApiException.NotFound("MEMBERSHIP_TYPE_NOT_FOUND", $"Membership type {id} was not found.");

        if (await _db.Memberships.AnyAsync(m => m.MembershipTypeId == id, ct))
        {
            throw ApiException.Conflict("MEMBERSHIP_TYPE_IN_USE", "Cannot delete membership type because memberships reference it.");
        }

        _db.MembershipTypes.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static MembershipTypeResponse ToResponse(MembershipType mt) => new()
    {
        MembershipTypeId = mt.MembershipTypeId,
        Name = mt.Name,
        MaxActiveLoans = mt.MaxActiveLoans,
        LoanDays = mt.LoanDays,
        MaxRenewals = mt.MaxRenewals,
        RenewalDays = mt.RenewalDays,
        MaxReservations = mt.MaxReservations,
        FinePerDay = mt.FinePerDay,
        MaxFinePerLoan = mt.MaxFinePerLoan,
        AnnualFee = mt.AnnualFee,
        BlockThreshold = mt.BlockThreshold
    };
}

