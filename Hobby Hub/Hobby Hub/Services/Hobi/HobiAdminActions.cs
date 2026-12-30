using System.ComponentModel.DataAnnotations;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Communities;
using Hobby_Hub.Services.Site;
using Hobby_Hub.ViewModels.Hobi;
using Microsoft.EntityFrameworkCore;
using static Hobby_Hub.Services.Hobi.HobiReplies;
using static Hobby_Hub.Services.Hobi.HobiText;

namespace Hobby_Hub.Services.Hobi;

// Does what the administrator asked for, with the same services as the admin pages.
// An account changes only when its full name or email is written. A payment to an organizer is confirmed on its own page.
// This class has the accounts, the messages and the posts. The other three have the requests, the website and the hobbies.
public class HobiAdminActions(ApplicationDbContext database, MemberAccountStatusService accountStatus, AdminAccountService newAccounts, ContactMessageService messages,
    ContactAnswerService answers, CommunityService communities, WorkspaceActivityService activities, HobiRequestActions requests, HobiWebsiteActions website,
    HobiCatalogActions catalog, IHttpContextAccessor web, IConfiguration configuration)
{
    public Task<HobiAnswer> DoAsync(HobiJob job) => job.Order.Action switch
    {
        "deactivate_member" => SetMemberAsync(job, deactivate: true),
        "activate_member" => SetMemberAsync(job, deactivate: false),
        "add_member" => AddMemberAsync(job),
        "answer_message" => AnswerMessageAsync(job),
        "archive_message" => ArchiveMessageAsync(job),
        "read_messages" => ReadMessagesAsync(job),
        "write_to_organizer" => WriteToOrganizerAsync(job),
        "hide_post" => SetPostAsync(job, isReply: false, visible: false),
        "show_post" => SetPostAsync(job, isReply: false, visible: true),
        "hide_reply" => SetPostAsync(job, isReply: true, visible: false),
        "show_reply" => SetPostAsync(job, isReply: true, visible: true),
        "change_name" => ChangeNameAsync(job),
        "read_notifications" => ReadNotificationsAsync(job),
        "review_request" or "prepare_offer" or "send_offer" or "edit_request" or "publish_request" or "close_request" or "pay_organizer" => requests.DoAsync(job),
        "change_prices" or "change_colour" or "restore_colour" or "change_text" or "restore_text" => website.DoAsync(job),
        "add_hobby" or "edit_hobby" or "delete_hobby" or "delete_category" or "archive_hobby" or "restore_hobby" or "add_category" or "edit_category" or "archive_category" or "restore_category" or
            "edit_community" or "close_community" or "open_community" => catalog.DoAsync(job),
        _ => Task.FromResult(OnPage(job, HobiActions.For(job.Role)[job.Order.Action]))
    };

    // ---------- Accounts ----------

    private async Task<HobiAnswer> SetMemberAsync(HobiJob job, bool deactivate)
    {
        var members = await (from profile in database.UserProfiles.AsNoTracking()
            join link in database.UserRoles on profile.IdentityUserId equals link.UserId
            join role in database.Roles on link.RoleId equals role.Id
            where role.Name == AccountRoles.User
            orderby profile.FullName
            select new { profile.UserId, profile.IdentityUserId, profile.FullName, profile.IdentityUser.Email, profile.IdentityUser.LockoutEnd }).ToListAsync(job.Token);
        // Two members can have the same name. Then the email is written next to it.
        var twice = members.GroupBy(member => HobiDetails.Plain(member.FullName)).Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet();
        var records = members.Select(member => new HobiRecord(twice.Contains(HobiDetails.Plain(member.FullName)) ? $"{member.FullName} ({member.Email})" : member.FullName,
            member.UserId.ToString(), [], OtherNames: twice.Contains(HobiDetails.Plain(member.FullName)) ? $"{member.Email}|{member.FullName}" : member.Email ?? "")).ToList();
        var (id, problem) = PickWritten(job, records, "member", "عضو");
        // A button with the email means that one account, also when another member has the same name.
        if (id is null && HobiPrivateWords.EmailIn(job.Message) is { } email) id = members.FirstOrDefault(member => string.Equals(member.Email, email, StringComparison.OrdinalIgnoreCase))?.UserId;
        if (id is null) return problem!;

        var chosen = members.First(member => member.UserId == id);
        var card = Page(job.Role, "accounts");
        var name = Keep(chosen.FullName);
        if (chosen.LockoutEnd == ApplicationUser.DisabledUntil == deactivate)
            return Same(deactivate ? job.Say($"{name} is already deactivated.", $"حساب {name} موقوف من قبل.") : job.Say($"{name} is already active.", $"حساب {name} نشط من قبل."), card);
        if (await accountStatus.SetAsync(chosen.IdentityUserId, deactivate, job.Token) is { } error)
            return Same(job.Say(error, "لم يتغيّر الحساب. تأكد أولًا من أن العضو ليس لديه دفعات معلّقة أو حجوزات مدفوعة قادمة."), card);
        return Done(job.Order, deactivate ? job.Say($"I deactivated {name}. This member can’t log in now.", $"أوقفت حساب {name}. لا يمكنه تسجيل الدخول الآن.")
            : job.Say($"I activated {name} again.", $"أعدت تفعيل حساب {name}."), card);
    }

    // The new member gets a temporary password by email. Nobody sees it, also not in this chat.
    private async Task<HobiAnswer> AddMemberAsync(HobiJob job)
    {
        // The newest message counts first, so a corrected email replaces the wrong one.
        var newest = job.Written.Split('\n').Reverse().ToList();
        if (HobiOrderWords.WrongEmail(newest[0]) is { } wrong)
            return Ask(job, $"I can’t use {Keep(wrong.Text)}: {wrong.English}. An email looks like rana@example.com. What is the right one?",
                $"لا أستطيع استخدام {Keep(wrong.Text)}: {wrong.Arabic}. البريد الصحيح يكون مثل {Keep("rana@example.com")}. ما هو البريد الصحيح؟");
        var email = newest.Select(line => HobiOrderWords.WrongEmail(line) is null ? HobiPrivateWords.EmailIn(line) : null).FirstOrDefault(found => found is not null);
        var name = HobiOrderWords.MemberName(job.Written, email ?? "");
        if (email is null || !new EmailAddressAttribute().IsValid(email))
            return name is null ? Ask(job, "Write the name and the email of the new member, like this: Rana Odeh, rana@example.com", $"اكتب اسم العضو الجديد وبريده هكذا: رنا عودة، {Keep("rana@example.com")}")
                : Ask(job, $"What is the email of {Keep(name)}? It looks like rana@example.com.", $"ما هو بريد {Keep(name)}؟ يكون مثل {Keep("rana@example.com")}.");
        if (name is null) return Ask(job, "What is the full name of the new member?", "ما الاسم الكامل للعضو الجديد؟");
        if (!MemberProfileRules.IsValidName(name)) return Ask(job, "A name has 2 to 120 characters. What is the full name?", "الاسم من حرفين إلى 120 حرفًا. ما الاسم الكامل؟");
        var card = Page(job.Role, "accounts");
        if (web.HttpContext?.Request is not { } request) return Failed(job, "accounts");
        var publicUrl = configuration["Accounts:PublicBaseUrl"];
        var origin = string.IsNullOrWhiteSpace(publicUrl) ? $"{request.Scheme}://{request.Host}" : publicUrl.TrimEnd('/');
        return await newAccounts.CreateAndEmailAsync(name, email, $"{origin}/Account/Login", job.Token) is { } error
            ? error.StartsWith("The account is pending")
                ? Same(job.Say($"I made the account of {Keep(name)}, but the email could not be sent. Ask me to add it again, and a new temporary password goes out.", HobiErrors.Arabic(error)), card)
                : Refused(job, error, card)
            : Done(job.Order, job.Say($"I added {Keep(name)}. The temporary password went to {Keep(email)}.", $"أضفت {Keep(name)}. وصلت كلمة المرور المؤقتة إلى {Keep(email)}."), card);
    }

    private async Task<HobiAnswer> ChangeNameAsync(HobiJob job)
    {
        if (HobiActions.OwnText(job.Order, job.Message, job.Written) is not { } name) return Ask(job, "What is the new name?", "ما هو الاسم الجديد؟", wantsText: true);
        if (!MemberProfileRules.IsValidName(name)) return Ask(job, "Enter a name between 2 and 120 characters.", "اكتب اسمًا من حرفين إلى 120 حرفًا.", wantsText: true);
        await database.UserProfiles.Where(profile => profile.IdentityUserId == job.AccountId).ExecuteUpdateAsync(update => update.SetProperty(profile => profile.FullName, name), job.Token);
        return Done(job.Order, job.Say($"Your name is now {Keep(name)}.", $"أصبح اسمك {Keep(name)}."));
    }

    private async Task<HobiAnswer> ReadNotificationsAsync(HobiJob job)
    {
        await MemberProfileRules.MarkNotificationsReadAsync(database, job.AccountId, DateTimeOffset.UtcNow, job.Token);
        return Done(job.Order, job.Say("Your notifications are marked as read.", "أصبحت كل إشعاراتك مقروءة."), Page(job.Role, "notifications"));
    }

    // ---------- Messages ----------

    // The sender gets exactly the administrator's words. An organizer reads them on HobbyHub and by email, everybody else by email.
    private async Task<HobiAnswer> AnswerMessageAsync(HobiJob job)
    {
        var (message, problem) = await PickMessageAsync(job);
        if (message is null) return problem!;
        if (HobiActions.OwnText(job.Order, job.Message, job.Written) is not { } text) return Ask(job, "What should I answer?", "ماذا أكتب في الرد؟", wantsText: true) with { About = job.About };
        if (ContactAnswerService.CheckText(text) is { } wrong) return Ask(job, wrong, "اكتب من 5 إلى 2000 حرف.", wantsText: true) with { About = job.About };
        if (web.HttpContext?.Request is not { } request) return Failed(job, "messages");
        var result = await answers.AnswerAsync(message.MessageId, text, Guid.NewGuid(), request, job.Token);
        if (!result.Succeeded) return Same(job.Say(result.Message, "لم تُرسل الرسالة. تأكد من البريد وحاول مرة أخرى."), Page(job.Role, "messages"));
        return Done(job.Order, job.Say($"I answered {Keep(message.SenderName)}: {Keep(text)}", $"رددت على {Keep(message.SenderName)}: {Keep(text)}"), Page(job.Role, "messages"));
    }

    private async Task<HobiAnswer> ArchiveMessageAsync(HobiJob job)
    {
        var (message, problem) = await PickMessageAsync(job);
        if (message is null) return problem!;
        if (await messages.ArchiveAsync(message.MessageId, job.Token) == 0) return Failed(job, "messages");
        return Done(job.Order, job.Say($"I archived the message from {Keep(message.SenderName)}: {Keep(Snippet(message.Body))}", $"أرشفت رسالة {Keep(message.SenderName)}: {Keep(Snippet(message.Body))}"), Page(job.Role, "messages"));
    }

    private async Task<HobiAnswer> ReadMessagesAsync(HobiJob job)
    {
        var count = await messages.MarkReadAsync(int.MaxValue, job.Token);
        return count == 0 ? Same(job.Say("There are no new messages.", "لا توجد رسائل جديدة."), Page(job.Role, "messages"))
            : Done(job.Order, job.Say($"I marked {Count(count, "message")} as read.", $"علّمت الرسائل الجديدة كمقروءة ({count})."), Page(job.Role, "messages"));
    }

    private async Task<(ContactMessage? Message, HobiAnswer? Problem)> PickMessageAsync(HobiJob job)
    {
        var inbox = await database.ContactMessages.AsNoTracking().Where(message => message.Status != "Archived").OrderByDescending(message => message.MessageId).Take(100).ToListAsync(job.Token);
        if (inbox.Count == 0) return (null, Same(job.Say("There are no messages.", "لا توجد رسائل."), Page(job.Role, "messages")));
        var records = inbox.Select(message => new HobiRecord($"{message.SenderName} – {Snippet(message.Body)}", message.MessageId.ToString(), [],
            OtherNames: $"{message.SenderName}|{message.SenderName.Split(' ')[0]}|{message.SenderEmail}")).ToList();
        // "Reply to her" after one message was shown is about that message.
        if (job.About is { } about && HobiActions.Has(job.Written, @"\b(him|her|them|it|this|that)\b|علي(ه|ها|هم)|\bهاي\b") && records.FirstOrDefault(record => record.Title == about) is { } shown)
            return (inbox.First(message => message.MessageId.ToString() == shown.Href), null);
        var (id, problem) = PickWritten(job, records, "message", "رسالة", newestFirst: true);
        return (inbox.FirstOrDefault(message => message.MessageId == id), problem);
    }

    private async Task<HobiAnswer> WriteToOrganizerAsync(HobiJob job)
    {
        var rows = await activities.ReadAsync(null, job.Token);
        var (requestId, problem) = PickWritten(job, rows.Select(row => new HobiRecord($"{row.Title} ({row.Organizer})", row.RequestId.ToString(), [], row.Type, OtherNames: $"{row.Title}|{row.Organizer}")).ToList(), "class or event", "دورة أو فعالية", newestFirst: true);
        if (requestId is null)
        {
            // Not an organizer, but somebody who wrote to HobbyHub: "send Rana a message" answers her last one.
            var inbox = await PickMessageAsync(job);
            return inbox.Message is not null ? await AnswerMessageAsync(job) : problem!;
        }
        if (HobiActions.OwnText(job.Order, job.Message, job.Written) is not { } text) return Ask(job, "What should I write to the organizer?", "ماذا أكتب للمنظّم؟", wantsText: true);
        if (ContactAnswerService.CheckText(text) is { } wrong) return Ask(job, wrong, "اكتب من 5 إلى 2000 حرف.", wantsText: true);
        if (web.HttpContext?.Request is not { } request) return Failed(job, "requests");
        var row = rows.First(item => item.RequestId == requestId);
        var card = new HobiCard(row.Title, row.Organizer, $"/admin/requests/{row.RequestId}", Kind: Kind(row.Type, job.Arabic));
        var result = await answers.WriteToOrganizerAsync(row.RequestId, text, Guid.NewGuid(), request, job.Token);
        if (!result.Succeeded) return Same(job.Say(result.Message, "لم تُرسل الرسالة. تأكد من البريد وحاول مرة أخرى."), card);
        return Done(job.Order, job.Say($"I wrote to {Keep(row.Organizer)} about {Keep(row.Title)}: {Keep(text)}", $"كتبت إلى {Keep(row.Organizer)} عن {Keep(row.Title)}: {Keep(text)}"), card);
    }

    // ---------- Posts ----------

    private async Task<HobiAnswer> SetPostAsync(HobiJob job, bool isReply, bool visible)
    {
        // What a member deleted stays deleted, so it is not in the list.
        var from = visible ? "Hidden" : "Visible";
        var items = isReply
            ? await (from reply in database.CommunityPostReplies.AsNoTracking()
                join post in database.CommunityPosts on reply.PostId equals post.PostId
                join author in database.UserProfiles on reply.AuthorUserId equals author.UserId
                join community in database.Communities on post.CommunityId equals community.CommunityId
                where reply.Status == @from orderby reply.CreatedAt descending
                select new { Id = reply.ReplyId, reply.Body, Author = author.FullName, community.Hobby.Slug }).Take(200).ToListAsync(job.Token)
            : await (from post in database.CommunityPosts.AsNoTracking()
                join author in database.UserProfiles on post.AuthorUserId equals author.UserId
                join community in database.Communities on post.CommunityId equals community.CommunityId
                where post.Status == @from orderby post.CreatedAt descending
                select new { Id = post.PostId, post.Body, Author = author.FullName, community.Hobby.Slug }).Take(200).ToListAsync(job.Token);
        if (job.Order.Hobby is { } hobby) items = items.Where(item => item.Slug == hobby).ToList();
        if (items.Count == 0) return Same(visible ? job.Say("Nothing is hidden there.", "لا يوجد شيء مخفي هناك.") : job.Say("I found nothing there that fits.", "لم أجد هناك شيئًا مناسبًا."), Page(job.Role, "communities"));

        var records = items.Select(item => new HobiRecord($"{item.Author} – {Snippet(item.Body)}", item.Id.ToString(), [], OtherNames: $"{item.Author}|{item.Author.Split(' ')[0]}|{Snippet(item.Body)}")).ToList();
        var (id, problem) = isReply ? PickWritten(job, records, "reply", "رد", newestFirst: true) : PickWritten(job, records, "post", "منشور", newestFirst: true);
        // The only hidden post needs no name.
        if (id is null && items.Count == 1 && job.Request.Name is null) id = items[0].Id;
        if (id is null) return problem!;
        if (await communities.SetVisibleAsync(id.Value, isReply, visible, job.Token) == 0) return Failed(job, "communities");
        var words = Keep(records.First(record => record.Href == id.ToString()).Title);
        return Done(job.Order, visible ? job.Say($"Everybody can see it again: {words}", $"عاد ظاهرًا للجميع: {words}") : job.Say($"I hid it: {words}", $"أخفيته: {words}"), Page(job.Role, "communities"));
    }

    // ---------- Small helpers ----------

    private static HobiAnswer Failed(HobiJob job, string page) => Same(job.Say("That did not work, so nothing was changed. You can do it on this page.", "لم ينجح ذلك، ولم يتغيّر شيء. يمكنك فعله من هذه الصفحة."), Page(job.Role, page));
}
