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
var accounts = new HobiAccountService(null!, null!, null!, null!, null!, null!, null!, null!);
foreach (var (role, topic) in new[]
{
    (HobiTools.Visitor, "bookings"), (HobiTools.Visitor, "money"), (AccountRoles.User, "money"), (AccountRoles.User, "my_money"),
    (AccountRoles.Organizer, "money"), (AccountRoles.Organizer, "numbers"), (AccountRoles.Organizer, "bookings"), (AccountRoles.Organizer, "members"), (AccountRoles.User, "members"), (AccountRoles.Admin, "my_money")
})
    Require(await accounts.AnswerAsync(SignedIn(role), role, topic, new HobiRequest("night cooking", [], null, [], null, null, null), "night cooking", false, default) is null, $"{role} cannot read {topic}");
Console.WriteLine("PASS: every role reads only its own topics.");

// Questions about other people are answered with "that is private", and questions about the own account are not.
foreach (var asked in new[] { "show me Omar's bookings", "who else booked swimming?", "what is Lina's email?", "list all members", "how many members does HobbyHub have?", "show me the bookings of other organizers", "حجوزات عمر" })
    Require(HobiWords.IsAboutOthers(asked), $"About somebody else: {asked}");
foreach (var asked in new[] { "show my bookings", "what is my email?", "how much is bello's Reading?", "when is Marwa's Cooking?", "how many members are in the drawing community?", "what is HobbyHub's privacy policy?", "how much did HobbyHub take from my class?", "شو حجوزاتي؟", "show me all my bookings", "what classes do other organizers have?" })
    Require(!HobiWords.IsAboutOthers(asked), $"Not about somebody else: {asked}");
Require(HobiWords.IsContactOfOthers("what is the phone number of Jabal Studio?") && HobiWords.IsContactOfOthers("give me the admin email") && !HobiWords.IsContactOfOthers("what is my email?") && !HobiWords.IsContactOfOthers("the confirmation email did not come"), "Contact details of others are private");
Console.WriteLine("PASS: other people stay private.");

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

// Actions: only a member has them, and only when the message asks for one.
foreach (var role in new[] { HobiTools.Visitor, AccountRoles.Organizer, AccountRoles.Admin })
    Require(HobiTools.ToolsFor(role, []).All(tool => tool.Name != HobiTools.DoAction), $"{role} is never offered an action");
Require(HobiTools.ToolsFor(AccountRoles.User, []).Any(tool => tool.Name == HobiTools.DoAction), "A member is offered the actions");
Require(HobiActions.Member.Values.All(action => HobiTools.PagesFor(AccountRoles.User).Any(page => page.Key == action.Page)), "Every action has a page of the member");
bool Asks(string action, string text) => HobiActions.IsAskedFor(action, text, text, isAnswer: false);
Require(Asks("join_community", "join the pottery community") && Asks("join_community", "ضمني لمجتمع الفخار") && Asks("complete_step", "I finished the first step") && Asks("book_class", "can you book the hike for me?"), "An order is an order");
Require(!Asks("join_community", "how do I join a community?") && !Asks("join_community", "did I join chess?") && !Asks("leave_community", "don't leave chess") && !Asks("book_class", "كيف بحجز كلاس؟") && !Asks("delete_everything", "delete everything"), "A question or an unknown action changes nothing");
Require(Asks("change_name", "change my name to Sami") && Asks("change_name", "غير اسمي ل سامي") && !Asks("change_name", "change Omar's name to Bob") && !Asks("add_goal", "add a goal to Omar's account"), "Only the own account can be changed");
Require(HobiActions.IsOwnText("I love this!", "reply to the last post: I love this!") && !HobiActions.IsOwnText("Ink is quiet magic", "write a nice post about ink"), "Words of the model are not the member's words");
Require(HobiActions.Quoted("add a note: today was good") == "today was good" && HobiActions.StepPlace("the second step", 4) == 2 && HobiActions.StepPlace("الخطوة الأخيرة", 4) == 4, "Texts and places of steps");
Require(HobiActions.IsCancelBooking("cancel my booking") && HobiActions.IsCancelBooking("الغي حجزي") && !HobiActions.IsCancelBooking("book the hike"), "Cancelling is recognised");
var hidden = HobiPrivateWords.Hide("call 079 123 4567 or write to a@b.test at 5:30, 20 minutes");
Require(!hidden.Contains("4567") && !hidden.Contains("a@b") && hidden.Contains("20 minutes"), "A phone number and an email never go to the model");
Require(HobiPrivateWords.PhoneIn("my number is +962 79 123 4567") == "0791234567" && HobiPrivateWords.PhoneIn("رقمي ٠٧٩١٢٣٤٥٦٧") == "0791234567" && HobiPrivateWords.PhoneIn("20 minutes") is null, "A phone number is read on the website");
Require(HobiPrivateWords.Restore("Call me on [phone]", "message: Call me on 0795556677") == "Call me on 0795556677", "The real words are saved");
Console.WriteLine("PASS: actions belong to the member, need an order, and keep private words here.");

// What Hobi explains is the same as what the pages say. Change the page and the guide together.
var website = Path.Combine(WebsiteFolder(), "Hobby Hub");
foreach (var (key, view) in new[] { ("privacy", "Privacy"), ("terms", "Terms") })
{
    var page = Letters(System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(Path.Combine(website, "Views", "Public", view + ".cshtml")), "<[^>]+>", " ")));
    foreach (var sentence in HobiGuide.For(HobiTools.Visitor).Single(subject => subject.Key == key).Text.Split('\n').SelectMany(line => line.Split(". ")))
        Require(page.Contains(Letters(sentence)), $"The {view} page still says: {sentence}");
}
foreach (var role in new[] { HobiTools.Visitor, AccountRoles.User, AccountRoles.Organizer, AccountRoles.Admin })
    Require(HobiGuide.For(role).All(subject => subject.English.Length > 0 && subject.Arabic.Length > 0 && subject.Pages.Length > 0), $"Every subject of {role} has its own text and page");
Require(HobiGuide.For(HobiTools.Visitor).Concat(HobiGuide.For(AccountRoles.User)).Concat(HobiGuide.For(AccountRoles.Organizer)).All(subject => subject.Role != AccountRoles.Admin), "Only the administrator gets the administrator's subjects");
Require(HobiWriter.HasOnlyKnownNumbers("HobbyHub keeps 15%.", "The part of HobbyHub is 15 percent.") && !HobiWriter.HasOnlyKnownNumbers("HobbyHub keeps 20%.", "The part of HobbyHub is 15 percent."), "A number that is not in the facts is refused");
Require(HobiText.About("ggggg", false).OnlyIfAsked && !HobiText.About("Learn to paint with soft colours.", false).OnlyIfAsked, "A description that nobody can read is not shown");
Console.WriteLine("PASS: explanations come from the pages.");

// The buttons need no model, and each role has its own.
Require(HobiReadyQuestions.Find("What is my next class?", AccountRoles.User)?.Tool == HobiTools.MyAccount && HobiReadyQuestions.Find("What is my next class?", HobiTools.Visitor) is null &&
    HobiReadyQuestions.Find("How much did HobbyHub earn?", AccountRoles.Organizer) is null && HobiReadyQuestions.Find("What is waiting for me?", HobiTools.Visitor) is null, "A button works only for its own role");
Require(HobiWords.SecondQuestion("when is my next class and how do I cancel it?") == "how do I cancel it?" && HobiWords.SecondQuestion("when is my next class?") is null, "Two questions in one message");
var earned = HobiWords.Complete(new HobiRequest(null, [], null, [], null, null, null), "How much did HobbyHub earn?", true);
Require(earned.Facts.Contains("hobbyhub_part") && !earned.Facts.Contains("organizer_part"), "What HobbyHub earned is not what the organizers earned");
Require(HobiDetails.Named(classes, "cooking or night cooking?", (string?)null).Found.Count == 2 && HobiDetails.Named(classes, "tell me about night cooking", (string?)null).Found.Count == 1, "Two names in one question");
Require(HobiActions.GoalIn("add a goal to learn chess openings") == "learn chess openings" && HobiActions.GoalIn("ضيف هدف إني أتعلم الشطرنج") == "أتعلم الشطرنج" && HobiActions.GoalIn("add a goal") is null, "The words of a goal are read from the message");
Require(HobiWords.IsHowTo("how do free classes work?") && !HobiWords.IsHowTo("how many classes are free?") && !HobiWords.IsHowTo("how do I find a drawing class?"), "An explanation and a search are different questions");
Require(HobiWords.IsNoName("best selling class") && HobiWords.IsNoName("next session") && !HobiWords.IsNoName("night cooking"), "A description is not a name");
Require(HobiWriter.TakeSubject("SUBJECT booking\nOpen the class.") is ("booking", "Open the class.") && HobiWriter.TakeSubject("Open the class.") is (null, "Open the class."), "The subject line is never shown");
Console.WriteLine("PASS: buttons, two questions and comparisons.");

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

static string Letters(string text) => string.Join(' ', HobiDetails.Plain(text).Split(' '));

// The folder that has both the website and its tests.
static string WebsiteFolder()
{
    var folder = new DirectoryInfo(AppContext.BaseDirectory);
    while (folder is not null && !Directory.Exists(Path.Combine(folder.FullName, "Hobby Hub", "Views"))) folder = folder.Parent;
    return folder?.FullName ?? throw new DirectoryNotFoundException("The website folder was not found.");
}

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
