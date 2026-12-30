using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Communities;
using Hobby_Hub.Services.Payments;
using Hobby_Hub.Services.Site;
using Hobby_Hub.ViewModels.Accounts;
using Hobby_Hub.ViewModels.Hobi;
using Hobby_Hub.ViewModels.Site;
using Microsoft.EntityFrameworkCore;
using static Hobby_Hub.Services.Hobi.HobiText;

namespace Hobby_Hub.Services.Hobi;

// Answers about the account that is signed in. It only reads, through the same services as the pages, so the numbers are the same.
// The account comes from the login. The model chooses only a topic: it cannot name a person, and it never sees these answers.
public class HobiAccountService(ApplicationDbContext database, MemberOverviewService overview, CommunityService communities,
    WorkspaceActivityService activities, WorkspaceStatisticsService statistics, OrganizerSettlementService settlements,
    HobiRecordReader records, ActivityPreviewClock clock)
{
    private const int MostCards = 8;

    // Null = this topic does not belong to this role.
    public Task<HobiAnswer?> AnswerAsync(ClaimsPrincipal user, string role, string? topic, HobiRequest request, string message, bool arabic, CancellationToken token)
    {
        if (topic is null || !HobiTools.TopicsFor(role).ContainsKey(topic)) return Task.FromResult<HobiAnswer?>(null);
        request = HobiWords.Complete(request, message, workspace: role != AccountRoles.User);
        return role switch
        {
            AccountRoles.User => MemberAsync(user, topic, request, message, arabic, token),
            AccountRoles.Organizer => OrganizerAsync(user, topic, request, message, arabic, token),
            AccountRoles.Admin => AdminAsync(HobiWords.AdminTopic(message, topic), request, message, arabic, token),
            _ => Task.FromResult<HobiAnswer?>(null)
        };
    }

    // The classes that this member already booked, so a search can say so.
    public Task<List<int>> BookedActivityIdsAsync(ClaimsPrincipal user, CancellationToken token)
    {
        var accountId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return (from enrollment in database.Enrollments
            join profile in database.UserProfiles on enrollment.UserId equals profile.UserId
            where profile.IdentityUserId == accountId && enrollment.Status == "Confirmed"
            select enrollment.ActivityId).ToListAsync(token);
    }

    // The hobbies of this member: saved ones first, then the ones of their goals and bookings.
    public async Task<List<string>> HobbiesOfAsync(ClaimsPrincipal user, CancellationToken token)
    {
        var me = await overview.GetAsync(user, token);
        return me.Hobbies.Select(hobby => hobby.Slug).Concat(me.Goals.Select(goal => goal.HobbySlug)).Concat(me.Enrollments.Select(booking => booking.HobbySlug))
            .Where(slug => slug != "").Distinct().ToList();
    }

    // The community of one hobby. Null = this hobby has none.
    public async Task<HobiCard?> CommunityCardAsync(ClaimsPrincipal user, string hobby, CancellationToken token) =>
        (await communities.BrowseAsync(await communities.MemberIdAsync(user.FindFirstValue(ClaimTypes.NameIdentifier), token), token)).FirstOrDefault(community => community.HobbySlug == hobby) is { } one
            ? new HobiCard(one.Name, one.Members == 1 ? "1 member" : $"{one.Members} members", $"/Communities/Feed/{one.HobbySlug}", true) : null;

    // ---------- Member ----------

    private async Task<HobiAnswer?> MemberAsync(ClaimsPrincipal user, string topic, HobiRequest request, string message, bool arabic, CancellationToken token)
    {
        if (topic == "my_communities")
        {
            var memberId = await communities.MemberIdAsync(user.FindFirstValue(ClaimTypes.NameIdentifier), token);
            if (memberId is null) return null;
            var joined = (await communities.BrowseAsync(memberId, token)).Where(community => community.Joined).ToList();
            var communityDetails = HobiDetails.Answer(joined.Select(community => new HobiRecord(community.Name, $"/Communities/Feed/{community.HobbySlug}",
                    [Number("members", community.Members), new HobiFact("category", community.Category), new HobiFact("description", Short(community.Description))],
                    Hobby: community.HobbySlug, OtherNames: community.Hobby)).ToList(), request, message, ["members"],
                new HobiCard("Communities", "Join, read and write", "/Communities/Browse", true),
                Say(arabic, "You haven’t joined {name}. These are your communities:", "لم تنضم إلى {name}. هذه مجتمعاتك:"), arabic, clock.UtcNow);
            if (communityDetails is not null) return communityDetails;
            return joined.Count == 0
                ? Private(Say(arabic, "You haven’t joined a community yet.", "لم تنضم إلى أي مجتمع بعد."),
                    [new HobiCard("Communities", "Join, read and write", "/Communities/Browse", true)])
                : Private(Say(arabic, $"You joined {Count(joined.Count, "community", "communities")}{Names(joined.Select(community => community.Name), false)}.", $"المجتمعات التي انضممت إليها: {joined.Count}{Names(joined.Select(community => community.Name), true)}."),
                    WithAll(joined.Select(community => new HobiCard(community.Name,
                        community.Members == 1 ? "1 member" : $"{community.Members} members", $"/Communities/Feed/{community.HobbySlug}", true)),
                        joined.Count, new HobiCard("Communities", "Join, read and write", "/Communities/Browse", true)));
        }

        if (topic == "communities")
            return All((await communities.BrowseAsync(await communities.MemberIdAsync(user.FindFirstValue(ClaimTypes.NameIdentifier), token), token))
                    .Select(community => new HobiRecord(community.Name, $"/Communities/Feed/{community.HobbySlug}",
                        [Number("members", community.Members), new HobiFact("category", community.Category), new HobiFact("description", Short(community.Description))],
                        Hobby: community.HobbySlug, OtherNames: community.Hobby)).ToList(), request, message, ["members"],
                new HobiCard("Communities", "Join, read and write", "/Communities/Browse", true),
                Say(arabic, "Communities: ", "المجتمعات: "), Say(arabic, "I found no community called {name}.", "لم أجد مجتمعًا باسم {name}."), arabic);

        // "What are my next classes?" wants all of them.
        if (topic == "next_booking" && HobiWords.IsPlural(message)) topic = "bookings";
        var me = await overview.GetAsync(user, token);
        if (topic == "my_profile")
            return Profile(new HobiRecord(me.Name, "/Member/Profile", [new("email", me.Email), new("phone", HobiRecordReader.PhoneText(me.PhoneNumber, arabic))]),
                request, new HobiCard("My profile", "Your details and saved hobbies", "/Member/Profile", true), arabic);
        // The same order as My bookings: the nearest session first.
        var coming = me.Enrollments.Where(booking => !booking.IsCompleted)
            .OrderBy(booking => booking.NextStartsAt ?? DateTime.MaxValue).ToList();
        var past = me.Enrollments.Where(booking => booking.IsCompleted).OrderByDescending(booking => booking.EndsAt).ToList();
        var bookingsPage = new HobiCard("My bookings", "Your classes and receipts", "/Member/Profile#myEnrollments", true);
        var classesPage = new HobiCard("Classes & Events", "Everything you can book", "/Classes/Browse", true);

        if (await MemberDetailsAsync(user, me, topic, request, message, arabic, token) is { } details) return details;

        switch (topic)
        {
            case "next_booking":
                if (coming.Count == 0) goto case "bookings";
                var next = coming[0];
                var when = next.NextStartsAt is { } start ? Keep(DayAndTime(start, arabic)) : null;
                return Private(when is null
                    ? Say(arabic, "Your next booking has no date yet.", "حجزك القادم ليس له موعد بعد.")
                    : Say(arabic, $"Your next one is on {when}.", $"أقرب حجز لك: {when}."), [BookingCard(next, arabic)]);
            case "bookings":
                string Next(bool isArabic) => coming[0].NextStartsAt is not { } first ? "" : isArabic
                    ? $" الأقرب {Keep(coming[0].Title)}، {Keep(DateWithDistance(first, clock.UtcNow, true))}." : $" The nearest is {Keep(coming[0].Title)}, on {Keep(DateWithDistance(first, clock.UtcNow, false))}.";
                return coming.Count == 0
                    ? Private(Say(arabic, "You have no upcoming bookings.", "ليس لديك حجوزات قادمة."), [classesPage])
                    : Private(Say(arabic, $"You have {Count(coming.Count, "upcoming booking")}{Names(coming.Select(booking => booking.Title), false)}.{Next(false)}", $"حجوزاتك القادمة: {coming.Count}{Names(coming.Select(booking => booking.Title), true)}.{Next(true)}"),
                        WithAll(coming.Select(booking => BookingCard(booking, arabic)), coming.Count, bookingsPage));
            case "past_bookings":
                return past.Count == 0
                    ? Private(Say(arabic, "None of your bookings has ended yet.", "لم ينتهِ أي من حجوزاتك بعد."), [bookingsPage])
                    : Private(Say(arabic, $"{Count(past.Count, "booking")} ended{Names(past.Select(booking => booking.Title), false)}.", $"حجوزاتك المنتهية: {past.Count}{Names(past.Select(booking => booking.Title), true)}."),
                        WithAll(past.Select(booking => BookingCard(booking, arabic)), past.Count, bookingsPage));
            case "receipts":
                var paid = me.Enrollments.Where(booking => booking.PriceFils > 0).ToList();
                return paid.Count == 0
                    ? Private(Say(arabic, "You have no paid bookings.", "ليس لديك حجوزات مدفوعة."), [bookingsPage])
                    : Private(Say(arabic, $"You have {Count(paid.Count, "paid booking")}. The total is {Money(paid.Sum(booking => booking.PriceFils), false)}, in test mode.",
                            $"حجوزاتك المدفوعة: {paid.Count}. المجموع {Money(paid.Sum(booking => booking.PriceFils), true)}، في وضع الاختبار."),
                        WithAll(paid.Select(booking => new HobiCard(booking.Title,
                            Line(Say(arabic, "Receipt", "الإيصال"), Price(booking.PriceFils / 1000m, arabic), Day(booking.BookedAt, arabic)),
                            $"/Member/Receipt/{booking.EnrollmentId}", Kind: Kind(booking.Type, arabic))), paid.Count, bookingsPage));
            case "goals":
                var done = me.Goals.Count(goal => goal.StepCount > 0 && goal.CompletedStepCount == goal.StepCount);
                return me.Goals.Count == 0
                    ? Private(Say(arabic, "You have no goals yet. One small goal is enough to start.", "ليس لديك أهداف بعد. هدف صغير واحد يكفي للبداية."),
                        [new HobiCard("Add a goal", "Start with one small goal", "/Journey/NewGoal", true)])
                    : Private(Say(arabic, $"You have {Count(me.Goals.Count, "goal")}{Names(me.Goals.Select(goal => goal.Title), false)}. Completed: {done}.", $"أهدافك: {me.Goals.Count}{Names(me.Goals.Select(goal => goal.Title), true)}. المكتملة: {done}."),
                        WithAll(me.Goals.Select(goal => GoalCard(goal, arabic)), me.Goals.Count,
                            new HobiCard("My Journey", "Your goals and practice", "/Journey/MyJourney", true)));
            default:
                return me.Hobbies.Count == 0
                    ? Private(Say(arabic, "You haven’t saved a hobby yet. The quiz can help you find one.", "لم تحفظ أي هواية بعد. الاختبار يساعدك على إيجاد واحدة."),
                        [new HobiCard("Find your hobby", "A short quiz about you", "/Discovery/Flow", true)])
                    : Private(Say(arabic, $"You saved {Count(me.Hobbies.Count, "hobby", "hobbies")}{Names(me.Hobbies.Select(hobby => hobby.Name), false)}.", $"هواياتك المحفوظة: {me.Hobbies.Count}{Names(me.Hobbies.Select(hobby => hobby.Name), true)}."),
                        WithAll(me.Hobbies.Select(hobby => new HobiCard(hobby.Name, hobby.Category,
                            $"/Member/Hobby/{Uri.EscapeDataString(hobby.Slug)}", true)), me.Hobbies.Count,
                            new HobiCard("My profile", "Your details and saved hobbies", "/Member/Profile", true)));
        }
    }

    // A question about one booking, goal or hobby, or about some of them.
    private async Task<HobiAnswer?> MemberDetailsAsync(ClaimsPrincipal user, MemberOverviewViewModel me, string topic, HobiRequest request,
        string message, bool arabic, CancellationToken token)
    {
        if (topic == "goals")
        {
            if (await communities.MemberIdAsync(user.FindFirstValue(ClaimTypes.NameIdentifier), token) is not { } memberId) return null;
            return HobiDetails.Answer(await records.GoalsAsync(memberId, me.Goals, arabic, token), request, message, ["progress", "next_step", "practised"],
                new HobiCard("My Journey", "Your goals and practice", "/Journey/MyJourney", true),
                Say(arabic, "You have no goal called {name}. These are yours:", "ليس لديك هدف باسم {name}. هذه أهدافك:"), arabic, clock.UtcNow);
        }
        if (topic == "saved_hobbies")
            return HobiDetails.Answer(me.Hobbies.Select(hobby => new HobiRecord(hobby.Name, $"/Member/Hobby/{Uri.EscapeDataString(hobby.Slug)}",
                    [new HobiFact("category", hobby.Category), new HobiFact("saved_on", Day(hobby.SavedAt, arabic), hobby.SavedAt.Ticks)],
                    Hobby: hobby.Slug, When: hobby.SavedAt)).ToList(), request, message, ["category", "saved_on"],
                new HobiCard("My profile", "Your details and saved hobbies", "/Member/Profile", true),
                Say(arabic, "You haven’t saved {name}. These are your hobbies:", "لم تحفظ {name}. هذه هواياتك:"), arabic, clock.UtcNow);

        // "What did I pay this month?" looks at the day of the booking. "What do I have this week?" looks at the sessions.
        var byBookingDate = topic == "receipts" || request.Facts.Contains("booked_on") || request.Period is not null && request.Facts.Contains("you_paid");
        // A named booking is looked for in all of them, also when it ended.
        var bookings = await records.BookingsAsync(me.Enrollments, byBookingDate, arabic, token);
        if (HobiDetails.Named(bookings, message, request).Found.Count == 0 && request.State is null && request.Pick != "latest")
            bookings = topic switch
            {
                "past_bookings" => bookings.Where(record => record.State == "ended").ToList(),
                _ when byBookingDate && request.Period is not null => bookings,
                "receipts" => bookings.Where(record => record.Facts.Any(fact => fact is { Key: "you_paid", Number: > 0 })).ToList(),
                _ => bookings.Where(record => record.State == "upcoming").ToList()
            };
        // A hobby that only an old booking has: "When did I book tatreez?"
        if (request.Hobby is not null && bookings.All(record => record.Hobby != request.Hobby))
            bookings = await records.BookingsAsync(me.Enrollments, byBookingDate, arabic, token);
        // "Do I have anything tomorrow?" is about that day, not about the next booking.
        if (request.Period is not null && topic is "next_booking" or "bookings") request = request with { Pick = null };
        else if (topic == "next_booking" && request.Name is null && request.Earlier.Count == 0 && request.Hobby is null && request.Pick is null) request = request with { Pick = "next" };
        else if (request.Pick is null && !request.HasDetails && HobiDetails.Named(bookings, message, request).Found.Count == 0) return null;
        // The nearest one that did not end may have started already, so it is chosen here and not by its start.
        if (request.Pick == "next" && HobiDetails.Named(bookings, message, request).Found.Count == 0)
        {
            bookings = bookings.Where(record => record.State == "upcoming" && record.When is not null).OrderBy(record => record.When).Take(1).ToList();
            if (bookings.Count == 0) return null;
            request = new HobiRequest(null, request.Facts.Count > 0 ? request.Facts : ["date", "place"], "next", [], null, null, null);
        }
        return HobiDetails.Answer(bookings, request, message, byBookingDate ? ["you_paid", "booked_on", "state"] : ["date", "place", "organizer", "you_paid"],
            new HobiCard("My bookings", "Your classes and receipts", "/Member/Profile#myEnrollments", true),
            Say(arabic, "You have no booking called {name}. These are yours:", "ليس لديك حجز باسم {name}. هذه حجوزاتك:"), arabic, clock.UtcNow);
    }

    private static HobiCard BookingCard(MemberEnrollmentViewModel booking, bool arabic) => new(booking.Title,
        Line(booking.IsCompleted
                ? Say(arabic, $"Ended on {Day(booking.EndsAt!.Value, false)}", $"انتهى في {Day(booking.EndsAt!.Value, true)}")
                : booking.NextStartsAt is { } start ? DayAndTime(start, arabic) : Say(arabic, "Schedule to be confirmed", "الموعد يُحدَّد لاحقًا"),
            booking.Delivery == "Online" ? Say(arabic, "Online", "عن بُعد") : booking.VenueAddress,
            booking.PriceFils == 0 ? Price(0, arabic) : Say(arabic, "Paid ", "مدفوع: ") + Price(booking.PriceFils / 1000m, arabic)),
        $"/Classes/Details/{booking.ActivityId}", Kind: Kind(booking.Type, arabic));

    private static HobiCard GoalCard(MemberGoalViewModel goal, bool arabic) => new(goal.Title,
        Line(goal.StepCount == 0 ? Say(arabic, "No steps yet", "بلا خطوات بعد")
                : Say(arabic, $"{goal.CompletedStepCount} of {goal.StepCount} steps done", $"اكتملت {goal.CompletedStepCount} من {goal.StepCount} خطوات"),
            goal.NextStep is null ? null : Say(arabic, "Next: ", "التالية: ") + Keep(goal.NextStep)),
        $"/Journey/Goal/{goal.GoalId}");

    // ---------- Organizer ----------

    private async Task<HobiAnswer?> OrganizerAsync(ClaimsPrincipal user, string topic, HobiRequest request, string message, bool arabic, CancellationToken token)
    {
        var account = await OrganizerAsync(user, token);
        // Without this check, null would mean "every organizer" in the services below.
        if (account is null) return null;
        int? organizerId = account.OrganizerId;

        var classesPage = new HobiCard("My classes & events", "The state of every request", "/organizer/activities", true);
        if (topic == "my_profile")
            return Profile(new HobiRecord(account.BusinessName, "/organizer/profile",
                    [new("contact_person", account.ContactName ?? Say(arabic, "Not added", "غير مضاف")), new("email", account.Email), new("phone", HobiRecordReader.PhoneText(account.Phone, arabic))]),
                request, new HobiCard("Profile", "Your business and payout details", "/organizer/profile", true), arabic);
        if (topic == "messages")
            return Messages(await records.ConversationsAsync(account, arabic, token), request, message,
                new HobiCard("Messages", "Write to HobbyHub and read the answers", "/organizer/messages", true), arabic);

        var rows = await activities.ReadAsync(organizerId, token);
        // "How much did I earn?" gets the whole picture: the total, what arrived and what is on the way.
        if (topic == "my_money" && request.Facts.All(fact => fact is "your_part" or "payout") && !(request with { Facts = [] }).HasDetails && request.Earlier.Count == 0) request = request with { Facts = [] };
        if (await ClassDetailsAsync(rows, organizerId, topic, request, message, classesPage, arabic, token) is { } details) return details;

        if (topic == "my_money")
        {
            var earned = (await settlements.ReadOrganizerProceedsAsync(organizerId.Value, token)).Where(item => item.PaidBookings > 0).ToList();
            var paid = earned.Where(item => item.Recorded).Sum(item => item.ShareFils);
            var coming = earned.Where(item => !item.Recorded).Sum(item => item.ShareFils);
            var paymentsPage = new HobiCard("Payments", "Fees, sales and payouts", "/organizer/payments", true);
            return earned.Count == 0
                ? Private(Say(arabic, "Your earnings appear after the first paid booking.", "تظهر أرباحك بعد أول حجز مدفوع."), [paymentsPage])
                : Private(Say(arabic, $"Your total earnings are {Money(paid + coming, false)}. Paid to you: {Money(paid, false)}. On the way, after the last session: {Money(coming, false)}.",
                        $"مجموع أرباحك {Money(paid + coming, true)}. وصلك: {Money(paid, true)}. في الطريق بعد آخر جلسة: {Money(coming, true)}."),
                    WithAll(earned.Select(item => new HobiCard(item.Title, Line(
                        Say(arabic, $"Your part: {Money(item.ShareFils, false)}", $"حصتك: {Money(item.ShareFils, true)}"),
                        Say(arabic, Count(item.PaidBookings, "paid booking"), $"الحجوزات المدفوعة: {item.PaidBookings}"),
                        ShareState(item, arabic)), "/organizer/payments")), earned.Count, paymentsPage));
        }

        switch (topic)
        {
            case "waiting_for_me":
                var yours = rows.Where(row => row.NeedsOrganizer).OrderBy(row => row.OfferStartsAt).ToList();
                var working = rows.Count(row => row.NeedsAdmin);
                var also = working == 0 ? "" : Say(arabic, $" With HobbyHub: {working}.", $" وعند HobbyHub: {working}.");
                return yours.Count == 0
                    ? Private(Say(arabic, "Nothing is waiting for you right now.", "لا شيء بانتظارك الآن.") + also, [classesPage])
                    : Private(Say(arabic, $"Waiting for your answer: {yours.Count}{Names(yours.Select(row => row.Title), false)}. First: {Step(yours[0], false, false).ToLowerInvariant()} for {Keep(yours[0].Title)}.",
                            $"بانتظار ردّك: {yours.Count}{Names(yours.Select(row => row.Title), true)}. أولًا: {Step(yours[0], false, true)}، {Keep(yours[0].Title)}.") + also,
                        WithAll(yours.Select(row => new HobiCard(row.Title, Line(Step(row, false, arabic),
                                Say(arabic, $"before {DayAndTime(row.OfferStartsAt!.Value, false)}", $"قبل {DayAndTime(row.OfferStartsAt!.Value, true)}")),
                            row.Stage == 2 ? $"/organizer/payments/{row.RequestId}" : $"/organizer/activities/{row.RequestId}",
                            Kind: Kind(row.Type, arabic))), yours.Count, classesPage));
            case "my_bookings":
                var live = rows.Where(row => row.IsLive && !row.IsFinished).OrderByDescending(row => row.Booked).ToList();
                var weeks = (await statistics.ReadAsync(organizerId, token)).Weeks;
                return Private(Say(arabic,
                        $"In the last 8 weeks you got {Count(weeks.Bookings.Sum(), "booking")}. In the 8 weeks before: {weeks.EarlierBookings}. Open now: {live.Count}, with {live.Sum(row => row.Booked)} of {live.Sum(row => row.Capacity)} seats booked.",
                        $"حجوزاتك في آخر 8 أسابيع: {weeks.Bookings.Sum()}، وفي الأسابيع الثمانية قبلها: {weeks.EarlierBookings}. المنشور الآن: {live.Count}، والمقاعد المحجوزة {live.Sum(row => row.Booked)} من {live.Sum(row => row.Capacity)}."),
                    WithAll(live.Select(row => SeatsCard(row, "/organizer/activities/", arabic)), live.Count, classesPage));
            default:
                if (rows.Count == 0)
                    return Private(Say(arabic, "You haven’t sent a class or event yet.", "لم ترسل أي دورة أو فعالية بعد."),
                        [new HobiCard("Add a class or event", "Send it to HobbyHub for review", "/organizer/activities/new", true)]);
                // Every request is in exactly one of these groups, so the numbers add up to the total.
                var mine = rows.Count(row => row.NeedsOrganizer);
                var theirs = rows.Count(row => row.NeedsAdmin);
                var open = rows.Count(row => row.IsLive && !row.IsFinished);
                var ended = rows.Count(row => row.IsFinished);
                var stopped = rows.Count - mine - theirs - open - ended;
                // What needs the organizer first, then what is moving, and the closed ones last.
                var ordered = rows.OrderBy(row => row.NeedsOrganizer ? 0 : row.NeedsAdmin ? 1 : row.IsLive && !row.IsFinished ? 2 : row.IsFinished ? 3 : 4);
                return Private(Say(arabic,
                        $"You sent {rows.Count}. Waiting for you: {mine}. With HobbyHub: {theirs}. Open for booking: {open}. Ended: {ended}. Closed or declined: {stopped}.",
                        $"أرسلت {rows.Count}. بانتظارك: {mine}. عند HobbyHub: {theirs}. مفتوحة للحجز: {open}. انتهت: {ended}. مغلقة أو مرفوضة: {stopped}."),
                    WithAll(ordered.Select(row => new HobiCard(row.Title, Step(row, false, arabic), $"/organizer/activities/{row.RequestId}",
                        Kind: Kind(row.Type, arabic))), rows.Count, classesPage));
        }
    }

    private static string ShareState(OrganizerProceeds item, bool arabic) =>
        item.Recorded ? Say(arabic, "Paid to you", "وصلك") :
        item.ActivityFinished ? Say(arabic, "HobbyHub sends it next", "سيرسله HobbyHub") : Say(arabic, "After the last session", "بعد آخر جلسة");

    // ---------- Administrator ----------

    private async Task<HobiAnswer?> AdminAsync(string topic, HobiRequest request, string message, bool arabic, CancellationToken token)
    {
        var rows = await activities.ReadAsync(null, token);
        var live = rows.Where(row => row.IsLive && !row.IsFinished).ToList();
        var requestsPage = new HobiCard("Organizer requests", "Classes and events to review", "/admin/requests", true);
        var classesPage = new HobiCard("Classes & events", "Everything on the website", "/admin/activities", true);
        var paymentsPage = new HobiCard("Payments", "Fees, bookings and payouts", "/admin/payments", true);
        var peoplePage = new HobiCard("Members and organizers", "The accounts of HobbyHub", "/admin/users", true);
        // The same name may be in the other list: "the member Jabal Studio" is an organizer.
        if (topic is "members" or "organizers" && request.Name is not null)
        {
            var people = await records.MembersAsync(arabic, token);
            var isMember = HobiDetails.Named(people, message, request).Found.Count > 0;
            var isOrganizer = HobiDetails.Named(await records.OrganizersAsync(rows, arabic, token), message, request).Found.Count > 0;
            if (isMember != isOrganizer) topic = isMember ? "members" : "organizers";
        }
        switch (topic)
        {
            case "bookings":
                return All(await records.AllBookingsAsync(arabic, token), request, message, ["booked_class", "booking_date", "booking_price"], paymentsPage,
                    Say(arabic, "Bookings: ", "الحجوزات: "), Say(arabic, "I found no booking of {name}.", "لم أجد حجزًا باسم {name}."), arabic);
            case "messages":
                return Messages(await records.ContactMessagesAsync(arabic, token), request, message,
                    new HobiCard("Messages", "Read and answer", "/admin/messages", true), arabic);
            case "organizers":
                return All(await records.OrganizersAsync(rows, arabic, token), request, message, ["classes", "bookings", "organizer_part", "to_send"], peoplePage,
                    Say(arabic, "Organizers: ", "المنظّمون: "), Say(arabic, "I found no organizer called {name}.", "لم أجد منظّمًا باسم {name}."), arabic);
            case "members":
                return All(await records.MembersAsync(arabic, token), request, message, ["joined_on", "bookings", "members_paid"], peoplePage,
                    Say(arabic, "Members: ", "الأعضاء: "), Say(arabic, "I found no member called {name}.", "لم أجد عضوًا باسم {name}."), arabic);
            case "communities":
                return All(await records.AllCommunitiesAsync(arabic, token), request, message, ["members", "posts"],
                    new HobiCard("Communities", "Join, read and write", "/admin/communities", true),
                    Say(arabic, "Communities: ", "المجتمعات: "), Say(arabic, "I found no community called {name}.", "لم أجد مجتمعًا باسم {name}."), arabic);
        }
        // "How much did HobbyHub earn?" is the income from everything, not only the commission of some classes.
        if (topic == "money" && HobiWords.IsIncome(message) && !(request with { Facts = [] }).HasDetails && request.Earlier.Count == 0) request = request with { Facts = [] };
        // The most booked hobbies are a list of their own, not a comparison of classes.
        if (topic == "popular_hobbies") goto general;
        // "How much do we still send to Jabal Studio?" names an organizer or a member, whatever the topic is.
        if ((request.Name is not null || request.Earlier.Count > 0) && HobiDetails.Named(await records.ClassesAsync(rows, null, arabic, token), message, request).Found.Count == 0)
        {
            if (topic != "organizers" && HobiDetails.Named(await records.OrganizersAsync(rows, arabic, token), message, request).Found.Count > 0)
                return await AdminAsync("organizers", request, message, arabic, token);
            if (topic != "members" && HobiDetails.Named(await records.MembersAsync(arabic, token), message, request).Found.Count > 0)
                return await AdminAsync("members", request, message, arabic, token);
        }
        if (await ClassDetailsAsync(rows, null, topic, request, message, classesPage, arabic, token) is { } details) return details;

        general:
        switch (topic)
        {
            case "waiting_for_me":
                // The same total as "things need HobbyHub today" on the dashboard.
                var waiting = rows.Where(row => row.NeedsAdmin).OrderBy(row => row.SubmittedAt).ToList();
                var ready = (await settlements.ReadDashboardTotalsAsync(token)).Ready;
                var messages = await database.ContactMessages.CountAsync(message => message.Status == "New", token);
                if (waiting.Count + ready + messages == 0) return Private(Say(arabic, "Everything is up to date.", "لا شيء بانتظارك."), []);
                var jobs = new List<HobiCard>();
                if (ready > 0) jobs.Add(new HobiCard(Say(arabic, "Pay organizers", "ادفع للمنظّمين"),
                    Say(arabic, $"Ended and ready to pay: {ready}", $"انتهت وجاهزة للدفع: {ready}"), "/admin/payments"));
                if (messages > 0) jobs.Add(new HobiCard(Say(arabic, "Answer your messages", "أجب عن رسائلك"),
                    Say(arabic, $"New messages: {messages}", $"الرسائل الجديدة: {messages}"), "/admin/messages"));
                jobs.AddRange(WithAll(waiting.Select(row => new HobiCard(row.Title, Line(row.Organizer, Step(row, true, arabic)),
                    $"/admin/requests/{row.RequestId}", Kind: Kind(row.Type, arabic))), waiting.Count, requestsPage));
                return Private(Say(arabic, $"{waiting.Count + ready + messages} waiting: {Count(waiting.Count, "request")}, {Count(messages, "new message")} and {Count(ready, "payout")}.",
                    $"بانتظارك {waiting.Count + ready + messages}: طلبات ({waiting.Count})، رسائل جديدة ({messages})، دفعات للمنظّمين ({ready})."), jobs);
            case "money":
                var money = await settlements.ReadDashboardTotalsAsync(token);
                var period = (await statistics.ReadAsync(null, token)).Weeks;
                var income = period.CommissionFils.Sum() + period.HomepageFils.Sum() + period.ListingFils.Sum();
                return Private(Say(arabic,
                        $"HobbyHub earned {Money(income, false)} in the last 8 weeks, from its commission and the publishing fees. Members paid {Money(money.GrossFils, false)} in total for {Count(money.PaidBookings, "booking")}, and HobbyHub keeps {Money(money.CommissionFils, false)} of it. Sent to organizers: {Money(money.PaidToOrganizersFils, false)}. Still to send: {Money(money.OutstandingFils, false)}. The amounts include test payments.",
                        $"ربح HobbyHub في آخر 8 أسابيع {Money(income, true)}، من العمولة ورسوم النشر. دفع الأعضاء بالمجموع {Money(money.GrossFils, true)} (الحجوزات: {money.PaidBookings})، ويحتفظ HobbyHub منها بـ{Money(money.CommissionFils, true)}. أُرسل للمنظّمين: {Money(money.PaidToOrganizersFils, true)}. الباقي للإرسال: {Money(money.OutstandingFils, true)}. المبالغ تشمل دفعات الاختبار."),
                    [paymentsPage]);
            case "numbers":
                var numbers = await statistics.ReadAsync(null, token);
                var organizers = await database.Organizers.CountAsync(organizer => organizer.IsActive, token);
                return Private(Say(arabic,
                        $"Members: {numbers.Members}, {numbers.Weeks.NewMembers} of them new in the last 8 weeks. Active organizers: {organizers}. Published now: {live.Count}, with {live.Sum(row => row.Booked)} of {live.Sum(row => row.Capacity)} seats booked. Bookings in the last 8 weeks: {numbers.Weeks.Bookings.Sum()}.",
                        $"الأعضاء: {numbers.Members}، منهم {numbers.Weeks.NewMembers} جدد في آخر 8 أسابيع. المنظّمون النشطون: {organizers}. المنشور الآن: {live.Count}، والمقاعد المحجوزة {live.Sum(row => row.Booked)} من {live.Sum(row => row.Capacity)}. الحجوزات في آخر 8 أسابيع: {numbers.Weeks.Bookings.Sum()}."),
                    [new HobiCard("Dashboard", "Numbers and what needs you", "/admin/dashboard", true)]);
            case "popular_hobbies":
                var hobbies = (await statistics.ReadAsync(null, token)).Hobbies;
                return hobbies.Count == 0
                    ? Private(Say(arabic, "There are no bookings in the last 8 weeks.", "لا توجد حجوزات في آخر 8 أسابيع."), [])
                    : Private(Say(arabic, $"The most booked hobby in the last 8 weeks is {Keep(hobbies[0].Name)}, with {Count(hobbies[0].Bookings, "booking")}. After it: {List(hobbies.Skip(1).Take(3).Select(hobby => hobby.Name).ToList(), false)}.",
                            $"الهواية الأكثر حجزًا في آخر 8 أسابيع: {Keep(hobbies[0].Name)}، والحجوزات {hobbies[0].Bookings}. بعدها: {List(hobbies.Skip(1).Take(3).Select(hobby => hobby.Name).ToList(), true)}."),
                        hobbies.Select(hobby => new HobiCard(hobby.Name, Count(hobby.Bookings, "booking"), "/admin/dashboard", true)).ToList());
            default:
                var upcoming = live.Where(row => row.FirstSession > DateTime.UtcNow).OrderBy(row => row.FirstSession).ToList();
                return upcoming.Count == 0
                    ? Private(Say(arabic, "Nothing is coming up.", "لا شيء قادم الآن."), [classesPage])
                    : Private(Say(arabic, $"Published and not started yet: {upcoming.Count}.", $"المنشور الذي لم يبدأ بعد: {upcoming.Count}."),
                        WithAll(upcoming.Select(row => SeatsCard(row, "/admin/requests/", arabic)), upcoming.Count, classesPage));
        }
    }

    // ---------- Shared ----------

    // An organizer or the administrator who names a class of their own pages gets those details, not the public card.
    // Null = the question names none of them, so the search in the open classes answers.
    public async Task<HobiAnswer?> OwnClassAsync(ClaimsPrincipal user, string role, HobiRequest request, string message, bool arabic, CancellationToken token)
    {
        if (role == HobiTools.Visitor) return null;
        if (role == AccountRoles.User)
        {
            // "When did the hike end?" The public list has no old classes, but the member's bookings do.
            var asked = HobiWords.Complete(request, message, workspace: false);
            var me = await overview.GetAsync(user, token);
            if (HobiWords.IsAboutSpending(message)) return await MemberDetailsAsync(user, me, "receipts", asked with { Facts = ["you_paid"] }, message, arabic, token);
            // "What is the next step in Make my first bowl?" names a goal, not a class.
            var goals = me.Goals.Select(goal => new HobiRecord(goal.Title, "", [])).ToList();
            // A follow-up means the goal only when the last question or answer was about it.
            if (HobiDetails.Named(goals, message, request with { Earlier = request.Earlier.Take(2).ToList() }).Found.Count > 0) return await MemberDetailsAsync(user, me, "goals", asked, message, arabic, token);
            // "Who teaches drrowing?" The member booked it, so its details are here also when it is not open any more.
            if (HobiDetails.Named(await records.BookingsAsync(me.Enrollments, false, arabic, token), message, (string?)null) is { Asked: true, Found.Count: > 0 } && !asked.Facts.Any(fact => fact is "price" or "seats_left"))
                return await MemberDetailsAsync(user, me, "bookings", asked with { Pick = null, Kinds = [], State = null }, message, arabic, token);
            if (!HobiWords.IsAboutPast(message) || asked.Facts.Any(fact => fact is "price" or "seats_left")) return null;
            var bookings = await records.BookingsAsync(me.Enrollments, false, arabic, token);
            return HobiDetails.Named(bookings, message, request).Found.Count == 0 && bookings.All(record => record.Hobby != asked.Hobby) ? null
                : await MemberDetailsAsync(user, me, "past_bookings", asked, message, arabic, token);
        }
        int? organizerId = null;
        if (role == AccountRoles.Organizer && (organizerId = (await OrganizerAsync(user, token))?.OrganizerId) is null) return null;
        request = HobiWords.Complete(request, message, workspace: true);
        var rows = await activities.ReadAsync(organizerId, token);
        var isNamed = HobiDetails.Named(await records.ClassesAsync(rows, organizerId, arabic, token), message, request).Found.Count > 0;
        // "Which class has the most bookings?" and "how many events are open?" are about their own classes too.
        if (!isNamed && (!request.HasDetails || request.Hobby is not null && rows.All(row => row.HobbySlug != request.Hobby))) return null;
        return await ClassDetailsAsync(rows, organizerId, "classes", isNamed ? request with { Pick = null, Kinds = [], Hobby = null, State = null, Period = null } : request with { Name = null }, message,
            new HobiCard("Classes & events", "Everything on the website", "/admin/activities", true), arabic, token);
    }

    // The organizer comes from the login, never from the question.
    private Task<Organizer?> OrganizerAsync(ClaimsPrincipal user, CancellationToken token)
    {
        var accountId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return database.Organizers.AsNoTracking().SingleOrDefaultAsync(organizer =>
            organizer.IdentityUserId != null && organizer.IdentityUserId == accountId && organizer.IsActive, token);
    }

    // A question about one class, some classes, or the bookings of a period. organizerId = null is the administrator.
    private async Task<HobiAnswer?> ClassDetailsAsync(List<WorkspaceActivityRow> rows, int? organizerId, string topic, HobiRequest request,
        string message, HobiCard all, bool arabic, CancellationToken token)
    {
        var admin = organizerId is null;
        var part = admin ? "organizer_part" : "your_part";
        var classes = await records.ClassesAsync(rows, organizerId, arabic, token);
        var named = HobiDetails.Named(classes, message, request).Found;
        if ((topic is "money" or "my_money" or "numbers" || topic == "my_bookings" && HobiWords.IsAboutBookings(message)) && HobiPeriod.Find(request.Period, DateTime.UtcNow) is { } period)
            return await PeriodAsync(rows.Where(row => named.Count == 0 || named.Any(record => record.Href.EndsWith("/" + row.RequestId))).ToList(),
                named.Count == 0 ? null : string.Join(", ", named.Select(record => record.Title).Distinct()), admin, period, arabic, token);

        if (named.Count == 0)
        {
            // These two topics are a group of classes themselves, so a detail is looked for inside the group.
            if (topic == "waiting_for_me" && request.State is null) request = request with { State = request.HasDetails ? admin ? "with_hobbyhub" : "waiting_for_organizer" : null };
            if (topic == "upcoming" && request is { State: null, HasDetails: true }) request = request with { State = "open" };
        }
        string[] usual = topic switch
        {
            "my_money" or "money" => [part, "members_paid", "hobbyhub_part", "payout"],
            "my_bookings" or "numbers" => ["booked", "seats_left", "date", part],
            _ when admin => ["state", "organizer", "date", "booked", "members_paid"],
            _ => ["state", "date", "booked", part, "fee_due"]
        };
        // "How much did I earn in night cooking?" names no detail for the model, but the topic says which one is meant.
        if (named.Count > 0 && request.Facts.Count == 0 && topic is "my_money" or "money" or "my_bookings") request = request with { Facts = [.. usual] };
        var answer = HobiDetails.Answer(classes, request, message, usual, all,
            admin ? Say(arabic, "I found no class or event called {name}.", "لم أجد دورة أو فعالية باسم {name}.")
                : Say(arabic, "You have no class or event called {name}. These are yours:", "ليس لديك دورة أو فعالية باسم {name}. هذه دوراتك:"), arabic, DateTime.UtcNow);
        // The organizer's pages show numbers, never the names of members.
        return answer is null || admin || !HobiWords.IsWhoBooked(message) ? answer : answer with
        {
            Reply = answer.Reply + "\n" + Say(arabic, "I can show you how many booked, not who. HobbyHub keeps the names of members private.", "أستطيع أن أعرض لك العدد لا الأسماء، لأن HobbyHub يحافظ على خصوصية الأعضاء.")
        };
    }

    // Bookings made in one period, counted by the day of the booking, as in the charts of the dashboard.
    private async Task<HobiAnswer> PeriodAsync(List<WorkspaceActivityRow> rows, string? name, bool admin, HobiPeriod period, bool arabic, CancellationToken token)
    {
        var ids = rows.Select(row => row.ActivityId).ToList();
        var bookings = await database.Enrollments.AsNoTracking().Where(booking => booking.Status == "Confirmed" && ids.Contains(booking.ActivityId) &&
                (booking.ConfirmedAt ?? booking.CreatedAt) >= period.From && (booking.ConfirmedAt ?? booking.CreatedAt) < period.To)
            .Select(booking => new { booking.BookedPriceFils, booking.BookedCommissionPercent }).ToListAsync(token);
        var paid = bookings.Sum(booking => booking.BookedPriceFils);
        var kept = bookings.Sum(booking => OrganizerSettlementService.Commission(booking.BookedPriceFils, booking.BookedCommissionPercent));
        var lines = new List<string>
        {
            (name is null ? "" : Keep(name) + "\n") + Say(arabic, "Bookings made ", "الحجوزات التي تمّت ") + Keep(period.Name(arabic)),
            $"{HobiDetails.Label("bookings", arabic)}: {bookings.Count}",
            $"{HobiDetails.Label("members_paid", arabic)}: {Money(paid, arabic)}",
            $"{HobiDetails.Label("hobbyhub_part", arabic)}: {Money(kept, arabic)}",
            $"{HobiDetails.Label(admin ? "organizer_part" : "your_part", arabic)}: {Money(paid - kept, arabic)}"
        };
        if (admin && name is null)
        {
            var fees = await (from invoice in database.Invoices
                join payment in database.PaymentTransactions on invoice.InvoiceId equals payment.InvoiceId
                where invoice.Status == "Paid" && payment.Purpose == "PublicationPayment" && payment.Status == "Succeeded" &&
                    payment.ConfirmedAt >= period.From && payment.ConfirmedAt < period.To
                select invoice.ListingChargeFils + invoice.HomepageChargeFils).SumAsync(token);
            var joined = (await records.MembersAsync(arabic, token)).Count(member => member.When >= period.From && member.When < period.To);
            lines.Add($"{HobiDetails.Label("fee_paid", arabic)}: {Money(fees, arabic)}");
            lines.Add(Say(arabic, $"HobbyHub income: {Money(kept + fees, false)}", $"دخل HobbyHub: {Money(kept + fees, true)}"));
            lines.Add(Say(arabic, $"New members: {joined}", $"الأعضاء الجدد: {joined}"));
        }
        return Private(string.Join("\n", lines), [admin ? new HobiCard("Payments", "Fees, bookings and payouts", "/admin/payments", true)
            : new HobiCard("Payments", "Fees, sales and payouts", "/organizer/payments", true)]);
    }

    private static HobiAnswer Messages(List<HobiRecord> messages, HobiRequest request, string question, HobiCard page, bool arabic)
    {
        if (messages.Count == 0) return Private(Say(arabic, "There are no messages yet.", "لا توجد رسائل بعد."), [page]);
        string[] usual = ["message", "from", "message_date", "state"];
        // "Open the messages" is an order. Only a class can be open for booking.
        if (request.State is "open") request = request with { State = null };
        if (OneMessage(messages, request, question, page, arabic) is { } one) return one;
        // "Read me the new messages" wants their words.
        if (request.Facts.Count == 0 && request.HasDetails) request = request with { Facts = ["message"] };
        var details = HobiDetails.Answer(messages, request, question, usual, page,
            Say(arabic, "I found no message with {name}. These are the newest:", "لم أجد رسالة باسم {name}. هذه الأحدث:"), arabic, DateTime.UtcNow);
        if (details is not null) return details;
        var isNew = messages.Count(record => record.State == "new");
        return Private(Say(arabic, $"{(page.Href.StartsWith("/admin") ? "Messages" : "Messages with HobbyHub")}: {messages.Count}.", $"{(page.Href.StartsWith("/admin") ? "الرسائل" : "الرسائل مع HobbyHub")}: {messages.Count}.") +
            (page.Href.StartsWith("/admin") ? Say(arabic, $" New: {isNew}.", $" الجديدة: {isNew}.") : "") + Say(arabic, $" The newest, {Keep(messages[0].Title)}: ", $" الأحدث، {Keep(messages[0].Title)}: ") + Keep(messages[0].Facts.First(fact => fact.Key == "message").Value),
            HobiDetails.Cards(messages, usual, page, arabic));
    }

    // "Open the message from Rana" and "read the last message": all its words, and a button that answers it. Null = no single message is meant.
    private static HobiAnswer? OneMessage(List<HobiRecord> messages, HobiRequest request, string question, HobiCard page, bool arabic)
    {
        if (!HobiActions.Has(question, @"\b(read|open|show|see)\b|\bwhat did\b.*\b(say|write)\b|اقر|إقر|قرأ|افتح|ورجيني|أرني|ارني|اعرض|شو (حك|كت|بعت)")) return null;
        var isAdmin = page.Href.StartsWith("/admin");
        var fitting = messages.Where(record => request.State is null || record.State == request.State).ToList();
        // The organizer reads what HobbyHub wrote, unless the question is about the own messages.
        if (!isAdmin && request.State is null && !HobiActions.Has(question, @"\bi (wrote|sent)\b|كتبت|بعثت|بعتت")) fitting = fitting.Where(record => record.State == "from_hobbyhub").ToList();
        var named = HobiDetails.Named(fitting, question, request).Found;
        // "Rana" is enough for Rana Odeh when nobody else has this name.
        if (named.Count == 0 && isAdmin) named = fitting.Where(record => HobiDetails.IsWritten(record.Title.Split(' ')[0], question)).ToList();
        var isLast = request.Pick is "latest" || HobiActions.Has(question, @"\b(last|latest|newest)\b|آخر|اخر|أحدث|احدث");
        if (named.Count == 0 && !isLast || named.Count > 1 && !isLast && named.Select(record => record.Title).Distinct().Count() > 1) return null;
        if ((named.Count > 0 ? named : fitting).FirstOrDefault() is not { FullText: { } text } message) return null;
        var more = named.Count > 1 ? Say(arabic, $"\nThis is the newest of {named.Count}.", $"\nهذه الأحدث من {named.Count}.") : "";
        var title = $"{Keep(message.Title)}{(message.Label is null ? "" : " · " + Keep(message.Label))} · {Keep(message.Facts.First(fact => fact.Key == "message_date").Value)}";
        // The button names this one message, so the answer can’t go to another person.
        var reply = isAdmin ? Say(arabic, $"Reply to {message.Title} – {HobiReplies.Snippet(text)}", $"رد على {message.Title} – {HobiReplies.Snippet(text)}")
            : message.Title is "Contact page" or "صفحة التواصل" ? Say(arabic, "Reply to HobbyHub", "رد على HobbyHub") : Say(arabic, $"Reply to HobbyHub about {message.Title}", $"رد على HobbyHub عن {message.Title}");
        return Private($"{title}\n{Keep(text)}{more}", [page]) with { Questions = [reply], About = isAdmin ? $"{message.Title} – {HobiReplies.Snippet(text)}" : message.Title.Length <= 200 ? message.Title : null };
    }

    private static HobiAnswer All(List<HobiRecord> found, HobiRequest request, string message, string[] usual, HobiCard page, string title,
        string nothing, bool arabic) =>
        HobiDetails.Answer(found, request, message, usual, page, nothing, arabic, DateTime.UtcNow)
            ?? Private($"{title}{found.Count}.", HobiDetails.Cards(found, usual, page, arabic));

    // The person's own account. Everything on it, or only the detail that was asked.
    private static HobiAnswer? Profile(HobiRecord mine, HobiRequest request, HobiCard page, bool arabic)
    {
        var asked = mine.Facts.Where(fact => request.Facts.Contains(fact.Key)).ToList();
        var lines = (asked.Count > 0 ? asked : mine.Facts).Select(fact => $"\n{HobiDetails.Label(fact.Key, arabic)}: {Keep(fact.Value)}");
        return Private(Keep(mine.Title) + string.Concat(lines), [page]);
    }

    // A short list is said by name: ": A, B and C".
    private static string Names(IEnumerable<string> titles, bool arabic) => titles.ToList() is { Count: <= 5 } few ? ": " + List(few, arabic) : "";

    // Private answers stay between HobbyHub and the person: the chat remembers the topic only, so the model never receives them.
    private static HobiAnswer Private(string reply, List<HobiCard> cards) => new(reply, true, cards, [], IsPrivate: true);

    private static List<HobiCard> WithAll(IEnumerable<HobiCard> cards, int total, HobiCard all) =>
        total > MostCards ? [.. cards.Take(MostCards), all] : [.. cards];

    private static HobiCard SeatsCard(WorkspaceActivityRow row, string address, bool arabic) => new(row.Title,
        Line(row.FirstSession is { } start ? DayAndTime(start, arabic) : null,
            Say(arabic, $"{row.Booked} of {row.Capacity} seats booked", $"محجوز {row.Booked} من {row.Capacity} مقاعد")),
        address + row.RequestId, Kind: Kind(row.Type, arabic));

    // The words of the pages, with the same Arabic as shared/lang/ar-workspace.js.
    public static string Step(WorkspaceActivityRow row, bool admin, bool arabic)
    {
        var step = WorkspaceText.NextStep(row, admin);
        return arabic ? ArabicSteps.GetValueOrDefault(step, step) : step;
    }

    private static readonly Dictionary<string, string> ArabicSteps = new()
    {
        ["This request is closed"] = "هذا الطلب مغلق",
        ["The organizer declined the offer"] = "رفض المنظّم العرض",
        ["You declined the offer"] = "رفضت العرض",
        ["The last session has ended"] = "انتهت آخر جلسة",
        ["Open for booking"] = "مفتوح للحجز",
        ["The fee is paid but the dates passed"] = "الرسوم مدفوعة لكن المواعيد مرّت",
        ["The dates passed. HobbyHub will contact you"] = "مرّت المواعيد. سيتواصل HobbyHub معك",
        ["The dates passed. Close this request"] = "مرّت المواعيد. أغلق هذا الطلب",
        ["The dates passed before publishing"] = "مرّت المواعيد قبل النشر",
        ["The offer expired. Choose new dates"] = "انتهى العرض. اختر تواريخ جديدة",
        ["The offer expired. HobbyHub chooses new dates"] = "انتهى العرض. يختار HobbyHub تواريخ جديدة",
        ["Review and prepare an offer"] = "راجع الطلب وجهّز العرض",
        ["HobbyHub is checking the details"] = "HobbyHub يراجع التفاصيل",
        ["Change the offer"] = "عدّل العرض",
        ["HobbyHub is changing the offer"] = "HobbyHub يعدّل العرض",
        ["Send the offer"] = "أرسل العرض",
        ["HobbyHub is preparing your offer"] = "HobbyHub يجهّز عرضك",
        ["Waiting for the organizer’s reply"] = "بانتظار ردّ المنظّم",
        ["Reply to your offer"] = "ردّ على عرضك",
        ["Waiting for the publishing fee"] = "بانتظار رسوم النشر",
        ["Pay the publishing fee"] = "ادفع رسوم النشر",
        ["Publish it now"] = "انشره الآن",
        ["HobbyHub is getting it ready to publish"] = "HobbyHub يجهّزه للنشر"
    };
}
