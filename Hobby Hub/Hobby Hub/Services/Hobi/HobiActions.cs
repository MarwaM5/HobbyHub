using System.Text.RegularExpressions;
using Hobby_Hub.Models;
using Hobby_Hub.ViewModels.Hobi;

namespace Hobby_Hub.Services.Hobi;

// One thing the member asked Hobi to do. Text = the words to write, or the new name.
public record HobiOrder(string Action, string? Hobby, string? Text, string? Step, List<string> Steps, int? Minutes, string? Reaction)
{
    // Hobi asked "What should I answer?", so the whole message is the text.
    public bool TextIsMessage { get; init; }
}

// Help = what the model reads. Words = the message must have one of them. Page = where the person can do it alone.
public record HobiAction(string Help, string Words, string Page);

// The lists of everything Hobi may do, one for each role. What is not here, he cannot do.
public static class HobiActions
{
    // The chat keeps this line instead of the answer, so the next message is read as the answer to a question.
    public const string AskedMark = "(Hobi asked:";

    public static readonly IReadOnlyDictionary<string, HobiAction> Member = new Dictionary<string, HobiAction>
    {
        ["save_hobby"] = new("save a hobby", @"\bsave|\bkeep|\badd\b|احفظ|إحفظ|خزن|ضيف|ضف", "my_profile"),
        ["unsave_hobby"] = new("remove a saved hobby", @"remove|unsave|delete|take off|شيل|احذف|إحذف|امسح|الغ|إلغ|زل", "my_profile"),
        ["join_community"] = new("join a community", @"\bjoin|add me|sign me|انضم|إنضم|ضم|ضيفني|سجل|اشترك|دخل|فوت", "communities"),
        ["leave_community"] = new("leave a community", @"\bleave|\bquit|\bexit|remove me|get me out|طلع|غادر|اترك|انسحب|الغ|إلغ", "communities"),
        ["write_post"] = new("write a post in a community", @"\bpost|writ|publish|share|\bsay|\btell|اكتب|كتب|انشر|نشر|شارك|نزل|احك|قول", "communities"),
        ["write_reply"] = new("reply to a post", @"repl|answer|comment|writ|\bsay|\btell|رد|علق|علّق|تعليق|جاوب|اكتب|احك|قول", "communities"),
        ["react"] = new("react to a post or reply", @"react|like|love|clap|laugh|helpful|fire|heart|تفاعل|لايك|حب|صف|قلب|نار|عجب|ضحك|مفيد", "communities"),
        ["remove_reaction"] = new("take back a reaction", @"remove|unlike|take back|undo|شيل|احذف|امسح|الغ|إلغ|زل", "communities"),
        ["delete_post"] = new("delete their own post", @"delete|remove|احذف|إحذف|امسح|شيل|زل", "communities"),
        ["delete_reply"] = new("delete their own reply", @"delete|remove|احذف|إحذف|امسح|شيل|زل", "communities"),
        ["book_class"] = new("book a class, event or training, also a paid one", @"\bbook|reserv|sign me|enrol|register|\bjoin|get me|\bpay(ment)?\b|حجز|سجل|اشترك|ادفع|أدفع|الدفع", "classes"),
        ["add_goal"] = new("add a goal: text, hobby, and always steps: theirs, or 3 to 5 short useful steps that you write", @"goal|هدف", "new_goal"),
        ["complete_step"] = new("mark a step of a goal as done", @"done|finish|complet|\bmark|\bdid\b|check|tick|خلص|نهي|علم|علّم|كمل|مكتمل|عملت", "my_journey"),
        ["reopen_step"] = new("mark a step as not done", @"undo|not done|n.t (done|finish)|reopen|uncheck|unmark|رجع|رجّع|مش |غير|الغ|إلغ|ما خلص", "my_journey"),
        ["add_step"] = new("add steps to a goal: steps = the new steps", @"\badd\b|new step|ضيف|ضف|زيد|حط", "my_journey"),
        ["rename_step"] = new("step = the old words, text = the new words", @"rename|change|edit|replace|غير|غيّر|عدل|عدّل|بدل|بدّل", "my_journey"),
        ["add_note"] = new("write a note on a goal", @"\bnote|writ|ملاحظ|اكتب|سجل|دون|دوّن", "my_journey"),
        ["start_session"] = new("start a practice session of a goal", @"start|begin|ابدأ|ابدا|إبدأ|بلش|بلّش|شغل|شغّل", "my_journey"),
        ["pause_session"] = new("pause the practice session", @"pause|stop|hold|وقف|وقّف", "my_journey"),
        ["resume_session"] = new("continue a paused practice session", @"resume|continue|كمل|كمّل|استمر|تابع|ارجع|رجع", "my_journey"),
        ["extend_session"] = new("add minutes to the practice session", @"extend|\badd\b|more|longer|زيد|مدد|مدّد|ضيف|ضف", "my_journey"),
        ["end_session"] = new("end the practice session", @"\bend\b|finish|stop|done|خلص|نهي|وقف|وقّف|سكر", "my_journey"),
        ["send_message"] = new("send a message to the HobbyHub team, also about a class or another subject: text = the message", @"send|writ|messag|tell|contact|\bask\b|بعت|بعث|رسل|رسال|راسل|اكتب|احك|خبر", "contact"),
        ["change_name"] = new("change their own name", @"change|update|\bset\b|edit|call me|name is|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|اسمي", "my_profile"),
        ["change_phone"] = new("change their own phone number", @"change|update|\bset\b|\badd\b|edit|number is|phone is|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|حط|ضيف|ضف|رقمي", "my_profile"),
        ["change_photo"] = new("change or add their own profile picture", @"photo|picture|image|صورة|صوره|صورتي", "my_profile"),
        ["read_notifications"] = new("mark all notifications as read", @"read|clear|\bmark|مقروء|اقر|قرأ|علم|علّم", "notifications")
    };

    // Actions that only open their page: accepting or declining an offer, paying, publishing, the picture and the payout account.
    public static readonly IReadOnlyDictionary<string, HobiAction> Organizer = new Dictionary<string, HobiAction>
    {
        ["send_message"] = new("send a message to HobbyHub, also about one of their classes", @"send|writ|messag|tell|contact|\bask\b|repl|answer|بعت|بعث|رسل|رسال|راسل|اكتب|احك|خبر|اسأل|اسال|رد|جاوب", "messages"),
        ["ask_changes"] = new("ask HobbyHub to change the offer they got for a class: text = what to change", @"offer|chang|عرض|تعديل|عدل|عدّل|غير|غيّر", "my_classes"),
        ["answer_offer"] = new("accept or decline an offer", @"accept|agree|approve|declin|refuse|reject|اقبل|قبول|موافق|وافق|ارفض|رفض", "my_classes"),
        ["pay_fee"] = new("pay a publishing fee", @"\bpay|ادفع|دفع|سدد", "payments"),
        ["add_class"] = new("add or publish a new class, event or training", @"\badd\b|publish|creat|new|offer|ضيف|ضف|أضف|اضف|انشر|نزل|اعمل|جديد", "add_class"),
        ["change_payout_account"] = new("change the bank account, wallet or IBAN that gets their money", @"account|bank|iban|wallet|cliq|حساب|بنك|آيبان|ايبان|محفظ|كليك", "profile"),
        ["change_business_name"] = new("change the name of their business or studio", @"change|update|\bset\b|edit|rename|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي", "profile"),
        ["change_name"] = new("change the name of the contact person, their own name", @"change|update|\bset\b|edit|call me|name is|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|اسمي", "profile"),
        ["change_phone"] = new("change their own phone number", @"change|update|\bset\b|edit|number is|phone is|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|حط|رقمي", "profile"),
        ["change_photo"] = new("change or add their own profile picture", @"photo|picture|image|صورة|صوره|صورتي", "profile"),
        ["read_notifications"] = new("mark all notifications as read", @"read|clear|\bmark|مقروء|اقر|قرأ|علم|علّم", "notifications")
    };

    // Actions that only open their page: the payment of an organizer, new dates, pictures and common questions.
    public static readonly IReadOnlyDictionary<string, HobiAction> Admin = new Dictionary<string, HobiAction>
    {
        ["deactivate_member"] = new("deactivate, block or stop the account of a member", @"deactivat|disabl|block|\bban\b|suspend|\bstop|وقف|وقّف|أوقف|اوقف|عطل|عطّل|احظر|حظر|بلوك|جمد|جمّد", "accounts"),
        ["activate_member"] = new("activate the account of a member again", @"\bactivat|reactivat|enable|unblock|unban|فعل|فعّل|تفعيل|رجع|رجّع|شغل|شغّل|فك", "accounts"),
        ["add_member"] = new("add a new member account: text = the name", @"\badd\b|creat|invite|new|ضيف|ضف|أضف|اضف|اعمل|أنشئ|جديد", "accounts"),
        ["answer_message"] = new("answer a message that somebody sent to HobbyHub: name = the sender, text = the answer", @"answer|repl|respond|\btell|رد|جاوب|أجب|اجب|احك|قول", "messages"),
        ["archive_message"] = new("archive or delete a message that somebody sent to HobbyHub", @"archiv|delet|remov|أرشف|ارشف|احذف|امسح|شيل", "messages"),
        ["read_messages"] = new("mark all messages of the inbox as read", @"clear|\bmark|مقروء|علم|علّم", "messages"),
        ["write_to_organizer"] = new("write a message to an organizer about their class: name = the class or the organizer, text = the message", @"send|writ|messag|tell|contact|\bask\b|بعت|بعث|رسل|رسال|راسل|اكتب|احك|خبر|قول", "requests"),
        ["hide_post"] = new("hide a community post: name = its writer or its words", @"\bhid|remov|delet|take down|خفي|خبي|اخف|احذف|امسح|شيل|نزل", "communities"),
        ["show_post"] = new("show a hidden post again", @"show|unhide|restore|bring back|رجع|رجّع|أظهر|اظهر|بين|بيّن", "communities"),
        ["hide_reply"] = new("hide a reply or comment in a community", @"\bhid|remov|delet|take down|خفي|خبي|اخف|احذف|امسح|شيل|نزل", "communities"),
        ["show_reply"] = new("show a hidden reply again", @"show|unhide|restore|bring back|رجع|رجّع|أظهر|اظهر|بين|بيّن", "communities"),
        ["close_community"] = new("hide a whole community", @"\bhid|clos|archiv|خفي|خبي|اخف|سكر|سكّر|أغلق|اغلق|أرشف|ارشف", "communities"),
        ["open_community"] = new("show a hidden community again", @"show|open|unhide|restore|رجع|رجّع|افتح|أظهر|اظهر", "communities"),
        ["delete_hobby"] = new("delete a hobby that nobody uses yet, with its empty community", @"delet|remov|احذف|أحذف|حذف|امسح|مسح|شيل", "hobbies"),
        ["archive_hobby"] = new("archive a hobby, so it leaves the website", @"archiv|remov|delet|\bhid|أرشف|ارشف|احذف|امسح|شيل|خفي|اخف", "hobbies"),
        ["restore_hobby"] = new("bring an archived hobby back", @"restor|bring back|unarchive|show|رجع|رجّع|أعد|اعد|استرجع|أظهر|اظهر", "hobbies"),
        ["change_name"] = new("change the administrator's own name", @"change|update|\bset\b|edit|call me|name is|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|اسمي", "dashboard"),
        ["read_notifications"] = new("mark all notifications as read", @"notif|إشعار|اشعار|تنبيه", "notifications"),
        ["review_request"] = new("show all details of an organizer's request or offer, and the next step", @"request|offer|detail|review|show|open|طلب|عرض|تفاصيل|راجع|افتح", "requests"),
        ["prepare_offer"] = new("prepare the offer for a request", @"prepar|\bready|offer|جهز|جهّز|حضر|حضّر|عرض", "requests"),
        ["send_offer"] = new("send a prepared offer to its organizer", @"\bsend|ابعث|ابعت|بعث|بعت|رسل", "requests"),
        ["edit_request"] = new("change the price, seats, title, description or home page of an organizer's class that is not published yet", @"change|update|\bset\b|edit|make|rename|\bput|remove|\btake|\badd|feature|ضيف|ضف|زيل|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|ارفع|نزل|زيد|حط|شيل", "requests"),
        ["publish_request"] = new("publish a class or event that is ready", @"publish|انشر|أنشر|نشر", "requests"),
        ["close_request"] = new("close the request of an organizer because its dates passed", @"clos|سكر|سكّر|أغلق|اغلق|غلق", "requests"),
        ["pay_organizer"] = new("open the page that pays an organizer for a finished class", @"\bpay|transfer|settle|ادفع|دفع|حول|حوّل|تحويل", "payments"),
        ["change_prices"] = new("change the commission of HobbyHub, the daily price of the home page, or the daily publishing price of free classes", @"change|update|\bset\b|edit|make|rais|lower|increas|reduc|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|ارفع|أرفع|نزل|حط", "prices"),
        ["change_colour"] = new("change a colour of the website: main, accent, background or text", @"colou?r|background|#[0-9a-f]{6}|لون|ألوان|الوان|خلفية|" + HobiOrderWords.ColourSwap, "website"),
        ["restore_colour"] = new("bring the original colours of the website back", @"restor|bring back|reset|return|undo|original|رجع|رجّع|أعد|اعد|أصلي|اصلي", "website"),
        ["change_text"] = new("change a text on a page of the website: text = the new words", @"change|update|\bset\b|edit|make|replace|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|حط", "website"),
        ["restore_text"] = new("bring the original text of a page back", @"restor|bring back|reset|return|undo|original|رجع|رجّع|أعد|اعد|أصلي|اصلي", "website"),
        ["add_hobby"] = new("add a new hobby: text = its name", @"\badd\b|creat|new|ضيف|ضف|أضف|اضف|اعمل|جديد", "hobbies"),
        ["edit_hobby"] = new("rename a hobby or change its description: text = the new words", @"change|update|\bset\b|edit|rename|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|سمي|سمّي", "hobbies"),
        ["add_category"] = new("add a new category of hobbies: text = its name", @"\badd\b|creat|new|ضيف|ضف|أضف|اضف|اعمل|جديد", "hobbies"),
        ["edit_category"] = new("rename a category: text = the new name", @"change|update|\bset\b|edit|rename|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|سمي|سمّي", "hobbies"),
        ["delete_category"] = new("delete a category that has no hobbies", @"delet|remov|احذف|أحذف|حذف|امسح|مسح|شيل", "hobbies"),
        ["archive_category"] = new("archive a category with its hobbies", @"archiv|remov|delet|\bhid|أرشف|ارشف|احذف|امسح|شيل|خفي|اخف", "hobbies"),
        ["restore_category"] = new("bring an archived category back", @"restor|bring back|unarchive|show|unhide|رجع|رجّع|أعد|اعد|استرجع|أظهر|اظهر", "hobbies"),
        ["edit_community"] = new("rename a community or change its description: text = the new words", @"change|update|\bset\b|edit|rename|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|سمي|سمّي", "communities"),
        ["edit_website"] = new("change pictures, common questions or quiz questions of the website", @"change|update|\bset\b|edit|make|\badd\b|غير|غيّر|عدل|عدّل|خلي|ضيف|ضف", "website")
    };

    public static IReadOnlyDictionary<string, HobiAction> For(string role) => role switch
    {
        AccountRoles.Admin => Admin,
        AccountRoles.Organizer => Organizer,
        AccountRoles.User => Member,
        _ => new Dictionary<string, HobiAction>()
    };

    // The model chooses the action, but the message itself has to ask for it.
    // "How do I join a community?" and "did I book it?" are questions, so nothing changes.
    public static bool IsAskedFor(string role, string action, string message, string written, bool isAnswer) =>
        For(role).TryGetValue(action, out var known) && Has(written, known.Words) && !IsForSomebodyElse(role, action, written) &&
        !Has(message, @"^\s*(please )?(don.?t|do not|never)\b|^\s*لا ت|^[^:]*\b(i )?(don.?t|do not) want to\b|^\s*(ما|مش) بدي") &&
        (isAnswer || !Has(message, @"^\s*(how|what|when|where|why|which|who|did|do i|do you|does|am i|is|are|was|have i|should)\b|" +
            @"^\s*(كيف|شو|متى|ايمتى|إيمتى|وين|أين|اين|ليش|لماذا|مين|من الذي|كم|قديش|هل (?!(يمكن|تستطيع|تقدر|بتقدر|ممكن)))"));

    // "Change Omar's name to Bob" must never change the member's own name.
    private static bool IsForSomebodyElse(string role, string action, string written) =>
        action is "change_name" or "change_phone" && !Has(written, @"\b(my|me)\b|اسمي|إسمي|رقمي|رقم (تلفوني|هاتفي|موبايلي)|تلفوني|هاتفي|موبايلي|خليني") ||
        // The orders of the administrator are about other people. Hobi finds the account by its full name.
        role != AccountRoles.Admin && Has(written, @"\b(?!(it|that|let|here|what)['’])\w+['’]s (\w+ )?(account|profile|goals?|name|phone|number)\b|account of \w|\b(his|her|their) (account|profile|goals?|name|phone|number)\b|(ل|ب|من |)حساب (?!ي)[ء-ي]{3,}|(اسم|رقم|أهداف|اهداف) (عمر|غيري|حدا|شخص)");

    // A booking cannot be cancelled on the website, so he says it before anything else.
    public static bool IsCancelBooking(string message) =>
        Has(message, @"\bcancel\b.*\b(book|class|event|training|place|seat|reserv)|(الغ|إلغ|ألغ|كنسل)\S* .*(حجز|كلاس|دور|فعالي|تدريب|مقعد)");

    // Only a message that can be an order gets the actions at all.
    public static bool MayBeOrder(string role, string message, string written, bool isAnswer) => For(role).Keys.Any(action => IsAskedFor(role, action, message, written, isAnswer));

    // "Which goal?" "The guitar one." Together the messages say what to do. IsAnswer = he asked something just before.
    public static (string Written, bool IsAnswer) Written(string message, List<HobiLine> history)
    {
        List<string> lines = [message];
        for (var place = history.Count - 1; place > 0; place -= 2)
        {
            if (history[place].FromMe || !history[place].Text!.Contains(AskedMark) || !history[place - 1].FromMe) break;
            lines.Insert(0, history[place - 1].Text!);
        }
        return (string.Join("\n", lines), lines.Count > 1);
    }

    // The action that waits for an answer, from the line that Hobi kept in the chat. Null = he asked nothing just before.
    public static (string Action, bool WantsText)? Waiting(string role, List<HobiLine> history)
    {
        if (history.LastOrDefault() is not { FromMe: false, Text: { } line } || Regex.Match(line, @"\[(?<action>\w+)(?<text> text)?\]$") is not { Success: true } match) return null;
        return For(role).ContainsKey(match.Groups["action"].Value) ? (match.Groups["action"].Value, match.Groups["text"].Success) : null;
    }

    // The start of the button that says "yes, this is the text".
    public static string YesMark(bool arabic) => arabic ? "نعم: " : "Yes: ";

    // A short answer such as "Crochet a Winter Scarf", and not a new question or order.
    public static bool IsShortAnswer(string message) => message.Contains(" – ") || message.Split(' ').Length <= 8 && !message.Contains('?') && !message.Contains('؟') &&
        !Has(message, @"^\s*(show|list|open|find|give|tell|how|what|when|where|who|which|why|is|are|do|does|did|can|i want)\b|^\s*(شو|كم|قديش|وين|مين|متى|كيف|ليش|هل|بدي|اعرض|ورجيني|أرني|ارني|افتح|احكيلي)(\s|$)");

    // "Never mind" after a question of Hobi.
    public static bool IsNoThanks(string message) =>
        Has(message, @"^\s*(no|nope|cancel|stop|never ?mind|forget it|no thanks|لا|لأ|بلاش|خلص|انسى|إلغاء|الغاء|مش مهم|ولا اشي|ولا إشي)( thanks| thank you| it| شكرا| شكرًا| خلص| بلاش)?\s*[.!]*\s*$");

    // Hobi asked "What is the name of the new member?" and the person wrote another order instead. Then the earlier messages do not count.
    public static string WrittenFor(string role, string action, string message, string written) =>
        For(role).TryGetValue(action, out var known) && written.Length > message.Length && !Has(written[..^message.Length], known.Words) ? message : written;

    // An account is never deleted, because its bookings and receipts stay.
    public static bool IsDeleteAccount(string message) => Has(message, @"^\s*(please )?(delete|remove|erase)\b.*\b(account|accounts|member|members|user|users)\b|^\s*(احذف|احذفي|إحذف|امسح|امسحي|شيل)\S* .*(حساب|عضو|أعضاء|اعضاء)");

    // The email is the login name, so the website does not change it.
    public static bool IsChangeEmail(string message) => Has(message, @"^\s*(please |can you |i want to |بدي )?(change|update|edit|غير|غيّر|أغير|اغير|عدل|عدّل)\b[^:]*\b(my|the)? ?(e-?mail|ايميل|إيميل|بريد)");

    // Orders that only the administrator can give, written by somebody else. Hobi has no such action for them; this makes him say it clearly.
    public static bool IsAdminOrder(string message) =>
        OnlyAdmin.Contains(HobiOrderWords.AdminOrder(message)) && !Has(message, @"\b(my|goal|step|post|note|class|event|offer)\b|هدف|خطوة|ملاحظة|منشور|بوست|كلاس|دورة|عرض|صورتي") ||
        Has(message, @"^\s*(please |can you |could you )?(deactivate|reactivate|activate|suspend|ban|block)\b(?!.*\bmy\b)|^\s*(please |can you |could you )?(hide|archive|restore)\b.*\b(post|reply|community|hobby|message|member)|^\s*(وقف|وقّف|أوقف|اوقف|عطل|عطّل|احظر|فعل|فعّل)\s+(حساب|عضو|العضو)\s*(?!ي\b)|^\s*(أرشف|ارشف|اخفي|أخفي|خبي)\s");

    // Orders about the website itself, its prices, categories and accounts.
    private static readonly string[] OnlyAdmin = ["change_prices", "change_colour", "restore_colour", "change_text", "restore_text", "add_member", "add_category", "edit_category", "archive_category", "delete_category", "restore_category", "edit_community", "close_community", "open_community"];

    // "Book me the chess evening" is an order, also when the model chose the search.
    private static bool IsBookingOrder(string message) =>
        Has(message, @"^\s*(please |hobi,? |can you |could you |i want to |i would like to |i.d like to )*(book|reserve|enrol|sign me up)\b|(^|\s)(احجز|إحجز|احجزلي|إحجزلي|سجلني|سجّلني)(\s|$)") &&
        !Has(message, @"communit|مجتمع") && IsAskedFor(AccountRoles.User, "book_class", message, message, isAnswer: false);

    // "Open the payment page for the hike" and "بدي أدفع": the page of the payment opens.
    private static bool IsPayingOrder(string message) =>
        Has(message, @"^\s*(please |can you |i want to )*(pay (for|the)|(open|go to|take me to) .*\bpayment)\b|^\s*(بدي |ممكن |لو سمحت )*(ادفع|أدفع|(ا?فتح|إفتح)\S* .*الدفع)");

    // The model sometimes only reads the data when the message is clearly an order. Null = leave its choice.
    public static string? ClearOrder(string message) => IsBookingOrder(message) || IsPayingOrder(message) ? "book_class" :
        Has(message, @"^\s*(i |i.ve |i have |we )?(just )?(finished|completed|did)\b.*\bstep\b|^\s*(خلصت|خلّصت|أنهيت|انهيت|كملت|كمّلت|عملت).*خطوة") ? "complete_step" :
        Has(message, @"^\s*(please |can you |i want to )*((send|write)( a)? message\b|write to hobbyhub|tell hobbyhub)|^\s*(بدي |ممكن )?[أاإ]?(بعث|بعت|بعتلي|رسل|كتب) (رسالة|مسج)") && !Has(message, @"communit|مجتمع") ? "send_message" : null;

    // The same for the organizer and the administrator, whose orders are in HobiOrderWords.
    public static string? ClearWorkspaceOrder(string role, string message) => role switch
    {
        AccountRoles.Organizer when Has(message, @"^\s*(please |can you |i want to )*((send|write)( a)? message|write to hobbyhub|(reply|answer|respond) to|tell hobbyhub)|^\s*(بدي |ممكن )?[أاإ]?(ابعث|ابعت|ابعتلي|بعت|بعث|ارسل|رسل|اكتب|كتب) (رسالة|مسج)|^\s*(رد|ردّ|ردي|جاوب) على") => "send_message",
        AccountRoles.Admin => HobiOrderWords.AdminOrder(message),
        _ => null
    };

    // The action of a message that needs no model: a clear order, or the short answer to Hobi's own question. Null = the model has to read it.
    public static string? KnownOrder(string role, string message, (string Action, bool WantsText)? waiting)
    {
        if (role is not (AccountRoles.Organizer or AccountRoles.Admin) || HobiReadyQuestions.Find(message, role) is not null) return null;
        if (ClearWorkspaceOrder(role, message) is { } clear)
            // "Archive chess and change the commission to 10%" has two orders, and the model finds both.
            return Regex.Split(message, @"\s(?:and then|and also|and|then|also|وكمان|وبعدين|وبعدها|ثم)\s", RegexOptions.IgnoreCase).Skip(1).Any(part => ClearWorkspaceOrder(role, part) is not null) ? null : clear;
        // A text that goes to another person is checked by the model first, because it could be a question to Hobi.
        var goesToSomebody = waiting?.Action is "send_message" or "write_to_organizer" or "answer_message" or "ask_changes" or "close_request";
        return role == AccountRoles.Admin && waiting is { } asked && !(asked.WantsText && goesToSomebody) && IsShortAnswer(message) ? asked.Action : null;
    }

    // "Add a goal to learn chess openings" = "learn chess openings". Null = the goal is not in the message.
    public static string? GoalIn(string message)
    {
        var match = Regex.Match(message, @"(?:\bgoal\s*(?:to|:|called|named|for)|هدف\S*\s*(?:جديد\s*)?(?:إني|اني|أن|ان|:|اسمه))\s+(?<goal>.{4,100})$", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        return match.Success ? match.Groups["goal"].Value.Trim() : null;
    }

    // The words after ":" or between quotes are exactly what has to be written.
    public static string? Quoted(string message)
    {
        var match = Regex.Match(message, "[\"“«](?<text>.+)[\"”»]", RegexOptions.Singleline);
        if (!match.Success) match = Regex.Match(message, @":\s+(?<text>.+)$", RegexOptions.Singleline);
        return match.Success && match.Groups["text"].Value.Trim() is { Length: > 0 } text ? text : null;
    }

    // True when the person wrote these words. Words that the model made up are never published in somebody's name.
    public static bool IsOwnText(string text, string written) =>
        HobiDetails.Plain(text) is { Length: > 0 } plain ? $" {HobiDetails.Plain(written)} ".Contains($" {plain} ") : written.Contains(text.Trim());

    // Only the person's own words are sent or saved. Null = there are no words yet. The newest message first, and each message alone.
    public static string? OwnText(HobiOrder order, string message, string written)
    {
        if (order.TextIsMessage) return message;
        if (written.Split('\n').Reverse().Prepend(message).Select(Quoted).FirstOrDefault(words => words is not null) is { } quoted) return quoted;
        if (order.Action is "send_message" or "write_to_organizer" or "answer_message" or "ask_changes" && written.Split('\n').Reverse().Select(HobiOrderWords.MessageIn).FirstOrDefault(words => words is not null) is { } said) return said;
        // "Send a message to HobbyHub" is only the order. It has no words to send yet.
        var isOrder = order.Text is { } words && (message == written && HobiDetails.Plain(words) == HobiDetails.Plain(message) || Has(words, @"^\s*(a |the )?(message|reply|answer|note|post|رسالة|رد|ملاحظة|منشور)(\s+(to|in|on|for|ل|إلى|الى|على)\b.*)?\s*$"));
        if (!isOrder && order.Text is { Length: > 0 } text && IsOwnText(text, written)) return text;
        return order.Action is "change_name" or "change_business_name" ? NewNameIn(message) ?? HobiOrderWords.NewValueIn(message) : null;
    }

    // The actions whose message has words to write. For all others the whole message says what is meant.
    public static bool HasText(string action) => action is "send_message" or "write_to_organizer" or "answer_message" or "ask_changes" or "close_request" or "change_name" or "change_business_name" ||
        action.StartsWith("add_") || action.StartsWith("edit_") || action.StartsWith("write_");

    // "Change my name to Sami Khalil" = "Sami Khalil"
    public static string? NewNameIn(string message)
    {
        var match = Regex.Match(message, @"(?:\bname\b.*?\b(?:to|is)|\bcall me|(?:اسم)\S*(?:\s+\S+)?\s+(?:ل|لـ|إلى|الى))\s+(?<name>[^.!?؟]{2,150})\s*[.!]?$", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups["name"].Value.Trim() : null;
    }

    // "the first step", "step 3", "الخطوة الأخيرة". Zero = the next open one, null = no place was named.
    public static int? StepPlace(string message, int count)
    {
        if (Regex.Match(message, @"(step|خطوة|الخطوة)\s*(number |رقم )?(?<number>\d{1,2})\b", RegexOptions.IgnoreCase) is { Success: true } match) return int.Parse(match.Groups["number"].Value);
        return Has(message, @"\bfirst\b|(ال)?(أولى|اولى|أول|اول)( |$)") ? 1 : Has(message, @"\bsecond\b|الثانية|التانية|ثاني|تاني") ? 2 :
            Has(message, @"\bthird\b|الثالثة|التالتة|ثالث|تالت") ? 3 : Has(message, @"\blast\b|الأخيرة|الاخيرة|آخر|اخر") ? count :
            Has(message, @"\bnext\b|التالية|الجاي|القادمة") ? 0 : null;
    }

    public static bool Has(string message, string words) => Regex.IsMatch(message, words, RegexOptions.IgnoreCase);
}
