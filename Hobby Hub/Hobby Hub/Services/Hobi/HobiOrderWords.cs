using System.Globalization;
using System.Text.RegularExpressions;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Site;

namespace Hobby_Hub.Services.Hobi;

// Reads the parts of an order from the message itself: the words to send, the subject, a new name, a number.
// The website reads them, not the model, so nothing is guessed.
public static class HobiOrderWords
{
    private const string Send = @"\b(send|write|tell|message|ask|let .+ know|repl(y|ies)|answer|respond)\b|ابعث|ابعت|إبعث|إبعت|أبعث|أبعت|ارسل|أرسل|اكتب|أكتب|احك|إحك|خبر|خبّر|قول|اسأل|اسال|رد|ردّ|جاوب|رسالة|مسج";
    private const string That = "انو|إنو|إنه|انه|أنه|أنو|أن|إن";
    private const string Keep = "if|whether|when|why|اذا|إذا|هل|متى|ليش|إني|اني|أني";

    // "Send a message to HobbyHub about Chess that the place is far" = "the place is far". Null = the words are not in the message.
    public static string? MessageIn(string message)
    {
        if (Regex.Match(message, Send, RegexOptions.IgnoreCase) is not { Success: true } send) return null;
        var match = Regex.Match(message[(send.Index + send.Length)..], $@"(?:^|[\s,،])(?:(?:that|saying|and (?:say|tell them)|{That}|واحك\w*|وقول\w*)\s+(?<text>.+)|(?<text>(?:{Keep})\s.+))$",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        return match.Success && match.Groups["text"].Value.Trim() is { Length: >= 2 } text ? text : null;
    }

    // "about Chess that ..." = "Chess"
    public static string? TopicIn(string message)
    {
        var match = Regex.Match(message, $@"(?:\b(?:about|regarding|concerning|with the (?:subject|topic|title))|(?:^|\s)(?:عن|بخصوص|حول|بموضوع|موضوعها|عنوانها))\s*:?\s+(?<topic>[^:،,\n]{{2,150}}?)\s*(?=$|[:،,\n]|\s(?:that|saying|and say|{That}|{Keep}|واحك\w*|وقول\w*)(?:\s|$))", RegexOptions.IgnoreCase);
        if (!match.Success) return null;
        var topic = Regex.Replace(match.Groups["topic"].Value, @"^(?:the |my |a |an )?(?:(?:subject|topic|class|event|training|course|workshop)(?: of| called)?\s+|(?:ال)?(?:موضوع|كلاس|دورة|دوره|فعالية|تدريب|ورشة)\s+)*", "", RegexOptions.IgnoreCase).Trim(' ', '.', '"', '“', '”', '«', '»');
        return topic.Length >= 2 ? topic : null;
    }

    // "Rename the hobby Chess to Fast chess" = "Fast chess"
    public static string? NewValueIn(string message)
    {
        var match = Regex.Match(message, @"(?:^|\s)(?:to|into|إلى|الى|لـ|ل)\s+[""“«]?(?<text>[^""”»\n]{1,2000}?)[""”»]?\s*[.!]?\s*$", RegexOptions.IgnoreCase);
        return match.Success && match.Groups["text"].Value.Trim() is { Length: > 0 } text ? text : null;
    }

    // Change "Find Your Next" to "Find Your New". The words are given with quotes, or after "text" and "to".
    public static (string? Old, string? New) ChangeIn(string message)
    {
        var quoted = Regex.Matches(message, "[\"“”«](?<text>[^\"“”«»]+)[\"“”»]").Select(match => match.Groups["text"].Value.Trim()).Where(text => text.Length > 0).ToList();
        if (quoted.Count >= 2) return (quoted[0], quoted[1]);
        var match = Regex.Match(message, @"(?:\b(?:texts?|titles?|headings?|words?|sentence|phrase)\b|(?:^|\s)(?:ال)?(?:نص|جملة|كلمة|عنوان|كتابة|كلام))\s*:?\s+(?<old>.{2,300}?)\s+(?:to|into|إلى|الى|لـ|ل)\s+(?<new>.{1,3000})$", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (match.Success) return (Trim(match.Groups["old"].Value), Trim(match.Groups["new"].Value));
        return (quoted.FirstOrDefault(), null);

        static string Trim(string text) => text.Trim(' ', '"', '“', '”', '«', '»');
    }

    // The number of an order: "from 15 to 12.5%" = 12.5. Arabic digits count too.
    public static decimal? NumberIn(string message)
    {
        var text = string.Concat(message.Select(letter => letter is >= '٠' and <= '٩' ? (char)('0' + letter - '٠') : letter == '٫' ? '.' : letter));
        var numbers = Regex.Matches(text, @"(?<![A-Za-z0-9_.#])-?\d{1,9}(?:\.\d{1,6})?(?![A-Za-z0-9_])|(?<![A-Za-z0-9_.#])-?\d{1,9}(?:\.\d{1,6})?(?=\s*(?:%|jod|jd|دينار|dinar))", RegexOptions.IgnoreCase);
        return numbers.Count == 0 ? null : decimal.Parse(numbers[^1].Value, CultureInfo.InvariantCulture);
    }

    // "add Violin as a hobby" and "ضيف كمان كهواية": here the name stands before the word.
    private static string? NameBefore(string message, string thing)
    {
        var match = Regex.Match(message, $@"{Start}(?:{Add})\s+(?<name>[^:،,\n]{{2,100}}?)\s+(?:as (?:a |an )?(?:new )?(?:{thing})|to (?:the |our )?(?:hobbies|categories))\b|{ArabicStart}(?:{ArabicAdd})\S*\s+(?<name>[^:،,\n]{{2,100}}?)\s+(?:ك(?:{thing})|(?:على|ع|لل|إلى) ?(?:ال)?(?:هوايات|فئات))", RegexOptions.IgnoreCase);
        return match.Success && !Regex.IsMatch(match.Groups["name"].Value, $@"^(a|an|the|new|{thing})\b", RegexOptions.IgnoreCase) ? match.Groups["name"].Value.Trim(' ', '"', '“', '”', '«', '»') : null;
    }

    // The name after "called", or between "hobby" and "to the category".
    public static string? NameOfNew(string message, string thing)
    {
        if (NameBefore(message, thing) is { } before) return before;
        var match = Regex.Match(message, $@"(?:{thing})\S*\s+(?:(?:جديد\S*|new)\s+)?(?:(?:called|named|name is|اسمها|إسمها|اسمه|إسمه|باسم)\s+)?[:""“«]*\s*(?<name>[^:""”»،,\n]{{2,100}}?)[""”»]*\s*(?=$|[،,\n:]|\s(?:to|in|into|under|with|على|ع|في|ب|لفئة|بفئة|ضمن|تحت|الها|وصفها)\s)", RegexOptions.IgnoreCase);
        return match.Success && match.Groups["name"].Value.Trim() is { Length: >= 2 } name && !Regex.IsMatch(name, @"^(to|in|into|under|with|called|new|على|في|جديدة|جديد)$", RegexOptions.IgnoreCase) ? name : null;
    }

    // The name and email of a new member may come in any order: "Rana Odeh, rana@example.com" or "email: ..., name: ...".
    public static string? MemberName(string message, string email)
    {
        var label = Regex.Match(message, @"(?:\bname\b(?: is)?|(?:^|\s)(?:ال)?(?:اسم|إسم)(?:ها|ه|و)?)\s*[:=]?\s+(?<name>[^,،\n:@]{2,120}?)\s*(?=$|[,،\n]|\s(?:and|with|email|e-mail|و?(?:ال)?[اإ]يميل\S*|و?(?:ال)?بريد\S*)|\s\S*@)", RegexOptions.IgnoreCase);
        if (label.Success) return label.Groups["name"].Value.Trim();
        foreach (var line in message.Split('\n').Reverse())
        {
            var rest = Regex.Replace(email == "" ? line : line.Replace(email, " "), @"\S*@\S*", " ");
            rest = Regex.Replace(rest, @"\b(please|can you|could you|i want to|add|create|invite|new|a|an|the|member|user|account|person|for|called|named|with|email|e-mail|is|his|her|and)\b|(?<=^|\s)(بدي|ممكن|لو سمحت|أ?ضيف\w*|ضف|أضف|اضف|اعمل\w*|أنشئ|انشئ|(ال)?(عضو|يوزر|مستخدم|حساب|شخص)\w*|جديد\w*|(ال|و|و ?ال)?[اإ]يميل\w*|(ال|و|و ?ال)?بريد\w*|على|هو|هي|اسمه|اسمها)(?=\s|$|[:،,])", " ", RegexOptions.IgnoreCase);
            rest = Regex.Replace(rest, @"[^\p{L}\p{M}'’.\- ]+", " ");
            rest = Regex.Replace(rest, @"\s+", " ").Trim(' ', '.', '-');
            if (rest.Length >= 2 && rest.Split(' ').Length <= 6) return rest;
        }
        return null;
    }

    // What is wrong with an email that somebody wrote, and how a right one looks. Null = there is no wrong email in the message.
    public static (string Text, string English, string Arabic)? WrongEmail(string message)
    {
        var word = Regex.Matches(message, @"[^\s,،;()<>]*@[^\s,،;()<>]*").Select(match => match.Value.TrimEnd('.', ':', '!', '؟', '?')).LastOrDefault();
        if (word is null)
        {
            var bare = Regex.Match(message, @"(?:\be-?mail\b|[اإ]يميل\S*|بريد\S*)\s*(?:is|هو)?\s*:?\s+(?<word>[\w-]+(?:\.[\w-]+)+)", RegexOptions.IgnoreCase);
            return bare.Success ? (bare.Groups["word"].Value, "it has no @", "لا توجد فيه علامة @") : null;
        }
        var parts = word.Split('@');
        if (parts.Length > 2) return (word, "it has more than one @", "فيه أكثر من علامة @");
        var (name, place) = (parts[0], parts[1]);
        if (name == "") return (word, "the part before @ is missing", "الجزء الذي قبل @ ناقص");
        if (place == "") return (word, "the part after @ is missing, such as gmail.com", "الجزء الذي بعد @ ناقص، مثل gmail.com");
        if (!place.Contains('.')) return (word, "the part after @ has no ending, such as .com", "الجزء الذي بعد @ بلا نهاية، مثل ‎.com");
        if (word.Contains("..") || place.StartsWith('.') || place.EndsWith('.') || name.StartsWith('.') || name.EndsWith('.')) return (word, "it has a dot in a wrong place", "فيه نقطة في مكان خاطئ");
        if (!Regex.IsMatch(word, @"^[A-Za-z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}$")) return (word, "it has a letter or sign that an email can’t have", "فيه حرف أو علامة لا تُستخدم في البريد");
        return null;
    }

    // "Open the payments page" and "افتحلي الدفع": the browser goes there. "Where is it?" only shows the link.
    public static bool IsOpen(string message) => HobiActions.Has(message, @"^\s*(hobi,? |please |can you |could you |i want to )*(open|go to|take me|bring me)\b|^\s*(هوبي،? |ممكن |بدي |بدك |لو سمحت |يا هوبي )*(ا?فتح\S*|إفتح\S*|تفتح\S*|وديني|ودّيني|خذني|خدني|روح\S*)( |$)");

    // An order of the administrator that is clear from its first words, so the model cannot choose another one. The first line that fits wins.
    private const string Start = @"^\s*(?:hobi,? |please |can you |could you |i want to |i would like to |i.d like to |let.s )*";
    private const string ArabicStart = @"^\s*(?:هوبي،? |يا هوبي |ممكن |بدي |بدّي |بدك |بدي منك |بدي ياك |بدي إياك |أريد أن |اريد |أريد |لو سمحت |بقدر |بتقدر |تقدر |فيك )*[أإات]?";
    private const string Change = "change|make|set|update|edit|turn|rename|raise|lower|increase|reduce|put", ArabicChange = @"غي[ّ]?ر|عد[ّ]?ل|خل[ّ]?ي|بد[ّ]?ل|رفع|نز[ّ]?ل|زيد|سم[ّ]?ي|حط";
    private const string Add = "add|create|new", ArabicAdd = @"ضيف|ضف|ضيفي|نشئ|عمل|إضافة";
    private const string Hide = "archive|hide|remove|delete|close", ArabicHide = @"رشف|خفي|خف|خب[ّ]?ي|حذف|شيل|مسح|سك[ّ]?ر|غلق";
    private const string Delete = "delete|remove", ArabicDelete = "حذف|شيل|مسح";
    private const string Back = "restore|bring back|reset|return|show|unhide|undo|unarchive|reopen", ArabicBack = @"رج[ّ]?ع|عد(?![ّ]?ل)|عيد|سترجع|ظهر|سترد";
    private const string Original = "restore|bring back|reset|return|undo", ArabicOriginal = @"رج[ّ]?ع|عد(?![ّ]?ل)|عيد|سترجع|سترد";
    private const string Hobby = @"\bhobby\b|هواية|هوايه", Category = @"\bcategor|فئة|فئه|تصنيف|قسم", Community = @"\bcommunit|مجتمع|كوميونتي";
    private const string Colour = @"\bcolou?rs?\b|\bbackground\b|لون|ألوان|الوان|خلفية|#[0-9a-fA-F]{6}", Text = @"\b(texts?|sentence|phrase|headings?|headline)\b|نص(\s|$|وص)|جملة|كلام|عنوان الصفحة|العنوان الرئيسي|عنوان الموقع";
    private const string Request = @"\brequest|\boffer|\bclass\b|\bevent\b|\btraining\b|طلب|عرض|كلاس|دورة|فعالية|تدريب";
    private const string Rate = @"\bcommission|عمولة|العموله|نسبة|(home ?page|front page|listing|publishing|classes page).*\b(price|fee|cost)|\b(price|fee|cost)s?\b.*(home ?page|listing|publishing|per day|a day)|(سعر|رسوم|تكلفة).*(الرئيسية|النشر|نشر|اليوم|باليوم)";

    // "Make the website blue", "purple instead of green" and "بدل الأخضر بدي أزرق" are about a colour without the word colour.
    public const string ColourSwap = $@"^(?=.*({SiteColours.AnyName})).*(\binstead of\b|\bbuttons?\b|\b(web)?site\b|بدل|بدال|موقع|أزرار|ازرار|كبسات)|({SiteColours.AnyName}).*\s(to|into|ل|إلى|الى)\s?(ال)?({SiteColours.AnyName})";

    private static readonly (string Action, string English, string Arabic, string Words, string Not)[] AdminOrders =
    [
        ("restore_colour", Original, ArabicOriginal, $@"^(?!.*#[0-9a-fA-F]{{6}}).*({Colour})", ""),
        ("change_colour", Change, ArabicChange, Colour, ""),
        ("change_colour", Change + "|i want|use|" + SiteColours.AnyName, ArabicChange + "|(ال)?(" + SiteColours.AnyName + ")|موقع|زرار|كبسات", ColourSwap, $"{Hobby}|{Category}|{Community}|{Request}"),
        ("change_prices", Change, ArabicChange, Rate, ""),
        ("restore_text", Original, ArabicOriginal, Text, $"{Hobby}|{Community}|{Request}"),
        ("change_text", Change, ArabicChange, Text + "|[\"“«][^\"”»]+[\"”»]\\s+(to|into|إلى|الى|ل|لـ)\\s", $"{Hobby}|{Category}|{Community}|{Request}|question|سؤال"),
        ("add_member", Add + "|invite", ArabicAdd, @"\b(member|user|account)\b|عضو|يوزر|مستخدم|حساب", $@"{Hobby}|{Category}|\bmy\b|\bphoto|\bpicture|صورة|حسابي"),
        ("add_hobby", Add, ArabicAdd, @$"^.{{0,25}}({Hobby})|\bas (a |an )?(new )?hobby\b|\bto (the |our )?hobbies\b|كهواية|(على|ع|لل|إلى) ?(ال)?هوايات", @"\bmy\b"),
        ("add_category", Add, ArabicAdd, @$"^.{{0,25}}({Category})", ""),
        ("edit_community", Change, ArabicChange, Community, ""),
        ("edit_category", Change, ArabicChange, @$"^.{{0,30}}({Category})", ""),
        ("edit_hobby", Change, ArabicChange, Hobby, ""),
        ("close_community", Hide, ArabicHide, Community, @"\bpost|\breply|\bcomment|منشور|بوست|رد |تعليق"),
        ("open_community", Back, ArabicBack, Community, @"\bshow me|\bpost|\breply|\bcomment|منشور|بوست|رد |تعليق"),
        ("delete_category", Delete, ArabicDelete, Category, Hobby),
        ("archive_category", Hide, ArabicHide, Category, ""),
        ("restore_category", Back, ArabicBack, Category, @"\bshow"),
        ("delete_hobby", Delete, ArabicDelete, Hobby, ""),
        ("archive_hobby", Hide, ArabicHide, Hobby, ""),
        ("restore_hobby", Back, ArabicBack, Hobby, @"\bshow"),
        ("prepare_offer", "prepare|get .*ready", @"جه[ّ]?ز|حض[ّ]?ر|حضّر", @"\boffer|عرض", ""),
        ("send_offer", "send", @"بعث|بعت|رسل", @"\boffer|عرض", @"\bmessage|رسالة|مسج"),
        ("publish_request", "publish", @"نشر", "", @"\bpost\b|منشور|رسوم"),
        ("close_request", "close", @"سك[ّ]?ر|غلق|غلقي", @"\brequest|\bclass|\bevent|طلب|كلاس|دورة|فعالية", ""),
        ("pay_organizer", "pay|transfer|settle", @"دفع|حو[ّ]?ل", "", @"\bmembers?\b|عضو"),
        ("pay_organizer", "open|go to|take me", @"فتح\S*|ود[ّ]?ي", @"\bpay(ment|out)?\b(?!s)|الدفع|دفع|الدفعة|التحويل", @"\bpayments page|صفحة المدفوعات"),
        ("edit_request", Change, ArabicChange, @"\bprice|\bseats?\b|\bcapacity|\btitle|\bdates?\b|\bdescription|\bhome ?page|\bname of the (class|event|training)|سعر|مقاعد|مقعد|عنوان|تاريخ|موعد|وصف|الرئيسية|(اسم|إسم) (ال)?(كلاس|دورة|فعالية|تدريب)", @"\bmy name|اسمي"),
        ("edit_request", "remove|take|put|add|feature", "شيل|حط|ضيف|ضف|زيل", @"\bhome ?page|الرئيسية", @"\bprice|\btext|\bpicture|\bcolou?r|سعر|نص|صورة|لون"),
        ("review_request", "open|show( me)?|give me|review", @"فتح\S*|ورجيني|عرض لي|عطيني|راجع", @"\b(request|offer) (of|for|from)\b|\bdetails of the (request|offer)|(طلب|عرض) \S|تفاصيل (ال)?(طلب|عرض)", @"\brequests\b|طلبات"),
        ("answer_message", @"reply|respond|answer", @"رد|ردّ|ردي|جاوب|جاوبي|جيب", @"^\s*(?:\S+\s+){0,5}?(to|on|him|her|them|it)\b|على|علي(ه|ها|هم)", ""),
        ("write_to_organizer", @"(send|write)( a)? (message|note) to|write to|message", @"(بعث|بعت|رسل|كتب)\S* (رسالة|مسج)|كتب\S* ل", "", ""),
        ("deactivate_member", "deactivate|suspend|block|ban", @"(وقف|وق[ّ]?ف|عطل|عطّل|حظر) (حساب|عضو|العضو)", "", $"{Hobby}|{Community}|post"),
        ("activate_member", "reactivate|activate", @"(فعل|فعّل) (حساب|عضو|العضو)", "", $"{Hobby}|{Community}|post"),
        ("archive_message", "archive", @"رشف", @"\bmessage|رسالة|مسج", "")
    ];

    public static string? AdminOrder(string message)
    {
        // The words that have to be sent say nothing about the order. The new text of a page does not either.
        var order = AdminOrders.FirstOrDefault(row =>
            Regex.Match(message, $@"{Start}(?:{row.English})\b|{ArabicStart}(?:{row.Arabic})", RegexOptions.IgnoreCase) is { Success: true } && HobiActions.Has(Head(message), row.Words) &&
            (row.Not == "" || !HobiActions.Has(Head(message), row.Not)));
        return order.Action;

        static string Head(string text) => text.IndexOf(": ", StringComparison.Ordinal) is > 0 and var at ? text[..at] : text;
    }
}
