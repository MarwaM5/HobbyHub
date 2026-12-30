using Hobby_Hub.Data;
using Hobby_Hub.Services.Site;
using Hobby_Hub.ViewModels.Hobi;
using Hobby_Hub.ViewModels.Site;
using Microsoft.EntityFrameworkCore;
using static Hobby_Hub.Services.Hobi.HobiReplies;
using static Hobby_Hub.Services.Hobi.HobiText;

namespace Hobby_Hub.Services.Hobi;

// The administrator changes the colours, the texts and the prices of the website. After each change a button brings the old one back.
public class HobiWebsiteActions(ApplicationDbContext database, SiteSettingsService site)
{
    public async Task<HobiAnswer> DoAsync(HobiJob job)
    {
        var admin = await database.UserProfiles.Where(profile => profile.IdentityUserId == job.AccountId).Select(profile => profile.UserId).SingleAsync(job.Token);
        var settings = await site.ReadPublicAsync(job.Token);
        return job.Order.Action switch
        {
            "change_prices" => await ChangePriceAsync(job, settings.Rates, admin),
            "change_colour" => await ChangeColourAsync(job, settings.Theme ?? SiteSettingsService.DefaultTheme, admin),
            "restore_colour" => await RestoreColourAsync(job, settings.Theme ?? SiteSettingsService.DefaultTheme, admin),
            "restore_text" => await RestoreTextAsync(job, settings.Blocks, admin),
            _ => await ChangeTextAsync(job, settings.Blocks, admin)
        };
    }

    // ---------- Prices ----------

    private async Task<HobiAnswer> ChangePriceAsync(HobiJob job, SiteRates rates, int admin)
    {
        var card = Page(job.Role, "prices");
        var isCommission = HobiActions.Has(job.Written, @"commission|عمولة|العموله|نسبة|%");
        var isHome = HobiActions.Has(job.Written, @"home ?page|front page|الرئيسية");
        if (!isCommission && !isHome && !HobiActions.Has(job.Written, @"listing|publish|classes page|نشر"))
            return Ask(job, "Which one: the commission, the home page price, or the publishing price?", "أيها: العمولة، أم سعر الصفحة الرئيسية، أم سعر النشر؟",
                job.Arabic ? ["العمولة", "سعر الصفحة الرئيسية", "سعر النشر"] : ["The commission", "The home page price", "The publishing price"]);
        if (HobiOrderWords.NumberIn(job.Written) is not { } number)
            return isCommission ? Ask(job, "What percentage? For example 12.", "كم النسبة؟ مثلًا 12.") : Ask(job, "How many JOD for each day? For example 1.5.", "كم دينارًا لليوم الواحد؟ مثلًا 1.5.");

        if (isCommission)
        {
            if (number == rates.DefaultCommissionPercent) return Same(job.Say($"The commission is already {number:0.##}%.", $"العمولة {number:0.##}% من قبل."), card);
            if (await site.SaveCommissionAsync(number, admin, job.Token) is { } wrong) return Refused(job, wrong, card);
            return Done(job.Order, job.Say($"The commission is now {number:0.##}%. It was {rates.DefaultCommissionPercent:0.##}%. It counts for new classes only. Classes that were already sent keep their old commission.",
                $"أصبحت العمولة {number:0.##}%، وكانت {rates.DefaultCommissionPercent:0.##}%. تُحسب على الدورات الجديدة فقط، وما أُرسل قبل ذلك يبقى على عمولته."), card)
                .Then(job.Say($"Change the commission back to {rates.DefaultCommissionPercent:0.##}%", $"غيّر العمولة إلى {rates.DefaultCommissionPercent:0.##}%"));
        }

        var before = isHome ? rates.HomepageDailyFils : rates.FreeListingDailyFils;
        var fils = number is >= 0 and <= 1000 && decimal.Round(number, 3) == number ? (long)(number * 1000) : -1;
        if (fils == before) return Same(job.Say($"It is already {Money(fils, false)} for each day.", $"السعر من قبل {Money(fils, true)} لليوم."), card);
        if (await site.SaveDailyPriceAsync(isHome, fils, admin, job.Token) is { } error) return Refused(job, error, card);
        return Done(job.Order, isHome
            ? job.Say($"A place on the home page now costs {Money(fils, false)} for each day. It was {Money(before, false)}. Offers that are ready keep their old price.", $"أصبح الظهور في الصفحة الرئيسية {Money(fils, true)} لليوم، وكان {Money(before, true)}. العروض الجاهزة تبقى على سعرها.")
            : job.Say($"Publishing a free class now costs {Money(fils, false)} for each day. It was {Money(before, false)}. Offers that are ready keep their old price.", $"أصبح نشر الدورة المجانية {Money(fils, true)} لليوم، وكان {Money(before, true)}. العروض الجاهزة تبقى على سعرها."), card)
            .Then(isHome ? job.Say($"Change the home page price back to {before / 1000m:0.###} JOD", $"غيّر سعر الصفحة الرئيسية إلى {before / 1000m:0.###} دينار")
                : job.Say($"Change the publishing price back to {before / 1000m:0.###} JOD", $"غيّر سعر النشر إلى {before / 1000m:0.###} دينار"));
    }

    // ---------- Colours ----------

    private static readonly (string Key, string Words, string English, string Arabic)[] Places =
    [
        ("background", @"background|خلفي", "background", "لون الخلفية"), ("text", @"\btexts?\b|\bwords?\b|\bwriting|\bfont|نص|كتابة|خط(\s|$)|كلام", "text colour", "لون النص"),
        ("secondary", @"secondary|accent|highlight|مميز|مميّز|ثانوي", "accent colour", "اللون المميّز"), ("success", @"\bsuccess|نجاح", "success colour", "لون النجاح"),
        ("warning", @"\bwarning|تنبيه|تحذير", "warning colour", "لون التنبيه"), ("error", @"\berrors?\b|خطأ|أخطاء", "error colour", "لون الخطأ"),
        ("info", @"\binfo|معلوم", "information colour", "لون المعلومات"), ("primary", @"\bmain|primary|button|أساسي|اساسي|رئيسي|أزرار|ازرار|كبسات|زر", "main colour", "اللون الأساسي")
    ];

    private async Task<HobiAnswer> ChangeColourAsync(HobiJob job, SiteTheme theme, int admin)
    {
        var card = Page(job.Role, "website");
        var (hex, isExact) = HobiOrderWords.NewValueIn(job.Message) is { } value && SiteColours.Find(value) is { Hex: not null } last ? last : SiteColours.Find(job.Written);
        if (hex is null) return Ask(job, "Which colour? Write a name such as dark blue, or a code such as #1F5FA8.", "أي لون؟ اكتب اسمه مثل أزرق غامق، أو رمزه مثل ‎#1F5FA8.", job.Arabic ? ["أزرق", "كحلي", "بنفسجي", "أخضر"] : ["Blue", "Navy", "Purple", "Green"]);
        // "Make the colour blue" means the main one, the colour of the buttons.
        var place = Places.FirstOrDefault(row => HobiActions.Has(job.Written, row.Words), Places[^1]);
        if (!isExact) hex = SiteColours.Fit(hex, place.Key, theme, job.Written);
        var before = Read(theme, place.Key);
        if (string.Equals(before, hex, StringComparison.OrdinalIgnoreCase)) return Same(job.Say($"The {place.English} is already {Keep(hex)}.", $"{place.Arabic} هو {Keep(hex)} من قبل."), card);
        var changed = Write(theme, place.Key, hex);
        if (SiteColours.Problem(changed) is { } problem) return Same(job.Say(problem.English, problem.Arabic), card);
        if (await site.SaveColoursAsync(changed, admin, job.Token) is { } error) return Refused(job, error, card);
        return Done(job.Order, job.Say($"The {place.English} is now {Keep(hex)}. You see it here now, and everybody sees it when they open a page.", $"أصبح {place.Arabic} {Keep(hex)}. تراه هنا الآن، ويراه الجميع عند فتح أي صفحة."), card)
            // The way back to the original colours is always the first button. The colour before it is there when it was another one.
            .Then(changed == SiteSettingsService.DefaultTheme ? null : job.Say("Bring back the original colours", "رجّع الألوان الأصلية"),
                theme == SiteSettingsService.DefaultTheme ? null : job.Say($"Change the {place.English} back to {before}", $"غيّر {place.Arabic} إلى {before}")) with { Theme = changed };
    }

    private async Task<HobiAnswer> RestoreColourAsync(HobiJob job, SiteTheme theme, int admin)
    {
        var card = Page(job.Role, "website");
        var place = Places.FirstOrDefault(row => HobiActions.Has(job.Written, row.Words));
        var original = place.Key is null ? SiteSettingsService.DefaultTheme : Write(theme, place.Key, Read(SiteSettingsService.DefaultTheme, place.Key));
        if (original == theme) return Same(job.Say("The website already has its original colours.", "الموقع بألوانه الأصلية من قبل."), card);
        if (SiteColours.Problem(original) is { } problem) return Same(job.Say(problem.English, problem.Arabic), card).Then(job.Say("Bring back the original colours", "رجّع الألوان الأصلية"));
        if (await site.SaveColoursAsync(original, admin, job.Token) is { } error) return Refused(job, error, card);
        return Done(job.Order, place.Key is null ? job.Say("The original colours of the website are back.", "عادت ألوان الموقع الأصلية.")
            : job.Say($"The original {place.English} is back.", $"عاد {place.Arabic} الأصلي."), card) with { Theme = original };
    }

    private static string Read(SiteTheme theme, string place) => place switch
    {
        "background" => theme.Background, "text" => theme.Text, "secondary" => theme.Secondary, "success" => theme.Success,
        "warning" => theme.Warning, "error" => theme.Error, "info" => theme.Info, _ => theme.Primary
    };

    private static SiteTheme Write(SiteTheme theme, string place, string hex) => place switch
    {
        "background" => theme with { Background = hex }, "text" => theme with { Text = hex }, "secondary" => theme with { Secondary = hex }, "success" => theme with { Success = hex },
        "warning" => theme with { Warning = hex }, "error" => theme with { Error = hex }, "info" => theme with { Info = hex }, _ => theme with { Primary = hex }
    };

    // ---------- Texts ----------

    // The person writes the old words as they are on the page, so no text is changed by a guess.
    private async Task<HobiAnswer> ChangeTextAsync(HobiJob job, List<SiteBlock> saved, int admin)
    {
        var card = Page(job.Role, "website");
        // The order may come in two messages: first the old words, then the new ones.
        var (old, text) = job.Written.Split('\n').Reverse().Select(HobiOrderWords.ChangeIn).FirstOrDefault(change => change.Old is not null);
        if (job.Order.TextIsMessage) text = job.Message;
        var isHeading = HobiActions.Has(job.Written, @"(main|big|home ?page|front page|website|site) (title|heading|headline)|(title|heading|headline) (of|on) the (home ?page|front page|website|site)|العنوان الرئيسي|عنوان (الصفحة الرئيسية|الرئيسية|الموقع)");
        var texts = Texts(saved);
        var found = old is null ? [] : Find(texts, old);
        if (found.Count == 0 && isHeading)
        {
            found = texts.Where(item => item.Id == "home-hero-heading").ToList();
            old = null;
            text ??= HobiActions.Quoted(job.Message) ?? HobiOrderWords.NewValueIn(job.Message);
        }
        if (found.Count == 0) return old is null
            ? Ask(job, "Write the words that are on the page and the new ones, like this: “Find Your Next” to “Find Your New”.", "اكتب لي الكلمات الموجودة في الصفحة والكلمات الجديدة، هكذا: «Find Your Next» إلى «Find Your New».") with { Cards = [card] }
            : Same(job.Say($"I can’t find {Keep(old)} on the pages of the website. Copy the words exactly as they are in English, or press the text on this page.", $"لم أجد {Keep(old)} في صفحات الموقع. انسخ الكلمات كما هي بالنسخة الإنجليزية، أو اضغط على النص من هذه الصفحة."), card);
        if (found.Count > 1) return Same(job.Say("These words are in more than one place. Write a longer part of the text:", "هذه الكلمات في أكثر من مكان. اكتب جزءًا أطول من النص:") + "\n" +
            string.Join("\n", found.Take(5).Select(item => $"{PageName(item.Page, job.Arabic)}: {Keep(Snippet(item.Body!))}")), card);
        if (string.IsNullOrWhiteSpace(text)) return Ask(job, $"What is the new text for “{Snippet(found[0].Body!)}”?", $"ما هو النص الجديد بدل «{Snippet(found[0].Body!)}»؟", wantsText: true);

        var one = found[0];
        // A part of a longer text changes only that part.
        var at = old is null ? -1 : one.Body!.IndexOf(old, StringComparison.OrdinalIgnoreCase);
        var body = at < 0 ? text.Trim() : one.Body![..at] + text.Trim() + one.Body[(at + old!.Length)..];
        if (await site.SaveBlockAsync(one.Id, new SiteBlockUpdate(body, null), admin, job.Token) is { } error) return Refused(job, error, card);
        return Done(job.Order, job.Say($"I changed the text on this page: {PageName(one.Page, false)}.\nBefore: {Keep(Short(one.Body))}\nNow: {Keep(Short(body))}", $"غيّرت النص في {PageName(one.Page, true)}.\nقبل: {Keep(Short(one.Body))}\nالآن: {Keep(Short(body))}"),
            PageCard(one.Page, job), card).Then(job.Say($"Bring back the original text: {Snippet(body)}", $"رجّع النص الأصلي: {Snippet(body)}"));
    }

    private async Task<HobiAnswer> RestoreTextAsync(HobiJob job, List<SiteBlock> saved, int admin)
    {
        var card = Page(job.Role, "website");
        var original = SiteSettingsService.OriginalTexts.ToDictionary(item => item.Id);
        var changed = Texts(saved).Where(item => item.Body != original[item.Id].Body).ToList();
        if (changed.Count == 0) return Same(job.Say("Every text is already the original one.", "كل النصوص هي الأصلية من قبل."), card);
        var words = HobiActions.Quoted(job.Message) ?? (job.Message == job.Written ? null : job.Message);
        var found = words is null ? changed : Find(changed, words.TrimEnd('…'));
        if (found.Count != 1) return Ask(job, "Which text should be the original one again?", "أي نص أعيده إلى الأصل؟", (found.Count == 0 ? changed : found).Select(item => Snippet(item.Body!)));
        await site.RestoreBlockAsync(found[0].Id, admin, job.Token);
        return Done(job.Order, job.Say($"The original text is back: {Keep(Short(original[found[0].Id].Body))}", $"عاد النص الأصلي: {Keep(Short(original[found[0].Id].Body))}"), PageCard(found[0].Page, job), card);
    }

    // What the pages show now: the saved text, or the original one.
    private static List<SiteBlock> Texts(List<SiteBlock> saved) =>
        SiteSettingsService.OriginalTexts.Select(item => saved.FirstOrDefault(row => row.Id == item.Id) is { Body: not null } now ? item with { Body = now.Body } : item).ToList();

    // The whole text first, then a part of one.
    public static List<SiteBlock> Find(List<SiteBlock> texts, string words)
    {
        var wanted = HobiDetails.Plain(words);
        if (wanted == "") return [];
        var same = texts.Where(item => HobiDetails.Plain(item.Body!) == wanted).ToList();
        return same.Count > 0 ? same : wanted.Length < 4 ? [] : texts.Where(item => $" {HobiDetails.Plain(item.Body!)} ".Contains($" {wanted} ")).ToList();
    }

    private static readonly Dictionary<string, (string English, string Arabic, string Href)> Pages = new()
    {
        ["home"] = ("Home page", "الصفحة الرئيسية", "/"), ["about"] = ("About Us", "من نحن", "/About"), ["classes"] = ("Classes & Events", "الدورات والفعاليات", "/Classes/Browse"),
        ["communities"] = ("Communities", "المجتمعات", "/Communities"), ["contact"] = ("Contact Us", "تواصل معنا", "/Contact"), ["hobbyDiscovery"] = ("Find your hobby", "اكتشف هوايتك", "/Discover"),
        ["ai"] = ("Practice ideas", "أفكار للتدريب", "/Journey"), ["journey"] = ("Journey", "الرحلة", "/Journey"), ["privacy"] = ("Privacy Policy", "سياسة الخصوصية", "/Privacy"), ["terms"] = ("Terms & Conditions", "الشروط والأحكام", "/Terms")
    };

    private static string PageName(string page, bool arabic) => Say(arabic, Pages[page].English, Pages[page].Arabic);
    private static HobiCard PageCard(string page, HobiJob job) => new(PageName(page, job.Arabic), job.Say("See it on the website", "شاهده على الموقع"), Pages[page].Href);
}
