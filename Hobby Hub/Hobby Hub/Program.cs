using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Email;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.Services.Communities;
using Hobby_Hub.Services.Discovery;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Payments;
using Hobby_Hub.Services.Journey;
using Hobby_Hub.Services.Hobi;
using Hobby_Hub.Services.Site;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;

var seedRoles = args.Length == 1 && args[0] == "--seed-roles";
var seedAdmin = args.Length == 1 && args[0] == "--seed-admin";
var seedCommunities = args.Length == 1 && args[0] == "--seed-communities";
var seedCommunityMembers = args.Length == 1 && args[0] == "--seed-community-test-members";
var builder = WebApplication.CreateBuilder(seedRoles || seedAdmin || seedCommunities || seedCommunityMembers ? Array.Empty<string>() : args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddMemoryCache();
// The quiz answers stay for the day, so a member who comes back still finds the suggestions.
builder.Services.AddSession(options => options.IdleTimeout = TimeSpan.FromHours(12));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddScoped<SmtpEmailSender>();
builder.Services.AddScoped<AccountRegistrationService>();
builder.Services.AddScoped<MemberIdentityService>();
builder.Services.AddScoped<MemberOverviewService>();
builder.Services.AddScoped<MemberHobbyService>();
builder.Services.AddScoped<CatalogReadService>();
builder.Services.AddScoped<CommunityService>();
builder.Services.AddScoped<JourneyService>();
builder.Services.AddScoped<SiteSettingsService>();
builder.Services.AddScoped<WorkspaceActivityService>();
builder.Services.AddScoped<OrganizerConversationService>();
builder.Services.AddScoped<WorkspaceStatisticsService>();
builder.Services.AddScoped<WorkspaceMenuService>();
builder.Services.Configure<JourneyAiOptions>(builder.Configuration.GetSection("JourneyAi"));
builder.Services.AddHttpClient<JourneyAiService>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.Configure<HobiAiOptions>(builder.Configuration.GetSection("HobiAi"));
builder.Services.PostConfigure<HobiAiOptions>(options =>
{
    if (options.Second.ApiKey is not { Length: > 0 }) options.Second.ApiKey = builder.Configuration["JourneyAi:Primary:ApiKey"] ?? "";
});
builder.Services.AddHttpClient<HobiAiClient>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<HobiHobbyNames>();
builder.Services.AddScoped<HobiWriter>();
builder.Services.AddScoped<HobiRecordReader>();
builder.Services.AddScoped<HobiAccountService>();
builder.Services.AddScoped<ContactMessageService>();
builder.Services.AddScoped<HobiMemberActions>();
builder.Services.AddScoped<HobiOrganizerActions>();
builder.Services.AddScoped<HobiAdminActions>();
builder.Services.AddScoped<HobiRequestActions>();
builder.Services.AddScoped<HobiWebsiteActions>();
builder.Services.AddScoped<HobiCatalogActions>();
builder.Services.AddScoped<HobiInvoices>();
builder.Services.AddScoped<CatalogEditService>();
builder.Services.AddScoped<HobiService>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("JourneyAi", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = Math.Clamp(builder.Configuration.GetValue("JourneyAi:RequestsPerMinute", 4), 1, 20),
            Window = TimeSpan.FromMinutes(1)
        }));
    // Members are counted by account and visitors by address, so visitors do not share one limit.
    options.AddPolicy("Hobi", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? VisitorAddress(context),
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = Math.Clamp(builder.Configuration.GetValue("HobiAi:RequestsPerMinute", 8), 1, 30),
            Window = TimeSpan.FromMinutes(1)
        }));
    // The map asks while someone types. This stops one account from flooding the search.
    options.AddPolicy("Places", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 240, Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddScoped<DiscoveryQuestionReadService>();
builder.Services.AddScoped<DiscoverySavedHobbies>();
builder.Services.Configure<DiscoveryAiOptions>(builder.Configuration.GetSection("DiscoveryAi"));
builder.Services.AddHttpClient<DiscoveryAiService>().ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<PublishedActivityReadService>();
builder.Services.AddScoped<ActivitySubmissionService>();
builder.Services.AddSingleton<JordanPlaces>();
builder.Services.AddHttpClient<PlaceSearchService>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(4);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("StudentCapstone/1.0");
    })
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<ActivityOfferService>();
builder.Services.AddScoped<ActivityPublicationService>();
builder.Services.AddScoped<PublicationCheckoutService>();
builder.Services.AddScoped<FreeEnrollmentService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<PaidEnrollmentService>();
builder.Services.AddScoped<OrganizerSettlementService>();
builder.Services.AddScoped<InvoicePaperService>();
builder.Services.AddScoped<ContactAnswerService>();
builder.Services.AddScoped<CliqCheckoutService>();
builder.Services.AddHttpClient<CliqSandboxClient>(client => client.Timeout = TimeSpan.FromSeconds(12))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<PayPalCheckoutService>();
builder.Services.AddScoped<PayPalPublicationService>();
builder.Services.AddHttpClient<PayPalSandboxClient>(client => client.Timeout = TimeSpan.FromSeconds(20))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ActivityPreviewClock>();
builder.Services.AddScoped<AdminAccountService>();
builder.Services.AddScoped<MemberAccountStatusService>();

var app = builder.Build();

if (seedCommunities || seedCommunityMembers)
{
    if (seedCommunityMembers && !app.Environment.IsDevelopment())
        throw new InvalidOperationException("Test members are available only in Development.");

    await using var scope = app.Services.CreateAsyncScope();
    var services = scope.ServiceProvider;
    var count = await CommunitySetup.SeedAsync(services.GetRequiredService<ApplicationDbContext>());
    Console.WriteLine($"Created {count} missing communities.");
    if (seedCommunityMembers)
    {
        await CommunitySetup.SeedMembersAsync(
            services.GetRequiredService<UserManager<ApplicationUser>>(),
            services.GetRequiredService<AccountRegistrationService>(),
            builder.Configuration["Communities:TestMemberPassword"]);
    }
    return;
}

if (seedRoles || seedAdmin)
{
    await using var scope = app.Services.CreateAsyncScope();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    await IdentityRoleSeeder.SeedAsync(roleManager);
    if (seedAdmin)
    {
        await AdminAccountSeeder.SeedAsync(app.Configuration,
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            scope.ServiceProvider.GetRequiredService<AccountRegistrationService>());
        Console.WriteLine("The HobbyHub admin account is ready.");
    }
    else
    {
        Console.WriteLine("Account roles are ready.");
    }
    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseMiddleware<PictureCacheMiddleware>();
// A visitor often opens another page before the last one has finished. Stopping its database reading halfway throws an error,
// and Visual Studio can pause the whole site on it. A page only reads, so it finishes quietly. Forms and payments are not changed.
app.Use((context, next) =>
{
    if (HttpMethods.IsGet(context.Request.Method)) context.RequestAborted = CancellationToken.None;
    return next(context);
});
// A visitor who opens a wrong address sees the HobbyHub "not found" page. Requests from JavaScript keep their plain answer.
app.UseWhen(context => HttpMethods.IsGet(context.Request.Method) && context.Request.Headers.Accept.ToString().Contains("text/html"),
    pages => pages.UseStatusCodePagesWithReExecute("/Home/PageNotFound"));
app.UseRouting();

app.UseAuthentication();
app.UseMiddleware<TemporaryPasswordMiddleware>();
app.UseAuthorization();
app.UseRateLimiter();
app.UseSession();

// Pictures, styles and scripts are the same for everyone, so they are sent before the login check.
// Without ShortCircuit, every file of a page asks the database again who the member is: about 200 questions for one page.
app.MapStaticAssets().ShortCircuit();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("HobbyHub:OpenLocalBrowser"))
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        try
        {
            using var browser = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "https://localhost:7100",
                UseShellExecute = true
            });
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            app.Logger.LogWarning(error, "Could not open HobbyHub in the default browser.");
        }
    });
}

app.Run();

// Through the Cloudflare link every visitor arrives from this computer, so Cloudflare's own header says who it is.
static string VisitorAddress(HttpContext context)
{
    var address = context.Connection.RemoteIpAddress;
    var forwarded = context.Request.Headers["CF-Connecting-IP"].ToString();
    return address is not null && System.Net.IPAddress.IsLoopback(address) && forwarded.Length is > 0 and <= 45
        ? forwarded : address?.ToString() ?? "visitor";
}
