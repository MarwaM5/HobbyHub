using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Journey;
using Hobby_Hub.Services.Payments;
using Hobby_Hub.Services.Site;
using Hobby_Hub.ViewModels.Accounts;
using Hobby_Hub.ViewModels.Site;
using Microsoft.EntityFrameworkCore;
using static Hobby_Hub.Services.Hobi.HobiText;

namespace Hobby_Hub.Services.Hobi;

// Reads the details behind the pages. It never changes anything.
// The caller decides whose data this is, from the login. organizerId = null means everyone, and only the administrator gets that.
public class HobiRecordReader(ApplicationDbContext database, OrganizerSettlementService settlements, JourneyService journey,
    OrganizerConversationService conversations, ActivityPreviewClock clock)
{
    private record PaidFee(int RequestId, long Fils, DateTime? PaidAt, string Method);

    // Every class and event of one organizer, or of the whole website.
    public async Task<List<HobiRecord>> ClassesAsync(List<WorkspaceActivityRow> rows, int? organizerId, bool arabic, CancellationToken token)
    {
        var admin = organizerId is null;
        var ids = rows.Select(row => row.ActivityId).ToList();
        var details = await database.Activities.AsNoTracking().Where(activity => ids.Contains(activity.ActivityId))
            .ToDictionaryAsync(activity => activity.ActivityId, token);
        var sessions = await SessionsAsync(ids, token);
        var proceeds = await ProceedsAsync(organizerId, token);
        var fees = (await (from payment in database.PaymentTransactions.AsNoTracking()
            join invoice in database.Invoices on payment.InvoiceId equals invoice.InvoiceId
            join offer in database.ActivityOffers on invoice.OfferId equals offer.OfferId
            join request in database.ActivityRequests on offer.RequestId equals request.RequestId
            where payment.Purpose == "PublicationPayment" && payment.Status == "Succeeded" && ids.Contains(request.ActivityId)
            select new PaidFee(request.RequestId, payment.AmountFils, payment.ConfirmedAt, payment.Method)).ToListAsync(token)).ToLookup(fee => fee.RequestId);

        return rows.Select(row =>
        {
            var activity = details[row.ActivityId];
            var money = proceeds.GetValueOrDefault(row.ActivityId);
            var part = admin ? "organizer_part" : "your_part";
            var dates = sessions[row.ActivityId].ToList();
            var paid = fees[row.RequestId].ToList();
            var due = row is { Stage: 2, IsExpired: false } ? row.FeeFils : 0;
            var facts = new List<HobiFact>
            {
                new("state", HobiAccountService.Step(row, admin, arabic)),
                // The organizer and admin pages use the real time.
                DateFact(dates, DateTime.UtcNow, arabic),
                new("all_dates", AllDates(dates, arabic), dates.Count),
                Place(activity.Delivery, activity.VenueAddress, arabic),
                new("level", Level(activity.Level, arabic)),
                new("price", Price(row.PriceFils / 1000m, arabic), row.PriceFils / 1000m, IsMoney: true),
                // Only a published class can be compared by its bookings, and only an open one has free seats.
                new("booked", Say(arabic, $"{row.Booked} of {row.Capacity}", $"{row.Booked} من {row.Capacity}"), row.IsLive ? row.Booked : null, Adds: true),
                Number("capacity", row.Capacity),
                row.IsLive && !row.IsFinished ? Number("seats_left", Math.Max(0, row.Capacity - row.Booked))
                    : new("seats_left", Say(arabic, "Not open for booking now", "غير مفتوحة للحجز الآن")),
                Amount("members_paid", money?.GrossFils ?? 0, arabic, money is null ? null : Say(arabic, Count(money.PaidBookings, "paid booking"), $"الحجوزات المدفوعة: {money.PaidBookings}")),
                Amount("hobbyhub_part", money?.CommissionFils ?? 0, arabic),
                new("commission_percent", $"{activity.CommissionPercent:0.##}%", activity.CommissionPercent),
                Amount(part, money?.ShareFils ?? 0, arabic),
                new("payout", Payout(money, admin, arabic)),
                Amount("fee_paid", paid.Sum(fee => fee.Fils), arabic, paid.Count == 0 ? null : $"{(paid[0].PaidAt is { } at ? Day(at, arabic) : "")} {paid[0].Method}".Trim()),
                Amount("fee_due", due, arabic, due == 0 ? null : Say(arabic, "before ", "قبل ") + DayAndTime(row.OfferStartsAt!.Value, arabic)),
                new("on_home_page", activity.IsHomepageFeatured ? Say(arabic, "Yes", "نعم") : Say(arabic, "No", "لا")),
                new("sent_on", Day(row.SubmittedAt, arabic), row.SubmittedAt.Ticks),
                About(activity.Description, arabic)
            };
            if (row.IsLive && activity.PublishedAt is { } published) facts.Add(new("published_on", Day(published, arabic), published.Ticks));
            if (row.IsLive) facts.Add(new("booking_closes", DayAndTime(activity.BookingClosesAt, arabic), activity.BookingClosesAt.Ticks));
            if (admin)
            {
                facts.Add(new("organizer", row.Organizer));
                facts.Add(Amount("paid_out", money is { Recorded: true } ? money.ShareFils : 0, arabic));
                facts.Add(Amount("to_send", money is { Recorded: false } ? money.ShareFils : 0, arabic));
            }
            return new HobiRecord(row.Title, (admin ? "/admin/requests/" : "/organizer/activities/") + row.RequestId, facts, row.Type, row.HobbySlug,
                row.IsFinished ? "ended" : row.IsLive ? "open" : row.NeedsOrganizer ? "waiting_for_organizer" : row.NeedsAdmin ? "with_hobbyhub" : "closed",
                Nearest(dates, DateTime.UtcNow), Label: Kind(row.Type, arabic));
        }).ToList();
    }

    public async Task<List<HobiRecord>> BookingsAsync(List<MemberEnrollmentViewModel> bookings, bool byBookingDate, bool arabic, CancellationToken token)
    {
        var ids = bookings.Select(booking => booking.ActivityId).ToList();
        var details = await (from activity in database.Activities.AsNoTracking()
            where ids.Contains(activity.ActivityId)
            select new
            {
                activity.ActivityId, activity.Level, activity.Description,
                Organizer = database.Organizers.Where(organizer => organizer.OrganizerId == activity.OrganizerId)
                    .Select(organizer => organizer.BusinessName).FirstOrDefault() ?? "HobbyHub"
            }).ToDictionaryAsync(row => row.ActivityId, token);
        var sessions = await SessionsAsync(ids, token);
        // The member pages use the clock of the website, so the answer names the same next session as the dashboard.
        var now = clock.UtcNow;
        return bookings.Select(booking =>
        {
            var dates = sessions[booking.ActivityId].ToList();
            return new HobiRecord(booking.Title,
                byBookingDate && booking.PriceFils > 0 ? $"/Member/Receipt/{booking.EnrollmentId}" : $"/Classes/Details/{booking.ActivityId}",
                [
                    new("state", booking.IsCompleted ? Say(arabic, "Ended", "انتهى") : Say(arabic, "Confirmed, and not finished yet", "مؤكّد ولم ينتهِ بعد")),
                    DateFact(dates, now, arabic), new("all_dates", AllDates(dates, arabic), dates.Count),
                    Place(booking.Delivery, booking.VenueAddress, arabic),
                    new("organizer", details[booking.ActivityId].Organizer), new("level", Level(details[booking.ActivityId].Level, arabic)),
                    new("you_paid", booking.PriceFils == 0 ? Price(0, arabic) : Money(booking.PriceFils, arabic), booking.PriceFils / 1000m, Adds: true, IsMoney: true), new("booked_on", Day(booking.BookedAt, arabic), booking.BookedAt.Ticks),
                    About(details[booking.ActivityId].Description, arabic)
                ], booking.Type, booking.HobbySlug, booking.IsCompleted ? "ended" : "upcoming",
                byBookingDate ? booking.BookedAt : Nearest(dates, now), Label: Kind(booking.Type, arabic));
        }).ToList();
    }

    public async Task<List<HobiRecord>> GoalsAsync(int memberId, List<MemberGoalViewModel> goals, bool arabic, CancellationToken token)
    {
        var records = new List<HobiRecord>();
        foreach (var goal in goals)
        {
            if (await journey.ReadAsync(memberId, goal.GoalId, token) is not { } details) continue;
            var steps = string.Concat(details.Milestones.Select(step => $"\n{(step.Done ? "✓" : "○")} {Keep(step.Text)}"));
            // Minutes are counted as whole minutes, as on the goal page.
            var minutes = details.Sessions.Sum(session => session.ElapsedSeconds) / 60;
            records.Add(new HobiRecord(goal.Title, $"/Journey/Goal/{goal.GoalId}",
            [
                new("progress", Say(arabic, $"{goal.CompletedStepCount} of {goal.StepCount}", $"{goal.CompletedStepCount} من {goal.StepCount}"),
                    goal.StepCount == 0 ? 0 : (decimal)goal.CompletedStepCount / goal.StepCount),
                new("next_step", goal.NextStep ?? (goal.StepCount == 0 ? Say(arabic, "No steps yet", "بلا خطوات بعد") : Say(arabic, "Every step is done", "اكتملت كل الخطوات"))),
                new("all_steps", steps.Length == 0 ? Say(arabic, "No steps yet", "بلا خطوات بعد") : steps, goal.StepCount),
                Number("practised", minutes), new("session_minutes", details.PlannedMinutes.ToString(), details.PlannedMinutes),
                new("description", Short(details.Description))
            ], Hobby: goal.HobbySlug, State: goal.StepCount > 0 && goal.CompletedStepCount == goal.StepCount ? "done" : "in_progress"));
        }
        return records;
    }

    // Every message between this organizer and HobbyHub, the newest first. The title is the subject.
    public async Task<List<HobiRecord>> ConversationsAsync(Organizer organizer, bool arabic, CancellationToken token) =>
        (await conversations.ReadAsync(organizer, token))
            .SelectMany(conversation => conversation.Lines.Where(line => line.Text != "").Select(line => new HobiRecord(
                conversation.Subject == "General" ? Say(arabic, "Contact page", "صفحة التواصل") : conversation.Subject, "/organizer/messages",
                [
                    new("message", Short(line.Text)), new("from", line.Update is null ? Say(arabic, "You", "أنت") : "HobbyHub"),
                    new("message_date", DayAndTime(line.At, arabic), line.At.Ticks)
                ], State: line.Update is null ? "from_me" : "from_hobbyhub", When: line.At) { FullText = line.Text }))
            .OrderByDescending(message => message.When).ToList();

    // The same list as the administrator's messages page: everything that is not archived, the newest first.
    public async Task<List<HobiRecord>> ContactMessagesAsync(bool arabic, CancellationToken token)
    {
        var messages = await database.ContactMessages.AsNoTracking().Where(message => message.Status != "Archived")
            .OrderByDescending(message => message.MessageId)
            .Select(message => new
            {
                message.SenderName, message.SubjectOrTopic, message.Body, message.SubmittedAt, message.Status,
                Answered = database.OrganizerUpdates.Any(update => update.ContactMessageId == message.MessageId)
            }).ToListAsync(token);
        return messages.Select(message => new HobiRecord(message.SenderName, "/admin/messages",
        [
            new("message", Short(message.Body)), new("message_date", DayAndTime(message.SubmittedAt, arabic), message.SubmittedAt.Ticks),
            new("state", message.Answered ? Say(arabic, "Answered", "تمّ الرد") : message.Status == "New" ? Say(arabic, "New", "جديدة") : Say(arabic, "Read", "مقروءة")),
            new("from", message.SenderName)
        ], State: message.Answered ? "answered" : message.Status == "New" ? "new" : "", When: message.SubmittedAt,
            OtherNames: message.SubjectOrTopic == "General" ? "" : message.SubjectOrTopic,
            Label: message.SubjectOrTopic == "General" ? null : message.SubjectOrTopic) { FullText = message.Body }).ToList();
    }

    // Administrator only: each organizer with the same sums as the payments page.
    public async Task<List<HobiRecord>> OrganizersAsync(List<WorkspaceActivityRow> rows, bool arabic, CancellationToken token)
    {
        var organizers = await database.Organizers.AsNoTracking().OrderBy(organizer => organizer.BusinessName).ToListAsync(token);
        var owners = await database.Activities.AsNoTracking().Where(activity => activity.OrganizerId != null)
            .ToDictionaryAsync(activity => activity.ActivityId, activity => activity.OrganizerId, token);
        var proceeds = await ProceedsAsync(null, token);
        return organizers.Select(organizer =>
        {
            var own = rows.Where(row => owners.GetValueOrDefault(row.ActivityId) == organizer.OrganizerId).ToList();
            var money = own.Select(row => proceeds.GetValueOrDefault(row.ActivityId)).OfType<OrganizerProceeds>().ToList();
            return new HobiRecord(organizer.BusinessName, "/admin/users?tab=organizers",
            [
                Number("classes", own.Count), Number("open_classes", own.Count(row => row.IsLive && !row.IsFinished)),
                Number("bookings", own.Sum(row => row.Booked)),
                Amount("members_paid", money.Sum(item => item.GrossFils), arabic), Amount("hobbyhub_part", money.Sum(item => item.CommissionFils), arabic),
                Amount("organizer_part", money.Sum(item => item.ShareFils), arabic),
                Amount("paid_out", money.Where(item => item.Recorded).Sum(item => item.ShareFils), arabic),
                Amount("to_send", money.Where(item => !item.Recorded).Sum(item => item.ShareFils), arabic),
                new("joined_on", Day(organizer.CreatedAt, arabic), organizer.CreatedAt.Ticks),
                new("email", organizer.Email), new("phone", PhoneText(organizer.Phone, arabic)),
                new("contact_person", string.IsNullOrWhiteSpace(organizer.ContactName) ? Say(arabic, "Not added", "غير مضاف") : organizer.ContactName),
                new("account_state", organizer.IsActive ? Say(arabic, "Active", "نشط") : Say(arabic, "Deactivated", "موقوف"))
            ], State: !organizer.IsActive ? "inactive" : own.Any(row => row.IsLive && !row.IsFinished) ? "open" : "active", When: organizer.CreatedAt);
        }).OrderByDescending(record => record.Facts[0].Number).ToList();
    }

    // Administrator only: the members, the newest first, with what the Members page shows. The model never receives it.
    public async Task<List<HobiRecord>> MembersAsync(bool arabic, CancellationToken token)
    {
        var members = await (from profile in database.UserProfiles.AsNoTracking()
            join membership in database.UserRoles on profile.IdentityUserId equals membership.UserId
            join role in database.Roles on membership.RoleId equals role.Id
            where role.Name == AccountRoles.User
            orderby profile.CreatedAt descending
            select new
            {
                profile.FullName, profile.CreatedAt, profile.IdentityUser.Email, profile.IdentityUser.PhoneNumber,
                Off = profile.IdentityUser.LockoutEnd == ApplicationUser.DisabledUntil,
                Pending = profile.IdentityUser.MustChangePassword || !profile.IdentityUser.EmailConfirmed,
                Bookings = database.Enrollments.Count(booking => booking.UserId == profile.UserId && booking.Status == "Confirmed"),
                Paid = database.Enrollments.Where(booking => booking.UserId == profile.UserId && booking.Status == "Confirmed").Sum(booking => booking.BookedPriceFils)
            }).ToListAsync(token);
        return members.Select(member => new HobiRecord(member.FullName, "/admin/users",
        [
            new("joined_on", Day(member.CreatedAt, arabic), member.CreatedAt.Ticks), Number("bookings", member.Bookings),
            Amount("members_paid", member.Paid, arabic), new("email", member.Email ?? ""), new("phone", PhoneText(member.PhoneNumber, arabic)),
            new("account_state", member.Off ? Say(arabic, "Deactivated", "موقوف") : member.Pending ? Say(arabic, "Not confirmed yet", "لم يُؤكَّد بعد") : Say(arabic, "Active", "نشط"))
        ], State: member.Off ? "inactive" : member.Pending ? "" : "active", When: member.CreatedAt)).ToList();
    }

    // Administrator only: who booked what, as on the payments page. The newest first.
    public async Task<List<HobiRecord>> AllBookingsAsync(bool arabic, CancellationToken token) =>
        (await (from booking in database.Enrollments.AsNoTracking()
            join activity in database.Activities on booking.ActivityId equals activity.ActivityId
            join member in database.UserProfiles on booking.UserId equals member.UserId
            where booking.Status == "Confirmed"
            orderby booking.EnrollmentId descending
            select new { member.FullName, activity.Title, Type = activity.ActivityType, booking.BookedPriceFils, At = booking.ConfirmedAt ?? booking.CreatedAt })
            .ToListAsync(token)).Select(booking => new HobiRecord(booking.FullName, "/admin/payments",
            [
                new("booked_class", booking.Title), new("booking_date", Day(booking.At, arabic), booking.At.Ticks),
                new("booking_price", booking.BookedPriceFils == 0 ? Price(0, arabic) : Money(booking.BookedPriceFils, arabic), booking.BookedPriceFils / 1000m, Adds: true, IsMoney: true)
            ], booking.Type, When: booking.At, OtherNames: booking.Title)).ToList();

    public static string PhoneText(string? phone, bool arabic) => string.IsNullOrWhiteSpace(phone) ? Say(arabic, "Not added", "غير مضاف") : phone;

    public async Task<List<HobiRecord>> AllCommunitiesAsync(bool arabic, CancellationToken token) =>
        (await database.Communities.AsNoTracking().OrderBy(community => community.Name).Select(community => new
        {
            community.Name, community.Hobby.Slug, Hobby = community.Hobby.Name, community.Status,
            Members = database.CommunityMemberships.Count(membership => membership.CommunityId == community.CommunityId),
            Posts = database.CommunityPosts.Count(post => post.CommunityId == community.CommunityId && post.Status == "Visible")
        }).ToListAsync(token)).Select(community => new HobiRecord(community.Name, "/admin/communities",
            [Number("members", community.Members), Number("posts", community.Posts),
                new("state", community.Status == "Active" ? Say(arabic, "Open", "مفتوح") : Say(arabic, "Hidden", "مخفي"))],
            Hobby: community.Slug, OtherNames: community.Hobby)).ToList();

    // What each class earned, with the numbers of the organizer's payments page.
    public async Task<Dictionary<int, OrganizerProceeds>> ProceedsAsync(int? organizerId, CancellationToken token)
    {
        List<int> owners = organizerId is { } one ? [one] : await database.Activities.Where(activity => activity.OrganizerId != null &&
            database.Enrollments.Any(booking => booking.ActivityId == activity.ActivityId && booking.Status == "Confirmed" && booking.BookedPriceFils > 0))
            .Select(activity => activity.OrganizerId!.Value).Distinct().ToListAsync(token);
        var found = new Dictionary<int, OrganizerProceeds>();
        foreach (var owner in owners)
            foreach (var item in await settlements.ReadOrganizerProceedsAsync(owner, token)) found[item.ActivityId] = item;
        return found;
    }

    private async Task<ILookup<int, ActivitySession>> SessionsAsync(List<int> ids, CancellationToken token) =>
        (await database.ActivitySessions.AsNoTracking().Where(session => ids.Contains(session.ActivityId))
            .OrderBy(session => session.StartsAt).ToListAsync(token)).ToLookup(session => session.ActivityId);

    // The open classes that have a session in these days, not only their next one.
    public async Task<HashSet<int>> WithSessionAsync(List<int> ids, HobiPeriod period, CancellationToken token) =>
        (await database.ActivitySessions.AsNoTracking().Where(session => ids.Contains(session.ActivityId) && session.StartsAt >= period.From && session.StartsAt < period.To)
            .Select(session => session.ActivityId).Distinct().ToListAsync(token)).ToHashSet();

    // The next session that has not ended. When all have ended, the last one.
    private static DateTime? Nearest(List<ActivitySession> sessions, DateTime now) =>
        (sessions.FirstOrDefault(session => session.EndsAt > now) ?? sessions.LastOrDefault())?.StartsAt;

    private static HobiFact DateFact(List<ActivitySession> sessions, DateTime now, bool arabic) =>
        sessions.Count == 0 ? new("date", Say(arabic, "To be confirmed", "يُحدَّد لاحقًا")) :
        sessions[^1].EndsAt <= now
            ? new("date", Say(arabic, $"None left. The last one was on {DayAndTime(sessions[^1].StartsAt, false)}", $"لا يوجد. كانت الأخيرة {DayAndTime(sessions[^1].StartsAt, true)}"))
            : new("date", DateWithDistance(Nearest(sessions, now)!.Value, now, arabic), Nearest(sessions, now)!.Value.Ticks);

    public static string AllDates(IEnumerable<ActivitySession> sessions, bool arabic) =>
        string.Concat(sessions.Take(10).Select(session => $"\n{Keep($"{DayAndTime(session.StartsAt, arabic)} – {Time(session.EndsAt, arabic)}")}"))
            is { Length: > 0 } text ? text : Say(arabic, "To be confirmed", "تُحدَّد لاحقًا");

    private static string Payout(OrganizerProceeds? money, bool admin, bool arabic) => money switch
    {
        null => Say(arabic, "No paid bookings yet", "لا حجوزات مدفوعة بعد"),
        { Recorded: true, PaidOn: { } day } => Say(arabic, $"{(admin ? "Sent" : "Paid to you")} on {day.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture)}",
            $"{(admin ? "أُرسل" : "وصلك")} في {day.Day}/{day.Month}/{day.Year}"),
        { Recorded: true } => admin ? Say(arabic, "Sent", "أُرسل") : Say(arabic, "Paid to you", "وصلك"),
        { ActivityFinished: true } => admin ? Say(arabic, "Ready to send", "جاهز للإرسال") : Say(arabic, "HobbyHub sends it next", "سيرسله HobbyHub"),
        _ => Say(arabic, "After the last session", "بعد آخر جلسة")
    };
}
