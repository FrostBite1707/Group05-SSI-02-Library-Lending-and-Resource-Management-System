using LibraryManagement.Web.Filters;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Web.Controllers;

public class ReadersController : Controller
{
    private readonly IApiClient _apiClient;

    public ReadersController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet]
    [RequireRole("Administrator", "Librarian", "LibraryManager")]
    public async Task<IActionResult> Index(
        string? q,
        string sortBy = "fullName",
        string sortDir = "asc",
        int page = 1,
        int pageSize = 10)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var vm = new ReaderListViewModel
        {
            Query = q,
            SortBy = sortBy,
            SortDir = sortDir,
            Page = page,
            PageSize = pageSize
        };

        var parts = new List<string>
        {
            $"page={page}",
            $"pageSize={pageSize}",
            $"sortBy={Uri.EscapeDataString(sortBy)}",
            $"sortDir={Uri.EscapeDataString(sortDir)}"
        };
        if (!string.IsNullOrWhiteSpace(q))
        {
            parts.Add($"q={Uri.EscapeDataString(q.Trim())}");
        }

        try
        {
            vm.Result = await _apiClient.GetPagedAsync<ReaderDto>($"readers?{string.Join('&', parts)}");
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
    [RequireRole("Administrator", "Librarian", "LibraryManager", "Reader")]
    public async Task<IActionResult> Details(long id)
    {
        try
        {
            var reader = await _apiClient.GetAsync<ReaderDetailDto>($"readers/{id}");
            if (reader is null)
            {
                return NotFound();
            }

            if (reader.Memberships.Count == 0 && reader.CurrentMembership is not null)
            {
                reader.Memberships.Add(reader.CurrentMembership);
            }

            if (reader.Loans.Count == 0)
            {
                try
                {
                    reader.Loans = (await _apiClient.GetPagedAsync<LoanDto>($"loans?readerId={id}&page=1&pageSize=25")).Items;
                }
                catch (ApiException)
                {
                    // Non-fatal if caller cannot query loans list.
                }
            }

            if (reader.Penalties.Count == 0)
            {
                try
                {
                    reader.Penalties = (await _apiClient.GetPagedAsync<PenaltyDto>($"penalties?readerId={id}&page=1&pageSize=25")).Items;
                }
                catch (ApiException)
                {
                    // Non-fatal if caller cannot query penalties list.
                }
            }

            return View(reader);
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    [RequireRole("Administrator", "Librarian")]
    public IActionResult Create()
    {
        return View("CreateEdit", new ReaderUpsertModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> Create(ReaderUpsertModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("CreateEdit", model);
        }

        try
        {
            var created = await _apiClient.PostAsync<object, ReaderDto>("readers", new
            {
                readerCode = string.IsNullOrWhiteSpace(model.ReaderCode) ? null : model.ReaderCode.Trim(),
                fullName = model.FullName.Trim(),
                email = model.Email.Trim(),
                phone = model.Phone.Trim(),
                address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim(),
                tier = model.Tier
            });

            TempData["SuccessMessage"] = "Reader created successfully.";
            return created is { Id: > 0 }
                ? RedirectToAction(nameof(Details), new { id = created.Id })
                : RedirectToAction(nameof(Index));
        }
        catch (ApiException ex)
        {
            AddApiErrors(ex);
            return View("CreateEdit", model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "Unable to reach the Backend API server. Please try again later.");
            return View("CreateEdit", model);
        }
    }

    [HttpGet]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> Edit(long id)
    {
        try
        {
            var reader = await _apiClient.GetAsync<ReaderDetailDto>($"readers/{id}");
            if (reader is null)
            {
                return NotFound();
            }

            return View("CreateEdit", new ReaderUpsertModel
            {
                Id = reader.Id,
                ReaderCode = reader.ReaderCode,
                FullName = reader.FullName,
                Email = reader.Email,
                Phone = reader.Phone,
                Address = reader.Address,
                Tier = reader.EffectiveTier ?? "Standard"
            });
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> Edit(long id, ReaderUpsertModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View("CreateEdit", model);
        }

        try
        {
            await _apiClient.PutAsync<object, ReaderDto>($"readers/{id}", new
            {
                fullName = model.FullName.Trim(),
                email = model.Email.Trim(),
                phone = model.Phone.Trim(),
                address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim()
            });

            TempData["SuccessMessage"] = "Reader updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex)
        {
            AddApiErrors(ex);
            return View("CreateEdit", model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "Unable to reach the Backend API server. Please try again later.");
            return View("CreateEdit", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> Delete(long id)
    {
        try
        {
            await _apiClient.DeleteAsync($"readers/{id}");
            TempData["SuccessMessage"] = "Reader deleted/deactivated.";
            return RedirectToAction(nameof(Index));
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> AddMembership(long id, AddMembershipModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Invalid membership parameters.";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _apiClient.PostAsync<object, object>($"readers/{id}/memberships", new
            {
                tier = model.Tier,
                durationMonths = model.DurationMonths,
                maxBorrowLimit = model.MaxBorrowLimit
            });
            TempData["SuccessMessage"] = "Membership issued/renewed.";
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private void AddApiErrors(ApiException ex)
    {
        ModelState.AddModelError(string.Empty, ex.Error.DisplayMessage);
        foreach (var err in ex.Error.AllErrors)
        {
            if (!string.IsNullOrWhiteSpace(err.Message))
            {
                ModelState.AddModelError(err.Field ?? string.Empty, err.Message);
            }
        }
    }
}
