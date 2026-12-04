using System.ComponentModel.DataAnnotations;

namespace Hobby_Hub.Areas.Admin.ViewModels;

public class AddUserViewModel
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;
}
