using System.ComponentModel.DataAnnotations;
using LibraryManagement.DTOs;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "ADMINISTRATOR,LIBRARY_MANAGER,LIBRARIAN")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardSummaryResponse>> GetSummary(CancellationToken ct)
    {
        return Ok(await _dashboard.GetSummaryAsync(ct));
    }

    [HttpGet("loans")]
    [ProducesResponseType(typeof(LoanStatusReportResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<LoanStatusReportResponse>> GetLoans(
        [FromQuery] DashboardQueryRequest query,
        CancellationToken ct)
    {
        return Ok(await _dashboard.GetLoanStatusReportAsync(query, ct));
    }

    [HttpGet("availability")]
    [ProducesResponseType(typeof(AvailabilityReportResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AvailabilityReportResponse>> GetAvailability(
        [FromQuery] DashboardQueryRequest query,
        CancellationToken ct)
    {
        return Ok(await _dashboard.GetAvailabilityReportAsync(query, ct));
    }

    [HttpGet("monthly-volume")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARY_MANAGER")]
    [ProducesResponseType(typeof(MonthlyVolumeResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MonthlyVolumeResponse>> GetMonthlyVolume(
        [FromQuery] DashboardQueryRequest query,
        CancellationToken ct)
    {
        return Ok(await _dashboard.GetMonthlyVolumeAsync(query, ct));
    }

    [HttpGet("popular-titles")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARY_MANAGER")]
    [ProducesResponseType(typeof(PopularTitlesResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PopularTitlesResponse>> GetPopularTitles(
        [FromQuery] DashboardQueryRequest query,
        CancellationToken ct)
    {
        return Ok(await _dashboard.GetPopularTitlesAsync(query, ct));
    }

    [HttpGet("inactive-items")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARY_MANAGER")]
    [ProducesResponseType(typeof(InactiveItemsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<InactiveItemsResponse>> GetInactiveItems(
        [FromQuery, Range(1, 120)] int thresholdMonths = 6,
        [FromQuery, Range(1, 100)] int limit = 50,
        CancellationToken ct = default)
    {
        return Ok(await _dashboard.GetInactiveItemsAsync(thresholdMonths, limit, ct));
    }

    [HttpGet("average-loan-duration")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARY_MANAGER")]
    [ProducesResponseType(typeof(AverageLoanDurationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AverageLoanDurationResponse>> GetAverageLoanDuration(
        [FromQuery] DashboardQueryRequest query,
        CancellationToken ct)
    {
        return Ok(await _dashboard.GetAverageLoanDurationAsync(query, ct));
    }
}

