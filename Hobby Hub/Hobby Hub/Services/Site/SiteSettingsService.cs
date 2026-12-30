using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.ViewModels.Site;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Site;

public class SiteSettingsService(ApplicationDbContext database, TimeProvider clock)
{
    public static readonly SiteTheme DefaultTheme = new("#1E6B52", "#E0A83A", "#FAF3E8", "#403A34",
        "#2F7D4F", "#B7791F", "#B3363A", "#0F766E");
    // The palette used before the redesign. Saved rows that still hold it follow the new defaults.
    private static readonly SiteTheme PreviousDefaultTheme = new("#ED7052", "#F6A15A", "#FFF8F1", "#332E2A",
        "#7DA477", "#E0A63A", "#C8503E", "#5B8FA8");
    private static readonly SiteContact DefaultContact = new("hello@hobbyhub.example", "0790000000");
    private static readonly SiteRates DefaultRates = new(1000, 1000, 15);
    private static readonly ContentCatalog Catalog = LoadContentCatalog();

    // Every text that the administrator can change, with its page and its original words. Pictures are not in the list.
    public static readonly IReadOnlyList<SiteBlock> OriginalTexts =
        Catalog.Sections.Where(row => !row.Value.AllowsImage).Select(row => new SiteBlock(row.Key, row.Value.Page, row.Value.Text, null)).ToList();

    public async Task<PublicSiteSettings> ReadPublicAsync(CancellationToken token)
    {
        var settings = await database.PlatformSettings.AsNoTracking().SingleOrDefaultAsync(token);
        var rows = await database.ContentBlocks.AsNoTracking().OrderBy(item => item.SortOrder)
            .ThenBy(item => item.ContentBlockId).ToListAsync(token);
        var blocks = rows.Where(row => row.IsActive && row.BlockType != "FAQ" && Catalog.Sections.ContainsKey(row.BlockKey))
            .Select(row => new SiteBlock(row.BlockKey, row.PageKey, row.BodyText, row.ImagePath)).ToList();
        return new PublicSiteSettings(settings is null ? null : Theme(settings),
            settings is null ? DefaultContact : new SiteContact(settings.ContactEmail, settings.ContactPhone),
            Rates(settings), blocks, MergeFaqs(rows));
    }

    public static async Task<SiteRates> ReadRatesAsync(ApplicationDbContext database, CancellationToken token) =>
        Rates(await database.PlatformSettings.AsNoTracking().SingleOrDefaultAsync(token));

    public async Task<object> ReadAdminAsync(CancellationToken token)
    {
        var site = await ReadPublicAsync(token);
        var settings = await database.PlatformSettings.AsNoTracking().SingleOrDefaultAsync(token);
        var categoryTints = await database.Categories.OrderBy(category => category.SortOrder)
            .Select(category => new { Id = category.Slug, category.Name, category.TintColor }).ToListAsync(token);
        return new
        {
            Site = site with { Theme = site.Theme ?? DefaultTheme },
            CategoryTints = categoryTints,
            Account = new SiteReceivingAccount(settings?.ReceivingAccountName,
                settings?.ReceivingMethod?.ToLowerInvariant(), settings?.ReceivingProvider, settings?.ReceivingAccountNumber)
        };
    }

    public async Task<string?> SaveThemeAsync(SiteThemeInput input, int adminId, CancellationToken token)
    {
        if (input.Theme is not { } theme || input.CategoryTints is null || input.CategoryTints.Count > 100 ||
            !ValidTheme(theme) || input.CategoryTints.Values.Any(value => !IsColor(value)) ||
            input.DefaultCommissionPercent is < 0 or > 100 ||
            decimal.Round(input.DefaultCommissionPercent, 2) != input.DefaultCommissionPercent)
            return "Choose the colours, and enter a percentage from 0 to 100.";

        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var settings = await LockSettingsAsync(adminId, token);
        var slugs = input.CategoryTints.Keys.ToList();
        var categories = await database.Categories.Where(category => slugs.Contains(category.Slug)).ToListAsync(token);
        if (categories.Count != input.CategoryTints.Count || categories.Any(category => !input.CategoryTints.ContainsKey(category.Slug)))
            return "The category list changed. Refresh the page and try again.";

        ApplyTheme(settings, theme);
        settings.DefaultCommissionPercent = input.DefaultCommissionPercent;
        foreach (var category in categories) category.TintColor = input.CategoryTints[category.Slug];
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    // Hobi changes one thing at a time, so everything else stays as it is.
    public async Task<string?> SaveCommissionAsync(decimal percent, int adminId, CancellationToken token)
    {
        if (percent is < 0 or > 100 || decimal.Round(percent, 2) != percent) return "Enter a percentage from 0 to 100.";
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        (await LockSettingsAsync(adminId, token)).DefaultCommissionPercent = percent;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    public async Task<string?> SaveDailyPriceAsync(bool homepage, long fils, int adminId, CancellationToken token)
    {
        if (fils is < 0 or > 1_000_000) return "Enter a daily price between JOD 0 and JOD 1000.";
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var settings = await LockSettingsAsync(adminId, token);
        if (homepage) settings.HomepageDailyFils = fils;
        else settings.FreeListingDailyFils = fils;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    public async Task<string?> SaveColoursAsync(SiteTheme theme, int adminId, CancellationToken token)
    {
        if (!ValidTheme(theme)) return "Choose the colours again.";
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        ApplyTheme(await LockSettingsAsync(adminId, token), theme);
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    public async Task<string?> SaveBillingAsync(SiteBillingInput input, int adminId, CancellationToken token)
    {
        if (input.FreeListingDailyFils is < 0 or > 1_000_000 || input.HomepageDailyFils is < 0 or > 1_000_000)
            return "Enter a daily price between JOD 0 and JOD 1000.";

        var account = input.Account;
        var name = account?.Holder?.Trim();
        var provider = account?.Provider?.Trim();
        var identifier = account?.Identifier?.Trim();
        var hasAccount = !string.IsNullOrEmpty(name) || !string.IsNullOrEmpty(provider) || !string.IsNullOrEmpty(identifier);
        if (hasAccount)
        {
            if (account?.Method != "cliq") return "HobbyHub’s account has to be a CliQ account.";
            if (name?.Length > 120 || provider?.Length > 100 || identifier?.Length > 80)
                return "The account details are too long.";
            var error = ActivitySubmissionRules.ValidateReceivingDetails(name, provider, "cliq", identifier);
            if (error is not null) return error;
        }

        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var settings = await LockSettingsAsync(adminId, token);
        settings.FreeListingDailyFils = input.FreeListingDailyFils;
        settings.HomepageDailyFils = input.HomepageDailyFils;
        settings.ReceivingAccountName = hasAccount ? name : null;
        settings.ReceivingMethod = hasAccount ? "CliQ" : null;
        settings.ReceivingProvider = hasAccount ? provider : null;
        settings.ReceivingAccountNumber = hasAccount ? identifier : null;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    public async Task<string?> SaveContactAsync(SiteContact input, int adminId, CancellationToken token)
    {
        var email = input.Email?.Trim() ?? "";
        var phone = input.Phone?.Trim() ?? "";
        if (email.Length > 254 || !MailAddress.TryCreate(email, out var address) || address.Address != email)
            return "Enter a valid email address.";
        if (!JordanianMobile.IsValid(phone))
            return JordanianMobile.ErrorMessage;

        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var settings = await LockSettingsAsync(adminId, token);
        settings.ContactEmail = email;
        settings.ContactPhone = phone;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    public async Task<string?> SaveBlockAsync(string key, SiteBlockUpdate input, int adminId, CancellationToken token)
    {
        if (!Catalog.Sections.TryGetValue(key, out var section)) return "This part of the website was not found.";
        var body = input.Body?.Trim();
        var image = input.ImageUrl?.Trim();
        if (string.IsNullOrEmpty(body) || body.Length > 5000)
            return "Write up to 5000 characters.";
        if (!string.IsNullOrEmpty(image) && (!section.AllowsImage || !IsImageReference(image)))
            return "Use a picture link that starts with https, or a picture from the site.";

        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var row = await LockBlockAsync(key, section.Page, section.AllowsImage ? "Image" : "Text", adminId, token);
        row.BodyText = body;
        row.ImagePath = string.IsNullOrEmpty(image) ? null : image;
        row.IsActive = true;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    // The saved text leaves the page, so the original one of the website shows again.
    public Task RestoreBlockAsync(string key, int adminId, CancellationToken token) =>
        database.ContentBlocks.Where(block => block.BlockKey == key && block.BlockType != "FAQ").ExecuteUpdateAsync(update => update
            .SetProperty(block => block.IsActive, false).SetProperty(block => block.UpdatedByUserId, adminId)
            .SetProperty(block => block.UpdatedAt, clock.GetUtcNow().UtcDateTime), token);

    public async Task<string?> SaveFaqAsync(string? id, SiteFaqInput? input, int adminId, CancellationToken token)
    {
        var defaults = Catalog.Faqs.FindIndex(faq => faq.Id == id);
        if (id is not null && defaults < 0 && !Regex.IsMatch(id, "^faq-[a-f0-9]{32}$"))
            return "This question was not found.";
        var question = input?.Question?.Trim();
        var answer = input?.Answer?.Trim();
        if (input is not null && (string.IsNullOrEmpty(question) || question.Length > 500 ||
            string.IsNullOrEmpty(answer) || answer.Length > 4000))
            return "Enter a question and an answer.";

        var key = id ?? $"faq-{Guid.NewGuid():N}";
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var row = await LockBlockAsync(key, "home", "FAQ", adminId, token);
        if (id is not null && defaults < 0 && row.ContentBlockId == 0) return "This question was not found.";
        if (row.ContentBlockId == 0) row.SortOrder = defaults < 0 ? Catalog.Faqs.Count : defaults;
        if (input is not null)
        {
            row.Title = question;
            row.BodyText = answer;
        }
        row.IsActive = input is not null;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    private async Task<PlatformSettings> LockSettingsAsync(int adminId, CancellationToken token)
    {
        var settings = await database.PlatformSettings.FromSqlRaw(
            "SELECT * FROM dbo.PlatformSettings WITH (UPDLOCK, HOLDLOCK) WHERE SettingsId = 1").SingleOrDefaultAsync(token);
        if (settings is null)
        {
            settings = new PlatformSettings
            {
                SettingsId = 1, SiteName = "HobbyHub", Tagline = "Discover • Learn • Connect • Grow",
                ContactEmail = DefaultContact.Email, ContactPhone = DefaultContact.Phone,
                DefaultCommissionPercent = DefaultRates.DefaultCommissionPercent,
                FreeListingDailyFils = DefaultRates.FreeListingDailyFils, HomepageDailyFils = DefaultRates.HomepageDailyFils,
                DiscoveryRevision = 1
            };
            ApplyTheme(settings, DefaultTheme);
            database.PlatformSettings.Add(settings);
        }
        settings.UpdatedByUserId = adminId;
        settings.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        return settings;
    }

    private async Task<ContentBlock> LockBlockAsync(string key, string page, string type, int adminId, CancellationToken token)
    {
        var row = await database.ContentBlocks.FromSqlInterpolated(
            $"SELECT * FROM dbo.ContentBlocks WITH (UPDLOCK, HOLDLOCK) WHERE BlockKey = {key}").SingleOrDefaultAsync(token);
        if (row is null)
        {
            row = new ContentBlock { BlockKey = key, PageKey = page, BlockType = type };
            database.ContentBlocks.Add(row);
        }
        row.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        row.UpdatedByUserId = adminId;
        return row;
    }

    private static List<SiteFaq> MergeFaqs(List<ContentBlock> rows)
    {
        var saved = rows.Where(row => row.BlockType == "FAQ").ToDictionary(row => row.BlockKey);
        var results = new List<SiteFaq>();
        foreach (var faq in Catalog.Faqs)
        {
            if (!saved.Remove(faq.Id, out var row)) results.Add(faq);
            else if (row.IsActive) results.Add(new SiteFaq(row.BlockKey, row.Title!, row.BodyText!));
        }
        results.AddRange(saved.Values.Where(row => row.IsActive)
            .Select(row => new SiteFaq(row.BlockKey, row.Title!, row.BodyText!)));
        return results;
    }

    private static SiteTheme Theme(PlatformSettings settings) => new(
        CurrentColor(settings.PrimaryColor, PreviousDefaultTheme.Primary, DefaultTheme.Primary),
        CurrentColor(settings.SecondaryColor, PreviousDefaultTheme.Secondary, DefaultTheme.Secondary),
        CurrentColor(settings.BackgroundColor, PreviousDefaultTheme.Background, DefaultTheme.Background),
        CurrentColor(settings.TextColor, PreviousDefaultTheme.Text, DefaultTheme.Text),
        CurrentColor(settings.SuccessColor, PreviousDefaultTheme.Success, DefaultTheme.Success),
        CurrentColor(settings.WarningColor, PreviousDefaultTheme.Warning, DefaultTheme.Warning),
        CurrentColor(settings.ErrorColor, PreviousDefaultTheme.Error, DefaultTheme.Error),
        CurrentColor(settings.InfoColor, PreviousDefaultTheme.Info, DefaultTheme.Info));

    // A color the administrator chose is kept. Only an untouched old default is replaced.
    private static string CurrentColor(string saved, string previousDefault, string newDefault) =>
        string.Equals(saved, previousDefault, StringComparison.OrdinalIgnoreCase) ? newDefault : saved;

    private static void ApplyTheme(PlatformSettings settings, SiteTheme theme)
    {
        settings.PrimaryColor = theme.Primary;
        settings.SecondaryColor = theme.Secondary;
        settings.BackgroundColor = theme.Background;
        settings.TextColor = theme.Text;
        settings.SuccessColor = theme.Success;
        settings.WarningColor = theme.Warning;
        settings.ErrorColor = theme.Error;
        settings.InfoColor = theme.Info;
    }

    private static SiteRates Rates(PlatformSettings? settings) => settings is null ? DefaultRates :
        new SiteRates(settings.FreeListingDailyFils, settings.HomepageDailyFils, settings.DefaultCommissionPercent);

    private static bool IsColor(string? value) => value is not null && Regex.IsMatch(value, "^#[0-9a-fA-F]{6}$");

    private static bool ValidTheme(SiteTheme theme) =>
        new[] { theme.Primary, theme.Secondary, theme.Background, theme.Text, theme.Success, theme.Warning, theme.Error, theme.Info }
            .All(IsColor);

    private static bool IsImageReference(string value)
    {
        if (value.Length > 512) return false;
        if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
            return uri.UserInfo.Length == 0;
        return Regex.IsMatch(value, @"^/?(?:animation|pages|shared|images)/[a-zA-Z0-9_./ -]+.(?:png|jpe?g|webp|avif)$",
            RegexOptions.IgnoreCase) && !value.Contains("..", StringComparison.Ordinal);
    }

    private static ContentCatalog LoadContentCatalog()
    {
        using var stream = typeof(SiteSettingsService).Assembly.GetManifestResourceStream("HobbyHub.SiteContentCatalog.json")!;
        return JsonSerializer.Deserialize<ContentCatalog>(stream, JsonSerializerOptions.Web)!;
    }

    private sealed record ContentCatalog(Dictionary<string, EditableSection> Sections, List<SiteFaq> Faqs);
    private sealed record EditableSection(string Page, bool AllowsImage, string Text);
}
