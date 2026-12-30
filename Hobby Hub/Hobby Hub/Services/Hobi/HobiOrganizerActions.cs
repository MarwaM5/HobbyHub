using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Site;
using Hobby_Hub.ViewModels.Hobi;
using Hobby_Hub.ViewModels.Site;
using Microsoft.EntityFrameworkCore;
using static Hobby_Hub.Services.Hobi.HobiReplies;
using static Hobby_Hub.Services.Hobi.HobiText;

namespace Hobby_Hub.Services.Hobi;

// Does what the signed-in organizer asked for, with the same services as the organizer's pages.
// Everything starts from the organizer of the login, so the classes of another organizer are never in the list.
public class HobiOrganizerActions(ApplicationDbContext database, WorkspaceActivityService activities, ActivityOfferService offers, ContactMessageService contact, OrganizerConversationService conversations)
{
    public async Task<HobiAnswer> DoAsync(HobiJob job)
    {
        var organizer = await database.Organizers.SingleOrDefaultAsync(row => row.IdentityUserId == job.AccountId && row.IsActive, job.Token);
        if (organizer is null) return Failed(job, "profile");
        return job.Order.Action switch
        {
            "send_message" => await SendMessageAsync(job, organizer),
            "ask_changes" => await AskChangesAsync(job, organizer),
            "change_business_name" or "change_name" or "change_phone" => await ChangeProfileAsync(job, organizer),
            "read_notifications" => await ReadNotificationsAsync(job),
            "answer_offer" or "pay_fee" => await OpenClassAsync(job, organizer),
            _ => OnPage(job, HobiActions.For(job.Role)[job.Order.Action])
        };
    }

    private async Task<HobiAnswer> SendMessageAsync(HobiJob job, Organizer organizer)
    {
        if (HobiActions.OwnText(job.Order, job.Message, job.Written) is not { Length: >= 2 } text) return Ask(job, "What should I write to HobbyHub?", "ماذا أكتب لفريق HobbyHub؟", wantsText: true);
        var sender = await database.UserProfiles.AsNoTracking().Where(profile => profile.IdentityUserId == job.AccountId)
            .Select(profile => new { profile.UserId, profile.FullName, profile.IdentityUser.Email }).SingleAsync(job.Token);
        if (string.IsNullOrWhiteSpace(sender.Email)) return Failed(job, "messages");
        // A message about one class goes to the conversation of that class, as on its page. Another subject starts its own conversation.
        var titles = (await activities.ReadAsync(organizer.OrganizerId, job.Token)).Select(row => row.Title).Distinct().ToList();
        var named = HobiDetails.Named(titles.Select(title => new HobiRecord(title, "", [])).ToList(), job.WithoutText, (string?)null);
        var about = job.Written.Split('\n').Reverse().Select(HobiOrderWords.TopicIn).FirstOrDefault(words => words is not null);
        var topic = named is { Asked: true, Found.Count: 1 } ? named.Found[0].Title : about is not null ? Topic(about, titles) : "General";
        // "Reply to the last message" goes on with the conversation where HobbyHub wrote last.
        if (topic == "General" && HobiActions.Has(job.Written, @"\b(reply|answer|respond)\b|(^|\s)(رد|ردّ|ردي|جاوب)\s") &&
            (await conversations.ReadAsync(organizer, job.Token)).FirstOrDefault(talk => talk.Lines.Any(line => line.Update is not null)) is { } last) topic = last.Subject;
        await contact.SaveAsync(sender.UserId, sender.FullName, sender.Email, topic, text, job.Token);
        return Done(job.Order, (topic == "General" ? job.Say("I sent this to HobbyHub: ", "أرسلت هذا إلى HobbyHub: ")
            : job.Say($"I sent this to HobbyHub about {Keep(topic)}: ", $"أرسلت هذا إلى HobbyHub عن {Keep(topic)}: ")) + Keep(text), Page(job.Role, "messages"));
    }

    // Asks HobbyHub for another offer. Accepting or declining an offer stays on its page.
    private async Task<HobiAnswer> AskChangesAsync(HobiJob job, Organizer organizer)
    {
        var waiting = (await activities.ReadAsync(organizer.OrganizerId, job.Token)).Where(row => row.ReviewStatus == "AwaitingReply" && row.OfferSent).ToList();
        if (waiting.Count == 0) return Same(job.Say("No offer is waiting for your answer, so I can’t change it. HobbyHub changes a class for you: tell me what to write to them.",
            "لا يوجد عرض ينتظر ردك، فلا أستطيع تعديله. فريق HobbyHub يعدّل لك الدورة: قل لي ماذا أكتب لهم."), Page(job.Role, "my_classes"), Page(job.Role, "messages"));
        var (requestId, problem) = Pick(job, Records(waiting), "class or event", "دورة أو فعالية");
        if (requestId is null) return problem!;
        var card = ClassCard(waiting.First(row => row.RequestId == requestId), job);
        if (HobiActions.OwnText(job.Order, job.Message, job.Written) is not { } text) return Ask(job, "What should HobbyHub change in the offer?", "ما الذي تريد أن يغيّره HobbyHub في العرض؟", wantsText: true);
        if (text.Length > 300) return Same(job.Say("Write what to change in up to 300 characters.", "اكتب ما تريد تغييره في 300 حرف كحد أقصى."), card);
        var offerId = await database.ActivityOffers.Where(offer => offer.RequestId == requestId).OrderByDescending(offer => offer.VersionNumber).Select(offer => offer.OfferId).FirstAsync(job.Token);
        if (await offers.ReplyFromPortalAsync(requestId.Value, offerId, "ChangesRequested", text, organizer.OrganizerId, job.Token) is not null)
            return Same(job.Say("The offer can’t be answered now. Open it to see why.", "لا يمكن الرد على العرض الآن. افتحه لترى السبب."), card);
        return Done(job.Order, job.Say($"I asked HobbyHub to change the offer for {Keep(card.Title)}: {Keep(text)}", $"طلبت من HobbyHub تعديل عرض {Keep(card.Title)}: {Keep(text)}"), card);
    }

    // Opens the offer or the fee that is meant, or all that wait.
    private async Task<HobiAnswer> OpenClassAsync(HobiJob job, Organizer organizer)
    {
        var action = HobiActions.For(job.Role)[job.Order.Action];
        var isFee = job.Order.Action == "pay_fee";
        var waiting = (await activities.ReadAsync(organizer.OrganizerId, job.Token)).Where(row => isFee ? row.ReviewStatus == "AwaitingFees" : row.ReviewStatus == "AwaitingReply" && row.OfferSent).ToList();
        if (waiting.Count == 0) return Same(isFee ? job.Say("No publishing fee is waiting for you.", "لا توجد رسوم نشر بانتظارك.") : job.Say("No offer is waiting for your answer.", "لا يوجد عرض ينتظر ردك."), Page(job.Role, action.Page));
        var named = HobiDetails.Named(Records(waiting), job.Written, job.Request).Found.Select(record => record.Title).ToHashSet();
        var cards = waiting.Where(row => named.Count == 0 || named.Contains(row.Title)).Take(6).Select(row => ClassCard(row, job, isFee)).ToList();
        // Only one fits, so its page opens at once.
        if (cards.Count == 1) return Open(isFee ? job.Say($"The publishing fee of {Keep(cards[0].Title)} is {cards[0].More}. I’m opening the payment page, and you pay it there.", $"رسوم نشر {Keep(cards[0].Title)} هي {cards[0].More}. سأفتح صفحة الدفع، وتدفعها من هناك.")
            : job.Say($"I’m opening the offer for {Keep(cards[0].Title)}. Read it, then accept or decline it there. If you want a change, tell me what to ask HobbyHub.", $"سأفتح عرض {Keep(cards[0].Title)}. اقرأه، ثم اقبله أو ارفضه من هناك. وإن أردت تعديلًا، قل لي ماذا أطلب من HobbyHub."), [.. cards]);
        return Same(isFee ? job.Say("You pay the publishing fee yourself, on its page:", "رسوم النشر تدفعها بنفسك من صفحتها:")
            : job.Say("Read the offer first, then accept or decline it on its page. I can ask HobbyHub for a change if you tell me what to change.",
                "اقرأ العرض أولًا، ثم اقبله أو ارفضه من صفحته. وإن أردت تعديلًا، قل لي ماذا أطلب من HobbyHub."), [.. cards]);
    }

    private async Task<HobiAnswer> ChangeProfileAsync(HobiJob job, Organizer organizer)
    {
        string reply;
        if (job.Order.Action == "change_phone")
        {
            if (HobiPrivateWords.PhoneIn(job.Written) is not { } phone) return Ask(job, "What is the new number? It has 10 digits, such as 0791234567.", "ما هو الرقم الجديد؟ يكون من 10 أرقام، مثل 0791234567.");
            if (!JordanianMobile.IsValid(phone)) return Ask(job, JordanianMobile.ErrorMessage, "اكتب 10 أرقام تبدأ بـ 077 أو 078 أو 079.");
            organizer.Phone = phone;
            reply = job.Say($"Your phone number is now {Keep(phone)}.", $"أصبح رقم هاتفك {Keep(phone)}.");
        }
        else
        {
            var isBusiness = job.Order.Action == "change_business_name";
            if (HobiActions.OwnText(job.Order, job.Message, job.Written) is not { } name) return Ask(job, "What is the new name?", "ما هو الاسم الجديد؟", wantsText: true);
            if (!(isBusiness ? OrganizerProfileRules.IsValidBusinessName(name) : OrganizerProfileRules.IsValidContactName(name)))
                return Ask(job, "This name is too short or too long. What is the new name?", "الاسم قصير أو طويل جدًا. ما هو الاسم الجديد؟", wantsText: true);
            if (isBusiness) organizer.BusinessName = name;
            else
            {
                organizer.ContactName = name;
                (await database.UserProfiles.SingleAsync(profile => profile.IdentityUserId == job.AccountId, job.Token)).FullName = name;
            }
            reply = isBusiness ? job.Say($"Your business name is now {Keep(name)}.", $"أصبح اسم نشاطك {Keep(name)}.") : job.Say($"The contact name is now {Keep(name)}.", $"أصبح اسم الشخص المسؤول {Keep(name)}.");
        }
        await database.SaveChangesAsync(job.Token);
        return Done(job.Order, reply, Page(job.Role, "profile"));
    }

    private async Task<HobiAnswer> ReadNotificationsAsync(HobiJob job)
    {
        await MemberProfileRules.MarkNotificationsReadAsync(database, job.AccountId, DateTimeOffset.UtcNow, job.Token);
        return Done(job.Order, job.Say("Your notifications are marked as read.", "أصبحت كل إشعاراتك مقروءة."), Page(job.Role, "notifications"));
    }

    private static List<HobiRecord> Records(List<WorkspaceActivityRow> rows) => rows.Select(row => new HobiRecord(row.Title, row.RequestId.ToString(), [], row.Type, row.HobbySlug)).ToList();

    private static HobiCard ClassCard(WorkspaceActivityRow row, HobiJob job, bool isFee = false) =>
        new(row.Title, isFee ? Money(row.FeeFils, job.Arabic) : "", (isFee ? "/organizer/payments/" : "/organizer/activities/") + row.RequestId, Kind: Kind(row.Type, job.Arabic));

    private static HobiAnswer Failed(HobiJob job, string page) => Same(job.Say("That did not work, so nothing was changed. You can do it on this page.", "لم ينجح ذلك، ولم يتغيّر شيء. يمكنك فعله من هذه الصفحة."), Page(job.Role, page));
}
