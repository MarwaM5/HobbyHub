using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Hobi;
using Hobby_Hub.ViewModels.Catalog;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

// 1. The role comes from the login, and each role has its own pages.
Require(HobiTools.RoleOf(new ClaimsPrincipal(new ClaimsIdentity())) == HobiTools.Visitor, "Nobody signed in is a visitor");
Require(HobiTools.RoleOf(SignedIn(AccountRoles.Organizer)) == AccountRoles.Organizer, "An organizer is an organizer");
foreach (var role in new[] { HobiTools.Visitor, AccountRoles.User, AccountRoles.Organizer })
    Require(HobiTools.PagesFor(role).All(page => !page.Href.StartsWith("/admin")), $"{role} gets no administrator page");
foreach (var role in new[] { HobiTools.Visitor, AccountRoles.User })
    Require(HobiTools.PagesFor(role).All(page => !page.Href.StartsWith("/organizer")), $"{role} gets no organizer page");
Require(HobiTools.PagesFor(HobiTools.Visitor).All(page => !page.Href.StartsWith("/Member")), "A visitor gets no member page");
Console.WriteLine("PASS: every role has only its own pages.");

// Account data: a visitor has no topics, and a topic of another role is refused before anything is read.
// The services are null here on purpose: reading any data would stop the test with an error.
foreach (var role in new[] { HobiTools.Visitor, AccountRoles.User, AccountRoles.Organizer })
    Require(!HobiTools.TopicsFor(role).Keys.Any(topic => topic is "members" or "organizers" or "bookings" && role != AccountRoles.User), "Only the administrator reads other people");
Require(HobiTools.ToolsFor(HobiTools.Visitor, []).All(tool => tool.Name != HobiTools.MyAccount), "A visitor is not offered account data");
var accounts = new HobiAccountService(null!, null!, null!, null!, null!, null!, null!);
foreach (var (role, topic) in new[]
{
    (HobiTools.Visitor, "bookings"), (HobiTools.Visitor, "money"), (AccountRoles.User, "money"), (AccountRoles.User, "my_money"),
    (AccountRoles.Organizer, "money"), (AccountRoles.Organizer, "numbers"), (AccountRoles.Organizer, "bookings"), (AccountRoles.Organizer, "members"), (AccountRoles.User, "members"), (AccountRoles.Admin, "my_money")
})
    Require(await accounts.AnswerAsync(SignedIn(role), role, topic, new HobiRequest("night cooking", [], null, [], null, null, null), "night cooking", false, default) is null, $"{role} cannot read {topic}");
Console.WriteLine("PASS: every role reads only its own topics.");

// The answer is about the class that was named, with the detail that was asked.
List<HobiRecord> classes = [Class("cooking", 10), Class("night cooking", 85), Class("cooookingg", 42), Class("Hand-built Pottery Weekend", 85), Class("bello's dance", 0)];
Require(Found("in night cooking how much did i earn", null) == "night cooking", "The longest name wins");
Require(Found("how much did cooking earn", null) == "cooking", "A short name is not a part of a longer one");
Require(Found("how was it", "nigth cooking") == "night cooking", "A typing mistake is forgiven");
Require(Found("كم ربحت بالنايت كوكينغ", "نايت كوكينغ") == "night cooking", "An English name in Arabic letters is found");
Require(Found("when is the pottery weekend", null) == "Hand-built Pottery Weekend", "A part of the name is enough");
Require(Found("Bello’s Dance?", null) == "bello's dance", "Signs and capital letters do not matter");
Require(HobiDetails.Named(classes, "how much did moon dancing earn", "moon dancing") is { Found.Count: 0, Asked: true }, "An unknown name is said honestly");
Require(Reply("in night cooking how much did i earn").Contains("85.000") && !Reply("in night cooking how much did i earn").Contains("222"), "One class gets its own number, not the total");
Require(Reply("moon dancing", "moon dancing").Contains("not yours"), "Nothing is invented for an unknown class");
Require(HobiDetails.IsWritten("night cooking", "كم ربحت بالنايت كوكينغ") && HobiDetails.IsWritten("Night Cooking", "earn from night cooking?") &&
    !HobiDetails.IsWritten("night cooking", "how much did I earn this month?") && !HobiDetails.IsWritten("night cooking", "وكم أخذ منها؟"), "A name that nobody wrote is not used");
var followUp = new HobiRequest(null, ["your_part"], null, [], null, null, null) { Earlier = ["how many people booked it?", "tell me about night cooking", "and bello's dance"] };
Require(HobiDetails.Named(classes, "how much did I earn from it?", followUp).Found is [{ Title: "night cooking" }], "A follow-up question keeps the last class that was named");
Require(HobiWords.IsAboutEarlier("وكم أخذ HobbyHub منها؟") && !HobiWords.IsAboutEarlier("how much did I earn this month?"), "Only a follow-up looks back");
var most = HobiWords.Complete(new HobiRequest(null, [], null, ["Class"], null, null, null), "What did members pay this month, the most?", true);
Require(most is { Pick: "highest", Period: "this_month", Kinds.Count: 0 } && most.Facts[0] == "members_paid", "Words that the model forgot are read from the message");
var other = new HobiRequest(null, [HobiTools.OtherDetail], null, [], null, null, null);
Require(HobiWords.IsUnknownDetail(other, "is there a lift?") && !HobiWords.IsUnknownDetail(other, "the user Sami, what is the email?") &&
    HobiWords.IsUnknownDetail(new HobiRequest(null, [], null, [], null, null, null), "how many visitors came today?"), "An unknown detail is said honestly");
Require(HobiWords.IsHobbyCount("how much hobbies do we have?") && HobiWords.IsHobbyCount("كم هواية عنا؟") && !HobiWords.IsHobbyCount("how many hobbies did I save?"), "A question about the list of hobbies");
Require(HobiWords.AdminTopic("which class has the most bookings?", "bookings") == "classes" && HobiWords.AdminTopic("who booked the hike?", "classes") == "bookings" &&
    HobiWords.AdminTopic("what did Sami book?", "bookings") == "bookings", "Who booked, and the most booked class, are different questions");
var fewest = HobiWords.Complete(new HobiRequest(null, ["seats_left"], null, ["Class"], null, "open", null), "which class has the fewest bookings", true);
Require(fewest is { Pick: "lowest", State: null, Kinds.Count: 0 } && fewest.Facts[0] == "booked", "Filters that nobody asked for are ignored");
Require(HobiPeriod.Find("this_week", new DateTime(2026, 12, 29, 9, 0, 0, DateTimeKind.Utc)) is { } week && week.From == new DateTime(2026, 12, 26, 21, 0, 0) &&
    week.To - week.From == TimeSpan.FromDays(7), "The week starts on Sunday in Amman");
Console.WriteLine("PASS: names, details, words and periods.");

string? Found(string message, string? name) => HobiDetails.Named(classes, message, name).Found is [var one] ? one.Title : null;
string Reply(string message, string? name = null) => HobiDetails.Answer(classes, new HobiRequest(name, ["your_part"], null, [], null, null, null), message,
    ["your_part"], new Hobby_Hub.ViewModels.Hobi.HobiCard("", "", ""), "{name} is not yours", false, DateTime.UtcNow)!.Reply;
static HobiRecord Class(string title, int part) => new(title, "/organizer/activities/1", [new HobiFact("your_part", $"{part}.000 JOD", part, true, true)], "Class");

// 2. The model may choose only a tool that was offered.
List<CatalogCategoryViewModel> categories = [new("creative", "Creative", null, "#fff", [new("pottery", "Pottery", null, "Clay")])];
var tools = HobiTools.ToolsFor(HobiTools.Visitor, categories);
List<HobiMessage> messages = [new("user", "Find a pottery class")];
var good = ToolCall("find_classes", """{"hobby":"pottery"}""");

using var primary = new Replies(good);
var choice = await Client(primary).ChooseAsync(messages, tools, default);
Require(choice?.Tool == HobiTools.FindClasses && choice.Details.GetProperty("hobby").GetString() == "pottery" && primary.Hosts.Count == 1,
    "A good first answer needs no backup");
using var invented = new Replies(ToolCall("delete_user", "{}"), good);
Require((await Client(invented).ChooseAsync(messages, tools, default))?.Tool == HobiTools.FindClasses && invented.Hosts.Count == 2,
    "A tool that was not offered is refused");
Console.WriteLine("PASS: a tool that was not offered never runs.");

// 3. NVIDIA first, then the model on this computer, then an honest "sorry".
using var fallback = new Replies(null, good);
Require(await Client(fallback).ChooseAsync(messages, tools, default) is not null &&
    fallback.Hosts.SequenceEqual(["primary.example.test", "localhost"]), "The local model answers when the first one is down");
Require(fallback.Keys.SequenceEqual(["test-primary", null]), "The key is sent only to its own provider");
using var busy = new Replies("busy", good);
Require(await Client(busy).ChooseAsync(messages, tools, default) is not null &&
    busy.Hosts.SequenceEqual(["primary.example.test", "primary.example.test"]), "A busy model is asked again before the backup");
using var broken = new Replies("not json", null);
Require(await Client(broken).ChooseAsync(messages, tools, default) is null && broken.Hosts.Count == 2, "Two failures give no answer");
Console.WriteLine("PASS: primary, local backup and double failure.");

static ClaimsPrincipal SignedIn(string role) => new(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"));

static HobiAiClient Client(Replies replies)
{
    var options = new HobiAiOptions();
    options.Primary.Endpoint = "https://primary.example.test/chat/completions";
    options.Primary.ApiKey = "test-primary";
    options.Primary.Model = "test";
    options.Primary.BusyModel = "test-busy";
    options.Backup.Endpoint = "http://localhost:11434/v1/chat/completions";
    options.Backup.Model = "test";
    return new HobiAiClient(new HttpClient(replies), Options.Create(options), NullLogger<HobiAiClient>.Instance);
}

static string ToolCall(string name, string details) => JsonSerializer.Serialize(new
{
    choices = new[] { new { message = new { tool_calls = new[] { new { function = new { name, arguments = details } } } } } }
});

static void Require(bool success, string scenario)
{
    if (!success) throw new InvalidOperationException(scenario);
}

// Answers in place of the real providers. A null reply is a provider that is down.
class Replies(params string?[] replies) : HttpMessageHandler
{
    public List<string> Hosts { get; } = [];
    public List<string?> Keys { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var reply = replies[Hosts.Count];
        Hosts.Add(request.RequestUri!.Host);
        Keys.Add(request.Headers.Authorization?.Parameter);
        return Task.FromResult(reply is null
            ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            : reply == "busy" ? new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(reply, System.Text.Encoding.UTF8, "application/json") });
    }
}
