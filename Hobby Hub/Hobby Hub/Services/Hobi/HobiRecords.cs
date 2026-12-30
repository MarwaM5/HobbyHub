using System.Text;
using Hobby_Hub.ViewModels.Hobi;
using static Hobby_Hub.Services.Hobi.HobiText;

namespace Hobby_Hub.Services.Hobi;

// One detail of a record. Number is there when the detail can be compared, and Adds when a total of it makes sense.
// OnlyIfAsked = he does not show it by himself, such as "there is no clear description".
public record HobiFact(string Key, string Value, decimal? Number = null, bool Adds = false, bool IsMoney = false, bool OnlyIfAsked = false);

// One thing with all its details: a class, a booking, a goal, a message. OtherNames = more words that find it.
public record HobiRecord(string Title, string Href, List<HobiFact> Facts, string Type = "", string Hobby = "",
    string State = "", DateTime? When = null, string OtherNames = "", string? Label = null)
{
    // The whole message, for "read it to me". The list shows only its start.
    public string? FullText { get; init; }
}

// What the model understood from the question. The website looks it up; the model never sees the result.
public record HobiRequest(string? Name, List<string> Facts, string? Pick, List<string> Kinds, string? Hobby, string? State, string? Period)
{
    // For "and when is it?": what the person wrote before, the newest first.
    public List<string> Earlier { get; init; } = [];

    public bool HasDetails => Name is not null || Facts.Count > 0 || Pick is not null || Kinds.Count > 0 || Hobby is not null || State is not null || Period is not null;
}

// Finds the record that a question names, and answers with exactly the details it asks for.
public static class HobiDetails
{
    private const int MostCards = 8, MostLines = 9;

    // The name of each detail, in English and Arabic.
    private static readonly Dictionary<string, (string English, string Arabic)> Labels = new()
    {
        ["state"] = ("Status", "الحالة"), ["date"] = ("Next session", "الجلسة القادمة"), ["all_dates"] = ("Sessions", "الجلسات"),
        ["place"] = ("Place", "المكان"), ["level"] = ("Level", "المستوى"), ["price"] = ("Price", "السعر"),
        ["seats_left"] = ("Seats left", "المقاعد المتبقية"), ["booked"] = ("Booked seats", "المقاعد المحجوزة"), ["capacity"] = ("All seats", "كل المقاعد"),
        ["members_paid"] = ("Members paid", "دفع الأعضاء"), ["hobbyhub_part"] = ("HobbyHub keeps", "حصة HobbyHub"),
        ["commission_percent"] = ("Commission", "العمولة"), ["your_part"] = ("Your part", "حصتك"), ["organizer_part"] = ("The organizer’s part", "حصة المنظّم"),
        ["payout"] = ("Payout", "التحويل"), ["fee_paid"] = ("Publishing fee paid", "رسوم النشر المدفوعة"), ["fee_due"] = ("Publishing fee to pay", "رسوم النشر المطلوبة"),
        ["booking_closes"] = ("Booking closes", "يُغلق الحجز"), ["published_on"] = ("Published on", "نُشر في"), ["sent_on"] = ("Sent on", "أُرسل في"),
        ["on_home_page"] = ("On the home page", "على الصفحة الرئيسية"), ["organizer"] = ("Organizer", "المنظّم"), ["description"] = ("About it", "عنه"),
        ["you_paid"] = ("You paid", "دفعت"), ["booked_on"] = ("Booked on", "حجزته في"), ["booking_date"] = ("Booked on", "تاريخ الحجز"),
        ["progress"] = ("Steps done", "الخطوات المكتملة"), ["next_step"] = ("Next step", "الخطوة التالية"), ["all_steps"] = ("Steps", "الخطوات"),
        ["practised"] = ("Minutes practised", "دقائق التدريب"), ["session_minutes"] = ("Minutes for each session", "دقائق كل جلسة"),
        ["members"] = ("Members", "الأعضاء"), ["posts"] = ("Posts", "المنشورات"), ["category"] = ("Category", "الفئة"), ["saved_on"] = ("Saved on", "حُفظت في"),
        ["message"] = ("Message", "الرسالة"), ["from"] = ("From", "من"), ["message_date"] = ("Date", "التاريخ"), ["message_count"] = ("Messages", "عدد الرسائل"),
        ["classes"] = ("Classes and events", "الدورات والفعاليات"), ["open_classes"] = ("Open for booking", "المفتوح للحجز"),
        ["paid_out"] = ("Already sent", "أُرسل"), ["to_send"] = ("Still to send", "الباقي للإرسال"), ["joined_on"] = ("Joined on", "انضمّ في"), ["bookings"] = ("Bookings", "الحجوزات"),
        ["email"] = ("Email", "البريد الإلكتروني"), ["phone"] = ("Phone", "رقم الهاتف"), ["contact_person"] = ("Contact person", "الشخص المسؤول"),
        ["account_state"] = ("Account", "الحساب"), ["booked_class"] = ("Booked", "الحجز"), ["booking_price"] = ("Price", "السعر")
    };

    private static readonly Dictionary<string, (string English, string Arabic)> States = new()
    {
        ["waiting_for_organizer"] = ("waiting for the organizer", "بانتظار المنظّم"), ["with_hobbyhub"] = ("with HobbyHub", "عند HobbyHub"),
        ["open"] = ("open for booking", "مفتوحة للحجز"), ["ended"] = ("ended", "انتهت"), ["closed"] = ("closed or declined", "مغلقة أو مرفوضة"),
        ["full"] = ("full", "مكتملة"), ["upcoming"] = ("upcoming", "قادمة"), ["done"] = ("completed", "مكتملة"), ["in_progress"] = ("in progress", "قيد التقدّم"),
        ["from_hobbyhub"] = ("from HobbyHub", "من HobbyHub"), ["from_me"] = ("from you", "منك"),
        ["new"] = ("new", "جديدة"), ["answered"] = ("answered", "تمّ الرد عليها"),
        ["active"] = ("active", "نشط"), ["inactive"] = ("deactivated", "موقوف")
    };

    private static readonly string[] Dates = ["date", "booked_on", "booking_date", "booking_closes", "published_on", "sent_on", "message_date", "joined_on", "saved_on"];

    public static string Label(string key, bool arabic) => Say(arabic, Labels[key].English, Labels[key].Arabic);

    // A detail that the model made up is not one.
    public static bool IsKnown(string key) => key == HobiTools.OtherDetail || Labels.ContainsKey(key);

    // Null = the question has no detail, so the general answer of the topic is the right one.
    // usual = the details that matter most for this topic, for a question such as "tell me about night cooking".
    public static HobiAnswer? Answer(List<HobiRecord> records, HobiRequest request, string message, string[] usual, HobiCard all,
        string nothing, bool arabic, DateTime now)
    {
        var (named, asked) = Named(records, message, request);
        if (asked && named.Count == 0 && !(request.Hobby is not null && records.Any(record => record.Hobby == request.Hobby)))
            return Reply(nothing.Replace("{name}", Keep(request.Name!)), Cards(records, usual, all, arabic));
        if (named.Count == 0 && !(request with { Name = null }).HasDetails) return null;

        var found = named.Count > 0 ? named : records;
        var filters = new List<string>();
        if (named.Count != 1)
        {
            if (request.Kinds.Count > 0) Filter(record => request.Kinds.Contains(record.Type), string.Join(Say(arabic, " or ", " أو "), request.Kinds.Select(kind => Kind(kind, arabic))));
            if (request.Hobby is not null && named.Count == 0 && records.Any(record => record.Hobby != ""))
            {
                Filter(record => record.Hobby == request.Hobby, request.Hobby.Replace('-', ' '));
                if (found.Count == 0 && filters.Count == 1) return Reply(nothing.Replace("{name}", filters[0]), Cards(records, usual, all, arabic));
            }
            if (request.State is not null && States.TryGetValue(request.State, out var state))
                Filter(record => record.State == request.State || request.State == "active" && record.State == "open" || request.State == "full" && record.Facts.Any(fact => fact is { Key: "seats_left", Number: 0 }), Say(arabic, state.English, state.Arabic));
            if (request.Period is not null && HobiPeriod.Find(request.Period, now) is { } period)
                Filter(record => record.When >= period.From && record.When < period.To, period.Name(arabic));
        }
        // This account has none yet and nothing was filtered: the page of the topic has its own words for that.
        if (found.Count == 0 && filters.Count == 0) return null;
        if (found.Count == 0)
            return Reply(Say(arabic, $"I found none ({string.Join(", ", filters)}).", $"لم أجد شيئًا ({string.Join("، ", filters)})."), [all]);

        var from = found.Count;
        var facts = request.Facts.Where(Labels.ContainsKey).Where(key => found.Any(record => record.Facts.Any(fact => fact.Key == key))).Distinct().ToList();
        var show = facts.Count > 0 ? facts : [.. usual];

        // "Which class earned the most?" compares the first detail. "The next one" and "the latest one" compare the dates.
        if (request.Pick is "highest" or "lowest" && found.Count > 1)
        {
            // Without a detail that can be compared, the main number of the topic is compared: what was paid, booked or done.
            var key = facts.FirstOrDefault(key => !Dates.Contains(key) && found.Any(record => Value(record, key) is not null))
                ?? usual.FirstOrDefault(key => !Dates.Contains(key) && found.Any(record => Value(record, key) is not null));
            var values = found.Where(record => key is not null && Value(record, key) is not null).ToList();
            if (values.Count > 0)
            {
                var best = request.Pick == "highest" ? values.Max(record => Value(record, key!)) : values.Min(record => Value(record, key!));
                found = values.Where(record => Value(record, key!) == best).ToList();
                if (facts.Count == 0) facts.Add(key!);
            }
        }
        else if (request.Pick is "next" or "latest" && found.Count > 1)
        {
            var dated = request.Pick == "next"
                ? found.Where(record => record.When > now).OrderBy(record => record.When)
                : found.Where(record => record.When <= now).OrderByDescending(record => record.When);
            found = [.. dated.Take(1)];
            if (found.Count == 0) return Reply(Say(arabic, "I found none.", "لم أجد شيئًا."), [all]);
        }

        // "Which fees do I still pay?" lists the classes that have one, not every class with a zero.
        if (facts.Count > 0 && found.Count > 1 && found.Any(record => Main(record) is { IsMoney: true, Adds: true, Number: > 0 }))
            found = found.Where(record => Main(record)?.Number > 0).OrderByDescending(record => Main(record)!.Number).ToList();

        // A detail that some do not have, such as the free seats of a class that is not published, leaves them out.
        if (facts.Count > 0 && named.Count != 1 && found.Any(record => Main(record) is { Adds: true, Number: not null }))
            found = found.Where(record => Main(record)?.Number is not null).ToList();

        // One winner of several: the answer says what it was compared with.
        var scope = request.Pick is not null && from > 1
            ? Say(arabic, $"Out of {from}", $"من بين {from}") + (filters.Count > 0 ? $" ({string.Join(Say(arabic, ", ", "، "), filters)})" : "") + ":\n"
            // "How many events are open?" needs the number, also when it is one.
            : request.Pick is null && facts.Count == 0 && named.Count == 0 && filters.Count > 0 ? Say(arabic, "I found 1", "وجدت 1") + $" ({string.Join(Say(arabic, ", ", "، "), filters)}):\n" : "";
        if (found.Count == 1) return One(found[0], facts, usual, scope, arabic);

        // "What is the next step in my goals?" and "cooking or night cooking?" get a line for each one.
        if (found.Count <= 4 && (facts.Count > 0 || HobiWords.IsComparison(message)) && !facts.Any(key => found.Any(record => record.Facts.Any(fact => fact.Key == key && fact is { Adds: true, Number: not null }))))
        {
            List<string> keys = facts.Count > 0 ? facts : [.. usual, "level"];
            return Reply(string.Join("\n", found.Select(record => $"{Keep(record.Title)}: " +
                Sentences(record.Facts.Where(fact => keys.Contains(fact.Key) && !fact.OnlyIfAsked).OrderBy(fact => keys.IndexOf(fact.Key)), arabic))), Cards(found, show, all, arabic));
        }
        // Two winners with the same number.
        if (request.Pick is "highest" or "lowest" && facts.Count > 0 && found.Count > 1 && Main(found[0]) is { } same)
            return Reply(Say(arabic, $"{found.Count} are equal: ", $"{found.Count} متساوية: ") + List(found.Take(MostCards).Select(record => record.Title).ToList(), arabic) + $".\n{Label(facts[0], arabic)}: {same.Value}.", Cards(found, show, all, arabic));

        // Several fit: how many, the total of each detail that can be added, and one card for each.
        // The total comes first, because it is what the question asked for.
        var reply = new StringBuilder();
        foreach (var key in facts)
        {
            var parts = found.SelectMany(record => record.Facts).Where(fact => fact.Key == key && fact is { Adds: true, Number: not null }).ToList();
            if (parts.Count == 0) continue;
            var total = parts.Sum(fact => fact.Number!.Value);
            reply.Append(Say(arabic, $"{Label(key, false)}, in total: ", $"{Label(key, true)} بالمجموع: "))
                .Append(parts[0].IsMoney ? Money((long)(total * 1000), arabic) : total.ToString("0.##")).Append('\n');
        }
        var limits = filters.Count > 0 ? $" ({string.Join(Say(arabic, ", ", "، "), filters)})" : "";
        // A short list is said by name, so the message alone is already an answer.
        var titles = found.Select(record => record.Title).Distinct().ToList();
        // "What did Lina book?" finds Lina many times, so the classes are said.
        var booked = found.SelectMany(record => record.Facts).Where(fact => fact.Key == "booked_class").Select(fact => fact.Value).Distinct().ToList();
        var names = titles.Count == 1 && booked.Count is > 1 and <= 12 ? ": " + List(booked, arabic) : titles.Count <= 6 ? ": " + List(titles, arabic) : "";
        var isActivity = found.All(record => record.Label is not null && record.Type != "");
        reply.Append(reply.Length > 0 ? Say(arabic, $"From {found.Count}{(isActivity ? " classes and events" : "")}", $"من {found.Count}{(isActivity ? " من الدورات والفعاليات" : "")}") : Say(arabic, $"I found {found.Count}", $"وجدت {found.Count}"))
            .Append(limits).Append(names).Append('.');
        return Reply(reply.ToString(), Cards(found, show, all, arabic));

        HobiFact? Main(HobiRecord record) => record.Facts.FirstOrDefault(fact => fact.Key == facts[0]);

        void Filter(Func<HobiRecord, bool> fits, string name)
        {
            found = found.Where(fits).ToList();
            filters.Add(Keep(name));
        }
    }

    // The details that were asked for are in the message. The card shows what goes with them.
    private static HobiAnswer One(HobiRecord record, List<string> asked, string[] usual, string scope, bool arabic)
    {
        // "Tell me about it" gets what matters most and what the organizer wrote, not every detail that is saved.
        var lines = (asked.Count > 0 ? asked : usual.Concat(["level", "description"]).Distinct())
            .Select(key => record.Facts.FirstOrDefault(fact => fact.Key == key)).OfType<HobiFact>()
            .Where(fact => asked.Count > 0 || !fact.OnlyIfAsked).Take(MostLines).ToList();
        var others = usual.Where(key => lines.All(line => line.Key != key))
            .Select(key => record.Facts.FirstOrDefault(fact => fact.Key == key)).OfType<HobiFact>().Take(3);
        var reply = scope + Keep(record.Title) + (record.Label is null || asked.Count > 0 ? "" : $" ({record.Label})") + "\n" + Sentences(lines, arabic);
        if (lines.Count == 0) reply += Say(arabic, "\nThis detail is not saved here.", "\nهذه المعلومة غير محفوظة هنا.");
        return Reply(reply, [new HobiCard(record.Title, asked.Count == 0 ? Say(arabic, "Open it", "افتحها") : Text(others, arabic), record.Href, Kind: record.Label)]) with { About = Fits(record.Title) };

        static string Fits(string title) => title.Length <= 200 ? title : title[..200];
        static string Text(IEnumerable<HobiFact> facts, bool arabic) =>
            Line([.. facts.Select(fact => $"{Label(fact.Key, arabic)}: {fact.Value}")]) is { Length: > 0 } text ? text : Say(arabic, "Open it", "افتحها");
    }

    // The details as short sentences. A detail without a sentence of its own gets a line with its name.
    public static string Sentences(IEnumerable<HobiFact> facts, bool arabic)
    {
        var text = new StringBuilder();
        foreach (var fact in facts)
        {
            var sentence = Sentence(fact, arabic);
            if (text.Length > 0) text.Append(sentence is null || text[^1] == '\n' ? "\n" : " ");
            text.Append(sentence ?? $"{Label(fact.Key, arabic)}: {Keep(fact.Value)}\n");
        }
        return text.ToString().Replace("\n\n", "\n").Trim('\n');
    }

    private static string? Sentence(HobiFact fact, bool arabic)
    {
        var value = Keep(fact.Value);
        if (fact.OnlyIfAsked) return fact.Value + ".";
        return fact.Key switch
        {
            "date" when fact.Number is not null => Say(arabic, $"The next session is on {value}.", $"الجلسة القادمة {value}."),
            "place" => fact.Value is "Online" or "عن بُعد" ? Say(arabic, "It is online.", "وهي عن بُعد.") : Say(arabic, $"The place: {value}.", $"المكان: {value}."),
            "price" => fact.Number == 0 ? Say(arabic, "It is free.", "وهي مجانية.") : Say(arabic, $"It costs {value}.", $"السعر {value}."),
            "seats_left" when fact.Number is { } left => left == 0 ? Say(arabic, "It is full.", "المقاعد مكتملة.")
                : Say(arabic, left == 1 ? "1 seat is left." : $"{value} seats are left.", $"المقاعد المتبقية: {value}."),
            "organizer" => Say(arabic, $"{value} offers it.", $"يقدّمها {value}."),
            "level" => Say(arabic, fact.Value == "All levels" ? "It is for all levels." : $"The level is {fact.Value.ToLowerInvariant()}.", $"المستوى: {value}."),
            "you_paid" => fact.Number == 0 ? Say(arabic, "It was free.", "كانت مجانية.") : Say(arabic, $"You paid {value}.", $"دفعت {value}."),
            "booked_on" => Say(arabic, $"You booked it on {value}.", $"حجزتها في {value}."),
            "booked" => Say(arabic, $"{value} seats are booked.", $"المقاعد المحجوزة: {value}."),
            "members_paid" => Say(arabic, $"Members paid {value}.", $"دفع الأعضاء {value}."),
            "hobbyhub_part" => Say(arabic, $"HobbyHub keeps {value} of it.", $"حصة HobbyHub منها {value}."),
            "your_part" => Say(arabic, $"Your part is {value}.", $"حصتك {value}."),
            "organizer_part" => Say(arabic, $"The organizer’s part is {value}.", $"حصة المنظّم {value}."),
            _ => null
        };
    }

    public static List<HobiCard> Cards(List<HobiRecord> records, IEnumerable<string> show, HobiCard all, bool arabic)
    {
        var cards = records.Take(MostCards).Select(record => new HobiCard(record.Title,
            Line([.. show.Where(key => key != "all_dates").Select(key => record.Facts.FirstOrDefault(fact => fact.Key == key)).OfType<HobiFact>().Take(4)
                .Where(fact => !fact.OnlyIfAsked).Select(fact => $"{Label(fact.Key, arabic)}: {fact.Value}")]), record.Href, Kind: record.Label)).ToList();
        if (records.Count > MostCards) cards.Add(all);
        return cards;
    }

    private static HobiAnswer Reply(string text, List<HobiCard> cards) => new(text, true, cards, [], IsPrivate: true);

    private static decimal? Value(HobiRecord record, string key) => record.Facts.FirstOrDefault(fact => fact.Key == key)?.Number;

    // Looks for the names of this account's own records in the message first. The name that the model wrote is the second try.
    // Asked = the question names something, so "I can't find it" is the honest answer when nothing matches.
    public static (List<HobiRecord> Found, bool Asked) Named(List<HobiRecord> records, string message, HobiRequest request)
    {
        var now = Named(records, message, request.Name);
        if (now.Found.Count > 0 || now.Asked) return now;
        return request.Earlier.Select(line => Named(records, line, (string?)null)).FirstOrDefault(before => before.Found.Count > 0, now);
    }

    public static (List<HobiRecord> Found, bool Asked) Named(List<HobiRecord> records, string message, string? name)
    {
        var words = $" {Plain(message)} ";
        var inside = records.Where(record => Names(record).Any(title => title.Length > 2 && words.Contains($" {title} "))).ToList();
        if (inside.Count > 0)
        {
            // "night cooking" also has "cooking" in it. The longest name is taken out first, so "cooking" counts only when it is written on its own too.
            var longest = new List<string>();
            var left = words;
            foreach (var title in inside.SelectMany(Names).Distinct().OrderByDescending(title => title.Length))
                if (left.Contains($" {title} ") || left.Contains($" و{title} "))
                {
                    longest.Add(title);
                    left = left.Replace($" {title} ", " | ");
                }
            return (inside.Where(record => Names(record).Any(longest.Contains)).ToList(), true);
        }

        var wanted = Plain(name ?? "");
        if (wanted.Length < 2) return (PartOfName(records, words), false);
        var exact = records.Where(record => Names(record).Contains(wanted)).ToList();
        if (exact.Count > 0) return (exact, true);
        var part = records.Where(record => Names(record).Any(title => $" {title} ".Contains($" {wanted} "))).ToList();
        if (part.Count > 0) return (part, true);
        // An English name in Arabic letters: "نايت كوكينغ" and "night cooking" have the same consonants.
        if (wanted.Any(IsArabic) && Consonants(wanted) is { Length: > 1 } sound)
        {
            var same = records.Where(record => Names(record).Any(title => $" {Consonants(title)} ".Contains($" {sound} ") ||
                // "صن رايز" is two words in Arabic and one in "Sunrise".
                sound.Length > 4 && Consonants(title).Replace(" ", "").Contains(sound.Replace(" ", "")))).ToList();
            if (same.Count > 0) return (same, true);
        }
        // Small typing mistakes: "nigth cooking", "bellos dance".
        var close = records.Select(record => (record, score: Names(record).Max(title => Likeness(title, wanted))))
            .Where(row => row.score >= 0.75).ToList();
        if (close.Count > 0) return (close.Where(row => row.score == close.Max(item => item.score)).Select(row => row.record).ToList(), true);
        if (PartOfName(records, words) is { Count: > 0 } some) return (some, true);
        // A name that is not in the message was made up by the model. In an Arabic message it may be an English spelling: هدى = Huda.
        return ([], words.Contains($" {wanted} ") || message.Any(IsArabic));
    }

    // "pottery weekend" is enough to find "Hand-built Pottery Weekend": two or more words that stand together in its name.
    private static List<HobiRecord> PartOfName(List<HobiRecord> records, string words)
    {
        // An Arabic message is compared by its consonants, so "بالبوتري ويكند" finds "Pottery Weekend".
        var isArabic = words.Any(IsArabic);
        if (isArabic) words = $" {Consonants(words.Trim())} ";
        var shortest = isArabic ? 5 : 8;
        var scores = records.Select(record => (record, score: Names(record).Select(name => isArabic ? Consonants(name) : name).Max(title =>
        {
            var parts = title.Split(' ');
            var longest = 0;
            for (var start = 0; start < parts.Length; start++)
                for (var end = start + 2; end <= parts.Length; end++)
                {
                    var part = string.Join(' ', parts[start..end]);
                    if (part.Length >= shortest && part.Length > longest && words.Contains($" {part} ")) longest = part.Length;
                }
            return longest;
        }))).Where(row => row.score > 0).ToList();
        return scores.Where(row => row.score == scores.Max(item => item.score)).Select(row => row.record).ToList();
    }

    public static string WithoutArticle(string word)
    {
        foreach (var start in new[] { "بال", "وال", "لل", "ال" })
            if (word.StartsWith(start) && word.Length > start.Length + 1) return word[start.Length..];
        return word;
    }

    // True when at least one word of the name is in the text, also in Arabic letters.
    public static bool IsWritten(string name, string text)
    {
        var words = Plain(text);
        var sounds = Consonants(words).Replace(" ", "");
        return Plain(name).Split(' ').Any(word => word.Length > 1 &&
            ($" {words} ".Contains($" {word} ") || words.Any(IsArabic) && Consonants(word) is { Length: > 1 } sound && sounds.Contains(sound)));
    }

    private static bool IsArabic(char letter) => letter is >= 'ء' and <= 'ي';

    // Only the consonants, with one letter for sounds that Arabic writes in the same way: b and p, c and k, z and s.
    private static string Consonants(string plain) => string.Join(' ', plain.Split(' ').Select(word =>
    {
        word = WithoutArticle(word);
        var sound = new StringBuilder();
        foreach (var letter in word.Replace("gh", "").Replace("sh", "ش").Replace("ch", "ش").Replace("th", "ث").Replace("نغ", "نج"))
        {
            var one = letter switch
            {
                'ب' or 'p' => 'b', 'ت' or 'ط' => 't', 'ج' or 'غ' or 'j' => 'g', 'ح' or 'ه' => 'h', 'د' or 'ض' => 'd', 'ر' => 'r', 'س' or 'ص' or 'ز' or 'z' => 's',
                'ف' or 'v' => 'f', 'ق' or 'ك' or 'c' or 'q' => 'k', 'ل' => 'l', 'م' => 'm', 'ن' => 'n', 'ث' => 'ث', 'ش' => 'ش', 'خ' => 'خ',
                'a' or 'e' or 'i' or 'o' or 'u' or 'y' or 'w' or 'ا' or 'و' or 'ي' or 'ء' or 'ئ' or 'ؤ' or 'ع' => '\0', _ => letter
            };
            if (one != '\0' && (sound.Length == 0 || sound[^1] != one)) sound.Append(one);
        }
        return sound.ToString();
    }).Where(word => word.Length > 0));

    private static List<string> Names(HobiRecord record) =>
        [.. new[] { record.Title }.Concat(record.OtherNames.Split('|')).Select(Plain).Where(name => name.Length > 0)];

    // Small letters, one kind of alef and no signs, so "Bello’s Dance?" and "bellos dance" are the same.
    public static string Plain(string text)
    {
        var plain = new StringBuilder();
        foreach (var letter in text.ToLowerInvariant())
        {
            if (letter is '\'' or '’' or '‘' || letter is >= '\u064B' and <= '\u0652') continue;
            plain.Append(letter switch { 'أ' or 'إ' or 'آ' => 'ا', 'ة' => 'ه', 'ى' => 'ي', '+' => '+', _ when char.IsLetterOrDigit(letter) => letter, _ => ' ' });
        }
        return string.Join(' ', plain.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    // 1 = the same. It counts the letters that have to change (Levenshtein distance).
    private static double Likeness(string first, string second)
    {
        var row = Enumerable.Range(0, second.Length + 1).ToArray();
        for (var i = 1; i <= first.Length; i++)
        {
            var before = row[0];
            row[0] = i;
            for (var j = 1; j <= second.Length; j++)
            {
                var above = row[j];
                row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), before + (first[i - 1] == second[j - 1] ? 0 : 1));
                before = above;
            }
        }
        return 1 - (double)row[second.Length] / Math.Max(first.Length, second.Length);
    }
}
