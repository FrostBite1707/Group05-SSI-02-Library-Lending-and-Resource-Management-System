using LibraryManagement.DTOs;
using LibraryManagement.Models;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = $"{nameof(RoleName.ADMINISTRATOR)},{nameof(RoleName.LIBRARIAN)},{nameof(RoleName.LIBRARY_MANAGER)}")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ReportDashboardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ReportDashboardResponse>> GetDashboard(
        [FromQuery] string? fromDate,
        [FromQuery] string? toDate,
        [FromQuery] long? categoryId,
        CancellationToken ct)
    {
        return Ok(await _reportService.GetDashboardAsync(fromDate, toDate, categoryId, ct));
    }

    [HttpGet("popular-titles")]
    [ProducesResponseType(typeof(IReadOnlyList<PopularTitleReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<PopularTitleReportDto>>> GetPopularTitles(
        [FromQuery] string? fromDate,
        [FromQuery] string? toDate,
        [FromQuery] long? categoryId,
        [FromQuery] int top = 5,
        CancellationToken ct = default)
    {
        return Ok(await _reportService.GetPopularTitlesAsync(fromDate, toDate, categoryId, top, ct));
    }

    [HttpGet("inactive-items")]
    [ProducesResponseType(typeof(IReadOnlyList<InactiveItemReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<InactiveItemReportDto>>> GetInactiveItems(
        [FromQuery] string? fromDate,
        [FromQuery] string? toDate,
        [FromQuery] long? categoryId,
        CancellationToken ct)
    {
        return Ok(await _reportService.GetInactiveItemsAsync(fromDate, toDate, categoryId, ct));
    }

    [HttpGet("drill-down")]
    [ProducesResponseType(typeof(IReadOnlyList<ReportDrillDownLoanDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ReportDrillDownLoanDto>>> GetDrillDown(
        [FromQuery] string? dimension,
        [FromQuery] string? value,
        [FromQuery] string? fromDate,
        [FromQuery] string? toDate,
        [FromQuery] long? categoryId,
        [FromQuery] int maxRows = ReportService.MaxReportRows,
        CancellationToken ct = default)
    {
        return Ok(await _reportService.GetDrillDownAsync(dimension, value, fromDate, toDate, categoryId, maxRows, ct));
    }

    [HttpGet("export")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "csv",
        [FromQuery] string? fromDate = null,
        [FromQuery] string? toDate = null,
        [FromQuery] long? categoryId = null,
        [FromQuery] int maxRows = ReportService.MaxReportRows,
        CancellationToken ct = default)
    {
        var exportFile = await _reportService.ExportReportAsync(format, fromDate, toDate, categoryId, maxRows, ct);
        return File(exportFile.Content, exportFile.ContentType, exportFile.FileName);
    }
}
