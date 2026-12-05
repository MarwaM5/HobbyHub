using Hobby_Hub.Data;
using Hobby_Hub.ViewModels.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Catalog;

public class CatalogReadService(ApplicationDbContext database)
{
    public Task<List<CatalogCategoryViewModel>> GetCategoriesAsync(CancellationToken cancellationToken)
        => ActiveCategories().ToListAsync(cancellationToken);

    public Task<CatalogCategoryViewModel?> GetCategoryAsync(string? slug, CancellationToken cancellationToken)
        => ActiveCategories(slug).FirstOrDefaultAsync(cancellationToken);

    private IQueryable<CatalogCategoryViewModel> ActiveCategories(string? slug = null)
        => database.Categories.AsNoTracking()
            .Where(category => category.IsActive && (slug == null || category.Slug == slug))
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.CategoryId)
            .Select(category => new CatalogCategoryViewModel(
                category.Slug, category.Name, category.IconKey, category.TintColor,
                database.Hobbies
                    .Where(hobby => hobby.CategoryId == category.CategoryId && hobby.IsActive)
                    .OrderBy(hobby => hobby.HobbyId)
                    .Select(hobby => new CatalogHobbyViewModel(hobby.Slug, hobby.Name, hobby.IconKey, hobby.Definition))
                    .ToList()));
}
