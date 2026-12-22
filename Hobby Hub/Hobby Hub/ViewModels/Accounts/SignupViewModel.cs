using System.ComponentModel.DataAnnotations;

namespace Hobby_Hub.ViewModels.Accounts;

public class SignupViewModel
{
    private string name = string.Empty;
    private string email = string.Empty;

    public bool RegisterAsOrganizer { get; set; }

    [StringLength(150)]
    public string? BusinessName { get; set; }

    [StringLength(10)]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Enter a name between 2 and 120 characters.")]
    public string Name
    {
        get => name;
        set => name = value?.Trim() ?? string.Empty;
    }

    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(256)]
    public string Email
    {
        get => email;
        set => email = value?.Trim() ?? string.Empty;
    }

    [Required(ErrorMessage = "Please create a password.")]
    [RegularExpression(@"(?s)^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^a-zA-Z0-9\s]).{8,}$",
        ErrorMessage = "Use at least 8 characters with uppercase and lowercase letters, a number, and a special character.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password.")]
    [Compare(nameof(Password), ErrorMessage = "These passwords don't match yet.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Range(typeof(bool), "true", "true", ErrorMessage = "Please agree to continue creating your account.")]
    public bool Terms { get; set; }
}
