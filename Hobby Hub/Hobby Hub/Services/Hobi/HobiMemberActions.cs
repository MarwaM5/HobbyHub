using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.Services.Communities;
using Hobby_Hub.Services.Discovery;
using Hobby_Hub.Services.Journey;
using Hobby_Hub.Services.Site;
using Hobby_Hub.ViewModels.Catalog;
using Hobby_Hub.ViewModels.Communities;
using Hobby_Hub.ViewModels.Hobi;
using Hobby_Hub.ViewModels.Journey;
using Microsoft.EntityFrameworkCore;
using static Hobby_Hub.Services.Hobi.HobiText;

namespace Hobby_Hub.Services.Hobi;

// Does what the signed-in member asked for. Every action calls the same service as the button on the page, so the rules are the same.
// The account comes from the login. When it is not clear which goal, class or post is meant, he asks and changes nothing.
public class HobiMemberActions(ApplicationDbContext database, CommunityService communities, JourneyService journey,
    DiscoverySavedHobbies savedHobbies, FreeEnrollmentService freeEnrollment, PublishedActivityReadService activities,
    ContactMessageService contact, HobiHobbyNames hobbyNames)
{
    private const int MostChoices = 6;

    // Everything one action needs. Written = the message, and the messages before it when he asked something.
    private record Work(string AccountId, int MemberId, HobiOrder Order, HobiRequest Request, string Message, string Written,
        List<string> Earlier, List<CatalogCategoryViewModel> Categories, bool Arabic, CancellationToken Token)
    {
        public CatalogHobbyViewModel? Hobby => Categories.SelectMany(row => row.Hobbies).FirstOrDefault(item => item.Id == Order.Hobby);
        public string Say(string english, string arabic) => HobiText.Say(Arabic, english, arabic);
    }

    // Null = this is not something to do, so the caller shows the page instead.
    public async Task<HobiAnswer?> RunAsync(ClaimsPrincipal user, List<HobiOrder> orders, HobiRequest request, string message,
        List<HobiLine> history, List<CatalogCategoryViewModel> categories, bool arabic, CancellationToken token)
    {
        var accountId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (accountId is null || HobiTools.RoleOf(user) != AccountRoles.User) return null;
        var (written, isAnswer) = HobiActions.Written(message, history);
        orders = orders.Where(order => HobiActions.IsAskedFor(order.Action, message, written, isAnswer)).ToList();
        if (orders.Count == 0 || await communities.MemberIdAsync(accountId, token) is not { } memberId) return null;

        var answers = new List<HobiAnswer>();
        foreach (var order in WithNamedHobbies(orders, written, categories))
            answers.Add(await DoAsync(new Work(accountId, memberId, order, request, message, written,
                history.Where(line => line.FromMe).Select(line => line.Text!).Reverse().ToList(), categories, arabic, token)));
        return answers.Count == 1 ? answers[0] : new HobiAnswer(string.Join("\n", answers.Select(answer => answer.Reply).Distinct()),
            answers.Any(answer => answer.Understood), answers.SelectMany(answer => answer.Cards).DistinctBy(card => card.Href).ToList(),
            answers.SelectMany(answer => answer.Questions).Distinct().ToList(), IsPrivate: true, Changed: answers.Any(answer => answer.Changed),
            Remember: string.Join(" ", answers.Select(answer => answer.Remember)));
    }

    // The name of a hobby in the message counts more than what the model chose. "Join chess and pottery" is two orders.
    private List<HobiOrder> WithNamedHobbies(List<HobiOrder> orders, string written, List<CatalogCategoryViewModel> categories)
    {
        if (orders.Count > 1) return orders;
        var order = orders[0];
        var named = hobbyNames.FindAll(order.Text is null ? written : written.Replace(order.Text, " "), categories);
        // The model may guess a community from an earlier message. A post goes only to one that was named.
        if (named.Count == 0) return order.Action is "write_post" or "write_reply" or "react" or "remove_reaction" or "delete_post" or "delete_reply" ? [order with { Hobby = null }] : orders;
        if (order.Action is "save_hobby" or "unsave_hobby" or "join_community" or "leave_community")
            return named.Select(hobby => order with { Hobby = hobby }).ToList();
        return named.Contains(order.Hobby ?? "") ? orders : [order with { Hobby = named[0] }];
    }

    private Task<HobiAnswer> DoAsync(Work work) => work.Order.Action switch
    {
        "save_hobby" => SaveHobbyAsync(work, save: true),
        "unsave_hobby" => SaveHobbyAsync(work, save: false),
        "join_community" => MembershipAsync(work, join: true),
        "leave_community" => MembershipAsync(work, join: false),
        "write_post" => WriteAsync(work, isReply: false),
        "write_reply" => WriteAsync(work, isReply: true),
        "react" => ReactAsync(work, take: false),
        "remove_reaction" => ReactAsync(work, take: true),
        "delete_post" => DeleteAsync(work, isReply: false),
        "delete_reply" => DeleteAsync(work, isReply: true),
        "book_class" => BookAsync(work),
        "add_goal" => AddGoalAsync(work),
        "complete_step" or "reopen_step" or "rename_step" => ChangeStepAsync(work),
        "add_step" => AddStepsAsync(work),
        "add_note" => AddNoteAsync(work),
        "start_session" or "pause_session" or "resume_session" or "extend_session" or "end_session" => SessionAsync(work),
        "send_message" => SendMessageAsync(work),
        "change_name" or "change_phone" => ChangeProfileAsync(work),
        _ => ReadNotificationsAsync(work)
    };

    // ---------- Hobbies and communities ----------

    private async Task<HobiAnswer> SaveHobbyAsync(Work work, bool save)
    {
        var mine = await savedHobbies.GetSavedSlugsAsync(work.AccountId, work.Token);
        if (work.Hobby is not { } hobby) return Ask(work, "Which hobby?", "أي هواية؟", save ? [] : mine.Select(slug => HobbyName(work, slug)));
        var name = Keep(hobbyNames.NameIn(hobby.Name, work.Arabic));
        HobiCard[] cards = [new HobiCard("My profile", "Your details and saved hobbies", "/Member/Profile", true)];
        if (mine.Contains(hobby.Id) == save)
            return Same(save ? work.Say($"{name} is already in your saved hobbies.", $"{name} محفوظة عندك من قبل.")
                : work.Say($"{name} is not in your saved hobbies.", $"{name} ليست ضمن هواياتك المحفوظة."), cards);
        if (!await savedHobbies.SetSavedAsync(work.AccountId, hobby.Id, save, work.Token)) return Changed(work, "my_profile");
        return Done(work, save ? work.Say($"I saved {name} to your hobbies.", $"حفظت {name} في هواياتك.")
            : work.Say($"I removed {name} from your saved hobbies.", $"أزلت {name} من هواياتك المحفوظة."), cards);
    }

    private async Task<HobiAnswer> MembershipAsync(Work work, bool join)
    {
        var all = await communities.BrowseAsync(work.MemberId, work.Token);
        if (all.FirstOrDefault(item => item.HobbySlug == work.Order.Hobby) is not { } community)
            return Ask(work, "Which community?", "أي مجتمع؟", all.Where(item => item.Joined != join).Select(item => HobbyName(work, item.HobbySlug)));
        var name = Keep(hobbyNames.NameIn(community.Hobby, work.Arabic));
        if (community.Joined == join)
            return Same(join ? work.Say($"You are already in the {name} community.", $"أنت منضم إلى مجتمع {name} من قبل.")
                : work.Say($"You are not in the {name} community.", $"أنت لست منضمًا إلى مجتمع {name}."), [CommunityCard(community)]);
        if (!await communities.SetMembershipAsync(community.HobbySlug, work.MemberId, join, work.Token)) return Changed(work, "communities");
        return Done(work, join ? work.Say($"You joined the {name} community.", $"انضممت إلى مجتمع {name}.")
            : work.Say($"You left the {name} community.", $"غادرت مجتمع {name}."), CommunityCard(community));
    }

    private async Task<HobiAnswer> WriteAsync(Work work, bool isReply)
    {
        var (feed, problem) = await FeedAsync(work);
        if (feed is null) return problem!;
        DiscussionPost? post = null;
        if (isReply)
        {
            (post, problem) = PickPost(work, feed.Posts);
            if (post is null) return problem!;
        }

        var text = OwnText(work);
        var hobby = HobbyName(work, feed.Community.HobbySlug);
        if (text is null && work.Order.Text is { Length: > 0 and <= 300 } idea)
        {
            // He helped with the words, so the member sends them. A post is read by other people.
            var send = isReply ? work.Say($"Reply in the {hobby} community to “{Snippet(post!.Body)}”: {idea}", $"رد في مجتمع {hobby} على “{Snippet(post!.Body)}”: {idea}")
                : work.Say($"Post in the {hobby} community: {idea}", $"انشر في مجتمع {hobby}: {idea}");
            if (send.Length <= 500)
                return new HobiAnswer(work.Say("How about this? Press it to send it, or write your own words.", "ما رأيك بهذا؟ اضغط عليه لإرساله، أو اكتب كلماتك."),
                    true, [], [send], IsPrivate: true, Remember: "(He suggested words for a post. Nothing was sent.)");
        }
        if (text is null) return Ask(work, "What should I write?", "ماذا أكتب؟");
        if (text.Length > 500) return Same(work.Say("A post can have up to 500 characters.", "المنشور حتى 500 حرف."), [CommunityCard(feed.Community)]);
        if (await communities.WriteAsync(feed.Community.HobbySlug, work.MemberId, post?.Id, text, null, work.Token) != 204) return Changed(work, "communities");
        return Done(work, isReply ? work.Say("I sent your reply: ", "أرسلت ردك: ") + Keep(text)
            : work.Say($"I posted this in the {Keep(hobby)} community: ", $"نشرت هذا في مجتمع {Keep(hobby)}: ") + Keep(text), CommunityCard(feed.Community));
    }

    private async Task<HobiAnswer> ReactAsync(Work work, bool take)
    {
        var (feed, problem) = await FeedAsync(work);
        if (feed is null) return problem!;
        var kind = take ? null : ReactionKinds.All.FirstOrDefault(item => item == work.Order.Reaction) ?? "Love";
        int status;
        if (HobiActions.Has(work.Written, @"\breply\b|\bcomment\b|(^| )(ال)?(رد|تعليق)( |$)"))
        {
            var (reply, unclear) = PickReply(work, feed.Posts, _ => true);
            if (reply is not { } found) return unclear!;
            status = await communities.ReactToReplyAsync(feed.Community.HobbySlug, work.MemberId, found.Post.Id, found.Reply.Id, kind, work.Token);
        }
        else
        {
            var (post, unclear) = PickPost(work, take ? feed.Posts.Where(item => item.MyReaction is not null).ToList() : feed.Posts);
            if (post is null) return unclear!;
            status = await communities.ReactToPostAsync(feed.Community.HobbySlug, work.MemberId, post.Id, kind, work.Token);
        }
        if (status != 204) return Changed(work, "communities");
        return Done(work, take ? work.Say("I took your reaction back.", "أزلت تفاعلك.") : work.Say("Your reaction is there.", "أضفت تفاعلك."), CommunityCard(feed.Community));
    }

    private async Task<HobiAnswer> DeleteAsync(Work work, bool isReply)
    {
        var (feed, problem) = await FeedAsync(work);
        if (feed is null) return problem!;
        // Only the member's own posts and replies are in the list. RemoveAsync checks it again.
        int postId; int? replyId = null; string body;
        if (isReply)
        {
            var (reply, unclear) = PickReply(work, feed.Posts, item => item.IsMine);
            if (reply is not { } found) return unclear!;
            (postId, replyId, body) = (found.Post.Id, found.Reply.Id, found.Reply.Body);
        }
        else
        {
            var (post, unclear) = PickPost(work, feed.Posts.Where(item => item.IsMine).ToList());
            if (post is null) return unclear!;
            (postId, body) = (post.Id, post.Body);
        }
        if (await communities.RemoveAsync(feed.Community.HobbySlug, work.MemberId, postId, replyId, work.Token) != 204) return Changed(work, "communities");
        return Done(work, work.Say("I deleted it: ", "حذفته: ") + Keep(Snippet(body)), CommunityCard(feed.Community));
    }

    // The community that is meant, with its posts. Only its members can read it.
    private async Task<(CommunityFeed? Feed, HobiAnswer? Problem)> FeedAsync(Work work)
    {
        var all = await communities.BrowseAsync(work.MemberId, work.Token);
        var joined = all.Where(item => item.Joined).ToList();
        var community = all.FirstOrDefault(item => item.HobbySlug == work.Order.Hobby) ?? (joined.Count == 1 ? joined[0] : null);
        // "Delete my last post" goes on with the community they talked about before.
        community ??= work.Earlier.Select(line => hobbyNames.Find(line, work.Categories)).Where(slug => slug is not null)
            .Select(slug => joined.FirstOrDefault(item => item.HobbySlug == slug)).FirstOrDefault(item => item is not null);
        if (community is null) return (null, Ask(work, "In which community?", "في أي مجتمع؟", joined.Select(item => HobbyName(work, item.HobbySlug))));
        if (community.Joined && await communities.ReadAsync(community.HobbySlug, work.MemberId, work.Token) is { } feed) return (feed, null);
        var name = HobbyName(work, community.HobbySlug);
        return (null, new HobiAnswer(work.Say($"You are not in the {Keep(name)} community yet. Join it first.", $"أنت لست في مجتمع {Keep(name)} بعد. انضم إليه أولًا."),
            true, [CommunityCard(community)], [work.Say($"Join the {name} community", $"انضم إلى مجتمع {name}")], IsPrivate: true, Remember: "(Nothing was sent. They have to join first.)"));
    }

    private static (DiscussionPost? Post, HobiAnswer? Problem) PickPost(Work work, List<DiscussionPost> posts)
    {
        var (found, problem) = PickWritten(work, posts.Select(post => (post.Id, post.Author, post.Body)).ToList(), "post", "منشور");
        return (posts.FirstOrDefault(post => post.Id == found), problem);
    }

    private static ((DiscussionPost Post, DiscussionReply Reply)? Reply, HobiAnswer? Problem) PickReply(Work work, List<DiscussionPost> posts, Func<DiscussionReply, bool> allowed)
    {
        var replies = posts.SelectMany(post => post.Replies.Where(allowed).Select(reply => (Post: post, Reply: reply)))
            .OrderByDescending(item => item.Reply.CreatedAt).ThenByDescending(item => item.Reply.Id).ToList();
        var (found, problem) = PickWritten(work, replies.Select(item => (item.Reply.Id, item.Reply.Author, item.Reply.Body)).ToList(), "reply", "رد");
        return (found is null ? null : replies.First(item => item.Reply.Id == found), problem);
    }

    // Finds one post by its writer or its words. The newest is first in the list.
    private static (int? Id, HobiAnswer? Problem) PickWritten(Work work, List<(int Id, string Author, string Body)> items, string english, string arabic)
    {
        if (items.Count == 0) return (null, Same(work.Say($"I found no {english} there that fits.", $"لم أجد هناك أي {arabic} مناسب."), []));
        // The words of a new reply are not the name of a post.
        var search = OwnText(work) is { } text ? work.Written.Replace(text, " ") : work.Written;
        var records = items.Select(item => new HobiRecord(Snippet(item.Body), item.Id.ToString(), [], OtherNames: $"{item.Author}|{item.Author.Split(' ')[0]}")).ToList();
        var (found, asked) = HobiDetails.Named(records, search, work.Request.Name);
        var newest = HobiActions.Has(search, @"\b(last|latest|newest|recent)\b|آخر|اخر|أحدث|احدث|الأخير|الاخير");
        if (found.Count == 0 && (newest || !asked)) found = records;
        if (found.Count == 1 || found.Count > 1 && (newest || found.All(item => item.Title == found[0].Title))) return (int.Parse(found[0].Href), null);
        return (null, Ask(work, $"Which {english}?", $"أي {arabic}؟", (found.Count == 0 ? records : found).Select(item => item.Title)));
    }

    // ---------- Classes ----------

    private async Task<HobiAnswer> BookAsync(Work work)
    {
        var open = await activities.GetBrowseAsync(true, work.Token);
        var records = open.Select(card => new HobiRecord(card.Title, card.Id.ToString(), [], card.Type, card.HobbyId)).ToList();
        var (found, asked) = HobiDetails.Named(records, work.Written, work.Request);
        if (found.Count == 0 && !asked && work.Order.Hobby is { } hobby)
            found = records.Where(record => record.Hobby == hobby && (work.Request.Kinds.Count == 0 || work.Request.Kinds.Contains(record.Type))).ToList();
        if (found.Count != 1)
        {
            if (found.Count == 0 && (asked || work.Order.Hobby is not null))
                return Same(work.Say("I can’t find that among what is open right now.", "لم أجد ذلك ضمن المتاح الآن."), [Page("classes")]);
            var booked = await database.Enrollments.Where(row => row.UserId == work.MemberId && row.Status == "Confirmed").Select(row => row.ActivityId).ToListAsync(work.Token);
            var free = open.Where(card => card.Seats > 0 && !booked.Contains(card.Id)).Select(card => card.Title).ToList();
            return Ask(work, "Which one should I book?", "أيها أحجز لك؟", (found.Count > 0 ? found : records).Select(record => record.Title).Where(free.Contains));
        }

        var activity = open.First(card => card.Id == int.Parse(found[0].Href));
        var details = new HobiCard(activity.Title, Line(activity.Organizer, Price(activity.PriceJod, work.Arabic),
            activity.NextStartsAt is { } start ? DayAndTime(start, work.Arabic) : null), $"/Classes/Details/{activity.Id}", Kind: Kind(activity.Type, work.Arabic));
        var title = Keep(activity.Title);
        if (await database.Enrollments.AnyAsync(row => row.ActivityId == activity.Id && row.UserId == work.MemberId && row.Status == "Confirmed", work.Token))
            return Same(work.Say($"You already booked {title}.", $"{title} محجوز لك من قبل."), [details, Page("my_bookings")]);

        // Money never moves in the chat. He opens the payment page, and the member pays there.
        if (activity.PriceJod > 0 && activity.Seats > 0)
            return Same(work.Say($"{title} costs {Price(activity.PriceJod, false)}. Pay on its page and your place is booked.",
                $"سعر {title} هو {Price(activity.PriceJod, true)}. ادفع في صفحته ويصبح مقعدك محجوزًا."), [details with { Href = $"/Classes/Checkout/{activity.Id}" }]);

        return await freeEnrollment.EnrollAsync(activity.Id, work.AccountId, work.Token) switch
        {
            FreeEnrollmentResult.Confirmed => Done(work, work.Say($"Your place in {title} is booked.", $"حجزت لك مقعدًا في {title}."), details, Page("my_bookings")),
            FreeEnrollmentResult.SoldOut => Same(work.Say($"{title} is full.", $"{title} مكتمل العدد."), [details, Page("classes")]),
            FreeEnrollmentResult.PaymentPending => Same(work.Say($"A payment for {title} is not finished yet.", $"دفعة {title} لم تكتمل بعد."), [details]),
            _ => Same(work.Say($"Booking is closed for {title}.", $"الحجز مغلق في {title}."), [details])
        };
    }

    // ---------- Goals and practice ----------

    private async Task<HobiAnswer> AddGoalAsync(Work work)
    {
        if (work.Hobby is not { } hobby) return Ask(work, "For which hobby on HobbyHub?", "لأي هواية من هوايات HobbyHub؟", (await savedHobbies.GetSavedSlugsAsync(work.AccountId, work.Token)).Select(slug => HobbyName(work, slug)));
        if ((work.Order.Text is { Length: > 0 } written ? written : HobiActions.GoalIn(work.Message)) is not { } title) return Ask(work, "What is the goal?", "ما هو الهدف؟");
        title = title.Length > 100 ? title[..100].Trim() : title;
        var existing = (await journey.ListAsync(work.MemberId, work.Token)).FirstOrDefault(goal => goal.Hobby == hobby.Name && HobiDetails.Plain(goal.Title) == HobiDetails.Plain(title));
        if (existing is not null) return Same(work.Say("You already have this goal.", "هذا الهدف موجود عندك من قبل."), [GoalCard(existing.Id, existing.Title, hobby.Name)]);

        var steps = Steps(work.Order.Steps, 100);
        if (steps.Count == 0) return Ask(work, "What is the first step?", "ما هي أول خطوة؟");
        var form = new CreateJourneyGoal(hobby.Id, title, work.Order.Minutes ?? 30, steps);
        if (form.PlannedMinutes is < 5 or > 480) return Same(work.Say("A session can be 5 to 480 minutes.", "مدة الجلسة من 5 إلى 480 دقيقة."), [Page("new_goal")]);
        if (JourneyService.ValidateGoal(form) is not null || await journey.CreateAsync(work.MemberId, form, work.Token) is not { } id) return Changed(work, "new_goal");
        return Done(work, work.Say($"I added your goal: {Keep(title)}. Its steps:", $"أضفت هدفك: {Keep(title)}. خطواته:") + "\n" +
            string.Join("\n", steps.Select((step, place) => $"{place + 1}. {Keep(step!)}")), GoalCard(id, title, hobby.Name));
    }

    private async Task<HobiAnswer> AddStepsAsync(Work work)
    {
        var (goal, problem) = await PickGoalAsync(work);
        if (goal is null) return problem!;
        var steps = Steps(work.Order.Steps.Count > 0 ? work.Order.Steps : work.Order.Text is { } text ? [text] : [], 250);
        if (steps.Count == 0) return Ask(work, "What is the new step?", "ما هي الخطوة الجديدة؟");
        if (goal.Milestones.Count + steps.Count > JourneyService.MaxMilestones)
            return Same(work.Say($"A goal can have up to {JourneyService.MaxMilestones} steps.", $"الهدف حتى {JourneyService.MaxMilestones} خطوة."), [GoalCard(goal)]);
        var result = await journey.UpdatePlanAsync(work.MemberId, goal.Id, new JourneyPlanInput(goal.Milestones.Count, steps.Select(step => new JourneyPlanStep(null, step)).ToList()), work.Token);
        return result.Milestones is null ? Changed(work, "my_journey")
            : Done(work, work.Say($"I added to {Keep(goal.Title)}: ", $"أضفت إلى {Keep(goal.Title)}: ") + string.Join(work.Say(", ", "، "), steps.Select(step => Keep(step!))), GoalCard(goal));
    }

    private async Task<HobiAnswer> ChangeStepAsync(Work work)
    {
        var (goal, problem) = await PickGoalAsync(work);
        if (goal is null) return problem!;
        var action = work.Order.Action;
        // A finished step keeps its words, as on the page. So only open steps can be renamed or completed.
        var steps = goal.Milestones.Where(step => step.Done == (action == "reopen_step")).ToList();
        if (steps.Count == 0)
            return Same(action == "reopen_step" ? work.Say("No step of this goal is done yet.", "لا توجد خطوة مكتملة في هذا الهدف بعد.") : work.Say("Every step of this goal is done.", "كل خطوات هذا الهدف مكتملة."), [GoalCard(goal)]);

        if (action == "complete_step" && HobiActions.Has(work.Written, @"\b(all|every)\b.{0,12}steps?|whole goal|entire goal|كل (ال)?خطوات|كل خطواته|الهدف (كله|كامل)"))
        {
            foreach (var step in steps) await journey.SetCompletedAsync(work.MemberId, goal.Id, step.Id, true, work.Token);
            return Done(work, work.Say($"Every step of {Keep(goal.Title)} is done. Well done!", $"اكتملت كل خطوات {Keep(goal.Title)}. أحسنت!"), GoalCard(goal));
        }

        var (picked, unclear) = PickStep(work, goal, steps);
        if (picked is null) return unclear!;
        if (action == "rename_step")
        {
            if (work.Order.Text is not { Length: > 0 and <= 250 } text || !HobiActions.IsOwnText(text, work.Written)) return Ask(work, "What should the step say?", "ماذا أكتب في الخطوة؟");
            var result = await journey.UpdatePlanAsync(work.MemberId, goal.Id, new JourneyPlanInput(goal.Milestones.Count, [new JourneyPlanStep(picked.Id, text)]), work.Token);
            return result.Milestones is null ? Changed(work, "my_journey") : Done(work, work.Say($"The step is now: {Keep(text)}", $"أصبحت الخطوة: {Keep(text)}"), GoalCard(goal));
        }

        if (!await journey.SetCompletedAsync(work.MemberId, goal.Id, picked.Id, action == "complete_step", work.Token)) return Changed(work, "my_journey");
        if (action == "reopen_step") return Done(work, work.Say($"This step is open again: {Keep(picked.Text)}", $"عادت هذه الخطوة مفتوحة: {Keep(picked.Text)}"), GoalCard(goal));
        var next = steps.FirstOrDefault(step => step.Id != picked.Id);
        return Done(work, work.Say($"Done: {Keep(picked.Text)}. ", $"اكتملت: {Keep(picked.Text)}. ") + (next is null
            ? work.Say("That was the last step. Well done!", "كانت هذه آخر خطوة. أحسنت!") : work.Say($"Next: {Keep(next.Text)}", $"التالية: {Keep(next.Text)}")), GoalCard(goal));
    }

    private static (JourneyMilestone? Step, HobiAnswer? Problem) PickStep(Work work, JourneyGoalDetails goal, List<JourneyMilestone> steps)
    {
        // The title of the goal is not the name of a step.
        var search = work.Written.Replace(goal.Title, " ", StringComparison.OrdinalIgnoreCase);
        var records = steps.Select(step => new HobiRecord(step.Text, step.Id.ToString(), [])).ToList();
        var wanted = work.Order.Step is { } name && HobiDetails.IsWritten(name, search) ? name : null;
        var found = HobiDetails.Named(records, search, wanted).Found;
        if (found.Count == 1) return (steps.First(step => step.Id == int.Parse(found[0].Href)), null);

        if (found.Count == 0 && HobiActions.StepPlace(search, goal.Milestones.Count) is { } place)
        {
            var step = place == 0 ? steps[0] : goal.Milestones.ElementAtOrDefault(place - 1);
            if (step is null) return (null, Same(work.Say($"This goal has {goal.Milestones.Count} steps.", $"خطوات هذا الهدف: {goal.Milestones.Count}."), [GoalCard(goal)]));
            return steps.Contains(step) ? (step, null) : (null, Same(step.Done
                ? work.Say($"This step is already done: {Keep(step.Text)}", $"هذه الخطوة مكتملة من قبل: {Keep(step.Text)}")
                : work.Say($"This step is still open: {Keep(step.Text)}", $"هذه الخطوة ما زالت مفتوحة: {Keep(step.Text)}"), [GoalCard(goal)]));
        }
        if (found.Count == 0 && steps.Count == 1) return (steps[0], null);
        return (null, Ask(work, "Which step?", "أي خطوة؟", (found.Count > 0 ? found : records).Select(record => record.Title)));
    }

    private async Task<HobiAnswer> AddNoteAsync(Work work)
    {
        var (goal, problem) = await PickGoalAsync(work);
        if (goal is null) return problem!;
        if (OwnText(work) is not { } text) return Ask(work, "What should the note say?", "ماذا أكتب في الملاحظة؟");
        if (text.Length > 280) return Same(work.Say("A note can have up to 280 characters.", "الملاحظة حتى 280 حرفًا."), [GoalCard(goal)]);
        return await journey.AddNoteAsync(work.MemberId, goal.Id, text, work.Token) is null ? Changed(work, "my_journey")
            : Done(work, work.Say($"I wrote it on {Keep(goal.Title)}: {Keep(text)}", $"كتبتها في {Keep(goal.Title)}: {Keep(text)}"), GoalCard(goal));
    }

    private async Task<HobiAnswer> SessionAsync(Work work)
    {
        var action = work.Order.Action.Split('_')[0];
        var (goal, problem) = await PickGoalAsync(work, onlyWithSession: action != "start");
        if (goal is null) return problem!;
        var active = goal.ActiveSession;
        if (action == "start" && active is not null)
            return Same(work.Say("A session of this goal is already open.", "توجد جلسة مفتوحة لهذا الهدف."), [GoalCard(goal)]);
        if (action is "pause" or "resume" && active!.Status == "Expired")
            return Same(work.Say("The time of this session is over. I can add minutes or end it.", "انتهى وقت هذه الجلسة. يمكنني إضافة دقائق أو إنهاؤها."), [GoalCard(goal)])
                with { Questions = [work.Say("Add 10 minutes", "أضف 10 دقائق"), work.Say("End the session", "أنهِ الجلسة")] };
        if (action == "resume" && active!.Status == "Running")
            return Same(work.Say("Your session is already running.", "جلستك تعمل الآن."), [GoalCard(goal)]);
        var minutes = work.Order.Minutes ?? (action == "start" ? goal.PlannedMinutes : 0);
        if (action == "extend" && minutes == 0) return Ask(work, "How many minutes more?", "كم دقيقة أزيد؟");
        if (action == "start" && !PracticeSessionTiming.ValidDuration(minutes))
            return Same(work.Say("A session can be 5 to 480 minutes.", "مدة الجلسة من 5 إلى 480 دقيقة."), [GoalCard(goal)]);
        if (action == "extend" && (minutes is < 5 or > 180 || active!.PlannedMinutes + minutes > 480))
            return Same(work.Say("I can add 5 to 180 minutes, up to 480 in one session.", "يمكنني إضافة 5 إلى 180 دقيقة، وحتى 480 في الجلسة الواحدة."), [GoalCard(goal)]);

        var (session, error) = await journey.UpdateSessionAsync(work.MemberId, goal.Id, new JourneySessionInput(action, active?.Id, minutes), work.Token);
        if (session is null || error is not null) return Changed(work, "my_journey");
        var practised = session.ElapsedSeconds / 60;
        var title = Keep(goal.Title);
        return Done(work, action switch
        {
            "start" => work.Say($"Your {session.PlannedMinutes} minute session for {title} has started.", $"بدأت جلستك لهدف {title}، ومدتها {session.PlannedMinutes} دقيقة."),
            "pause" => work.Say($"Your session is paused after {practised} min.", $"توقفت جلستك مؤقتًا بعد {practised} دقيقة."),
            "resume" => work.Say("Your session goes on.", "تابعت جلستك."),
            "extend" => work.Say($"Your session is now {session.PlannedMinutes} minutes.", $"أصبحت مدة جلستك {session.PlannedMinutes} دقيقة."),
            _ => work.Say($"Your session has ended. You practised {practised} min.", $"انتهت جلستك. تدرّبت {practised} دقيقة.")
        }, GoalCard(goal));
    }

    // The member's own goal that is meant: by its title, by its hobby, or the only one.
    private async Task<(JourneyGoalDetails? Goal, HobiAnswer? Problem)> PickGoalAsync(Work work, bool onlyWithSession = false)
    {
        var goals = await journey.ListAsync(work.MemberId, work.Token);
        if (onlyWithSession)
        {
            var ids = goals.Select(goal => goal.Id).ToList();
            var open = await database.PracticeSessions.Where(session => ids.Contains(session.GoalId) && session.Status != "Ended").Select(session => session.GoalId).ToListAsync(work.Token);
            goals = goals.Where(goal => open.Contains(goal.Id)).ToList();
            if (goals.Count == 0) return (null, Same(work.Say("No practice session is open.", "لا توجد جلسة تدريب مفتوحة."), [Page("my_journey")]));
        }
        if (goals.Count == 0) return (null, Same(work.Say("You have no goals yet.", "ليس لديك أهداف بعد."), [Page("new_goal")]));

        var records = goals.Select(goal => new HobiRecord(goal.Title, goal.Id.ToString(), [], Hobby: goal.Hobby)).ToList();
        var found = HobiDetails.Named(records, OwnText(work) is { } text ? work.Written.Replace(text, " ") : work.Written, work.Request).Found;
        if (found.Count == 0 && work.Hobby is { } hobby) found = records.Where(record => record.Hobby == hobby.Name).ToList();
        if (found.Count == 0 && records.Count == 1) found = records;
        // "I finished the first step" goes on with the goal they talked about before.
        if (found.Count == 0) found = work.Earlier.Select(line => HobiDetails.Named(records, line, (string?)null).Found).FirstOrDefault(before => before.Count == 1) ?? found;
        if (found.Count != 1) return (null, Ask(work, "Which goal?", "أي هدف؟", (found.Count > 0 ? found : records).Select(record => record.Title)));
        return await journey.ReadAsync(work.MemberId, int.Parse(found[0].Href), work.Token) is { } goalDetails ? (goalDetails, null) : (null, Changed(work, "my_journey"));
    }

    // ---------- The account ----------

    private async Task<HobiAnswer> SendMessageAsync(Work work)
    {
        if (OwnText(work) is not { Length: >= 2 } text) return Ask(work, "What should I write to the HobbyHub team?", "ماذا أكتب لفريق HobbyHub؟");
        var sender = await database.UserProfiles.AsNoTracking().Where(profile => profile.UserId == work.MemberId)
            .Select(profile => new { profile.FullName, profile.IdentityUser.Email }).SingleAsync(work.Token);
        if (string.IsNullOrWhiteSpace(sender.Email)) return Changed(work, "contact");
        await contact.SaveAsync(work.MemberId, sender.FullName, sender.Email, "General", text, work.Token);
        return Done(work, work.Say("I sent this to the HobbyHub team: ", "أرسلت هذا إلى فريق HobbyHub: ") + Keep(text));
    }

    private async Task<HobiAnswer> ChangeProfileAsync(Work work)
    {
        var profile = await database.UserProfiles.Include(item => item.IdentityUser).SingleAsync(item => item.UserId == work.MemberId, work.Token);
        string reply;
        if (work.Order.Action == "change_phone")
        {
            if (HobiPrivateWords.PhoneIn(work.Written) is not { } phone) return Ask(work, "What is the new number?", "ما هو الرقم الجديد؟");
            if (!JordanianMobile.IsValid(phone)) return Ask(work, JordanianMobile.ErrorMessage, "اكتب 10 أرقام تبدأ بـ 077 أو 078 أو 079.");
            MemberProfileRules.SetPhone(profile, phone);
            reply = work.Say($"Your phone number is now {Keep(phone)}.", $"أصبح رقم هاتفك {Keep(phone)}.");
        }
        else
        {
            if (work.Order.Text is not { } name || !HobiActions.IsOwnText(name, work.Written)) return Ask(work, "What is the new name?", "ما هو الاسم الجديد؟");
            if (!MemberProfileRules.IsValidName(name)) return Ask(work, "Enter a name between 2 and 120 characters.", "اكتب اسمًا من حرفين إلى 120 حرفًا.");
            profile.FullName = name;
            reply = work.Say($"Your name is now {Keep(name)}.", $"أصبح اسمك {Keep(name)}.");
        }
        await database.SaveChangesAsync(work.Token);
        return Done(work, reply, Page("my_profile"));
    }

    private async Task<HobiAnswer> ReadNotificationsAsync(Work work)
    {
        await MemberProfileRules.MarkNotificationsReadAsync(database, work.AccountId, DateTimeOffset.UtcNow, work.Token);
        return Done(work, work.Say("Your notifications are marked as read.", "أصبحت كل إشعاراتك مقروءة."), Page("notifications"));
    }

    // ---------- Small helpers ----------

    // Only the member's own words are published. Null = he has no words yet.
    private static string? OwnText(Work work)
    {
        // The newest message first, and each message alone.
        if (work.Written.Split('\n').Reverse().Prepend(work.Message).Select(HobiActions.Quoted).FirstOrDefault(words => words is not null) is { } quoted) return quoted;
        return work.Order.Text is { Length: > 0 } text && HobiActions.IsOwnText(text, work.Written) ? text : null;
    }

    private static List<string?> Steps(IEnumerable<string> steps, int longest) =>
        steps.Select(step => step.Trim()).Where(step => step.Length > 0).Select(step => (string?)(step.Length > longest ? step[..longest].Trim() : step)).Take(10).ToList();

    private static string Snippet(string body) => body.ReplaceLineEndings(" ") is { Length: > 60 } line ? line[..60].TrimEnd() + "…" : body.ReplaceLineEndings(" ");
    private string HobbyName(Work work, string slug) => hobbyNames.NameIn(work.Categories.SelectMany(row => row.Hobbies).FirstOrDefault(item => item.Id == slug)?.Name ?? slug, work.Arabic);

    private static HobiCard Page(string key) => HobiTools.PagesFor(AccountRoles.User).First(page => page.Key == key) is var page ? new HobiCard(page.Title, page.More, page.Href, true) : null!;
    private static HobiCard CommunityCard(CommunityCard community) => new(community.Name, community.Category, $"/Communities/Feed/{community.HobbySlug}", true);
    private static HobiCard GoalCard(JourneyGoalDetails goal) => GoalCard(goal.Id, goal.Title, goal.Hobby);
    private static HobiCard GoalCard(int id, string title, string hobby) => new(title, hobby, $"/Journey/Goal/{id}");

    // The model learns only that it was done, never the private words.
    private static HobiAnswer Done(Work work, string reply, params HobiCard[] cards) =>
        new(reply, true, [.. cards], [], IsPrivate: true, Changed: true, Remember: $"(Done: {work.Order.Action}. Do not do it again.)", About: cards.FirstOrDefault()?.Title is { Length: <= 200 } title ? title : null);

    private static HobiAnswer Same(string reply, HobiCard[] cards) => new(reply, true, [.. cards], [], IsPrivate: true, Remember: "(Nothing was changed.)");

    private static HobiAnswer Ask(Work work, string english, string arabic, IEnumerable<string>? choices = null) =>
        new(work.Say(english, arabic), true, [], choices?.Distinct().Take(MostChoices).ToList() ?? [], IsPrivate: true, Remember: $"{HobiActions.AskedMark} {english})");

    // Somebody else changed it in the meantime, or a rule of the page said no.
    private static HobiAnswer Changed(Work work, string page) => Same(work.Say("That did not work, so nothing was changed. You can do it on this page.", "لم ينجح ذلك، ولم يتغيّر شيء. يمكنك فعله من هذه الصفحة."), [Page(page)]);
}
