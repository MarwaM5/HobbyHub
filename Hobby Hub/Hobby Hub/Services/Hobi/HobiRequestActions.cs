using Hobby_Hub.Areas.Admin.ViewModels;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Site;
using Hobby_Hub.ViewModels.Hobi;
using Hobby_Hub.ViewModels.Site;
using Microsoft.EntityFrameworkCore;
using static Hobby_Hub.Services.Hobi.HobiReplies;
using static Hobby_Hub.Services.Hobi.HobiText;

namespace Hobby_Hub.Services.Hobi;

// The steps between the administrator and an organizer: details, offer, publishing, closing and the payment page.
// Each step calls the service of its button on the request page, so a step that is not possible there is not possible here.
public class HobiRequestActions(ApplicationDbContext database, WorkspaceActivityService activities, HobiRecordReader records, ActivityOfferService offers,
    ActivityPublicationService publication, ContactAnswerService answers, IHttpContextAccessor web)
{
    public async Task<HobiAnswer> DoAsync(HobiJob job)
    {
        if (job.Order.Action == "pay_organizer") return await OpenPayoutAsync(job);
        var rows = await activities.ReadAsync(null, job.Token);
        return job.Order.Action switch
        {
            "prepare_offer" => await StepAsync(job, rows, row => row.ReviewStatus is "Review" or "ChangesRequested", PrepareAsync),
            "send_offer" => await StepAsync(job, rows, row => row is { ReviewStatus: "AwaitingReply", OfferSent: false }, SendAsync),
            "publish_request" => await StepAsync(job, rows, row => row.ReviewStatus == "ReadyToPublish", PublishAsync),
            "close_request" => await StepAsync(job, rows, row => row is { HasMissedSession: true, Stage: not null }, CloseAsync),
            "edit_request" => await StepAsync(job, rows, row => row.ReviewStatus is "Review" or "ChangesRequested" or "AwaitingReply", EditAsync),
            _ => await StepAsync(job, rows, row => row.NeedsAdmin, DetailsAsync)
        };
    }

    // Finds the request that is named. The ones that wait for this step come first, because two requests can have the same title.
    private static async Task<HobiAnswer> StepAsync(HobiJob job, List<WorkspaceActivityRow> rows, Func<WorkspaceActivityRow, bool> waits, Func<HobiJob, WorkspaceActivityRow, Task<HobiAnswer>> stepAsync)
    {
        var isReading = job.Order.Action == "review_request";
        var ready = rows.Where(waits).ToList();
        var list = !IsNamed(job, ready) && IsNamed(job, rows) ? rows : ready;
        if (list.Count == 0) return Same(job.Say("Nothing is waiting for this step now.", "لا يوجد شيء ينتظر هذه الخطوة الآن."), Page(job.Role, "requests"));
        var (id, problem) = isReading ? Pick(job, Records(list), "class or event", "دورة أو فعالية", newestFirst: true) : PickWritten(job, Records(list), "class or event", "دورة أو فعالية", newestFirst: true);
        if (id is null) return problem!;
        var row = list.First(item => item.RequestId == id);
        // It is in another state, so he says where it stands and what comes next.
        return waits(row) || isReading ? await stepAsync(job, row)
            : Same(job.Say($"This step is not possible now. {Keep(row.Title)}: {HobiAccountService.Step(row, true, false)}.", $"هذه الخطوة غير ممكنة الآن. {Keep(row.Title)}: {HobiAccountService.Step(row, true, true)}."), Card(row, job)).Then(NextOrder(row, job));
    }

    // ---------- The steps ----------

    private async Task<HobiAnswer> DetailsAsync(HobiJob job, WorkspaceActivityRow row)
    {
        var record = (await records.ClassesAsync([row], null, job.Arabic, job.Token))[0];
        string[] wanted = row.IsLive ? ["state", "organizer", "date", "place", "price", "booked", "members_paid", "organizer_part", "payout"]
            : ["state", "organizer", "all_dates", "place", "level", "price", "capacity", "on_home_page", "fee_due", "fee_paid", "description"];
        var facts = wanted.Select(key => record.Facts.FirstOrDefault(fact => fact.Key == key)).OfType<HobiFact>()
            .Where(fact => fact is not { IsMoney: true, Number: 0, Key: "fee_due" or "fee_paid" } && !fact.OnlyIfAsked);
        var text = $"{Keep(row.Title)} ({Kind(row.Type, job.Arabic)})\n" + string.Join("\n", facts.Select(fact => $"{HobiDetails.Label(fact.Key, job.Arabic)}: {Keep(fact.Value)}"));
        return (Same(text, Card(row, job)) with { About = row.Title, Open = HobiOrderWords.IsOpen(job.Message) }).Then(NextOrder(row, job),
            job.Say($"Write to the organizer of {row.Title}", $"اكتب رسالة لمنظّم {row.Title}"));
    }

    private async Task<HobiAnswer> PrepareAsync(HobiJob job, WorkspaceActivityRow row)
    {
        var offerId = await LatestOfferIdAsync(row, job);
        if (await offers.PrepareAsync(row.RequestId, job.AccountId, new ActivityOfferForm { OfferId = offerId }, job.Token) is { } error) return Refused(job, error, Card(row, job));
        var fee = (await activities.ReadAsync(null, job.Token)).First(item => item.RequestId == row.RequestId).FeeFils;
        return Done(job.Order, job.Say($"The offer for {Keep(row.Title)} is ready. The publishing fee is {Money(fee, false)}, and the ticket costs {Keep(Price(row.PriceFils / 1000m, false))}. Its organizer sees it after you send it.",
            $"عرض {Keep(row.Title)} جاهز. رسوم النشر {Money(fee, true)}، وسعر التذكرة {Keep(Price(row.PriceFils / 1000m, true))}. يراه المنظّم بعد أن ترسله."), Card(row, job))
            .Then(job.Say($"Send the offer for {row.Title}", $"أرسل عرض {row.Title}"));
    }

    private async Task<HobiAnswer> SendAsync(HobiJob job, WorkspaceActivityRow row)
    {
        var offerId = await LatestOfferIdAsync(row, job);
        // An organizer with an account reads the offer on HobbyHub. Everybody else gets it by email.
        var hasAccount = await database.Activities.AnyAsync(activity => activity.ActivityId == row.ActivityId &&
            database.Organizers.Any(owner => owner.OrganizerId == activity.OrganizerId && owner.IdentityUserId != null), job.Token);
        var error = hasAccount ? await offers.SendToPortalAsync(row.RequestId, offerId, job.Token) : await offers.SendEmailAsync(row.RequestId, offerId, job.Token);
        if (error is not null) return Refused(job, error, error.StartsWith("Save HobbyHub") ? [Card(row, job), Page(job.Role, "prices")] : [Card(row, job)]);
        return Done(job.Order, hasAccount ? job.Say($"I sent the offer for {Keep(row.Title)}. {Keep(row.Organizer)} sees it on HobbyHub now.", $"أرسلت عرض {Keep(row.Title)}. يراه {Keep(row.Organizer)} الآن على HobbyHub.")
            : job.Say($"I sent the offer for {Keep(row.Title)} to {Keep(row.Organizer)} by email.", $"أرسلت عرض {Keep(row.Title)} إلى {Keep(row.Organizer)} بالبريد."), Card(row, job));
    }

    private async Task<HobiAnswer> PublishAsync(HobiJob job, WorkspaceActivityRow row)
    {
        if (await publication.ScheduleAsync(row.RequestId, await LatestOfferIdAsync(row, job), job.Token) is { } error) return Refused(job, error, Card(row, job));
        var from = await database.Activities.Where(activity => activity.ActivityId == row.ActivityId).Select(activity => activity.PublishAt).SingleAsync(job.Token);
        return Done(job.Order, job.Say($"I published {Keep(row.Title)}. Members can book it from {Keep(DayAndTime(from, false))}.", $"نشرت {Keep(row.Title)}. يستطيع الأعضاء حجزه من {Keep(DayAndTime(from, true))}."), Card(row, job));
    }

    // Only a request whose first session passed can be closed. The words after ":" go to the organizer.
    private async Task<HobiAnswer> CloseAsync(HobiJob job, WorkspaceActivityRow row)
    {
        var text = HobiActions.Quoted(job.Message) ?? "";
        if (text != "" && ContactAnswerService.CheckText(text) is not null) return Same(job.Say("Write between 5 and 2000 characters for the organizer.", "اكتب للمنظّم من 5 إلى 2000 حرف."), Card(row, job));
        if (await offers.CloseAsync(row.RequestId, await LatestOfferIdAsync(row, job), text, Guid.NewGuid(), job.Token) is { } error) return Refused(job, error, Card(row, job));
        if (web.HttpContext?.Request is { } request) await answers.EmailClosingAsync(row.RequestId, text, request);
        return Done(job.Order, job.Say($"I closed the request for {Keep(row.Title)}. {Keep(row.Organizer)} sees it on their page.", $"أغلقت طلب {Keep(row.Title)}. يرى {Keep(row.Organizer)} ذلك في صفحته."), Card(row, job));
    }

    // Changes one detail and keeps the rest. Then the request needs a new offer, as on its page.
    private async Task<HobiAnswer> EditAsync(HobiJob job, WorkspaceActivityRow row)
    {
        var activity = await database.Activities.AsNoTracking().SingleAsync(item => item.ActivityId == row.ActivityId, job.Token);
        var form = new ActivityProposalEditForm
        {
            OfferId = await LatestOfferIdAsync(row, job), Title = activity.Title, Description = activity.Description, PriceJod = activity.TicketPriceFils / 1000m, Capacity = activity.Capacity,
            PublishAt = WorkspaceText.ToAmman(activity.PublishAt), BookingClosesAt = WorkspaceText.ToAmman(activity.BookingClosesAt), IsHomepageFeatured = activity.IsHomepageFeatured
        };
        // A title such as "Free drawing for 20 people" says nothing about the price.
        var words = System.Text.RegularExpressions.Regex.Replace(job.Written, System.Text.RegularExpressions.Regex.Escape(row.Title), " ", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        var number = HobiOrderWords.NumberIn(words);
        string english, arabic;
        if (HobiActions.Has(words, @"\bdescription|وصف"))
        {
            if (HobiActions.Quoted(job.Message) is not { } description) return Ask(job, "What is the new description? Write it after “description:”.", "ما هو الوصف الجديد؟ اكتبه بعد «الوصف:».");
            if (description.Length is < 10 or > 3000) return Same(job.Say("A description has 10 to 3000 characters.", "الوصف من 10 إلى 3000 حرف."), Card(row, job));
            form.Description = description;
            (english, arabic) = ("the description is new", "تغيّر الوصف");
        }
        else if (HobiActions.Has(words, @"\bdates?\b|\btime\b|\bdays?\b|تاريخ|تواريخ|موعد|مواعيد"))
            return Open(job.Say("New dates are chosen on the page of the request. I’m opening it.", "المواعيد الجديدة تُختار من صفحة الطلب. سأفتحها لك."), Card(row, job));
        else if (HobiActions.Has(words, @"\bseats?\b|\bcapacity|\bplaces\b|\bpeople\b|مقاعد|مقعد|السعة"))
        {
            if (number is not { } seats) return Ask(job, "How many seats?", "كم مقعدًا؟");
            if (seats is < 1 or > 100_000 || seats != Math.Floor(seats)) return Same(job.Say("Write a whole number of seats, from 1.", "اكتب عدد مقاعد صحيحًا، من 1 فما فوق."), Card(row, job));
            form.Capacity = (int)seats;
            (english, arabic) = ($"it has {seats:0} seats", $"عدد المقاعد {seats:0}");
        }
        else if (HobiActions.Has(words, @"\bprice|\bcost|\bjod\b|\bfree\b|سعر|دينار|مجاني|مجّاني"))
        {
            var price = HobiActions.Has(words, @"\bfree\b|مجاني|مجّاني") ? 0 : number;
            if (price is not { } jod) return Ask(job, "What is the new price in JOD?", "ما هو السعر الجديد بالدينار؟");
            if (jod is < 0 or > 1_000_000 || decimal.Round(jod, 3) != jod) return Same(job.Say("Write a price such as 12 or 12.500 JOD.", "اكتب سعرًا مثل 12 أو 12.500 دينار."), Card(row, job));
            form.PriceJod = jod;
            (english, arabic) = ($"the ticket costs {Keep(Price(jod, false))}", $"سعر التذكرة {Keep(Price(jod, true))}");
        }
        else if (HobiActions.Has(words, @"\bhome ?page|front page|الرئيسية"))
        {
            form.IsHomepageFeatured = !HobiActions.Has(words, @"\bremove|\btake|\boff\b|\bnot\b|\bdon.?t\b|شيل|أزل|ازل|بدون|بلا");
            (english, arabic) = form.IsHomepageFeatured ? ("it will be on the home page", "سيظهر في الصفحة الرئيسية") : ("it will not be on the home page", "لن يظهر في الصفحة الرئيسية");
        }
        else if (HobiActions.Has(words, @"\btitle|\bname\b|\brename|اسم|إسم|عنوان|سم[يّ]"))
        {
            if ((HobiActions.Quoted(job.Message) ?? HobiOrderWords.NewValueIn(job.Message)) is not { } title) return Ask(job, "What is the new title? Write it after “title:”.", "ما هو العنوان الجديد؟ اكتبه بعد «العنوان:».");
            if (title.Length is < 3 or > 150) return Same(job.Say("A title has 3 to 150 characters.", "العنوان من 3 إلى 150 حرفًا."), Card(row, job));
            form.Title = title;
            (english, arabic) = ($"the title is {Keep(title)}", $"العنوان {Keep(title)}");
        }
        else return Same(job.Say($"What should I change in {Keep(row.Title)}? Write for example “change the price of {row.Title} to 20 JOD”. I can also change the seats, the title, the description and the home page.",
            $"ماذا أغيّر في {Keep(row.Title)}؟ اكتب مثلًا «غيّر سعر {row.Title} إلى 20 دينار». أستطيع أيضًا تغيير المقاعد والعنوان والوصف والظهور في الصفحة الرئيسية."), Card(row, job));

        if (await offers.EditAsync(row.RequestId, form, job.Token) is { } error) return Refused(job, error, Card(row, job));
        return Done(job.Order, job.Say($"Saved for {Keep(form.Title)}: {english}. The organizer needs a new offer now.", $"حفظت في {Keep(form.Title)}: {arabic}. يحتاج المنظّم الآن إلى عرض جديد."), Card(row with { Title = form.Title }, job))
            .Then(job.Say($"Prepare the offer for {form.Title}", $"جهّز عرض {form.Title}"));
    }

    // The payment itself stays on its page, where the administrator reads the account and the amount.
    private async Task<HobiAnswer> OpenPayoutAsync(HobiJob job)
    {
        var rows = (await activities.ReadAsync(null, job.Token)).ToDictionary(row => row.ActivityId);
        var due = (await records.ProceedsAsync(null, job.Token)).Values.Where(item => item is { Recorded: false, ActivityFinished: true, ShareFils: > 0 } && rows.ContainsKey(item.ActivityId)).ToList();
        if (due.Count == 0) return Open(job.Say("No organizer is waiting for money now. I’m opening the payments page.", "لا يوجد منظّم ينتظر مبلغًا الآن. سأفتح صفحة المدفوعات."), Page(job.Role, "payments"));
        var all = due.Select(item => new HobiRecord(item.Title, item.ActivityId.ToString(), [], OtherNames: rows[item.ActivityId].Organizer)).ToList();
        var found = HobiDetails.Named(all, job.Written, job.Request).Found;
        // Another class was named. Opening the payment of this one would be a mistake.
        if (found.Count == 0 && HobiActions.Has(job.Written, @"\b(for|of)\s+\w|(كلاس|دورة|فعالية|تدريب|تبع|عن)\S*\s+\S"))
            return Same(job.Say("No money is waiting for that one. These are waiting:", "لا يوجد مبلغ ينتظر الدفع لهذه. هذه هي المنتظرة:"), [.. due.Take(6).Select(PayCard)]);
        var chosen = found.Count == 0 ? due : due.Where(item => found.Any(record => record.Href == item.ActivityId.ToString())).ToList();
        return chosen.Count == 1
            ? Open(job.Say($"{Keep(rows[chosen[0].ActivityId].Organizer)} gets {Money(chosen[0].ShareFils, false)} for {Keep(chosen[0].Title)}. I’m opening the payment page, and you confirm it there.",
                $"يستحق {Keep(rows[chosen[0].ActivityId].Organizer)} مبلغ {Money(chosen[0].ShareFils, true)} عن {Keep(chosen[0].Title)}. سأفتح صفحة الدفع، وتؤكده أنت هناك."), PayCard(chosen[0]))
            : Same(job.Say($"{chosen.Count} payments are waiting. Press the one you want to pay:", $"يوجد {chosen.Count} دفعات بانتظارك. اضغط على التي تريد دفعها:"), [.. chosen.Take(8).Select(PayCard)]);

        HobiCard PayCard(Services.Payments.OrganizerProceeds item) => new(item.Title, Line(rows[item.ActivityId].Organizer, Money(item.ShareFils, job.Arabic)), $"/admin/payments/payout/{item.ActivityId}");
    }

    // ---------- Small helpers ----------

    // The order that comes next for this request. Null = it waits for somebody else, or it is finished.
    private static string? NextOrder(WorkspaceActivityRow row, HobiJob job) =>
        row.Stage is null || row.IsLive || row.IsFeePaid && row.IsExpired ? null
        : row.HasMissedSession ? job.Say($"Close the request for {row.Title}", $"أغلق طلب {row.Title}")
        : row.IsExpired ? job.Say($"Change the dates of {row.Title}", $"غيّر مواعيد {row.Title}")
        : row.ReviewStatus is "Review" or "ChangesRequested" ? job.Say($"Prepare the offer for {row.Title}", $"جهّز عرض {row.Title}")
        : row is { ReviewStatus: "AwaitingReply", OfferSent: false } ? job.Say($"Send the offer for {row.Title}", $"أرسل عرض {row.Title}")
        : row.ReviewStatus == "ReadyToPublish" ? job.Say($"Publish {row.Title}", $"انشر {row.Title}") : null;

    private static bool IsNamed(HobiJob job, List<WorkspaceActivityRow> rows) => HobiDetails.Named(Records(rows), job.WithoutText, job.Request).Found.Count > 0;

    private static List<HobiRecord> Records(List<WorkspaceActivityRow> rows) =>
        rows.Select(row => new HobiRecord($"{row.Title} ({row.Organizer})", row.RequestId.ToString(), [], row.Type, OtherNames: $"{row.Title}|{row.Organizer}")).ToList();

    private Task<int> LatestOfferIdAsync(WorkspaceActivityRow row, HobiJob job) =>
        database.ActivityOffers.Where(offer => offer.RequestId == row.RequestId).OrderByDescending(offer => offer.VersionNumber).Select(offer => offer.OfferId).FirstOrDefaultAsync(job.Token);

    public static HobiCard Card(WorkspaceActivityRow row, HobiJob job) => new(row.Title, row.Organizer, $"/admin/requests/{row.RequestId}", Kind: Kind(row.Type, job.Arabic));
}
