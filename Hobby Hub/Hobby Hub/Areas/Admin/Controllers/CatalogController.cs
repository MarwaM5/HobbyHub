using System.Text.RegularExpressions;
using Hobby_Hub.Areas.Admin.ViewModels;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
public class CatalogController(ApplicationDbContext database, IWebHostEnvironment environment) : Controller
{
    [HttpGet("/admin/catalog/items")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var categories = await database.Categories.AsNoTracking()
            .OrderBy(category => category.SortOrder).ThenBy(category => category.Name)
            .Select(category => new
            {
                id = category.CategoryId,
                category.Name,
                category.IsActive, category.IconKey, category.TintColor, category.SortOrder,
                count = database.Hobbies.Count(hobby => hobby.CategoryId == category.CategoryId)
            }).ToListAsync(cancellationToken);

        var hobbies = await database.Hobbies.AsNoTracking().OrderBy(hobby => hobby.Name)
            .Select(hobby => new
            {
                id = hobby.HobbyId,
                hobby.Slug,
                hobby.Name,
                emoji = hobby.IconKey,
                category = hobby.Category.Name,
                hobby.CategoryId, hobby.IconKey, hobby.Definition, hobby.StarterStep,
                hobby.StartingRequirements, hobby.HomeImagePath, hobby.IsActive
            }).ToListAsync(cancellationToken);

        return Json(new { categories, hobbies, images = GetHomeImages() });
    }

    [HttpPost("/admin/catalog/categories")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCategory(CategoryForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();

        var name = form.Name.Trim();
        var category = await database.Categories.FindAsync([form.Id], cancellationToken);
        if (form.Id != 0 && category is null) return NotFound();
        if (await database.Categories.AnyAsync(item => item.Name == name && item.CategoryId != form.Id, cancellationToken))
            return BadRequest(new { message = "A category already uses that name." });

        if (category is null)
        {
            category = new Category { Slug = CreateSlug(name), IsActive = true };
            database.Categories.Add(category);
        }

        category.Name = name;
        category.IconKey = form.IconKey?.Trim();
        category.TintColor = form.TintColor;
        category.SortOrder = form.SortOrder;
        return await SaveAsync(cancellationToken);
    }

    [HttpPost("/admin/catalog/hobbies")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveHobby(HobbyForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return InvalidForm();

        var hobby = await database.Hobbies.FindAsync([form.Id], cancellationToken);
        if (form.Id != 0 && hobby is null) return NotFound();

        var categoryExists = await database.Categories.AnyAsync(
            item => item.CategoryId == form.CategoryId && item.IsActive, cancellationToken);
        if (!categoryExists && hobby?.CategoryId != form.CategoryId)
            return BadRequest(new { message = "Choose an active category." });

        var name = form.Name.Trim();
        if (await database.Hobbies.AnyAsync(item => item.Name == name && item.HobbyId != form.Id, cancellationToken))
            return BadRequest(new { message = "A hobby already uses that name." });

        if (hobby is null && string.IsNullOrEmpty(form.HomeImagePath))
            return BadRequest(new { message = "Choose a homepage image for the new hobby." });

        if (!string.IsNullOrEmpty(form.HomeImagePath) && form.HomeImagePath != hobby?.HomeImagePath &&
            !GetHomeImages().Contains(form.HomeImagePath))
            return BadRequest(new { message = "Choose an image from the homepage image list." });

        if (hobby is null)
        {
            hobby = new Hobby { Slug = CreateSlug(name), IsActive = true };
            database.Hobbies.Add(hobby);
        }

        hobby.Name = name;
        hobby.CategoryId = form.CategoryId;
        hobby.IconKey = form.IconKey?.Trim();
        hobby.Definition = form.Definition.Trim();
        hobby.StarterStep = form.StarterStep.Trim();
        hobby.StartingRequirements = form.StartingRequirements.Trim();
        hobby.HomeImagePath = form.HomeImagePath;
        if (form.Id == 0) database.Communities.Add(Hobby_Hub.Services.Communities.CommunitySetup.CreateFor(hobby));
        return await SaveAsync(cancellationToken);
    }

    [HttpPost("/admin/catalog/categories/{id:int}/{actionName:regex(^(archive|restore)$)}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCategoryStatus(int id, string actionName, CancellationToken cancellationToken)
    {
        var category = await database.Categories.FindAsync([id], cancellationToken);
        if (category is null) return NotFound();
        category.IsActive = actionName == "restore";
        return await SaveAsync(cancellationToken);
    }

    [HttpPost("/admin/catalog/hobbies/{id:int}/{actionName:regex(^(archive|restore)$)}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetHobbyStatus(int id, string actionName, CancellationToken cancellationToken)
    {
        var hobby = await database.Hobbies.FindAsync([id], cancellationToken);
        if (hobby is null) return NotFound();
        var restore = actionName == "restore";
        if (restore && !await database.Categories.AnyAsync(category =>
            category.CategoryId == hobby.CategoryId && category.IsActive, cancellationToken))
        {
            return BadRequest(new { message = "Restore this hobby’s category first." });
        }

        hobby.IsActive = restore;
        return await SaveAsync(cancellationToken);
    }

    private string[] GetHomeImages()
    {
        var assets = Path.Combine(environment.WebRootPath, "animation", "assets");
        return Directory.EnumerateFiles(assets, "featured-*")
            .Where(path => Path.GetExtension(path) is ".webp" or ".jpg" or ".jpeg" or ".png")
            .Select(path => "/animation/assets/" + Path.GetFileName(path))
            .OrderBy(path => path).ToArray();
    }

    private async Task<IActionResult> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return Ok(new { message = "Catalog updated." });
        }
        catch (DbUpdateException)
        {
            return Conflict(new { message = "The change could not be saved. Refresh the catalog and try again." });
        }
    }

    private IActionResult InvalidForm() =>
        BadRequest(new { message = "Check the required fields and their lengths." });

    private static string CreateSlug(string name)
    {
        var slug = Regex.Replace(name.ToLowerInvariant(), @"[^\p{L}\p{Nd}]+", "-").Trim('-');
        if (slug.Length > 60) slug = slug[..60].TrimEnd('-');
        return $"{slug}-{Guid.NewGuid().ToString("N")[..8]}";
    }
}
