using System.Text.RegularExpressions;
using Hobby_Hub.Areas.Admin.ViewModels;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Communities;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Catalog;

// Adds, changes and archives hobbies and categories. The Hobbies page and Hobi use the same rules.
// Every method returns null when it saved, and otherwise the reason why it did not.
public class CatalogEditService(ApplicationDbContext database, IWebHostEnvironment environment)
{
    private const string NotSaved = "The change could not be saved. Refresh the catalog and try again.";

    public async Task<string?> SaveCategoryAsync(CategoryForm form, CancellationToken token)
    {
        var name = form.Name.Trim();
        var category = await database.Categories.FindAsync([form.Id], token);
        if (form.Id != 0 && category is null) return "This category is no longer available.";
        if (await database.Categories.AnyAsync(item => item.Name == name && item.CategoryId != form.Id, token))
            return "A category already uses that name.";

        if (category is null)
        {
            category = new Category { Slug = CreateSlug(name), IsActive = true };
            database.Categories.Add(category);
        }
        category.Name = name;
        category.IconKey = form.IconKey?.Trim();
        category.TintColor = form.TintColor;
        category.SortOrder = form.SortOrder;
        return await SaveAsync(token);
    }

    public async Task<string?> SaveHobbyAsync(HobbyForm form, CancellationToken token)
    {
        var hobby = await database.Hobbies.FindAsync([form.Id], token);
        if (form.Id != 0 && hobby is null) return "This hobby is no longer available.";

        var categoryExists = await database.Categories.AnyAsync(item => item.CategoryId == form.CategoryId && item.IsActive, token);
        if (!categoryExists && hobby?.CategoryId != form.CategoryId) return "Choose an active category.";

        var name = form.Name.Trim();
        if (await database.Hobbies.AnyAsync(item => item.Name == name && item.HobbyId != form.Id, token)) return "A hobby already uses that name.";
        if (hobby is null && string.IsNullOrEmpty(form.HomeImagePath)) return "Choose a homepage image for the new hobby.";
        if (!string.IsNullOrEmpty(form.HomeImagePath) && form.HomeImagePath != hobby?.HomeImagePath && !HomeImages().Contains(form.HomeImagePath))
            return "Choose a picture from the list.";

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
        // Every hobby has its own community from the first day.
        if (form.Id == 0) database.Communities.Add(CommunitySetup.CreateFor(hobby));
        return await SaveAsync(token);
    }

    public async Task<string?> SetCategoryAsync(int id, bool active, CancellationToken token)
    {
        var category = await database.Categories.FindAsync([id], token);
        if (category is null) return "This category is no longer available.";
        category.IsActive = active;
        return await SaveAsync(token);
    }

    public async Task<string?> SetHobbyAsync(int id, bool active, CancellationToken token)
    {
        var hobby = await database.Hobbies.FindAsync([id], token);
        if (hobby is null) return "This hobby is no longer available.";
        if (active && !await database.Categories.AnyAsync(category => category.CategoryId == hobby.CategoryId && category.IsActive, token))
            return "Restore this hobby’s category first.";
        hobby.IsActive = active;
        return await SaveAsync(token);
    }

    // The pictures that the administrator can choose for a hobby.
    public string[] HomeImages()
    {
        var assets = Path.Combine(environment.WebRootPath, "animation", "assets");
        return Directory.EnumerateFiles(assets, "featured-*")
            .Where(path => Path.GetExtension(path) is ".webp" or ".jpg" or ".jpeg" or ".png")
            .Select(path => "/animation/assets/" + Path.GetFileName(path))
            .OrderBy(path => path).ToArray();
    }

    private async Task<string?> SaveAsync(CancellationToken token)
    {
        try
        {
            await database.SaveChangesAsync(token);
            return null;
        }
        catch (DbUpdateException)
        {
            return NotSaved;
        }
    }

    private static string CreateSlug(string name)
    {
        var slug = Regex.Replace(name.ToLowerInvariant(), @"[^\p{L}\p{Nd}]+", "-").Trim('-');
        if (slug.Length > 60) slug = slug[..60].TrimEnd('-');
        return $"{slug}-{Guid.NewGuid().ToString("N")[..8]}";
    }
}
