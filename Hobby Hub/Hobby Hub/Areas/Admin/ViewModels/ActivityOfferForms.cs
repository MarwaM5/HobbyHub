using System.ComponentModel.DataAnnotations;

namespace Hobby_Hub.Areas.Admin.ViewModels;

public class ActivityOfferForm
{
    public int OfferId { get; set; }
    [StringLength(120)]
    public string? AccountName { get; set; }
    public string? Method { get; set; }
    [StringLength(100)]
    public string? Provider { get; set; }
    [StringLength(120)]
    public string? AccountNumber { get; set; }
}

public class ActivityOfferReplyForm
{
    public int OfferId { get; set; }
    public string Decision { get; set; } = "";
    public string Channel { get; set; } = "";
    [Required, StringLength(300)]
    public string Reference { get; set; } = "";
    public bool Confirmed { get; set; }
}

public class ActivityProposalEditForm
{
    public int OfferId { get; set; }
    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = "";
    [Required, StringLength(3000, MinimumLength = 10)]
    public string Description { get; set; } = "";
    [Required]
    public decimal? PriceJod { get; set; }
    [Range(1, 100000)]
    public int Capacity { get; set; }
    public DateTime PublishAt { get; set; }
    public DateTime BookingClosesAt { get; set; }
    public bool IsHomepageFeatured { get; set; }
}
