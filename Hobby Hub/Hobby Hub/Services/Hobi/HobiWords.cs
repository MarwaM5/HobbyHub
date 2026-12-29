using System.Text.RegularExpressions;

namespace Hobby_Hub.Services.Hobi;

// The model sometimes forgets a word such as "most", "events" or "tomorrow". The message itself has it, so the website looks again.
public static class HobiWords
{
    // These words mean exactly one detail, so they come before what the model chose.
    private static readonly (string Words, string[] Facts)[] Sure =
    [
        (@"members?( \w+)? (paid|pay)|دفع(وا)? (الأعضاء|الاعضاء)", ["members_paid"]),
        (@"expensive|cheapest|أغلى|اغلى|أرخص|ارخص", ["you_paid", "price"]),
        (@"\bearn|ربح|كسبت", ["your_part", "organizer_part"]),
        (@"commission|hobbyhub (take|took|keep|keeps|kept)|عمول|(أخذ|اخذ) hobbyhub", ["hobbyhub_part"]),
        (@"when did i book|متى حجزت|ايمتى حجزت|إيمتى حجزت", ["booked_on"]),
        (@"how many .*book|(most|fewest|least) booking|كم .*(حاجز|حجز|حجوز)", ["booked", "bookings"]),
        (@"(seats?|spots?|places?) .*left|left .*(seats?|spots?)|(مقعد|مقاعد|محل) .*(ضايل|ضل|باقي|متبق|فاضي)|(ضايل|ضل|باقي) .*(مقعد|مقاعد)", ["seats_left"]),
        (@"(still|left|waiting) .*(send|sent)|to send|(ضايل|باقي|لازم) .*(نبعت|نرسل|نحول|نحوّل|ندفع)", ["to_send"]),
        (@"waiting for (the )?(payment|fee)|not paid|unpaid|مش مدفوع|غير مدفوع", ["fee_due"]),
        (@"^(?!.*(not paid|unpaid|not yet)).*(fees? .*\bpaid|paid .*\bfees?)|رسوم .*(المدفوعة|دفعنا|اندفعت)|(دفعت|دفعنا) .*رسوم", ["fee_paid"]),
        (@"home ?page|الرئيسية", ["on_home_page"]),
        (@"e-?mail|إيميل|ايميل|بريد", ["email"]), (@"phone|mobile|\bnumber of (the )?(member|user|organi[sz]er)\b|رقم (ال)?(هاتف|تلفون|تليفون|موبايل|جوال)|رقمه|رقمها|تلفون", ["phone"]),
        (@"(booking|registration) .{0,12}clos|clos\w* .{0,12}booking|(يسكر|يغلق|يقفل|يُغلق|بسكر) الحجز", ["booking_closes"]),
        (@"when .*publish|publish.* (on|date)|متى .*(نشر|انتشر|نُشر)", ["published_on"]),
        (@"contact person|الشخص المسؤول", ["contact_person"]),
        (@"practi[sc]e|تدرّ?بت", ["practised"])
    ];

    // These may mean something else too, so they count only when the model chose no detail.
    private static readonly (string Words, string[] Facts)[] Maybe =
    [
        (@"\bwhere\b|\bonline\b|وين|أين|اين", ["place"]),
        (@"\bwhen\b|what (time|day|date)|متى|إيمتى|ايمتى|أي ساعة|اي ساعة", ["date"]), (@"\bcheap\b|\bprice|سعر", ["price", "you_paid"]),
        (@"\bpaid\b|\bpay\b|\bspen[dt]\b|دفعت", ["you_paid"])
    ];

    private static readonly (string Words, string Period)[] Periods =
    [
        (@"\btomorrow\b|بكرا|بكرة|غدا|غدًا", "tomorrow"), (@"\btoday\b|\bاليوم", "today"),
        (@"\blast week\b|(الأسبوع|الاسبوع) الماضي", "last_week"), (@"\bthis week\b|(هذا|هاد|هاي) (الأسبوع|الاسبوع)|هال(أ|ا)سبوع", "this_week"),
        (@"\blast month\b|الشهر الماضي|الشهر اللي (فات|راح)", "last_month"), (@"\bthis month\b|(هذا|هاد) الشهر|هالشهر", "this_month"), (@"\bthis year\b|(هذه|هاي) السنة|هالسنة", "this_year")
    ];

    // workspace = an organizer or the administrator, whose classes have states such as open and closed.
    public static HobiRequest Complete(HobiRequest request, string message, bool workspace)
    {
        var sure = Sure.Where(row => Has(message, row.Words)).SelectMany(row => row.Facts).ToList();
        // The words in the message name a known detail, so "other" was a mistake.
        var facts = sure.Count > 0 ? sure.Concat(request.Facts.Where(fact => fact is not ("price" or HobiTools.OtherDetail))).Distinct().ToList()
            : request.Facts.Count > 0 && request.Facts is not [HobiTools.OtherDetail] ? request.Facts : Maybe.Where(row => Has(message, row.Words)).SelectMany(row => row.Facts).ToList();

        // "Where are my requests?" wants the list, not the place of each class.
        if (Has(message, @"where (are|is) my|وين (طلباتي|طلبي|حجوزاتي|إيصالاتي|ايصالاتي|رسائلي|أهدافي|اهدافي)")) facts.RemoveAll(fact => fact == "place");

        var pick = request.Pick ??
            (Has(message, @"\b(most|highest)\b|أكثر|اكثر|أعلى|اعلى|أغلى|اغلى") ? "highest" :
            Has(message, @"\b(least|lowest|cheapest|fewest)\b|أقل|اقل|أرخص|ارخص") ? "lowest" :
            Has(message, @"\b(latest|newest)\b|\blast (message|booking|class|event|member|one)\b|آخر|اخر") ? "latest" : null);

        // A kind counts only when the person wrote it. "The chess that I booked" is an event, whatever the model guessed.
        bool isClass = Has(message, @"\bclass|كلاس|دور"), isEvent = Has(message, @"\bevents?\b|فعالي"), isTraining = Has(message, @"\btrainings?\b|تدريب");
        List<string> kinds = !isClass && !isEvent && !isTraining ? [] :
            request.Kinds.Count == 0 && !isClass && isEvent != isTraining ? [isEvent ? "Event" : "Training"] : request.Kinds;

        // "Which class has the most bookings?" means any of them, also an event.
        if (pick is not null && kinds is ["Class"]) kinds = [];

        // A state counts only when the message has a word for one.
        var state = Has(message, @"open|full|clos|\bend|finish|over|wait|review|declin|reject|cancel|new|unread|read|done|complet|active|paus|progress|upcoming|past|paid|from|reply|answer|offer|" +
            @"مفتوح|ممتل|مغلق|سكر|انته|خلص|ينتظر|بانتظار|بستنا|مراجع|رفض|ملغ|جديد|مقروء|مكتمل|أنهي|انهي|نشط|متوقف|قادم|جاي|ساب|ماضي|مدفوع|من |رد|ردّ|عرض") ? request.State : null;
        if (workspace && Has(message, @"deactivat|inactive|موقوف|معطل")) state = "inactive";
        else if (workspace && state is null)
            state = Has(message, @"waiting for (the |an )?organizer|بانتظار المنظ") ? "waiting_for_organizer" : Has(message, @"\bopen\b|مفتوح") ? "open" : null;

        if (!workspace && state is null && Has(message, @"goals?.*(finish|complet)|(finish|complet)\w* .*goals?|(خلصت|أنهيت|انهيت|مكتمل) .*(هدف|أهداف|اهداف)|(هدف|أهداف|اهداف) .*(خلصت|أنهيت|انهيت|مكتمل)")) state = "done";

        // A period counts only when the message has a word for a time.
        var period = Periods.FirstOrDefault(row => Has(message, row.Words)).Period ??
            (Has(message, @"\b(day|week|month|year)\b|يوم|أسبوع|اسبوع|شهر|سنة") ? request.Period : null);
        return request with { Facts = facts, Pick = pick, Kinds = kinds, State = state, Period = period };
    }

    // "What do I have this week?" is about the sessions of a week. "How many bookings this week?" is about the bookings.
    public static bool IsAboutBookings(string message) => Has(message, @"\bbook|earn|paid|pay|حجز|حجوز|ربح|دفع");

    // "How much did I pay for it?" and "how many seats are left?" go on with the class of the earlier question.
    public static bool IsAboutEarlier(string message) =>
        Has(message, @"\b(it|its|her|his|she|he|that one|this one|that class|this class)\b|(^| )(منها|منه|إيميلها|ايميلها|إيميله|ايميله|رقمها|رقمه|فيها|فيه|إلها|الها|إله|عنها|عنه|هاي|هاد|هاذ|هي|هو)( |\?|؟|$)") ||
        Has(message, @"^(and |و ?)?(how many|كم) .*(seats?|spots?|مقعد|مقاعد)") && !Has(message, @"\b(all|my|classes|events|total)\b|كل|مجموع|دورات|كلاسات");

    // "How much did I spend in total?" is about the member's receipts, also when the model chose the search.
    public static bool IsAboutSpending(string message) => Has(message, @"\b(did|have) i (ever )?(spen[dt]|pay|paid)|\bi (spent|paid)\b|دفعت|صرفت");

    // "When did the hike end?" is about something the member did.
    public static bool IsAboutPast(string message) => Has(message, @"\b(did|was|ended|finished)\b|خلص|انتهى|انتهت|كان");

    // "What is the shoe size of Sami?" asks for something HobbyHub does not have here.
    public static bool IsUnknownDetail(HobiRequest request, string message) =>
        Has(message, @"\breviews\b|\bratings?\b|\breported\b|\bparking\b|\bvisitors?\b|\bviewe?[ds]?\b|password|payment method|طريقة (ال)?دفع|how old|\bage\b|تقييم|زوار|زيارات|مشاهدات|شاف|بلاغ|موقف سيار|مواقف سيار|كلمة (السر|المرور)|كم عمر") ||
        request.Facts is [HobiTools.OtherDetail] && !Sure.Concat(Maybe).Any(row => Has(message, row.Words)) &&
        // "How many communities do we have?" needs the list itself, not a detail.
        !Has(message, @"how many (communit|member|user|organi[sz]er|class|event|training|request|message|goal)|كم (مجتمع|عضو|منظ|كلاس|دور|فعالي|تدريب|طلب|رسال|هدف)");

    // "How many hobbies do we have?" is about the list of hobbies, whatever the model chose.
    public static bool IsHobbyCount(string message) =>
        Has(message, @"how (many|much) (hobb|categor)|كم (هواي|فئ|عدد الهواي)|عدد (الهواي|الفئ)") && !Has(message, @"\b(i|my|saved?|booked)\b|حفظ|محفوظ|محجوز|عندي");

    // "What hobbies are in the Creative category?" is not a search for classes.
    public static bool IsAboutHobbyList(string message) =>
        Has(message, @"(what|which) .*hobbies|(شو|ما|وش|أي|اي) .*(الهوايات|هوايات)") && !Has(message, @"\bclass|\bevent|training|كلاس|دور|فعالي|تدريب|\b(my|i)\b|محجوز|حجز");

    // The administrator's question names who it is about: "how many members", "كم منظّم".
    public static string AdminTopic(string message, string topic) =>
        Has(message, @"communit|مجتمع") ? "communities" :
        Has(message, @"who (has |have )?booked|مين (اللي )?(حجز|حاجز)|من حجز") ? "bookings" :
        topic == "bookings" && Has(message, @"(which|what) (class|event|training)\b.*\b(most|fewest|least)|(أكثر|اكثر|أقل|اقل) (كلاس|دور|فعالي|تدريب)") ? "classes" :
        topic == "popular_hobbies" && Has(message, @"\bclass|كلاس|دور") && !Has(message, @"hobb|هواي") ? "classes" :
        topic is not ("numbers" or "classes" or "money") ? topic :
        Has(message, @"how many (new |active )?(members|users)\b|كم (عضو|يوزر|مستخدم)") ? "members" :
        Has(message, @"how many (active )?organi[sz]ers\b|كم (منظ|جهة)") ? "organizers" : topic;

    private static bool Has(string message, string words) => Regex.IsMatch(message, words, RegexOptions.IgnoreCase);
}
