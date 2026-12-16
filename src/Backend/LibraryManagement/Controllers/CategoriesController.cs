using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Models;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Controllers;

[ApiController]
[Route("categories")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly LibraryDbContext _db;

    public CategoriesController(LibraryDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<CategoryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<CategoryResponse>>> GetAll([FromQuery] PagedRequest paging, CancellationToken ct)
    {
        var query = _db.Categories
            .AsNoTracking()
            .Include(c => c.ParentCategory);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderBy(c => c.Name)
            .Skip(paging.SkipCount)
            .Take(paging.EffectivePageSize)
            .Select(c => new CategoryResponse
            {
                CategoryId = c.CategoryId,
                Name = c.Name,
                ParentCategoryId = c.ParentCategoryId,
                ParentName = c.ParentCategory != null ? c.ParentCategory.Name : null,
                Description = c.Description
            })
            .ToListAsync(ct);

        return Ok(MappingHelpers.ToPagedResponse(items, paging.EffectivePage, paging.EffectivePageSize, total));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CategoryResponse>> GetById(long id, CancellationToken ct)
    {
        var category = await _db.Categories
            .AsNoTracking()
            .Include(c => c.ParentCategory)
            .FirstOrDefaultAsync(c => c.CategoryId == id, ct)
            ?? throw ApiException.NotFound("CATEGORY_NOT_FOUND", $"Category {id} was not found.");

        return Ok(ToResponse(category));
    }

    [HttpPost]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CategoryResponse>> Create([FromBody] CreateCategoryRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (await _db.Categories.AnyAsync(c => c.Name == name, ct))
        {
            throw ApiException.Conflict("DUPLICATE_CATEGORY", $"Category '{name}' already exists.");
        }

        Category? parent = null;
        if (request.ParentCategoryId.HasValue)
        {
            parent = await _db.Categories.FirstOrDefaultAsync(c => c.CategoryId == request.ParentCategoryId.Value, ct)
                ?? throw ApiException.NotFound("PARENT_CATEGORY_NOT_FOUND", $"Parent category {request.ParentCategoryId.Value} was not found.");
        }

        var category = new Category
        {
            Name = name,
            ParentCategoryId = request.ParentCategoryId,
            Description = request.Description?.Trim()
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);

        category.ParentCategory = parent;
        return CreatedAtAction(nameof(GetById), new { id = category.CategoryId }, ToResponse(category));
    }

    [HttpPatch("{id:long}")]
    [HttpPut("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CategoryResponse>> Update(long id, [FromBody] UpdateCategoryRequest request, CancellationToken ct)
    {
        var category = await _db.Categories
            .Include(c => c.ParentCategory)
            .FirstOrDefaultAsync(c => c.CategoryId == id, ct)
            ?? throw ApiException.NotFound("CATEGORY_NOT_FOUND", $"Category {id} was not found.");

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            var name = request.Name.Trim();
            if (name != category.Name && await _db.Categories.AnyAsync(c => c.Name == name && c.CategoryId != id, ct))
            {
                throw ApiException.Conflict("DUPLICATE_CATEGORY", $"Category '{name}' already exists.");
            }
            category.Name = name;
        }

        if (request.ParentCategoryId.HasValue)
        {
            var parentId = request.ParentCategoryId.Value;
            if (parentId == id)
            {
                throw ApiException.Conflict("CATEGORY_CYCLE_DETECTED", "A category cannot be its own parent.");
            }

            var parent = await _db.Categories.FirstOrDefaultAsync(c => c.CategoryId == parentId, ct)
                ?? throw ApiException.NotFound("PARENT_CATEGORY_NOT_FOUND", $"Parent category {parentId} was not found.");

            await EnsureNoCycleAsync(id, parentId, ct);
            category.ParentCategoryId = parentId;
            category.ParentCategory = parent;
        }

        if (request.Description is not null)
        {
            category.Description = request.Description.Trim();
        }

        await _db.SaveChangesAsync(ct);
        return Ok(ToResponse(category));
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "ADMINISTRATOR,LIBRARIAN")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.CategoryId == id, ct)
            ?? throw ApiException.NotFound("CATEGORY_NOT_FOUND", $"Category {id} was not found.");

        if (await _db.Categories.AnyAsync(c => c.ParentCategoryId == id, ct))
        {
            throw ApiException.Conflict("CATEGORY_HAS_CHILDREN", "Cannot delete category because child categories exist.");
        }

        if (await _db.Books.AnyAsync(b => b.CategoryId == id, ct))
        {
            throw ApiException.Conflict("CATEGORY_IN_USE", "Cannot delete category because books reference it.");
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task EnsureNoCycleAsync(long categoryId, long newParentId, CancellationToken ct)
    {
        var allParents = await _db.Categories
            .AsNoTracking()
            .Select(c => new { c.CategoryId, c.ParentCategoryId })
            .ToDictionaryAsync(c => c.CategoryId, c => c.ParentCategoryId, ct);

        long? current = newParentId;
        var visited = new HashSet<long>();
        while (current.HasValue)
        {
            if (current.Value == categoryId || !visited.Add(current.Value))
            {
                throw ApiException.Conflict("CATEGORY_CYCLE_DETECTED", "Setting this parent category creates a hierarchy cycle.");
            }

            current = allParents.TryGetValue(current.Value, out var next) ? next : null;
        }
    }

    private static CategoryResponse ToResponse(Category c) => new()
    {
        CategoryId = c.CategoryId,
        Name = c.Name,
        ParentCategoryId = c.ParentCategoryId,
        ParentName = c.ParentCategory?.Name,
        Description = c.Description
    };
}

