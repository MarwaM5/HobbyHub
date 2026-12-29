using System.Security.Claims;
using Hobby_Hub.Models;
using Hobby_Hub.ViewModels.Catalog;

namespace Hobby_Hub.Services.Hobi;

// One thing the model may ask for. Details is the JSON schema of what it has to fill in.
public record HobiTool(string Name, string Description, object Details);

// A page Hobi can open for somebody. Title is the name that the website already uses.
public record HobiPage(string Key, string Title, string More, string Href);

// The permissions of Hobi. The role comes from the login, never from the message.
public static class HobiTools
{
    public const string FindClasses = "find_classes", SuggestHobbies = "suggest_hobbies", OpenPage = "open_page", MyAccount = "my_account", Answer = "answer", CannotHelp = "cannot_help", ListHobbies = "list_hobbies";
    // The model puts this in facts when nobody listed the detail that was asked. Then Hobi says so and never answers with something else.
    public const string OtherDetail = "other";
    public const string Visitor = "Visitor";
    public static readonly string[] Kinds = ["Class", "Event", "Training"];
    private static readonly string[] Picks = ["highest", "lowest", "next", "latest"];
    private static readonly string[] OpenClassFacts = ["price", "date", "all_dates", "place", "seats_left", "organizer", "level", "description", OtherDetail];

    public static string RoleOf(ClaimsPrincipal user) =>
        user.IsInRole(AccountRoles.Admin) ? AccountRoles.Admin :
        user.IsInRole(AccountRoles.Organizer) ? AccountRoles.Organizer :
        user.IsInRole(AccountRoles.User) ? AccountRoles.User : Visitor;

    public static IReadOnlyList<HobiPage> PagesFor(string role) => role switch
    {
        AccountRoles.Admin => AdminPages,
        AccountRoles.Organizer => OrganizerPages,
        AccountRoles.User => MemberPages,
        _ => VisitorPages
    };

    // What somebody may ask about their own account. A visitor has none.
    public static IReadOnlyDictionary<string, string> TopicsFor(string role) => role switch
    {
        AccountRoles.User => new Dictionary<string, string>
        {
            ["next_booking"] = "the next class they booked and when it is",
            ["bookings"] = "every upcoming booking",
            ["past_bookings"] = "bookings that ended",
            ["receipts"] = "what they paid, receipts, and what they booked in a period such as this month",
            ["goals"] = "their goals and progress",
            ["saved_hobbies"] = "hobbies they saved",
            ["my_communities"] = "communities they joined",
            ["communities"] = "all the communities of HobbyHub: how many, and their members",
            ["my_profile"] = "their own account: name, email, phone number"
        },
        AccountRoles.Organizer => new Dictionary<string, string>
        {
            ["waiting_for_me"] = "what is waiting for them or needs their answer or payment now, such as \"شو في إشي بستناني\"",
            ["my_requests"] = "their classes and events: status, dates, place, price, and everything they sent",
            ["my_bookings"] = "bookings and seats, how their classes are doing",
            ["my_money"] = "their earnings, what members paid, HobbyHub's part, publishing fees that they paid or must pay (كم لازم أدفع رسوم), and payouts, for all or for one class",
            ["messages"] = "messages between them and HobbyHub",
            ["my_profile"] = "their own account: business name, contact person, email, phone number"
        },
        AccountRoles.Admin => new Dictionary<string, string>
        {
            ["waiting_for_me"] = "requests, messages and payouts that wait for the administrator, such as \"شو في إشي بستناني\"",
            ["money"] = "income, commission, what members paid, what organizers got",
            ["numbers"] = "a general summary of HobbyHub, only for a question such as \"how is HobbyHub doing\"",
            ["popular_hobbies"] = "the most booked hobbies",
            ["upcoming"] = "published classes and events that start soon",
            ["classes"] = "any class or event of an organizer: status, dates, price, seats, money",
            ["messages"] = "messages that people sent to HobbyHub",
            ["organizers"] = "the organizers: how many, email, phone, contact person, active or not, and what each one has and earned",
            ["members"] = "the members: how many, email, phone, who joined, active or not, and how much each one booked",
            ["communities"] = "the communities with their members and posts",
            ["bookings"] = "which member booked which class, such as \"who booked the hike\" or \"what did Sami book\""
        },
        _ => new Dictionary<string, string>()
    };

    // The details that each account may ask about. The names of the details are in HobiDetails.
    private static string[] FactsFor(string role) => role switch
    {
        AccountRoles.User => ["date", "all_dates", "place", "organizer", "level", "you_paid", "booked_on", "state", "description",
            "progress", "next_step", "all_steps", "practised", "session_minutes", "members", "category", "saved_on", "email", "phone", OtherDetail],
        AccountRoles.Organizer => ["state", "date", "all_dates", "place", "level", "price", "booked", "seats_left", "capacity", "members_paid", "hobbyhub_part",
            "commission_percent", "your_part", "payout", "fee_paid", "fee_due", "booking_closes", "published_on", "sent_on", "on_home_page", "description",
            "message", "from", "message_date", "email", "phone", "contact_person", OtherDetail],
        _ => ["state", "organizer", "date", "all_dates", "place", "level", "price", "booked", "seats_left", "capacity", "members_paid", "hobbyhub_part",
            "commission_percent", "organizer_part", "payout", "paid_out", "to_send", "fee_paid", "fee_due", "booking_closes", "published_on", "sent_on", "on_home_page",
            "description", "classes", "open_classes", "bookings", "joined_on", "members", "posts", "message", "from", "message_date",
            "email", "phone", "contact_person", "account_state", "booked_class", "booked_on", "booking_price", OtherDetail]
    };

    private static string[] StatesFor(string role) => role == AccountRoles.User ? ["upcoming", "ended", "done", "in_progress"] :
        role == AccountRoles.Organizer ? ["waiting_for_organizer", "with_hobbyhub", "open", "full", "ended", "closed", "from_hobbyhub", "from_me"] :
        ["waiting_for_organizer", "with_hobbyhub", "open", "full", "ended", "closed", "new", "answered", "active", "inactive"];

    private const string NameHelp = "The name that the person writes, copied exactly. An English title or a person's name in Arabic letters is written in English letters. For \"it\" or \"that one\", the name from their earlier message. Leave it out when no name is written.";
    private const string OtherHelp = " Use other when the question asks for a detail that none of these names. Never choose a detail that was not asked.";
    private const string PickHelp = "Only for a question about one winner: highest for most or most expensive; lowest for least or cheapest; next for the nearest one to come; latest for the last one.";

    public static IReadOnlyList<HobiTool> ToolsFor(string role, IReadOnlyList<CatalogCategoryViewModel> categories)
    {
        var topics = TopicsFor(role);
        var hobbies = categories.SelectMany(category => category.Hobbies).Select(hobby => hobby.Id).ToList();
        string[] reasons = role == Visitor
            ? ["other_subject", "unclear", "not_allowed", "needs_login"]
            : ["other_subject", "unclear", "not_allowed"];
        var answer = new { type = "string", description = "One or two short sentences for the person, in the answer language." };
        List<HobiTool> tools =
        [
            new(FindClasses, "Find open classes, events or trainings that anybody can book. Use it for every question about what is open, what to try or book, or what something costs.",
                Schema(new Dictionary<string, object>
                {
                    ["kinds"] = new
                    {
                        type = "array", items = new { type = "string", @enum = Kinds },
                        description = "Every kind that the last message names: Class for كلاس or دورة, Event for فعالية, Training for تدريب. " +
                            "Two kinds for \"فعاليات وتدريبات\". Leave it empty when the message names no kind, such as \"what is open\", \"شو المعروض\" or \"everything\"."
                    },
                    ["hobby"] = new { type = "string", @enum = hobbies, description = "Only when the person names a hobby." },
                    ["category"] = new { type = "string", @enum = categories.Select(category => category.Id), description = "Only when the person names a kind of hobby." },
                    ["name"] = new { type = "string", description = NameHelp },
                    ["facts"] = new { type = "array", items = new { type = "string", @enum = OpenClassFacts }, description = "Only the details that the question asks for. Leave it out for a general question." + OtherHelp },
                    ["pick"] = new { type = "string", @enum = Picks, description = PickHelp + " Put the detail that is compared first in facts, such as price for the cheapest." },
                    ["only_free"] = new { type = "boolean", description = "True only when the person asks for something free." },
                    ["this_week"] = new { type = "boolean", description = "True only when the message itself says this week, today, tomorrow or هذا الأسبوع. Otherwise leave it out." }
                })),
            new(SuggestHobbies, "Suggest hobbies to somebody who does not know what to try, or who describes what they like.",
                Schema(new Dictionary<string, object>
                {
                    ["hobbies"] = new { type = "array", items = new { type = "string", @enum = hobbies }, description = "Two or three hobbies that fit." },
                    ["answer"] = answer
                }, "hobbies", "answer")),
            new(ListHobbies, "Read the list of hobbies on HobbyHub: how many there are, which ones are in a category, or what one hobby is. Not for classes, and not for hobbies that the person saved.",
                Schema(new Dictionary<string, object>
                {
                    ["category"] = new { type = "string", @enum = categories.Select(category => category.Id), description = "Only when the person names a category." },
                    ["hobby"] = new { type = "string", @enum = hobbies, description = "Only when the person names one hobby." }
                })),
            new(OpenPage, "Give the link of a page. Use it when the person asks where or how to do something on HobbyHub.",
                Schema(new Dictionary<string, object>
                {
                    ["page"] = new
                    {
                        type = "string", @enum = PagesFor(role).Select(page => page.Key),
                        description = "In the answer, call the page by its title: " +
                            string.Join(", ", PagesFor(role).Select(page => $"{page.Key} = {page.Title}"))
                    },
                    ["answer"] = answer
                }, "page", "answer")),
            new(Answer, "Answer a greeting, small talk, or a general question about how HobbyHub works.",
                Schema(new Dictionary<string, object> { ["answer"] = answer }, "answer")),
            new(CannotHelp, "Use it when the message has nothing to do with HobbyHub or hobbies, when it cannot be understood, or when it asks for something this account may not see.",
                Schema(new Dictionary<string, object>
                {
                    ["reason"] = new { type = "string", @enum = reasons }
                }, "reason"))
        ];
        if (topics.Count > 0)
            tools.Insert(0, new(MyAccount, "Read the person's own data on HobbyHub. Use it for every question about their own " +
                "bookings, goals, classes, requests, messages, money or numbers, and for what is waiting for them. The website writes the answer. " +
                "Fill in name and facts whenever the question is about one thing or one detail.",
                Schema(new Dictionary<string, object>
                {
                    ["topic"] = new
                    {
                        type = "string", @enum = topics.Keys,
                        description = string.Join("; ", topics.Select(topic => $"{topic.Key} = {topic.Value}"))
                    },
                    ["name"] = new { type = "string", description = NameHelp },
                    ["facts"] = new { type = "array", items = new { type = "string", @enum = FactsFor(role) }, description = "Only the details that the question asks for, the most important first. Leave it out for a general question." + OtherHelp },
                    ["pick"] = new { type = "string", @enum = Picks, description = PickHelp },
                    ["kinds"] = new { type = "array", items = new { type = "string", @enum = Kinds }, description = "Only when the question is about one kind: Class, Event for فعالية, Training for تدريب. \"My classes\" and دوراتي mean everything, so leave it out." },
                    ["hobby"] = new { type = "string", @enum = hobbies, description = "When the question names a hobby in any language and not the title of a class: الشطرنج = chess, الفخار = pottery." },
                    ["state"] = new { type = "string", @enum = StatesFor(role), description = "Only when the question asks for one state." },
                    ["period"] = new { type = "string", @enum = HobiPeriod.Keys, description = "Only when the question names a time, such as this month or هذا الشهر." }
                }, "topic")));
        return tools;
    }

    private static object Schema(Dictionary<string, object> properties, params string[] required) =>
        new { type = "object", properties, required };

    private static readonly HobiPage[] VisitorPages =
    [
        new("classes", "Classes & Events", "What is open right now", "/Classes/Browse"),
        new("hobby_quiz", "Find your hobby", "How the hobby quiz works", "/Discover"),
        new("communities", "Communities", "People who share your hobby", "/Communities"),
        new("journey", "Journey", "Goals and practice, step by step", "/Journey"),
        new("sign_up", "Sign up", "A free account", "/Account/Signup"),
        new("log_in", "Log in", "You already have an account", "/Account/Login"),
        new("contact", "Contact Us", "Write to the HobbyHub team", "/Contact"),
        new("about", "About Us", "The idea behind HobbyHub", "/About"),
        new("privacy", "Privacy Policy", "What HobbyHub keeps about you", "/Privacy"),
        new("terms", "Terms & Conditions", "The rules of HobbyHub", "/Terms")
    ];

    private static readonly HobiPage[] MemberPages =
    [
        new("dashboard", "My dashboard", "Your next class and your next step", "/Member/Dashboard"),
        new("my_bookings", "My bookings", "Your classes and receipts", "/Member/Profile#myEnrollments"),
        new("my_profile", "My profile", "Your details and saved hobbies", "/Member/Profile"),
        new("classes", "Classes & Events", "Everything you can book", "/Classes/Browse"),
        new("hobby_quiz", "Find your hobby", "A short quiz about you", "/Discovery/Flow"),
        new("communities", "Communities", "Join, read and write", "/Communities/Browse"),
        new("my_journey", "My Journey", "Your goals and practice", "/Journey/MyJourney"),
        new("new_goal", "Add a goal", "Start with one small goal", "/Journey/NewGoal"),
        new("practice_ideas", "Practice ideas", "An idea that fits your time and tools", "/Journey/IdeaGenerator"),
        new("notifications", "Notifications", "What is new for you", "/notifications"),
        new("contact", "Contact Us", "Write to the HobbyHub team", "/Contact?from=member")
    ];

    private static readonly HobiPage[] OrganizerPages =
    [
        new("dashboard", "Dashboard", "Your classes at a glance", "/organizer"),
        new("my_classes", "My classes & events", "The state of every request", "/organizer/activities"),
        new("add_class", "Add a class or event", "Send it to HobbyHub for review", "/organizer/activities/new"),
        new("payments", "Payments", "Fees, sales and payouts", "/organizer/payments"),
        new("how_fees_work", "How fees work", "What you pay and what you earn", "/organizer/fees"),
        new("messages", "Messages", "Write to HobbyHub and read the answers", "/organizer/messages"),
        new("profile", "Profile", "Your business and payout details", "/organizer/profile"),
        new("notifications", "Notifications", "What is new for you", "/notifications")
    ];

    private static readonly HobiPage[] AdminPages =
    [
        new("dashboard", "Dashboard", "Numbers and what needs you", "/admin/dashboard"),
        new("requests", "Organizer requests", "Classes and events to review", "/admin/requests"),
        new("messages", "Messages", "Read and answer", "/admin/messages"),
        new("classes", "Classes & events", "Everything on the website", "/admin/activities"),
        new("payments", "Payments", "Fees, bookings and payouts", "/admin/payments"),
        new("hobbies", "Hobbies", "Categories, hobbies and quiz questions", "/admin/catalog"),
        new("communities", "Communities", "Posts and replies", "/admin/communities"),
        new("accounts", "Members & organizers", "Add an account or change its state", "/admin/users"),
        new("website", "Page texts & colours", "Texts, pictures, colours and questions", "/admin/settings"),
        new("prices", "Fees & commission", "What organizers pay", "/admin/prices"),
        new("notifications", "Notifications", "What is new for you", "/notifications")
    ];
}
