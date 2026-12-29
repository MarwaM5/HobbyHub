using System.Text.RegularExpressions;
using Hobby_Hub.ViewModels.Hobi;

namespace Hobby_Hub.Services.Hobi;

// One thing the member asked Hobi to do. Text = the words to write, or the new name.
public record HobiOrder(string Action, string? Hobby, string? Text, string? Step, List<string> Steps, int? Minutes, string? Reaction);

// Help = what the model reads. Words = the message must have one of them. Page = where the member can do it alone.
public record HobiAction(string Help, string Words, string Page);

// The list of everything Hobi may do for a member. What is not here, he cannot do.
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
        ["book_class"] = new("book a class, event or training, also a paid one", @"\bbook|reserv|sign me|enrol|register|\bjoin|get me|حجز|سجل|اشترك", "classes"),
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
        ["send_message"] = new("send a message to the HobbyHub team", @"send|writ|messag|tell|contact|\bask\b|بعت|بعث|رسل|رسال|راسل|اكتب|احك|خبر", "contact"),
        ["change_name"] = new("change their own name", @"change|update|\bset\b|edit|call me|name is|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|اسمي", "my_profile"),
        ["change_phone"] = new("change their own phone number", @"change|update|\bset\b|\badd\b|edit|number is|phone is|غير|غيّر|عدل|عدّل|بدل|بدّل|خلي|حط|ضيف|ضف|رقمي", "my_profile"),
        ["read_notifications"] = new("mark all notifications as read", @"read|clear|\bmark|مقروء|اقر|قرأ|علم|علّم", "notifications")
    };

    // The model chooses the action, but the message itself has to ask for it.
    // "How do I join a community?" and "did I book it?" are questions, so nothing changes.
    public static bool IsAskedFor(string action, string message, string written, bool isAnswer) =>
        Member.TryGetValue(action, out var known) && Has(written, known.Words) && !IsForSomebodyElse(action, written) && !Has(message, @"^\s*(please )?(don.?t|do not|never)\b|^\s*لا ت") &&
        (isAnswer || !Has(message, @"^\s*(how|what|when|where|why|which|who|did|do i|do you|does|am i|is|are|was|have i|should)\b|" +
            @"^\s*(كيف|شو|متى|ايمتى|إيمتى|وين|أين|اين|ليش|لماذا|مين|من الذي|كم|قديش|هل (?!(يمكن|تستطيع|تقدر|بتقدر|ممكن)))"));

    // "Change Omar's name to Bob" must never change the member's own name.
    private static bool IsForSomebodyElse(string action, string written) =>
        action is "change_name" or "change_phone" && !Has(written, @"\b(my|me)\b|اسمي|إسمي|رقمي|رقم (تلفوني|هاتفي|موبايلي)|تلفوني|هاتفي|موبايلي|خليني") ||
        Has(written, @"\b(?!(it|that|let|here|what)['’])\w+['’]s (\w+ )?(account|profile|goals?|name|phone|number)\b|account of \w|\b(his|her|their) (account|profile|goals?|name|phone|number)\b|(ل|ب|من |)حساب (?!ي)[ء-ي]{3,}|(اسم|رقم|أهداف|اهداف) (عمر|غيري|حدا|شخص)");

    // A booking cannot be cancelled on the website, so he says it before anything else.
    public static bool IsCancelBooking(string message) =>
        Has(message, @"\bcancel\b.*\b(book|class|event|training|place|seat|reserv)|(الغ|إلغ|ألغ|كنسل)\S* .*(حجز|كلاس|دور|فعالي|تدريب|مقعد)");

    // Only a message that can be an order gets the actions at all.
    public static bool MayBeOrder(string message, string written, bool isAnswer) => Member.Keys.Any(action => IsAskedFor(action, message, written, isAnswer));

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

    // "Book me the chess evening" is an order, also when the model chose the search.
    private static bool IsBookingOrder(string message) =>
        Has(message, @"^\s*(please |hobi,? |can you |could you |i want to |i would like to |i.d like to )*(book|reserve|enrol|sign me up)\b|(^|\s)(احجز|إحجز|احجزلي|إحجزلي|سجلني|سجّلني)(\s|$)") &&
        !Has(message, @"communit|مجتمع") && IsAskedFor("book_class", message, message, isAnswer: false);

    // The model sometimes only reads the data when the message is clearly an order. Null = leave its choice.
    public static string? ClearOrder(string message) => IsBookingOrder(message) ? "book_class" :
        Has(message, @"^\s*(i |i.ve |i have |we )?(just )?(finished|completed|did)\b.*\bstep\b|^\s*(خلصت|خلّصت|أنهيت|انهيت|كملت|كمّلت|عملت).*خطوة") ? "complete_step" :
        Has(message, @"^\s*(please )?(send|write) (a )?message\b|^\s*(ابعث|ابعت|ابعتلي|ارسل|أرسل|اكتب) رسالة") && !Has(message, @"communit|مجتمع") ? "send_message" : null;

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
