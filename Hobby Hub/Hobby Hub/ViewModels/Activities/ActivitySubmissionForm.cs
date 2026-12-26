using System.ComponentModel.DataAnnotations;
using Hobby_Hub.Models;

namespace Hobby_Hub.ViewModels.Activities;

public class ActivitySubmissionForm
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = "";
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";
    [Required, RegularExpression(JordanianMobile.Pattern, ErrorMessage = JordanianMobile.ErrorMessage)]
    public string Phone { get; set; } = "";
    [Required, StringLength(150, MinimumLength = 2)]
    public string BusinessName { get; set; } = "";
    [StringLength(1000)]
    public string? Message { get; set; }
    public string PreferredContact { get; set; } = "";
    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = "";
    [Required, StringLength(3000, MinimumLength = 10)]
    public string Description { get; set; } = "";
    [StringLength(3000)]
    public string? LearningOutcomes { get; set; }
    [Required, StringLength(80)]
    public string HobbyId { get; set; } = "";
    public string Type { get; set; } = "";
    public string Level { get; set; } = "";
    public string Delivery { get; set; } = "";
    [Range(1, 100000)]
    public int Seats { get; set; }
    [Required]
    public decimal? PriceJod { get; set; }
    public DateOnly Date { get; set; }
    public DateOnly EndDate { get; set; }
    public TimeOnly Time { get; set; }
    public TimeOnly EndTime { get; set; }
    public List<int> SessionDays { get; set; } = [];
    public DateTime PublishAt { get; set; }
    public DateTime BookingClosesAt { get; set; }
    public bool IsFeatured { get; set; }
    public bool AcceptedTerms { get; set; }
    [StringLength(1000)]
    public string? Location { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    [StringLength(500)]
    public string? ZoomUrl { get; set; }
    [StringLength(11)]
    public string? ZoomMeetingId { get; set; }
    [StringLength(120)]
    public string? ZoomPasscode { get; set; }
    [StringLength(120)]
    public string? PayoutName { get; set; }
    public string? PayoutMethod { get; set; }
    [StringLength(100)]
    public string? PayoutProvider { get; set; }
    [StringLength(120)]
    public string? PayoutIdentifier { get; set; }
    public IFormFile? Cover { get; set; }
}
