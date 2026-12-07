namespace Hobby_Hub.ViewModels.Site;

public record SiteTheme(string Primary, string Secondary, string Background, string Text,
    string Success, string Warning, string Error, string Info);

public record SiteContact(string Email, string Phone);
public record SiteRates(long FreeListingDailyFils, long HomepageDailyFils, decimal DefaultCommissionPercent);
public record SiteReceivingAccount(string? Holder, string? Method, string? Provider, string? Identifier);
public record SiteBillingInput(long FreeListingDailyFils, long HomepageDailyFils, SiteReceivingAccount? Account);
public record SiteThemeInput(SiteTheme? Theme, decimal DefaultCommissionPercent, Dictionary<string, string>? CategoryTints);
public record SiteBlockUpdate(string? Body, string? ImageUrl);
public record SiteFaqInput(string? Question, string? Answer);

public record SiteBlock(string Id, string Page, string? Body, string? ImageUrl);
public record SiteFaq(string Id, string Question, string Answer);
public record PublicSiteSettings(SiteTheme? Theme, SiteContact Contact, SiteRates Rates,
    List<SiteBlock> Blocks, List<SiteFaq> Faqs);
