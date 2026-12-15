using LibraryManagement.DTOs;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers;

[ApiController]
[Route("api/returns")]
[Authorize(Roles = "ADMINISTRATOR,LIBRARIAN,LIBRARY_MANAGER")]
public class ReturnsController : ControllerBase
{
    private readonly ICirculationService _circulation;

    public ReturnsController(ICirculationService circulation)
    {
        _circulation = circulation;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ReturnResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ReturnResponse>>> GetAll(
        [FromQuery] PagedRequest paging,
        CancellationToken ct)
    {
        return Ok(await _circulation.SearchReturnsAsync(paging, ct));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ReturnResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReturnResponse>> GetById(long id, CancellationToken ct)
    {
        return Ok(await _circulation.GetReturnAsync(id, ct));
    }

    [HttpPost]
    [Authorize(Roles = "LIBRARIAN,ADMINISTRATOR")]
    [ProducesResponseType(typeof(ReturnResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ReturnResponse>> Create([FromBody] ReturnLoanRequest request, CancellationToken ct)
    {
        var result = await _circulation.ReturnLoanAsync(null, request, User.GetUserId(), ct);
        return CreatedAtAction(nameof(GetById), new { id = result.ReturnId }, result);
    }
}

