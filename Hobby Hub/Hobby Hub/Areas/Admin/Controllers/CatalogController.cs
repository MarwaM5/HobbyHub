using Hobby_Hub.Areas.Admin.ViewModels;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
public class CatalogController(ApplicationDbContext database, CatalogEditService catalog) : Controller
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
                count = database.Hobbies.Count(hobby => hobby.CategoryId == category.CategoryId),
                canDelete = !database.Hobbies.Any(hobby => hobby.CategoryId == category.CategoryId) && !database.Activities.Any(activity => activity.CategoryId == category.CategoryId)
            }).ToListAsync(cancellationToken);

        var unused = catalog.UnusedHobbyIds();
        var hobbies = await database.Hobbies.AsNoTracking().OrderByDescending(hobby => hobby.HobbyId)
            .Select(hobby => new
            {
                id = hobby.HobbyId,
                hobby.Slug,
                hobby.Name,
                emoji = hobby.IconKey,
                category = hobby.Category.Name,
                hobby.CategoryId, hobby.IconKey, hobby.Definition, hobby.StarterStep,
                hobby.StartingRequirements, hobby.HomeImagePath, hobby.IsActive,
                canDelete = unused.Contains(hobby.HobbyId)
            }).ToListAsync(cancellationToken);

        return Json(new { categories, hobbies, images = catalog.HomeImages() });
    }

    [HttpPost("/admin/catalog/categories")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCategory(CategoryForm form, CancellationToken cancellationToken) =>
        ModelState.IsValid ? Result(await catalog.SaveCategoryAsync(form, cancellationToken)) : InvalidForm();

    [HttpPost("/admin/catalog/hobbies")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveHobby(HobbyForm form, CancellationToken cancellationToken) =>
        ModelState.IsValid ? Result(await catalog.SaveHobbyAsync(form, cancellationToken)) : InvalidForm();

    [HttpPost("/admin/catalog/categories/{id:int}/{actionName:regex(^(archive|restore)$)}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCategoryStatus(int id, string actionName, CancellationToken cancellationToken) =>
        Result(await catalog.SetCategoryAsync(id, actionName == "restore", cancellationToken));

    [HttpPost("/admin/catalog/hobbies/{id:int}/{actionName:regex(^(archive|restore)$)}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetHobbyStatus(int id, string actionName, CancellationToken cancellationToken) =>
        Result(await catalog.SetHobbyAsync(id, actionName == "restore", cancellationToken));

    // Only what nobody uses can be deleted.
    [HttpPost("/admin/catalog/hobbies/{id:int}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteHobby(int id, CancellationToken cancellationToken) => Result(await catalog.DeleteHobbyAsync(id, cancellationToken));

    [HttpPost("/admin/catalog/categories/{id:int}/delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id, CancellationToken cancellationToken) => Result(await catalog.DeleteCategoryAsync(id, cancellationToken));

    private IActionResult Result(string? error) =>
        error is null ? Ok(new { message = "Catalog updated." }) : BadRequest(new { message = error });

    private IActionResult InvalidForm() =>
        BadRequest(new { message = "Check the required fields and their lengths." });
}
