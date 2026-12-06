using System.ComponentModel.DataAnnotations;

namespace Hobby_Hub.Areas.Admin.ViewModels;

public class PublicationReceiptForm
{
    public int OfferId { get; set; }
    [Required]
    public decimal? AmountJod { get; set; }
    public DateOnly ReceivedOn { get; set; }
    [Required, StringLength(100)]
    public string Reference { get; set; } = "";
    public bool Confirmed { get; set; }
}
