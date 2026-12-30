using System.Security.Claims;
using System.Text.RegularExpressions;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.ViewModels.Hobi;
using Microsoft.EntityFrameworkCore;
using static Hobby_Hub.Services.Hobi.HobiText;

namespace Hobby_Hub.Services.Hobi;

// Finds the exact receipt or bill that somebody asks for, by its number, class, person, date or "the last one".
// Whose papers these are comes from the login: a member and an organizer find only their own, and the pages check it again.
public class HobiInvoices(ApplicationDbContext database)
{
    private const int MostCards = 8;
    private const string Number = @"\bHH[\s-]*(?<kind>BK|PAY|PUB)[\s-]*(?<id>\d{1,9})\b";

    // Kind = Booking, Payout or Fee. Names = the member or the organizer on the paper.
    private record Paper(string Number, string Kind, string Title, string Names, long Fils, DateTime? PaidAt, string? Method, string Hobby, string Href, string? PayHref = null, DateTime? DueAt = null);

    // "Show my receipt for pottery" is a question for this class. "How do receipts work?" and "tell HobbyHub that the bill is wrong" are not.
    public static bool IsAsked(string message) =>
        HobiActions.Has(message, @$"\b(invoices?|receipts?|bills?)\b|{Number}|فاتور|فواتير|إيصال|ايصال|(^|\s)(ال)?وصل (ال)?(دفع|حجز|استلام)|وصولات") &&
        !HobiActions.Has(message, @"^\s*(how (do|does|can|to|should)|what (is|does|are) (a|an|the)?\s*(invoices?|receipts?|bills?)|what does|explain|why|can i)\b|^\s*(كيف|شو يعني|ليش|لماذا|اشرح|هل)") &&
        !HobiActions.Has(message, @"^\s*(hobi,? |please |can you |i want to )*(send (a )?message|write|tell|reply|answer|ask|pay|add|remind)\b|^\s*(بدي |ممكن |أريد )*[أاإ]?(بعث|بعت|رسل|كتب) (رسالة|مسج)|^\s*(بدي |ممكن )*(رد|احك|احكي|خبر|خبّر|اكتب|ادفع|أدفع|سدد|اسأل)");

    public static bool WantsFile(string message) => HobiActions.Has(message, @"\bdownload|\bsave\b|\bpdf\b|\bprint|نزل|نزّل|تنزيل|تحميل|حمل|حمّل|اطبع|طباعة|بي دي اف");

    // Null = this account has no papers here, so the usual answer is the right one.
    public async Task<HobiAnswer?> AnswerAsync(ClaimsPrincipal user, string role, string message, string? hobby, DateTime now, bool arabic, CancellationToken token)
    {
        if (user.FindFirstValue(ClaimTypes.NameIdentifier) is not { } accountId || await ReadAsync(role, accountId, token) is not { } papers) return null;
        var page = role switch
        {
            AccountRoles.User => new HobiCard("My bookings", "Your classes and receipts", "/Member/Profile#myEnrollments", true),
            _ => HobiReplies.Page(role, "payments")
        };
        if (papers.Count == 0) return Private(Say(arabic, "There are no receipts or bills yet.", "لا توجد إيصالات أو فواتير بعد."), [page]);

        // 1. A number is exact.
        if (Regex.Match(message, Number, RegexOptions.IgnoreCase) is { Success: true } number)
        {
            var wanted = $"HH-{number.Groups["kind"].Value.ToUpperInvariant()}-{number.Groups["id"].Value}";
            return papers.FirstOrDefault(paper => paper.Number == wanted) is { } exact ? One(exact, message, page, arabic)
                : Private(Say(arabic, $"I can’t find {Keep(wanted)} in this account.", $"لم أجد {Keep(wanted)} في هذا الحساب."), [page]);
        }

        // 2. The kind, whether it is paid, and the days.
        var found = papers;
        if (Has(@"\bpublishing|\bfees?\b|رسوم|نشر")) found = found.Where(paper => paper.Kind == "Fee").ToList();
        else if (Has(@"\bpayouts?|\bearnings?|\bstatement|أرباح|ارباح|تحويل|مستحق")) found = found.Where(paper => paper.Kind == "Payout").ToList();
        else if (role == AccountRoles.Admin && Has(@"\bbookings?\b|\bmembers?\b|حجز|حجوز|عضو|أعضاء|اعضاء")) found = found.Where(paper => paper.Kind == "Booking").ToList();
        if (Has(@"\bunpaid|not paid|\bdue\b|have to pay|must pay|غير مدفوع|مش مدفوع|لازم أدفع|لازم ادفع|مستحقة الدفع")) found = found.Where(paper => paper.PaidAt is null).ToList();
        // A receipt is written after the payment. A bill can still wait for it.
        else if (Has(@"\breceipts?\b|إيصال|ايصال|(^|\s)(ال)?وصل\s|وصولات")) found = found.Where(paper => paper.PaidAt is not null).ToList();
        if (HobiPeriod.Find(HobiWords.Complete(new HobiRequest(null, [], null, [], null, null, null), message, true).Period, now) is { } period)
            found = found.Where(paper => paper.PaidAt >= period.From && paper.PaidAt < period.To).ToList();

        // 3. The class, the member or the organizer. The last word is a part of a name, such as "Rana".
        var records = found.Select((paper, place) => new HobiRecord(paper.Title, place.ToString(), [], OtherNames: paper.Names)).ToList();
        var named = HobiDetails.Named(records, message, (string?)null).Found;
        if (named.Count == 0 && hobby is not null) named = records.Where((_, place) => found[place].Hobby == hobby).ToList();
        if (named.Count == 0)
        {
            var words = HobiDetails.Plain(message).Split(' ').Where(word => word.Length > 2 && !Regex.IsMatch(word, Common)).ToHashSet();
            named = records.Where(record => HobiDetails.Plain($"{record.Title} {record.OtherNames.Replace('|', ' ')}").Split(' ').Any(words.Contains)).ToList();
            // Something was named, and nobody here has it. Showing another paper would be a wrong answer.
            if (named.Count == 0 && Regex.IsMatch(message, @"\b(?:for|of|from|about)\s+(?!(?:me|my|the (?:last|latest)|this|last|all|hobby ?hub|today|yesterday)\b)\w", RegexOptions.IgnoreCase) && words.Count > 0)
                return Private(Say(arabic, "I can’t find a receipt or bill for that. These are the newest:", "لم أجد إيصالًا أو فاتورة لذلك. هذه الأحدث:"), Cards(papers, page, arabic));
        }
        if (named.Count > 0) found = named.Select(record => found[int.Parse(record.Href)]).ToList();
        if (found.Count == 0) return Private(Say(arabic, "I found none that fit. These are the newest:", "لم أجد ما يناسب. هذه الأحدث:"), Cards(papers, page, arabic));

        // 4. "The last one", or the only one.
        if (found.Count == 1 || Has(@"\b(last|latest|newest|recent)\b(?! (week|month|year))|آخر|اخر|أحدث|احدث")) return One(found[0], message, page, arabic);
        var total = found.Sum(paper => paper.Fils);
        return Private(Say(arabic, $"I found {found.Count}, {Money(total, false)} together. Open the one you want, or tell me its number to save it as a PDF.",
            $"وجدت {found.Count}، ومجموعها {Money(total, true)}. افتح ما تريد، أو اكتب لي رقمه لأحفظه لك PDF."), Cards(found, page, arabic));

        bool Has(string words) => HobiActions.Has(message, words);
    }

    private const string Common = "^(the|for|and|show|give|get|open|find|see|want|need|please|can|you|all|last|latest|newest|class|event|training|receipts?|invoices?|bills?|pdf|download|save|print|paid|pay|payment|booking|from|this|that|with|number|hobi|hobbyhub|fee|fees|publishing|month|week|today|" +
        "بدي|اعطيني|عطيني|هات|هاتي|ورجيني|ارني|افتح|افتحلي|نزل|نزلي|نزللي|احفظ|اطبع|فاتوره|فاتورتي|الفاتوره|الفواتير|فواتير|فواتيري|ايصال|الايصال|ايصالي|وصل|الوصل|اخر|احدث|كلاس|الكلاس|دوره|الدوره|فعاليه|تدريب|حجز|حجزي|تبع|تبعت|لكلاس|لدوره|رسوم|النشر|شهر|الشهر|هاد|هذا|هذه|كل|على|عن|من|مع|لو|سمحت|ممكن)$";

    private static HobiAnswer One(Paper paper, string message, HobiCard page, bool arabic)
    {
        var file = new HobiCard(Say(arabic, "Save it as a PDF", "حفظها PDF"), Say(arabic, "Choose “Save as PDF” in the print window", "اختر «حفظ بتنسيق PDF» في نافذة الطباعة"), paper.Href + "?save=1");
        var open = new HobiCard(Say(arabic, "Open it", "افتحها"), Line(paper.Number, Money(paper.Fils, arabic)), paper.Href);
        var wantsFile = WantsFile(message);
        var reply = $"{Name(paper.Kind, paper.PaidAt is not null, arabic)} {Keep(paper.Number)}\n" +
            Say(arabic, $"For: {Keep(paper.Title)}\n", $"عن: {Keep(paper.Title)}\n") + (paper.Names == "" ? "" : Say(arabic, $"Name: {Keep(paper.Names.Split('|')[0])}\n", $"الاسم: {Keep(paper.Names.Split('|')[0])}\n")) +
            Say(arabic, $"Amount: {Money(paper.Fils, false)}\n", $"المبلغ: {Money(paper.Fils, true)}\n") +
            (paper.PaidAt is { } paid ? Say(arabic, $"Paid on {Keep(Day(paid, false))}{(paper.Method is null ? "" : $" with {paper.Method}")}.", $"دُفعت في {Keep(Day(paid, true))}{(paper.Method is null ? "" : $" بواسطة {paper.Method}")}.")
                : paper.DueAt is { } due ? Say(arabic, $"Not paid yet. Pay before {Keep(DayAndTime(due, false))}.", $"لم تُدفع بعد. آخر موعد {Keep(DayAndTime(due, true))}.") : Say(arabic, "Not paid yet.", "لم تُدفع بعد."));
        List<HobiCard> cards = wantsFile ? [file, open] : [open, file];
        if (paper.PayHref is { } pay) cards.Add(new HobiCard(Say(arabic, "Pay it", "ادفعها"), Money(paper.Fils, arabic), pay));
        cards.Add(page);
        return Private(reply, cards) with { Open = wantsFile || HobiOrderWords.IsOpen(message), About = paper.Title };
    }

    private static List<HobiCard> Cards(List<Paper> papers, HobiCard page, bool arabic)
    {
        var cards = papers.Take(MostCards).Select(paper => new HobiCard(paper.Title, Line(paper.Number, paper.Names.Split('|')[0], Money(paper.Fils, arabic),
            paper.PaidAt is { } paid ? Day(paid, arabic) : Say(arabic, "Not paid yet", "لم تُدفع بعد")), paper.Href, Kind: Name(paper.Kind, paper.PaidAt is not null, arabic))).ToList();
        if (papers.Count > MostCards) cards.Add(page);
        return cards;
    }

    private static string Name(string kind, bool isPaid, bool arabic) => kind switch
    {
        "Fee" => isPaid ? Say(arabic, "Publishing fee receipt", "إيصال رسوم النشر") : Say(arabic, "Publishing fee bill", "فاتورة رسوم النشر"),
        "Payout" => Say(arabic, "Earnings receipt", "إيصال الأرباح"),
        _ => Say(arabic, "Booking receipt", "إيصال الحجز")
    };

    // The newest first. Null = this role has no papers.
    private async Task<List<Paper>?> ReadAsync(string role, string accountId, CancellationToken token)
    {
        if (role is not (AccountRoles.User or AccountRoles.Organizer or AccountRoles.Admin)) return null;
        var isAdmin = role == AccountRoles.Admin;
        int? organizerId = null;
        if (role == AccountRoles.Organizer && (organizerId = await database.Organizers.Where(row => row.IdentityUserId == accountId && row.IsActive).Select(row => (int?)row.OrganizerId).SingleOrDefaultAsync(token)) is null) return null;
        var papers = new List<Paper>();
        if (role != AccountRoles.Organizer)
        {
            var bookings = await (from payment in database.PaymentTransactions.AsNoTracking()
                join booking in database.Enrollments on payment.EnrollmentId equals booking.EnrollmentId
                join member in database.UserProfiles on booking.UserId equals member.UserId
                join activity in database.Activities on booking.ActivityId equals activity.ActivityId
                join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
                where payment.Purpose == "EnrollmentPayment" && payment.Status == "Succeeded" && booking.Status == "Confirmed" && (isAdmin || member.IdentityUserId == accountId)
                select new { booking.EnrollmentId, activity.Title, member.FullName, payment.AmountFils, payment.ConfirmedAt, payment.Method, hobby.Slug }).ToListAsync(token);
            papers.AddRange(bookings.DistinctBy(row => row.EnrollmentId).Select(row => new Paper($"HH-BK-{row.EnrollmentId}", "Booking", row.Title, isAdmin ? row.FullName : "", row.AmountFils, row.ConfirmedAt, row.Method, row.Slug,
                isAdmin ? $"/admin/invoices/booking/{row.EnrollmentId}" : $"/Member/Receipt/{row.EnrollmentId}")));
        }
        if (role != AccountRoles.User)
        {
            var fees = await (from request in database.ActivityRequests.AsNoTracking()
                join activity in database.Activities on request.ActivityId equals activity.ActivityId
                join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
                where isAdmin || activity.OrganizerId == organizerId
                let offer = database.ActivityOffers.Where(item => item.RequestId == request.RequestId && item.ReplyDecision == "Accepted").OrderByDescending(item => item.VersionNumber).FirstOrDefault()
                where offer != null && offer.ListingFeeFils + offer.HomepageFeeFils > 0
                let invoice = database.Invoices.FirstOrDefault(item => item.OfferId == offer.OfferId)
                let payment = database.PaymentTransactions.Where(item => invoice != null && item.InvoiceId == invoice.InvoiceId && item.Purpose == "PublicationPayment" && item.Status == "Succeeded").OrderByDescending(item => item.TransactionId).FirstOrDefault()
                select new
                {
                    request.RequestId, request.ReviewStatus, request.SubmittedBusinessName, activity.Title, hobby.Slug, offer.OfferId, Fils = offer.ListingFeeFils + offer.HomepageFeeFils, offer.PublishAt,
                    Number = invoice == null ? null : invoice.InvoiceNumber, PaidAt = payment == null ? null : payment.ConfirmedAt, Method = payment == null ? null : payment.Method
                }).ToListAsync(token);
            papers.AddRange(fees.Select(row => new Paper(row.Number ?? $"HH-PUB-{row.OfferId}", "Fee", row.Title, isAdmin ? row.SubmittedBusinessName : "", row.Fils, row.PaidAt, row.Method, row.Slug,
                isAdmin ? $"/admin/invoices/fee/{row.RequestId}" : $"/organizer/invoices/{row.RequestId}",
                !isAdmin && row.PaidAt is null && row.ReviewStatus == "AwaitingFees" && row.PublishAt > DateTime.UtcNow ? $"/organizer/payments/{row.RequestId}" : null, row.PaidAt is null ? row.PublishAt : null)));
            var payouts = await (from payout in database.OrganizerPayouts.AsNoTracking()
                join activity in database.Activities on payout.ActivityId equals activity.ActivityId
                join organizer in database.Organizers on activity.OrganizerId equals organizer.OrganizerId
                join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
                where payout.Status == "Paid" && (isAdmin || activity.OrganizerId == organizerId)
                select new { payout.PayoutId, payout.ActivityId, activity.Title, organizer.BusinessName, payout.AmountFils, payout.PaidAt, payout.TransferMethod, hobby.Slug }).ToListAsync(token);
            papers.AddRange(payouts.Select(row => new Paper($"HH-PAY-{row.PayoutId}", "Payout", row.Title, isAdmin ? row.BusinessName : "", row.AmountFils, row.PaidAt, row.TransferMethod, row.Slug,
                isAdmin ? $"/admin/invoices/payout/{row.ActivityId}" : $"/organizer/statements/{row.ActivityId}")));
        }
        return papers.OrderByDescending(paper => paper.PaidAt ?? DateTime.MaxValue).ToList();
    }

    private static HobiAnswer Private(string reply, List<HobiCard> cards) => new(reply, true, cards, [], IsPrivate: true);
}
