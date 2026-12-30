using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Hobi;
using Hobby_Hub.Services.Site;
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

// Actions: each role has only its own, and only when the message asks for one.
Require(HobiTools.ToolsFor(HobiTools.Visitor, []).All(tool => tool.Name != HobiTools.DoAction) && HobiActions.For(HobiTools.Visitor).Count == 0, "A visitor is never offered an action");
foreach (var role in new[] { AccountRoles.User, AccountRoles.Organizer, AccountRoles.Admin })
{
    Require(HobiTools.ToolsFor(role, []).Any(tool => tool.Name == HobiTools.DoAction), $"{role} is offered the actions");
    Require(HobiActions.For(role).Values.All(action => HobiTools.PagesFor(role).Any(page => page.Key == action.Page)), $"Every action of {role} has a page of the same role");
}
Require(!HobiActions.For(AccountRoles.User).ContainsKey("deactivate_member") && !HobiActions.For(AccountRoles.Organizer).ContainsKey("deactivate_member") &&
    !HobiActions.IsAskedFor(AccountRoles.User, "deactivate_member", "deactivate Sami", "deactivate Sami", false) && !HobiActions.IsAskedFor(AccountRoles.Organizer, "hide_post", "hide the last post", "hide the last post", false), "Only the administrator has the administrator's actions");
bool AdminAsks(string action, string text) => HobiActions.IsAskedFor(AccountRoles.Admin, action, text, text, isAnswer: false);
bool OrganizerAsks(string action, string text) => HobiActions.IsAskedFor(AccountRoles.Organizer, action, text, text, isAnswer: false);
Require(AdminAsks("deactivate_member", "deactivate Sami Khalil") && AdminAsks("deactivate_member", "وقف حساب سامي") && !AdminAsks("deactivate_member", "how do I deactivate a member?") && !AdminAsks("deactivate_member", "don't deactivate Sami") &&
    !AdminAsks("deactivate_member", "I don't want to deactivate Sami") && !AdminAsks("change_name", "change Sami's name to Omar") && AdminAsks("answer_message", "reply to Omar: we will call you"), "The administrator's orders");
Require(OrganizerAsks("ask_changes", "ask for a change in the offer: a later date") && OrganizerAsks("change_business_name", "change my business name to Olive Hands") && !OrganizerAsks("change_phone", "change Olive Studio's phone number"), "The organizer's orders");
// Only a name that is really written changes somebody's account.
List<HobiRecord> people = [new("Sami Khalil", "1", [], OtherNames: "sami@example.test"), new("Sam Haddad", "2", []), new("Lina Nasser (a@example.test)", "3", [], OtherNames: "a@example.test|Lina Nasser"), new("Lina Nasser (b@example.test)", "4", [], OtherNames: "b@example.test|Lina Nasser")];
int? Picked(string text, string before = "") => HobiReplies.PickWritten(new HobiJob(AccountRoles.Admin, "x", new HobiOrder("deactivate_member", null, null, null, [], null, null), new HobiRequest(null, [], null, [], null, null, null), text, before + text, false, default), people, "member", "عضو").Id;
Require(Picked("deactivate Sami Khalil") == 1 && Picked("deactivate sami@example.test") == 1 && Picked("Lina Nasser (b@example.test)", "deactivate Lina Nasser\n") == 4, "The full name or the email is one account");
Require(Picked("deactivate Sami") is null && Picked("deactivate Lina Nasser") is null && Picked("deactivate somebody") is null && Picked("وقف سامي") is null && Picked("deactivate the last member") is null, "Anything else is asked first");
// The words in a button are never sent as the answer.
var reply = new HobiOrder("answer_message", null, null, null, [], null, null);
Require(HobiActions.OwnText(reply, "Omar – " + HobiReplies.Snippet("Question: \"when\" is it?"), "reply to Omar: we will call you\nOmar – " + HobiReplies.Snippet("Question: \"when\" is it?")) == "we will call you", "The administrator's words are sent, not the button");
Require(HobiActions.NewNameIn("change my name to Marwa Admin") == "Marwa Admin" && HobiActions.NewNameIn("غير اسمي إلى سامي خليل") == "سامي خليل" && HobiActions.NewNameIn("change my name") is null, "The new name in an order");
Require(HobiActions.WrittenFor(AccountRoles.Admin, "change_name", "change my name to Marwa", "add a new member: Rami\nchange my name to Marwa") == "change my name to Marwa" &&
    HobiActions.WrittenFor(AccountRoles.Admin, "deactivate_member", "Sami Khalil", "deactivate a member\nSami Khalil") == "deactivate a member\nSami Khalil", "A new order does not mix with the question before it");
Require(HobiActions.IsAdminOrder("deactivate Dana Khoury") && HobiActions.IsAdminOrder("hide the last post") && HobiActions.IsAdminOrder("وقف حساب دانا") && !HobiActions.IsAdminOrder("deactivate my account") &&
    !HobiActions.IsAdminOrder("how do I hide a post?") && !HobiActions.IsAdminOrder("وقف الجلسة"), "Orders of the administrator from another account");
List<Hobby_Hub.ViewModels.Hobi.HobiLine> Asked(string line) => [new(true, "reply to Omar"), new(false, line)];
Require(HobiActions.Waiting(AccountRoles.Admin, Asked("(Hobi asked: What should I answer?) [answer_message text]")) == ("answer_message", true) && HobiActions.Waiting(AccountRoles.User, Asked("(Hobi asked: Which?) [deactivate_member]")) is null &&
    HobiActions.Waiting(AccountRoles.Admin, []) is null, "A waiting action belongs to its role too");
Require(HobiActions.OwnText(reply with { Text = "See you at 5: bring water", TextIsMessage = true }, "See you at 5: bring water", "reply to Omar\nSee you at 5: bring water") == "See you at 5: bring water", "The whole answer is sent");
Require(HobiActions.OwnText(new HobiOrder("send_message", null, "send a message to HobbyHub", null, [], null, null), "send a message to HobbyHub", "send a message to HobbyHub") is null &&
    HobiActions.OwnText(new HobiOrder("send_message", null, "a message to HobbyHub", null, [], null, null), "send a message to HobbyHub", "send a message to HobbyHub") is null, "The order itself is never sent as the message");
Require(HobiActions.ClearWorkspaceOrder(AccountRoles.Admin, "reply to a message") == "answer_message" && HobiActions.ClearWorkspaceOrder(AccountRoles.Organizer, "reply to a message") == "send_message" && HobiActions.ClearWorkspaceOrder(AccountRoles.User, "deactivate Sami") is null, "A clear order belongs to its role");
Require(HobiActions.IsShortAnswer("Crochet a Winter Scarf") && HobiActions.IsShortAnswer("Omar – When is the class?") && !HobiActions.IsShortAnswer("how much did I earn?") && !HobiActions.IsShortAnswer("شو في إشي بستناني"), "An answer and a new question");
Require(HobiActions.IsDeleteAccount("احذف حساب لينا") && HobiActions.IsDeleteAccount("delete all members") && !HobiActions.IsDeleteAccount("delete the last post") && HobiActions.IsChangeEmail("change my email to a@b.test") && HobiActions.IsChangeEmail("غير ايميلي") &&
    !HobiActions.IsChangeEmail("how do I change my email?") && !HobiActions.IsChangeEmail("send a message: change my email"), "What the website does not do");
Require(HobiActions.IsNoThanks("never mind") && HobiActions.IsNoThanks("لا شكرا") && !HobiActions.IsNoThanks("No, the class is full"), "Never mind changes nothing");
Require(HobiPrivateWords.EmailIn("add Sami, sami@example.test.") == "sami@example.test", "An email is read on the website");
bool Asks(string action, string text) => HobiActions.IsAskedFor(AccountRoles.User, action, text, text, isAnswer: false);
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
Console.WriteLine("PASS: actions belong to their role, need an order and a written name, and keep private words here.");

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

// The parts of an order are read by the website, in both languages.
void Same(string? got, string? wanted, string message) => Require(got == wanted, $"\"{message}\" gives \"{got}\", not \"{wanted}\"");
foreach (var (text, words, topic) in new (string, string?, string?)[]
{
    ("send a message to HobbyHub about the pottery class that the place is far", "the place is far", "pottery class"),
    ("tell HobbyHub about Wheel Basics that I will be late", "I will be late", "Wheel Basics"),
    ("ابعث رسالة لهوبي هب عن موضوع كلاس الفخار انو المكان بعيد", "المكان بعيد", "الفخار"),
    ("بدي ابعت مسج لهوبي هب بخصوص الرسم انه الوقت ما بناسبني", "الوقت ما بناسبني", "الرسم"),
    ("send a message to HobbyHub", null, null), ("ابعث رسالة لهوبي هب", null, null)
})
{
    Same(HobiOrderWords.MessageIn(text), words, text);
    Same(HobiOrderWords.TopicIn(text), topic, text);
}
Same(HobiOrderWords.NewValueIn("rename the hobby Chess to Fast chess"), "Fast chess", "a new name");
Same(HobiOrderWords.NewValueIn("غيّر اسم هواية Chess إلى شطرنج سريع"), "شطرنج سريع", "a new Arabic name");
foreach (var text in new[] { "change the text “Find Your Next” to “Find Your New”", "change the text Find Your Next to Find Your New", "غيّر النص «Find Your Next» إلى «Find Your New»", "غير نص Find Your Next ل Find Your New" })
    Require(HobiOrderWords.ChangeIn(text) == ("Find Your Next", "Find Your New"), $"The old and the new text: {text} gives {HobiOrderWords.ChangeIn(text)}");
foreach (var (text, number) in new (string, decimal?)[] { ("change the commission from 15 to 12.5%", 12.5m), ("خلي العمولة ١٢٪", 12), ("غير العمولة ل12", 12), ("غيّر العمولة إلى 10%", 10), ("make it 1.500 JOD", 1.5m), ("change the commission", null), ("the colour #1F5FA8", null) })
    Require(HobiOrderWords.NumberIn(text) == number, $"The number in \"{text}\" is {HobiOrderWords.NumberIn(text)}");
foreach (var (text, thing, name) in new (string, string, string?)[]
{
    ("add a new hobby called Origami to the Creative category", "hobby|هواية", "Origami"), ("add the hobby Origami in Creative", "hobby|هواية", "Origami"), ("ضيف هواية جديدة اسمها أوريغامي على فئة الفنون", "hobby|هواية", "أوريغامي"),
    ("add Violin as a hobby , in the Music and dance category", "hobby|هواية", "Violin"), ("add violin to the hobbies", "hobby|هواية", "violin"), ("please add Contemporary Dancing as a new hobby", "hobby|هواية", "Contemporary Dancing"), ("ضيف كمان كهواية على الموسيقى والرقص", "hobby|هواية", "كمان"), ("بدي أضيف العود على الهوايات", "hobby|هواية", "العود"),
    ("ضيف هواية Origami", "hobby|هواية", "Origami"), ("add a new hobby", "hobby|هواية", null), ("add a category called Science", "category|فئة", "Science"), ("ضيف فئة اسمها علوم", "category|فئة", "علوم")
})
    Same(HobiOrderWords.NameOfNew(text, thing), name, text);
foreach (var (text, name) in new (string, string?)[]
{
    ("add a member: Rana Odeh, rana@example.test", "Rana Odeh"), ("add rana@example.test Rana Odeh", "Rana Odeh"), ("add a new member name: Rana Odeh email: rana@example.test", "Rana Odeh"), ("ضيف عضو اسمه رنا عودة وايميله rana@example.test", "رنا عودة"),
    ("ضيف يوزر جديد رنا عودة rana@example.test", "رنا عودة"), ("بدي أضيف عضو جديد\nرنا عودة، rana@example.test", "رنا عودة"), ("add a new member", null), ("ضيف يوزر جديد", null), ("add a user rana@example.test", null)
})
    Same(HobiOrderWords.MemberName(text, "rana@example.test"), name, text);
Require(HobiOrderWords.MemberName("add a new member", "") is null && HobiOrderWords.MemberName("سامر علي، samer@", "") == "سامر علي", "A name without a good email");
foreach (var text in new[] { "rana@", "rana@gmail", "@gmail.com", "rana@@gmail.com", "rana..o@gmail.com", "rana@gmail.c", "رنا@gmail.com", "add Rana, email: rana.gmail.com", "الايميل rana.gmail.com" })
    Require(HobiOrderWords.WrongEmail(text) is { English.Length: > 0, Arabic.Length: > 0 }, $"A wrong email is explained: {text}");
foreach (var text in new[] { "Rana, rana@example.test", "rana.odeh+1@mail.example.test.", "add a new member", "what is his email?" })
    Require(HobiOrderWords.WrongEmail(text) is null, $"Nothing is wrong here: {text}");
Require(!HobiPrivateWords.Hide("add Rana rana@gmail").Contains("rana@"), "A wrong email is private too");
Console.WriteLine("PASS: message, subject, names, numbers and emails in both languages.");

// A clear order of the administrator is known without the model.
List<string> wrong = [];
foreach (var (text, order) in new (string, string?)[]
{
    ("change the commission to 12%", "change_prices"), ("غيّر العمولة إلى 12%", "change_prices"), ("بدي اغير نسبة العمولة ل 12", "change_prices"), ("set the home page price to 3 JOD", "change_prices"),
    ("بدل الأخضر بدي أزرق", "change_colour"), ("بدي أزرق بدل الأخضر", "change_colour"), ("خلي الموقع أزرق", "change_colour"), ("make the website blue", "change_colour"), ("I want blue instead of green", "change_colour"), ("change the green to blue", "change_colour"), ("make the buttons purple", "change_colour"), ("is the website blue?", null),
    ("change the main colour to dark blue", "change_colour"), ("غير لون الموقع لأزرق", "change_colour"), ("Change the main colour back to #A3472B", "change_colour"), ("bring back the original colours", "restore_colour"), ("رجّع الألوان الأصلية", "restore_colour"), ("رجع اللون الاصلي", "restore_colour"), ("change the background to light blue", "change_colour"),
    ("change the text “Find Your Next” to “Find Your New”", "change_text"), ("غيّر النص «Find Your Next» إلى «Find Your New»", "change_text"), ("bring back the original text: Find Your New", "restore_text"), ("رجّع النص الأصلي: Find Your New", "restore_text"),
    ("add a new member: Rana Odeh, rana@example.test", "add_member"), ("ضيف يوزر جديد اسمه رنا", "add_member"), ("بدي أضيف عضو", "add_member"),
    ("add a new hobby called Origami to Creative", "add_hobby"), ("ضيف هواية اسمها أوريغامي", "add_hobby"), ("archive the hobby Chess", "archive_hobby"), ("اخفي هواية الشطرنج", "archive_hobby"), ("رجّع هواية الشطرنج", "restore_hobby"), ("rename the hobby Chess to Fast chess", "edit_hobby"),
    ("add Contemporary Dancing as a hobby", "add_hobby"), ("ضيف كمان كهواية", "add_hobby"), ("delete the hobby Violin", "delete_hobby"), ("remove the hobby Violin", "delete_hobby"), ("احذف هواية كمان", "delete_hobby"), ("delete the category Science", "delete_category"), ("احذف فئة العلوم", "delete_category"),
    ("add a category called Science", "add_category"), ("أرشف فئة العلوم", "archive_category"), ("restore the category Science", "restore_category"), ("غيّر اسم فئة العلوم إلى التجارب", "edit_category"),
    ("hide the community Chess", "close_community"), ("اخفي مجتمع الشطرنج", "close_community"), ("أظهر مجتمع الشطرنج", "open_community"), ("rename the community Chess to Chess Club", "edit_community"),
    ("prepare the offer for Wheel Basics", "prepare_offer"), ("جهّز عرض كلاس الفخار", "prepare_offer"), ("send the offer for Wheel Basics", "send_offer"), ("ابعث عرض كلاس الفخار", "send_offer"), ("publish Wheel Basics", "publish_request"), ("انشر كلاس الفخار", "publish_request"),
    ("close the request for Wheel Basics", "close_request"), ("pay the organizer of Wheel Basics", "pay_organizer"), ("ادفع لمنظم كلاس الفخار", "pay_organizer"), ("افتحلي الدفع لكلاس الفخار", "pay_organizer"), ("open the payment for Wheel Basics", "pay_organizer"),
    ("change the price of Wheel Basics to 20 JOD", "edit_request"), ("غيّر سعر كلاس الفخار إلى 20 دينار", "edit_request"), ("remove Wheel Basics from the home page", "edit_request"), ("حط كلاس الفخار بالصفحة الرئيسية", "edit_request"), ("show me the request of Olive Studio", "review_request"),
    ("reply to Omar: we will call you", "answer_message"), ("رد على عمر: رح نحكي معك", "answer_message"), ("send a message to Olive Studio: hello", "write_to_organizer"), ("ابعث رسالة لـ Olive Studio: مرحبا", "write_to_organizer"),
    ("how do I change the commission?", null), ("كيف بغير العمولة؟", null), ("how much did we earn?", null), ("show me the messages", null), ("which classes wait for an offer?", null), ("add a goal to learn chess", null)
})
    if (HobiOrderWords.AdminOrder(text) != order) wrong.Add($"{text} = {HobiOrderWords.AdminOrder(text) ?? "nothing"}, not {order ?? "nothing"}");
Require(wrong.Count == 0, "Orders of the administrator:\n" + string.Join('\n', wrong));
// Every order that is recognised exists, asks for the right words, and belongs to the administrator only.
foreach (var action in new[] { "change_prices", "change_colour", "change_text", "restore_text", "add_hobby", "edit_category", "edit_community", "prepare_offer", "publish_request", "close_request", "pay_organizer" })
{
    Require(HobiActions.For(AccountRoles.Admin).ContainsKey(action), $"The administrator has {action}");
    Require(!HobiActions.For(AccountRoles.User).ContainsKey(action) && !HobiActions.For(AccountRoles.Organizer).ContainsKey(action), $"Nobody else has {action}");
}
foreach (var text in new[] { "change the commission to 1%", "غيّر العمولة إلى 1%", "change the main colour to red", "add a category called Science", "أرشف فئة الفنون" })
    Require(HobiActions.IsAdminOrder(text) && HobiActions.ClearWorkspaceOrder(AccountRoles.Organizer, text) is null && HobiActions.ClearWorkspaceOrder(AccountRoles.User, text) is null, $"Only the administrator can do this: {text}");
Require(HobiActions.ClearWorkspaceOrder(AccountRoles.Organizer, "reply to HobbyHub: yes") == "send_message" && HobiActions.ClearWorkspaceOrder(AccountRoles.Organizer, "رد على هوبي هب: تمام") == "send_message" &&
    HobiActions.ClearOrder("send a message to HobbyHub about chess: hi") == "send_message" && HobiActions.ClearOrder("بدي ابعت مسج لهوبي هب") == "send_message" && HobiActions.ClearOrder("بدي أدفع كلاس الفخار") == "book_class" && HobiActions.ClearOrder("pay for the hike") == "book_class", "Clear orders of members and organizers");
Console.WriteLine("PASS: clear orders, and nobody else gets the administrator's.");

// What Hobi can do is written by the website, and the model can't say that something was done.
foreach (var text in new[] { "what can you do?", "شو بتقدر تعمل؟", "how can you help me?", "كيف بتقدر تساعدني؟" }) Require(HobiAbilities.IsAsked(text), $"Asks what he can do: {text}");
Require(!HobiAbilities.IsAsked("what can I do this week?") && !HobiAbilities.IsAsked("help me find a hobby"), "Other questions keep their own answer");
foreach (var text in new[] { "Changed the text on the home page.", "I've sent your message.", "Your class has been published.", "تم تغيير اللون.", "أرسلت الرسالة إلى الفريق." }) Require(HobiAbilities.ClaimsDone(text), $"Never said by the model: {text}");
foreach (var text in new[] { "Hello! What would you like to try?", "Watercolour is calm and easy to start.", "أهلًا! شو بتحب تجرّب؟" }) Require(!HobiAbilities.ClaimsDone(text), $"Only words: {text}");
Console.WriteLine("PASS: what he can do, and no false promises.");

// A receipt question goes to the receipts, and a message about a bill does not.
foreach (var text in new[] { "show my receipt for pottery", "HH-BK-12", "download the invoice of Olive Studio", "اعطيني فاتورة كلاس الفخار", "نزللي آخر فاتورة", "بدي وصل الدفع" })
    Require(HobiInvoices.IsAsked(text), $"About a receipt: {text}");
foreach (var text in new[] { "how do receipts work?", "what is an invoice?", "tell HobbyHub that the bill is wrong", "send a message: my receipt is missing", "ابعث رسالة عن الفاتورة", "كيف بنزل الفاتورة؟", "show my bookings", "pay the bill" })
    Require(!HobiInvoices.IsAsked(text), $"Not a search for a receipt: {text}");
Require(HobiInvoices.WantsFile("download my last receipt") && HobiInvoices.WantsFile("نزللي الفاتورة") && !HobiInvoices.WantsFile("show my receipt"), "A download is asked for");
Require(await new HobiInvoices(null!).AnswerAsync(new ClaimsPrincipal(new ClaimsIdentity()), HobiTools.Visitor, "HH-BK-1", null, DateTime.UtcNow, false, default) is null, "A visitor has no receipts, and nothing is read");
Require(HobiOrderWords.IsOpen("open the payments page") && HobiOrderWords.IsOpen("افتحلي صفحة الرسائل") && HobiOrderWords.IsOpen("روح على الرسائل") && !HobiOrderWords.IsOpen("where is the payments page?"), "A page opens only when that is asked");
Console.WriteLine("PASS: receipts and opening pages.");

// Colours stay readable, and the original texts are the ones in the pages.
var theme = SiteSettingsService.DefaultTheme;
Require(SiteColours.Problem(theme) is null && SiteColours.Problem(theme with { Text = "#EEEEEE" }) is not null && SiteColours.Problem(theme with { Primary = "#FFEE00" }) is not null, "Words that nobody can read are refused");
foreach (var name in new[] { "blue", "navy", "purple", "light green", "yellow", "كحلي", "بنفسجي", "أزرق فاتح", "أخضر غامق", "زهري" })
{
    Require(SiteColours.Find(name) is { Hex: not null, IsExact: false }, $"The colour {name} is known");
    foreach (var place in new[] { "primary", "background", "text" })
    {
        var fitted = SiteColours.Fit(SiteColours.Find(name).Hex!, place, theme, name);
        // A dark background needs a light text first, so only the other places must always fit.
        if (place != "background" || !name.Contains("غامق") && !name.Contains("dark"))
            Require(SiteColours.Problem(place switch { "primary" => theme with { Primary = fitted }, "text" => theme with { Text = fitted }, _ => theme with { Background = fitted } }) is null, $"{name} is readable as {place}: {fitted}");
    }
}
foreach (var (text, name) in new[] { ("purple instead of green", "purple"), ("instead of blue I want green", "green"), ("بدل الأخضر بدي أزرق", "أزرق"), ("بدل الأزرق بدي أخضر", "أخضر"), ("بدي بنفسجي بدل اللون الأخضر", "بنفسجي"), ("بدل لأزرق", "أزرق") })
    Require(SiteColours.Find(text).Hex == SiteColours.Find(name).Hex, $"The new colour, not the old one: {text}");
Require(SiteColours.Find("make it #1f5fa8") == ("#1F5FA8", true) && SiteColours.Find("make it nice").Hex is null, "A colour code is taken as it is");
var data = File.ReadAllText(Path.Combine(website, "wwwroot", "shared", "js", "data.js")).Replace("\\n", " ");
Require(SiteSettingsService.OriginalTexts.Count > 150, "Every text of the pages has its original words");
foreach (var original in SiteSettingsService.OriginalTexts)
    Require(Letters(data).Contains(Letters(original.Body!)), $"The original text of {original.Id} is still the one in the page");
Require(HobiWebsiteActions.Find([.. SiteSettingsService.OriginalTexts], "Find Your Next") is [{ Id: "home-hero-heading" }], "A text is found by its words");
Console.WriteLine("PASS: readable colours and original texts.");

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
