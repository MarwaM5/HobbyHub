using System.Text.Json;
using Hobby_Hub.Models;

namespace Hobby_Hub.Services.Hobi;

// The buttons in the chat always mean the same thing, so the website answers them at once and asks no AI model.
public static class HobiReadyQuestions
{
    private static readonly (string English, string Arabic, string Tool, string Details, string? Role)[] Ready =
    [
        ("What is my next class?", "ما هي دورتي القادمة؟", HobiTools.MyAccount, """{"topic":"next_booking"}""", AccountRoles.User),
        ("Show my goals", "أرني أهدافي", HobiTools.MyAccount, """{"topic":"goals"}""", AccountRoles.User),
        ("Find a class for me", "ابحث لي عن دورة", HobiTools.FindClasses, """{"for_me":true}""", AccountRoles.User),
        ("What is waiting for me?", "ما الذي ينتظرني؟", HobiTools.MyAccount, """{"topic":"waiting_for_me"}""", null),
        ("How are my classes doing?", "كيف تسير دوراتي؟", HobiTools.MyAccount, """{"topic":"my_bookings"}""", AccountRoles.Organizer),
        ("How much did I earn?", "كم ربحت؟", HobiTools.MyAccount, """{"topic":"my_money"}""", AccountRoles.Organizer),
        ("How is HobbyHub doing?", "كيف تسير أمور HobbyHub؟", HobiTools.MyAccount, """{"topic":"numbers"}""", AccountRoles.Admin),
        ("How much did HobbyHub earn?", "كم دخل HobbyHub؟", HobiTools.MyAccount, """{"topic":"money"}""", AccountRoles.Admin),
        ("What can I try this week?", "ماذا يمكنني أن أجرّب هذا الأسبوع؟", HobiTools.FindClasses, """{"period":"this_week"}""", null),
        ("Help me find a hobby", "ساعدني في إيجاد هواية", HobiTools.SuggestHobbies, """{"hobbies":["drawing","hiking","chess"]}""", null),
        ("Suggest a hobby", "اقترح لي هواية", HobiTools.SuggestHobbies, """{"hobbies":["drawing","hiking","chess"]}""", null),
        ("How does HobbyHub work?", "كيف يعمل HobbyHub؟", HobiTools.Explain, """{"subjects":["about_hobbyhub"]}""", null)
    ];

    // Hello and thanks need no model either.
    public static HobiChoice? Greeting(string message, bool arabic)
    {
        var words = $" {HobiDetails.Plain(message).Replace("هوبي", "").Replace("hobi", "").Trim()} ";
        var text = words is " hi " or " hello " or " hey " or " good morning " or " good evening " or " مرحبا " or " هاي " or " هلا " or " اهلا " or " اهلين " or " السلام عليكم " or " صباح الخير " or " مساء الخير "
                ? HobiText.Say(arabic, "Hello! Ask me about a hobby, a class, or anything on HobbyHub.", "أهلًا! اسألني عن هواية أو دورة أو أي شيء في HobbyHub.")
            : words is " thanks " or " thank you " or " thank you so much " or " thx " or " شكرا " or " شكرا كتير " or " شكرا جزيلا " or " يسلمو " or " يعطيك العافيه "
                ? HobiText.Say(arabic, "You’re welcome! I’m here when you need me.", "على الرحب والسعة! أنا هنا متى احتجتني.") : null;
        return text is null ? null : new HobiChoice(HobiTools.Answer, JsonSerializer.SerializeToElement(new { answer = text }), null);
    }

    // "Open the messages" and "اقرأ آخر رسالة" show the messages here in the chat. "Open the messages page" goes to the page.
    private static bool IsReadingMessages(string message) =>
        HobiActions.Has(message, @"^\s*(hobi,? |please |can you |i want to )*(open|read|show|see|check)\b[^:]*\b(messages?|inbox)\b|^\s*(هوبي،? |ممكن |بدي |لو سمحت )*[أإات]?(قر|فتح|ورجي|رني|شوف|عرض)\S* [^:]*(رسالة|رسائل|مسج)") &&
        !HobiActions.Has(message, @"\bpage\b|صفحة|\bas read\b|مقروء");

    // Null = not one of the buttons, or a button of another role.
    public static HobiChoice? Find(string message, string role)
    {
        if (role is AccountRoles.Admin or AccountRoles.Organizer && IsReadingMessages(message)) return new HobiChoice(HobiTools.MyAccount, JsonSerializer.SerializeToElement(new { topic = "messages" }), null);
        var words = HobiDetails.Plain(message);
        var found = Ready.FirstOrDefault(row => (row.Role is null || row.Role == role) &&
            (HobiDetails.Plain(row.English) == words || HobiDetails.Plain(row.Arabic) == words));
        if (found.Tool is null || found.Tool == HobiTools.MyAccount && role is not (AccountRoles.Admin or AccountRoles.Organizer or AccountRoles.User)) return null;
        return new HobiChoice(found.Tool, JsonDocument.Parse(found.Details).RootElement.Clone(), null);
    }
}
