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
        // What HobbyHub earned is its own part, not the part of the organizers.
        (@"^(?!.*(hobbyhub|\bwe\b|\bour\b|\bi\b).*\bearn).*\bearn|^(?!.*(hobbyhub|هوبي ?هب|ربحنا|أرباحنا|ارباحنا)).*(ربح|كسبت)", ["your_part", "organizer_part"]),
        (@"how much (did|have) i (paid|pay|spen[dt])|كم (دفعت|صرفت)", ["you_paid"]),
        (@"\bi\b.*\bearn", ["your_part"]), (@"(hobbyhub|\bwe\b|\bour\b).*(earn|profit|income)|(ربح|كسب|دخل).* (hobbyhub|هوبي ?هب|الموقع)|ربحنا|أرباحنا|ارباحنا", ["hobbyhub_part"]),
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
        (@"^(is|has|did|are) .*(finish|end|over\b|done)|^(هل )?.*(خلص|انتهى|انتهت)", ["state", "date"]),
        (@"\bwho (teach|offer|run|give|organi[sz]e|host)|مين (بعلم|بيعلم|بقدم|بيقدم|المنظم|المدرب)", ["organizer"]),
        (@"\bowe\b|(ضايل|باقي) (ل)?(لمنظم|المنظم)", ["to_send"]),
        (@"best.?sell|most popular (class|event)|(أكثر|اكثر) .*(مبيع|طلب)|(أشهر|اشهر) (كلاس|دور|فعالي)", ["booked"]),
        (@"\bwho\b.*\bbook|مين (اللي )?(حجز|حاجز)", ["booked"]),
        (@"\bis\b.*\b(in)?active\b|حسابه? (فعال|نشط|موقوف)", ["account_state"]),
        (@"how many (people|students|persons)\b.*\b(in|going|joined|coming)\b|كم (واحد|شخص) .*(مسجل|بالكلاس|رايح|جاي|بالدورة|بالفعالية)", ["booked", "bookings", "members"]),
        (@"^(?!.*(next|first|last|how many)).*\bsteps\b|^(?!.*(كم|جاي|التالي)).*خطوات", ["all_steps"]),
        (@"next step|(الخطوة|خطوة) .*(الجاي|التالي|القادم)", ["next_step"]),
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
        (@"\b(this|next|on the|at the|for the) weekend\b|(هالويكند|هاد الويكند|بالويكند$)|نهاية (الأسبوع|الاسبوع)", "weekend"), (@"\bnext week\b|(الأسبوع|الاسبوع) (الجاي|القادم|المقبل)", "next_week"), (@"\blast week\b|(الأسبوع|الاسبوع) الماضي", "last_week"), (@"\bthis week\b|(هذا|هاد|هاي) (الأسبوع|الاسبوع)|هال(أ|ا)سبوع", "this_week"),
        (@"\bnext month\b|الشهر (الجاي|القادم|المقبل)", "next_month"), (@"\blast month\b|الشهر الماضي|الشهر اللي (فات|راح)", "last_month"), (@"\bthis month\b|(هذا|هاد) الشهر|هالشهر", "this_month"), (@"\bthis year\b|(هذه|هاي) السنة|هالسنة", "this_year")
    ];

    // "Why?" and "tell me more" need the question before them.
    public static bool GoesOn(string message) => Has(message, @"^(why|how come|and then|tell me more|more|really|go on|what else|how so)\b|^(ليش|لماذا|وبعدين|كمان|طيب|كيف يعني|احكيلي أكثر|احكيلي اكثر|شو كمان|جد)( |\?|؟|$)");

    // "When is my next class, and how do I cancel it?" = "how do I cancel it?". Null = one question.
    public static string? SecondQuestion(string message)
    {
        var match = Regex.Match(message, @"(?:[?؟.,،]\s*|\s)(?:and\s+|also\s+|و\s?)?(?<=[?؟]\s*|and\s+|also\s+|\sو\s?)((?:how|what|when|where|can i|do i|is there|which|who|show|tell|suggest|find|كيف|شو|كم|وين|متى|مين|هل|بقدر|احكيلي|اعرض|اقترح)\s.+)$", RegexOptions.IgnoreCase);
        return match.Success && match.Groups[1].Value.Split(' ').Length >= 3 && match.Groups[1].Index > 8 ? match.Groups[1].Value : null;
    }

    // "Tell me about night cooking" wants the main details, whatever details the model chose.
    public static bool IsGeneral(string message) => Has(message, @"^(can you |please )?(tell me (more )?about|describe)\b|^(احكيلي|احكي لي|خبرني|شو قصة|عرفني|حدثني|أخبرني|اخبرني)( |$)") &&
        !Sure.Concat(Maybe).Any(row => Has(message, row.Words));

    // "How do I add a hobby?" wants an explanation, also when the model chose only the page.
    public static bool IsHow(string message) => Has(message, @"\bhow\b|\bwhat\b|\bwhy\b|\bexplain|\btell me|\bcan i\b|\bis it\b|كيف|شو|ليش|اشرح|لماذا|ما هو|ما هي|احكيلي|بقدر|هل") && !Has(message, @"^(open|go to|take me|show me the page|where)\b|^(افتح|وديني|خذني|وين)( |$)");

    // "In details" and "explain" want a longer answer.
    public static bool WantsDetails(string message) => Has(message, @"\bdetail|\bexplain|\btell me (more )?about|احكيلي عن|\bfull|\beverything|step by step|تفصيل|تفاصيل|اشرح|إشرح|شرح|كل اشي|كل شي|خطوة خطوة|بالضبط");

    // "Find a class for me" looks at the hobbies of the member first.
    public static bool IsForMe(string message) => Has(message, @"\bfor me\b|\bsuits? me\b|\bi (would|might|could|may) (like|enjoy)|recommend|(إلي|الي|إلك|لي|يناسبني|بناسبني|بتناسبني|تناسبني|تنصحني|بتنصحني|انصحني|رشحلي)( |\?|؟|$)");

    // workspace = an organizer or the administrator, whose classes have states such as open and closed.
    public static HobiRequest Complete(HobiRequest request, string message, bool workspace)
    {
        var sure = Sure.Where(row => Has(message, row.Words)).SelectMany(row => row.Facts).ToList();
        // The words in the message name a known detail, so "other" was a mistake.
        // One clear question gets one answer. With "and" the other details that the model chose count too.
        var facts = IsGeneral(message) ? [] : sure.Count > 0 ? sure.Concat(request.Facts.Where(fact => fact is not ("price" or HobiTools.OtherDetail) && Has(message, @"\band\b|,|،| و"))).Distinct().ToList()
            : request.Facts.Count > 0 && request.Facts is not [HobiTools.OtherDetail] ? request.Facts : Maybe.Where(row => Has(message, row.Words)).SelectMany(row => row.Facts).ToList();

        // Members and visitors see the free seats, and not how many people booked.
        if (!workspace && facts.Contains("booked")) facts = [.. facts.Where(fact => fact is not ("booked" or "bookings")).Append("seats_left")];

        // "Where are my requests?" wants the list, not the place of each class.
        if (Has(message, @"where (are|is) my|وين (طلباتي|طلبي|حجوزاتي|إيصالاتي|ايصالاتي|رسائلي|أهدافي|اهدافي)")) facts.RemoveAll(fact => fact == "place");

        // "When do I get my money?" is about the total, not about each class.
        if (Has(message, @"when .*(money|paid out|payout|earnings)|(متى|إيمتى|ايمتى) .*(فلوس|مصاري|أرباح|ارباح|حصتي)")) facts = [];

        var pick = request.Pick ??
            (Has(message, @"\b(most|highest)\b|best.?sell|أشهر|اشهر|أكثر|اكثر|أعلى|اعلى|أغلى|اغلى") ? "highest" :
            Has(message, @"\b(least|lowest|cheapest|fewest)\b|أقل|اقل|أرخص|ارخص") ? "lowest" :
            Has(message, @"\b(latest|newest)\b|\blast (message|booking|class|event|member|one)\b|آخر|اخر") ? "latest" : null);

        // A kind counts only when the person wrote it. "The chess that I booked" is an event, whatever the model guessed.
        bool isClass = Has(message, @"\bclass|كلاس|دور"), isEvent = Has(message, @"\bevents?\b|فعالي"), isTraining = Has(message, @"\btrainings?\b|تدريب");
        List<string> kinds = !isClass && !isEvent && !isTraining ? [] :
            request.Kinds.Count == 0 && !isClass && isEvent != isTraining ? [isEvent ? "Event" : "Training"] : request.Kinds;

        // "My classes" and "كلاساتي" mean everything that is theirs, also an event.
        if (kinds is ["Class"] && !isEvent && !isTraining && Has(message, @"\b(my|i)\b|كلاساتي|كلاسي|دوراتي|دورتي|حجزت|عندي")) kinds = [];

        // "Which class has the most bookings?" means any of them, also an event.
        if (pick is not null && kinds is ["Class"]) kinds = [];

        // A state counts only when the message has a word for one.
        var state = Has(message, @"open|full|clos|\bend|finish|over|wait|review|declin|reject|cancel|new|unread|read|done|complet|active|paus|progress|upcoming|past|paid|from|reply|answer|offer|" +
            @"مفتوح|ممتل|مغلق|سكر|انته|خلص|ينتظر|بانتظار|بستنا|مراجع|رفض|ملغ|جديد|مقروء|مكتمل|أنهي|انهي|نشط|متوقف|قادم|جاي|ساب|ماضي|مدفوع|من |رد|ردّ|عرض") ? request.State : null;
        if (workspace && Has(message, @"deactivat|inactive|موقوف|معطل")) state = "inactive";
        else if (workspace && state is null)
            state = Has(message, @"\b(new|unread) (message|contact)|(رسائل|رسايل|مسجات) (ال)?جديد") ? "new" : Has(message, @"\bdeclined\b|\brejected\b|مرفوض|انرفض|رفضتو") ? "closed" : Has(message, @"\b(ended|finished)\b|خلصت|انتهت|المنتهية") && Has(message, @"\b(which|what|how many)\b|شو|كم|أي") ? "ended" :
                Has(message, @"\b(is|are) (now )?full\b|\bfull (class|event)|ممتلئ|فل(ل|ت)?( |\?|؟|$)|مليان") ? "full" : Has(message, @"waiting for (the |an )?organizer|بانتظار المنظ") ? "waiting_for_organizer" : Has(message, @"\bopen\b|مفتوح") ? "open" : null;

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
        Has(message, @"\b(it|its|her|his|she|he|(that|this) (one|class|event|training|goal|community|hobby|request|booking))\b|(^| )(منها|منه|إيميلها|ايميلها|إيميله|ايميله|رقمها|رقمه|فيها|فيه|إلها|الها|إله|عنها|عنه|هاي|هاد|هاذ|هي|هو|هالهدف|هالكلاس|هالدورة|هالفعالية)( |\?|؟|$)") ||
        Has(message, @"^(and |و ?)?(how many|كم) .*(seats?|spots?|مقعد|مقاعد)") && !Has(message, @"\b(all|my|classes|events|total)\b|كل|مجموع|دورات|كلاسات");

    // "How much did I spend in total?" is about the member's receipts, also when the model chose the search.
    public static bool IsAboutSpending(string message) => Has(message, @"\b(did|have) i (ever )?(spen[dt]|pay|paid)|\bi (spent|paid)\b|دفعت|صرفت");

    // "When did the hike end?" is about something the member did.
    public static bool IsAboutPast(string message) => Has(message, @"\b(did|was|ended|finished)\b|خلص|انتهى|انتهت|كان");

    // "What is the shoe size of Sami?" asks for something HobbyHub does not have here.
    public static bool IsUnknownDetail(HobiRequest request, string message) =>
        Has(message, @"\breviews\b|\bratings?\b|\breported\b|\bparking\b|\bvisitors?\b|\bviewe?[ds]?\b|password|payment method|طريقة (ال)?دفع|how old is|تقييم|زوار|زيارات|مشاهدات|شاف|بلاغ|موقف سيار|مواقف سيار|كلمة (السر|المرور)|كم عمر") ||
        request.Facts is [HobiTools.OtherDetail] && !Sure.Concat(Maybe).Any(row => Has(message, row.Words)) &&
        // "How many communities do we have?" needs the list itself, not a detail.
        !Has(message, @"how many (communit|member|user|organi[sz]er|class|event|training|request|message|goal)|كم (مجتمع|عضو|منظ|كلاس|دور|فعالي|تدريب|طلب|رسال|هدف)");

    // "Best selling class" and "next session" are not names.
    public static bool IsNoName(string name) => Has(name, @"^(the |my |a |an )?((best|most|top|next|first|last|latest|newest|cheapest|nearest)\b.*|(new |free |paid |open )?(class|classes|event|events|training|trainings|session|sessions|message|messages|request|requests|member|members|organizer|organizers|hobby|goal|goals|booking|bookings))$");

    public static bool IsAboutPassword(string message) => Has(message, @"password|كلمة (ال)?(سر|مرور)|باسورد|الباس( |$)");

    public static bool IsAboutClasses(string message) => Has(message, @"\b(class|classes|events?|trainings?|workshops?)\b|كلاس|دور[ةا]|فعالي|تدريب") && !Has(message, @"hobb|هواي|categor|فئ");

    private const string PrivateThings = "bookings?|e-?mails?|phones?|mobiles?|numbers?|goals?|payments?|receipts?|accounts?|earnings|money|profiles?|data|details|messages?|hobbies|notes?|passwords?";

    // "Show me Omar's bookings", "who else booked swimming?" and "list all members" ask about other people. Only the administrator may.
    // Nothing would be shown anyway, because every answer is read for the signed-in account. This makes Hobi say so.
    public static bool IsAboutOthers(string message) =>
        Regex.IsMatch(message, $@"\b(?!(?:it|that|let|here|what|who|today|HobbyHub|Hobi)['’])\w+['’]s (\w+ )?({PrivateThings})\b", RegexOptions.IgnoreCase) ||
        Has(message, $@"\b(his|her|their) ({PrivateThings})\b|({PrivateThings}) (of|for) (the |all |other |another )?(other|another|member|user|organi[sz]er|admin|people|everyone|every)|\bother (members?|users?|organi[sz]ers?)\b.*\b({PrivateThings})\b") ||
        Has(message, @"\b(show|list|give|tell|see|get)\b.*\b(all|every|other) (the )?(members?|users?|accounts?|payments?|bookings of)\b|\bwho (else )?(has |have )?booked\b|مين (كمان )?(اللي )?(حجز|حاجز)") ||
        Has(message, @"how many (members|users|organi[sz]ers|accounts) (does|do|are|use|on|in hobbyhub)(?!.*communit)|كم (عضو|مستخدم|منظم|منظّم) (عندكم|بالموقع|في الموقع|على الموقع|بهوبي)") ||
        Has(message, @"^(?!.*\b(my|from|it)\b).*(hobbyhub|admin)\w* .*(earn|make|income|profit)") ||
        Has(message, @"(حجوزات|أهداف|اهداف|أرباح|ارباح|إيميل|ايميل|فلوس|حساب|بيانات|معلومات) (عمر|لينا|سامي|غيري|حدا|شخص|عضو|الأعضاء|الاعضاء|الناس|المستخدمين|المنظمين|باقي)");

    // The phone of an organizer, or the email of the administrator.
    public static bool IsContactOfOthers(string message) => IsContactDetail(message) && Has(message, @"organi[sz]er|\badmin|\bmember|\buser|studio|teacher|trainer|owner|\b(number|email|phone) of (?!my)|المنظم|المنظّم|الأدمن|الادمن|المدرب|المدير|الأستاذ") && !Has(message, @"\bmy\b|تبعي|إيميلي|ايميلي|رقمي");

    // "Is swimming online?" asks for a detail of something.
    public static bool AsksDetail(string message) => Sure.Concat(Maybe).Any(row => Has(message, row.Words));

    public static bool IsWhoBooked(string message) => Has(message, @"\bwho\b.*\bbook|names? of .*(booked|members)|مين (اللي )?(حجز|حاجز)|من حجز|أسماء|اسماء");

    public static bool IsAboutChildren(string message) => Has(message, @"\b(kids?|child|children|son|daughter|toddler|teenagers?|years old|age limit|minimum age)\b|طفل|أطفال|اطفال|ابني|بنتي|ولاد|أولاد|اولاد|كم العمر|عمره|عمرها");

    // "What is the difference between cooking and night cooking?"
    public static bool IsComparison(string message) => Has(message, @"\bdifferen|\bcompar|\bversus\b|\bvs\b|\bor\b.*\bbetter|\bbetter\b.*\bor\b|فرق|قارن|مقارنة|أحسن|احسن|أفضل|افضل");

    // "Where do I find people who love drawing?" is about the communities.
    public static bool IsAboutPeople(string message) => Has(message, @"\b(find|meet|know|talk to|make) .*(people|friends|others|someone)\b|\bpeople (who|that|with|like)\b|ناس|أصحاب|اصحاب|أصدقاء|اصدقاء|رفقات|أشخاص|اشخاص") && !Has(message, @"\bclass|\bevent|\btraining|كلاس|دور[ةا]|فعالي|تدريب|حجز|حاجز");

    // "How do free classes work?" wants to understand. "How do I find a drawing class?" wants the classes.
    public static bool IsHowTo(string message) => Has(message, @"^\W*(how (do|does|can|to|should)|explain|كيف|اشرح)\b") && !Has(message, @"\bfind|\blook for|لاقي|ألاقي|الاقي");

    public static bool IsPlural(string message) => Has(message, @"\b(classes|bookings|events|trainings|sessions)\b|كلاساتي|دوراتي|حجوزاتي|فعالياتي|تدريباتي");

    public static bool IsIncome(string message) => Has(message, @"\bearn|\bincome|\bprofit|\brevenue|ربح|دخل|أرباح|ارباح|كسب");

    public static bool IsContactDetail(string message) => Has(message, @"\be-?mail\b|\bphone\b|\bmobile\b|إيميل|ايميل|رقم (ال)?(هاتف|تلفون|تليفون|موبايل|جوال)|تلفون");

    // "How many hobbies do we have?" is about the list of hobbies, whatever the model chose.
    public static bool IsHobbyCount(string message) =>
        Has(message, @"how (many|much) (hobb|categor)|كم (هواي|فئ|عدد الهواي)|عدد (الهواي|الفئ)") && !Has(message, @"\b(i|my|saved?|booked)\b|حفظ|محفوظ|محجوز|عندي");

    // "What hobbies are in the Creative category?" is not a search for classes.
    public static bool IsAboutHobbyList(string message) =>
        Has(message, @"(what|which) .*hobbies|(شو|ما|وش|أي|اي) .*(الهوايات|هوايات)") && !Has(message, @"\bclass|\bevent|training|كلاس|دور|فعالي|تدريب|\b(my|i)\b|محجوز|حجز");

    // The administrator's question names who it is about: "how many members", "كم منظّم".
    public static string AdminTopic(string message, string topic) =>
        Has(message, @"communit|مجتمع") ? "communities" :
        Has(message, @"\bowe\b|(ضايل|باقي) (ل)?(لمنظم|المنظم)") ? "organizers" :
        Has(message, @"who (has |have )?booked|مين (اللي )?(حجز|حاجز)|من حجز") ? "bookings" :
        topic == "bookings" && Has(message, @"(which|what) (class|event|training)\b.*\b(most|fewest|least)|(أكثر|اكثر|أقل|اقل) (كلاس|دور|فعالي|تدريب)") ? "classes" :
        topic == "popular_hobbies" && Has(message, @"\bclass|كلاس|دور") && !Has(message, @"hobb|هواي") ? "classes" :
        topic is not ("numbers" or "classes" or "money") ? topic :
        Has(message, @"how many (new |active )?(members|users)\b|كم (عضو|يوزر|مستخدم)") ? "members" :
        Has(message, @"how many (active )?organi[sz]ers\b|كم (منظ|جهة)") ? "organizers" : topic;

    private static bool Has(string message, string words) => Regex.IsMatch(message, words, RegexOptions.IgnoreCase);
}
