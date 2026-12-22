using Hobby_Hub.Services.Activities;
using Hobby_Hub.ViewModels.Activities;

var form = new ActivitySubmissionForm
{
    Date = new(2030, 6, 6), EndDate = new(2030, 6, 13), Time = new(14, 0), EndTime = new(15, 0),
    SessionDays = [4], AcceptedTerms = true, Type = "Class", Level = "Beginner",
    PreferredContact = "email", Delivery = "inperson", Location = "Studio", PriceJod = 0
};
void Require(bool match, string test)
{
    if (!match) throw new Exception(test);
}
var sessions = ActivitySubmissionRules.MakeSessions(form);
Require(sessions.Count == 2 && sessions[0].StartsAt == new DateTime(2030, 6, 6, 11, 0, 0, DateTimeKind.Utc), "Amman recurrence");
form.SessionDays = [1];
Require(ActivitySubmissionRules.MakeSessions(form).Count == 0, "Session endpoints must match weekdays");
Require(ActivitySubmissionRules.Validate(form) is null, "Free venue activity");
form.PriceJod = 2.0001m;
Require(ActivitySubmissionRules.Validate(form) is not null, "Fractional fils rejected");
form.PriceJod = 2.001m;
Require(ActivitySubmissionRules.Validate(form) is not null, "Paid activity needs payout details");
form.PayoutName = "Test Recipient"; form.PayoutMethod = "wallet"; form.PayoutProvider = "Test Wallet"; form.PayoutIdentifier = "0791234567";
Require(ActivitySubmissionRules.Validate(form) is not null, "New activity payouts use CliQ only");
form.PayoutMethod = "cliq";
Require(ActivitySubmissionRules.Validate(form) is not null, "Reject mobile for a new activity payout");
form.PayoutIdentifier = "organizer@example.test";
Require(ActivitySubmissionRules.Validate(form) is not null, "Reject email for a new activity payout");
form.PayoutIdentifier = "JO15 CBJO 0010 0000 0000 0131 0003 02";
Require(ActivitySubmissionRules.Validate(form) is null, "Accept a formatted Jordanian payout IBAN");
form.PayoutProvider = null;
Require(ActivitySubmissionRules.Validate(form) is not null, "Receiving bank or wallet provider is required");
form.PayoutProvider = "Test Bank";
form.Delivery = "online"; form.ZoomUrl = "https://zoom.us.example.test/j/123456789"; form.ZoomMeetingId = "123456789";
Require(ActivitySubmissionRules.Validate(form) is not null, "Reject unrelated meeting domain");
form.ZoomUrl = "https://us02web.zoom.us/j/123456789";
Require(ActivitySubmissionRules.Validate(form) is null, "Accept genuine Zoom domain");
var quoteStart = new DateTime(2030, 6, 1, 6, 0, 0, DateTimeKind.Utc);
Require(ActivityOfferService.FeeForPeriod(quoteStart, quoteStart.AddHours(102), 1000) == 4250, "Prorate a partial day");
Require(ActivityOfferService.FeeForPeriod(quoteStart, quoteStart.AddHours(12), 1) == 1, "Round half a fils up");
Require(ActivityPublicationService.MatchesFee(4.25m, 4250), "Exact receipt amount");
Require(!ActivityPublicationService.MatchesFee(4.249m, 4250), "Reject short receipt");
Require(!ActivityPublicationService.MatchesFee(4.251m, 4250), "Reject extra amount");
Require(!ActivityPublicationService.MatchesFee(0, 0), "Free publication skips receipt");
Console.WriteLine("PASS: intake rules, calendar and Amman conversion, price precision, payout, and Zoom domain.");

var bookingTime = new DateTime(2030, 6, 1, 9, 0, 0, DateTimeKind.Utc);
Require(!ActivityOfferService.HasExpired(bookingTime, bookingTime.AddSeconds(-1)), "Offer stays valid before the listing starts");
Require(ActivityOfferService.HasExpired(bookingTime, bookingTime), "Offer expires exactly when the listing starts");
Require(ActivityOfferService.HasExpired(bookingTime, bookingTime.AddSeconds(1)), "Offer stays expired after the listing starts");
Console.WriteLine("PASS: offer validity ends at the agreed listing start.");
var enrollments = new[]
{
    new Hobby_Hub.Models.Enrollment { EnrollmentId = 1, Status = "Confirmed" },
    new Hobby_Hub.Models.Enrollment { EnrollmentId = 2, Status = "PendingPayment", HoldExpiresAt = bookingTime.AddSeconds(1) },
    new Hobby_Hub.Models.Enrollment { EnrollmentId = 3, Status = "PendingPayment", HoldExpiresAt = bookingTime },
    new Hobby_Hub.Models.Enrollment { EnrollmentId = 4, Status = "PendingPayment", HoldExpiresAt = bookingTime.AddSeconds(-1) },
    new Hobby_Hub.Models.Enrollment { EnrollmentId = 5, Status = "PaymentFailed", HoldExpiresAt = bookingTime.AddSeconds(1) }
};
Require(ActivitySeats.Reserved(enrollments.AsQueryable(), bookingTime)
    .Select(enrollment => enrollment.EnrollmentId).SequenceEqual([1, 2]),
    "Only confirmed bookings and unexpired payment holds reserve seats");
Console.WriteLine("PASS: confirmed seats and active holds are counted; expired and failed holds are excluded.");


foreach (var valid in new[] { "0771234567", "0781234567", "0791234567" })
    Require(Hobby_Hub.Models.JordanianMobile.IsValid(valid), "Accept each supported Jordanian mobile prefix");
foreach (var invalid in new[] { "0712345678", "065551234", "+962791234567", "079123456", "07912345678", "079123456a" })
    Require(!Hobby_Hub.Models.JordanianMobile.IsValid(invalid), "Reject non-local or incomplete mobile numbers");
Console.WriteLine("PASS: profile, intake and site settings share the strict Jordanian mobile format.");
