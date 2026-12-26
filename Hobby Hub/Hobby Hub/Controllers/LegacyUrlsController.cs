using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

// Old addresses in bookmarks and emails. Each one sends the visitor to the new address of the same page.
// The move is permanent (301), so browsers and search engines remember the new address.
public class LegacyUrlsController : Controller
{
    [HttpGet("/pages/classes/classesBrowse/classesBrowse.html")]
    public IActionResult Classes(string? hobby) => RedirectToActionPermanent("Browse", "Classes", new { hobby });

    [HttpGet("/pages/classes/classesDetails/classesDetails.html")]
    public IActionResult ActivityDetails(string? id) => RedirectToActionPermanent("Details", "Classes", new { id });

    [HttpGet("/pages/classes/checkout/checkout.html")]
    public IActionResult Checkout(string? id, string? paid) => RedirectToActionPermanent("Checkout", "Classes", new { id, paid });

    [HttpGet("/pages/liveSession/liveSession.html")]
    public IActionResult LiveSession(string? id) => RedirectToActionPermanent("LiveSession", "Classes", new { id });

    [HttpGet("/pages/home/home.html")]
    public IActionResult Home() => RedirectToActionPermanent("Home", "Public");

    [HttpGet("/pages/about/about.html")]
    public IActionResult About() => RedirectToActionPermanent("About", "Public");

    [HttpGet("/pages/privacy/privacy.html")]
    public IActionResult Privacy() => RedirectToActionPermanent("Privacy", "Public");

    [HttpGet("/pages/terms/terms.html")]
    public IActionResult Terms() => RedirectToActionPermanent("Terms", "Public");

    [HttpGet("/pages/hobbyDiscovery/hobbyDiscovery.html")]
    public IActionResult Discover() => RedirectToActionPermanent("Discover", "Public");

    [HttpGet("/pages/communities/introCommunities/introCommunities.html")]
    public IActionResult Communities() => RedirectToActionPermanent("Communities", "Public");

    [HttpGet("/pages/journey/introJourney/journeyIntro.html")]
    public IActionResult Journey() => RedirectToActionPermanent("Journey", "Public");

    [HttpGet("/pages/ai/introAI/aiIntro.html")]
    public IActionResult Ideas() => RedirectToActionPermanent("Ideas", "Public");

    [HttpGet("/pages/contact/contact.html")]
    public IActionResult Contact(string? from) => RedirectToActionPermanent("Contact", "Public", new { from });

    [HttpGet("/pages/classes/classesIntro/classesIntro.html")]
    public IActionResult ClassesIntro(string? hobby) => RedirectToActionPermanent("Classes", "Public", new { hobby });

    [HttpGet("/pages/category/category.html")]
    public IActionResult Category(string? c) => RedirectToActionPermanent("Category", "Public", new { id = c });

    [HttpGet("/pages/communities/communitiesBrowse/communitiesBrowse.html")]
    public IActionResult CommunitiesBrowse(string? hobby) => RedirectToActionPermanent("Browse", "Communities", new { hobby });

    [HttpGet("/pages/community/communityFeed/communityFeed.html")]
    public IActionResult CommunityFeed(string? id) => RedirectToActionPermanent("Feed", "Communities", new { id });

    [HttpGet("/pages/hobbyDiscovery/discoveryFlow/discoveryFlow.html")]
    public IActionResult DiscoveryFlow() => RedirectToActionPermanent("Flow", "Discovery");

    [HttpGet("/pages/hobbyDiscovery/discoveryFlow/quiz/quiz.html")]
    public IActionResult DiscoveryQuiz() => RedirectToActionPermanent("Quiz", "Discovery");

    [HttpGet("/pages/journey/myJourney/myJourney.html")]
    public IActionResult MyJourney() => RedirectToActionPermanent("MyJourney", "Journey");

    [HttpGet("/pages/journey/journeyNewGoal/journeyNewGoal.html")]
    public IActionResult NewGoal() => RedirectToActionPermanent("NewGoal", "Journey");

    [HttpGet("/pages/journey/journeyGoal/journeyGoal.html")]
    public IActionResult Goal(string? id) => RedirectToActionPermanent("Goal", "Journey", new { id });

    [HttpGet("/pages/ai/aiGenerator/aiGenerator.html")]
    public IActionResult IdeaGenerator() => RedirectToActionPermanent("IdeaGenerator", "Journey");

    [HttpGet("/pages/dashboard/dashboard.html")]
    public IActionResult Dashboard() => RedirectToActionPermanent("Dashboard", "Member");

    [HttpGet("/pages/profile/profile.html")]
    public IActionResult Profile() => RedirectToActionPermanent("Profile", "Member");

    [HttpGet("/pages/profile/receipts/{id:int}")]
    public IActionResult Receipt(int id) => RedirectToActionPermanent("Receipt", "Member", new { id });

    [HttpGet("/admin/dashboard/dashboard.html")]
    public IActionResult AdminDashboard(string? tab, string? request) => RedirectToActionPermanent("Dashboard", "Pages", new { area = "Admin", tab, request });

    [HttpGet("/admin/activities/activities.html")]
    public IActionResult AdminActivities(string? tab, string? view, string? activity) => RedirectToActionPermanent("Activities", "Pages", new { area = "Admin", tab, view, activity });

    [HttpGet("/admin/catalog/catalog.html")]
    public IActionResult AdminCatalog(string? tab) => RedirectToActionPermanent("Catalog", "Pages", new { area = "Admin", tab });

    [HttpGet("/admin/communities/communities.html")]
    public IActionResult AdminCommunities() => RedirectToActionPermanent("Communities", "Pages", new { area = "Admin" });

    [HttpGet("/admin/payments/payments.html")]
    public IActionResult AdminPayments(string? tab, string? activity) => RedirectToActionPermanent("Payments", "Pages", new { area = "Admin", tab, activity });

    [HttpGet("/admin/settings/settings.html")]
    public IActionResult AdminSettings(string? tab) => RedirectToActionPermanent("Settings", "Pages", new { area = "Admin", tab });

    [HttpGet("/admin/users/users.html")]
    public IActionResult AdminUsers(string? tab) => RedirectToActionPermanent("Index", "Users", new { area = "Admin", tab });

    [HttpGet("/pages/partner/partner.html")]
    public IActionResult NewActivity() => RedirectToActionPermanent("NewActivity", "Organizer");

    [HttpGet("/organizer/requests/{id:int}")]
    public IActionResult OrganizerRequest(int id) => RedirectToActionPermanent("RequestDetails", "Organizer", new { id });

    [HttpGet("/pages/login/login.html")]
    public IActionResult Login(string? returnUrl) => RedirectToActionPermanent("Login", "Account", new { returnUrl });

    [HttpGet("/pages/login/access-denied")]
    public IActionResult AccessDenied(string? returnUrl) => RedirectToActionPermanent("AccessDenied", "Account", new { returnUrl });

    [HttpGet("/pages/signup/signup.html")]
    public IActionResult Signup(string? registerAsOrganizer) => RedirectToActionPermanent("Signup", "Account", new { registerAsOrganizer });

    // Emails that were sent before the addresses changed still have these two links.
    // They stay temporary (302) because the link has a secret token that the browser should not remember.
    [HttpGet("/pages/signup/confirm-email")]
    public IActionResult ConfirmEmail(string? userId, string? token) => RedirectToAction("ConfirmEmail", "Account", new { userId, token });

    [HttpGet("/pages/login/reset-password")]
    public IActionResult ResetPassword(string? userId, string? token) => RedirectToAction("ResetPassword", "Account", new { userId, token });

    [HttpGet("/pages/login/change-password")]
    public IActionResult ChangePassword() => RedirectToActionPermanent("Index", "ChangePassword");

    // A form that was already open when the address changed. The browser sends the same form again to the new address.
    [HttpPost("/pages/login/login.html")]
    public IActionResult LoginForm() => RedirectToActionPreserveMethod("Login", "Account");

    [HttpPost("/pages/login/logout")]
    public IActionResult LogoutForm() => RedirectToActionPreserveMethod("Logout", "Account");

    [HttpPost("/pages/login/forgot-password")]
    public IActionResult ForgotPasswordForm() => RedirectToActionPreserveMethod("ForgotPassword", "Account");

    [HttpPost("/pages/login/reset-password")]
    public IActionResult ResetPasswordForm() => RedirectToActionPreserveMethod("ResetPassword", "Account");

    [HttpPost("/pages/signup/signup.html")]
    public IActionResult SignupForm() => RedirectToActionPreserveMethod("Signup", "Account");

    [HttpPost("/pages/login/change-password")]
    public IActionResult ChangePasswordForm() => RedirectToActionPreserveMethod("Index", "ChangePassword");
}
