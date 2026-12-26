using System.ComponentModel.DataAnnotations;

namespace Hobby_Hub.ViewModels.Site;

public record ContactInquiryForm(
    string? Name,
    string? Email,
    [Required, StringLength(1000, MinimumLength = 10)] string Message,
    [StringLength(150)] string? Topic = null);
