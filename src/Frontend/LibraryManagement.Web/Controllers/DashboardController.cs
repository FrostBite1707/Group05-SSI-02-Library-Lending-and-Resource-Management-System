using System.Text.Json;
using LibraryManagement.Web.Filters;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Web.Controllers;

[RequireRole("Administrator", "Librarian", "LibraryManager")]
public class DashboardController : Controller
{
    private static readonly JsonSerializerOptions CategoryJsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IApiClient _apiClient;

    public DashboardController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        DateOnly? fromDate,
        DateOnly? toDate,
        int? categoryId,
        CancellationToken cancellationToken)
    {
        var effectiveTo = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var effectiveFrom = fromDate ?? effectiveTo.AddMonths(-6);

        var vm = new DashboardViewModel
        {
            FromDate = effectiveFrom,
            ToDate = effectiveTo,
            CategoryId = categoryId
        };

        try
        {
            vm.Categories = await LoadCategoriesAsync(cancellationToken);
        }
        catch (ApiException ex)
        {
            vm.ErrorMessage = ex.Error.DisplayMessage;
            return View(vm);
        }
        catch (HttpRequestException)
        {
            vm.ErrorMessage = "Unable to reach the Backend API server. Please try again later.";
            return View(vm);
        }

        if (effectiveFrom > effectiveTo)
        {
            vm.ErrorMessage = "From Date must be on or before To Date.";
            return View(vm);
        }

        var query = BuildReportQuery(effectiveFrom, effectiveTo, categoryId);

        try
        {
            var dashboardTask = _apiClient.GetAsync<DashboardResponseDto>($"reports/dashboard?{query}", cancellationToken);
            var popularTask = _apiClient.GetAsync<List<PopularTitleDto>>($"reports/popular-titles?top=5&{query}", cancellationToken);
            var inactiveTask = _apiClient.GetAsync<List<InactiveItemDto>>($"reports/inactive-items?{query}", cancellationToken);

            await Task.WhenAll(dashboardTask, popularTask, inactiveTask);

            vm.Dashboard = dashboardTask.Result ?? new DashboardResponseDto();
            vm.PopularTitles = popularTask.Result ?? new List<PopularTitleDto>();

            var allInactiveItems = inactiveTask.Result ?? new List<InactiveItemDto>();
            vm.TotalInactiveItemsCount = allInactiveItems.Count;
            vm.InactiveItems = allInactiveItems
                .Take(DashboardViewModel.DefaultMaxDisplayedInactiveItems)
                .ToList();
        }
        catch (ApiException ex)
        {
            vm.ErrorMessage = ex.Error.DisplayMessage;
        }
        catch (HttpRequestException)
        {
            vm.ErrorMessage = "Unable to reach the Backend API server. Please try again later.";
        }

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> DrillDown(
        string dimension,
        string? value,
        DateOnly? fromDate,
        DateOnly? toDate,
        int? categoryId,
        CancellationToken cancellationToken)
    {
        var allowedDimensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "active", "overdue", "returned", "category", "month", "book"
        };

        if (string.IsNullOrWhiteSpace(dimension) || !allowedDimensions.Contains(dimension))
        {
            ViewData["DrillDownError"] = "Invalid drill-down dimension.";
            return PartialView("_DrillDownPartial", new List<LoanDto>());
        }

        var effectiveTo = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var effectiveFrom = fromDate ?? effectiveTo.AddMonths(-6);

        if (effectiveFrom > effectiveTo)
        {
            ViewData["DrillDownError"] = "From Date must be on or before To Date.";
            return PartialView("_DrillDownPartial", new List<LoanDto>());
        }

        var query = $"dimension={Uri.EscapeDataString(dimension)}&{BuildReportQuery(effectiveFrom, effectiveTo, categoryId)}";
        if (!string.IsNullOrWhiteSpace(value))
        {
            query += $"&value={Uri.EscapeDataString(value)}";
        }

        try
        {
            var loans = await _apiClient.GetAsync<List<LoanDto>>($"reports/drill-down?{query}", cancellationToken)
                ?? new List<LoanDto>();
            return PartialView("_DrillDownPartial", loans);
        }
        catch (ApiException ex)
        {
            ViewData["DrillDownError"] = ex.Error.DisplayMessage;
            return PartialView("_DrillDownPartial", new List<LoanDto>());
        }
        catch (HttpRequestException)
        {
            ViewData["DrillDownError"] = "Unable to reach the Backend API server.";
            return PartialView("_DrillDownPartial", new List<LoanDto>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> Export(
        string format = "csv",
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        int? categoryId = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedFormat = format.Trim().ToLowerInvariant();
        if (normalizedFormat is not ("csv" or "json" or "xml"))
        {
            TempData["ErrorMessage"] = "Unsupported export format. Allowed formats: csv, json, xml.";
            return RedirectToAction(nameof(Index), new { fromDate, toDate, categoryId });
        }

        var effectiveTo = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var effectiveFrom = fromDate ?? effectiveTo.AddMonths(-6);

        if (effectiveFrom > effectiveTo)
        {
            TempData["ErrorMessage"] = "From Date must be on or before To Date.";
            return RedirectToAction(nameof(Index), new { fromDate, toDate, categoryId });
        }

        var query = $"format={normalizedFormat}&{BuildReportQuery(effectiveFrom, effectiveTo, categoryId)}";

        try
        {
            var (bytes, _, serverFileName) = await _apiClient.GetBytesAsync($"reports/export?{query}", cancellationToken);
            var (mimeType, defaultFileName) = normalizedFormat switch
            {
                "json" => ("application/json; charset=utf-8", $"library-report-{effectiveFrom:yyyyMMdd}-{effectiveTo:yyyyMMdd}.json"),
                "xml" => ("application/xml; charset=utf-8", $"library-report-{effectiveFrom:yyyyMMdd}-{effectiveTo:yyyyMMdd}.xml"),
                _ => ("text/csv; charset=utf-8", $"library-report-{effectiveFrom:yyyyMMdd}-{effectiveTo:yyyyMMdd}.csv")
            };

            return File(bytes, mimeType, string.IsNullOrWhiteSpace(serverFileName) ? defaultFileName : serverFileName);
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
            return RedirectToAction(nameof(Index), new { fromDate, toDate, categoryId });
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
            return RedirectToAction(nameof(Index), new { fromDate, toDate, categoryId });
        }
    }

    private static string BuildReportQuery(DateOnly fromDate, DateOnly toDate, int? categoryId)
    {
        var parts = new List<string>
        {
            $"fromDate={fromDate:yyyy-MM-dd}",
            $"toDate={toDate:yyyy-MM-dd}"
        };

        if (categoryId.HasValue)
        {
            parts.Add($"categoryId={categoryId.Value}");
        }

        return string.Join('&', parts);
    }

    private async Task<List<CategoryDto>> LoadCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = new List<CategoryDto>();
        const int pageSize = 100;
        const int maxPages = 10;

        for (var page = 0; page < maxPages; page++)
        {
            var payload = await _apiClient.GetAsync<JsonElement>($"categories?page={page}&size={pageSize}", cancellationToken);

            if (payload.ValueKind == JsonValueKind.Array)
            {
                return JsonSerializer.Deserialize<List<CategoryDto>>(payload.GetRawText(), CategoryJsonOptions)
                    ?? new List<CategoryDto>();
            }

            if (payload.ValueKind != JsonValueKind.Object)
            {
                break;
            }

            var paged = JsonSerializer.Deserialize<PagedResult<CategoryDto>>(payload.GetRawText(), CategoryJsonOptions);
            if (paged?.Items is { Count: > 0 })
            {
                categories.AddRange(paged.Items);
            }

            if (paged is null || paged.TotalPages <= page + 1)
            {
                break;
            }
        }

        return categories;
    }
}
