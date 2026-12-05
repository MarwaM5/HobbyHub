using System.ComponentModel.DataAnnotations;

namespace Hobby_Hub.Areas.Admin.ViewModels;

public class CategoryForm
{
    public int Id { get; set; }
    [Required, StringLength(100)]
    public string Name { get; set; } = "";
    [StringLength(100)]
    public string? IconKey { get; set; }
    [Required, RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string TintColor { get; set; } = "";
    [Range(0, int.MaxValue)]
    public int SortOrder { get; set; }
}

public class HobbyForm
{
    public int Id { get; set; }
    [Required, StringLength(100)]
    public string Name { get; set; } = "";
    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }
    [StringLength(100)]
    public string? IconKey { get; set; }
    [Required, StringLength(2000)]
    public string Definition { get; set; } = "";
    [Required, StringLength(2000)]
    public string StarterStep { get; set; } = "";
    [Required, StringLength(2000)]
    public string StartingRequirements { get; set; } = "";
    [StringLength(512)]
    public string? HomeImagePath { get; set; }
}
