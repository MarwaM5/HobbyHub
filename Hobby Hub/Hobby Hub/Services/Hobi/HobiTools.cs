using System.Security.Claims;
using Hobby_Hub.Models;
using Hobby_Hub.ViewModels.Catalog;
using Hobby_Hub.ViewModels.Communities;

namespace Hobby_Hub.Services.Hobi;

// One thing the model may ask for. Details is the JSON schema of what it has to fill in.
public record HobiTool(string Name, string Description, object Details);

// A page Hobi can open for somebody. Title is the name that the website already uses.
public record HobiPage(string Key, string Title, string More, string Href);

// The permissions of Hobi. The role comes from the login, never from the message.
public static class HobiTools
{
    public const string FindClasses = "find_classes", SuggestHobbies = "suggest_hobbies", OpenPage = "open_page", MyAccount = "my_account", Answer = "answer", CannotHelp = "cannot_help", DoAction = "do_action", ListHobbies = "list_hobbies", Explain = "explain";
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
            "email", "phone", "contact_person", "account_state", "booked_class", "booking_date", "booking_price", OtherDetail]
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
        var subjects = HobiGuide.For(role);
        string[] reasons = role == Visitor
            ? ["other_subject", "unclear", "not_allowed", "needs_login"]
            : ["other_subject", "unclear", "not_allowed"];
        var answer = new { type = "string", description = "What Hobi says to the person, in the answer language: one to three short sentences that really answer." };
        List<HobiTool> tools =
        [
            new(Explain, "Explain how HobbyHub works, what something on it is or means, its rules, or how to do something. Use it for every question such as \"how do I\", \"what is\", \"tell me about\", \"explain\", كيف, اشرح, شو يعني, about the website itself. The website then writes a full explanation from the true facts.",
                Schema(new Dictionary<string, object>
                {
                    ["subjects"] = new
                    {
                        type = "array", items = new { type = "string", @enum = subjects.Select(subject => subject.Key) },
                        description = "The one subject that has the answer. Two only when the question is about two. " +
                            string.Join("; ", subjects.Select(subject => $"{subject.Key} = {subject.About}"))
                    }
                }, "subjects")),
            new(FindClasses, "Find open classes, events or trainings that anybody can book. Use it for every question about what is open, what to try or book, or what one class costs.",
                Schema(new Dictionary<string, object>
                {
                    ["kinds"] = new
                    {
                        type = "array", items = new { type = "string", @enum = Kinds },
                        description = "Every kind that the last message names: Class for كلاس or دورة, Event for فعالية, Training for تدريب. " +
                            "Two kinds for \"فعاليات وتدريبات\". Leave it empty when the message names no kind, such as \"what is open\", \"شو المعروض\" or \"everything\"."
                    },
                    ["hobby"] = new { type = "string", description = "Only when the person names a hobby, in English: الشطرنج = chess." },
                    ["category"] = new { type = "string", @enum = categories.Select(category => category.Id), description = "Only when the person names a kind of hobby." },
                    ["name"] = new { type = "string", description = NameHelp },
                    ["facts"] = new { type = "array", items = new { type = "string", @enum = OpenClassFacts }, description = "Only the details that the question asks for. Leave it out for a general question." + OtherHelp },
                    ["pick"] = new { type = "string", @enum = Picks, description = PickHelp + " Put the detail that is compared first in facts, such as price for the cheapest." },
                    ["for_me"] = new { type = "boolean", description = "True when the person wants something that suits them, such as \"find a class for me\" or شو بناسبني, and names no hobby." },
                    ["level"] = new { type = "string", @enum = new[] { "Beginner", "Intermediate", "Advanced" }, description = "Only when the person names a level, such as beginner or مبتدئ." },
                    ["delivery"] = new { type = "string", @enum = new[] { "Online", "InPerson" }, description = "Only when the person asks for online or for in person." },
                    ["max_price"] = new { type = "number", description = "In JOD, only when the person names the most they want to pay." },
                    ["only_free"] = new { type = "boolean", description = "True only when the person asks for something free." },
                    ["period"] = new { type = "string", @enum = new[] { "today", "tomorrow", "this_week", "weekend", "next_week", "this_month", "next_month" }, description = "Only when the message itself names a time." }
                })),
            new(SuggestHobbies, "Suggest hobbies to somebody who does not know what to try, or who describes what they like. Not for classes.",
                Schema(new Dictionary<string, object>
                {
                    ["hobbies"] = new { type = "array", items = new { type = "string", @enum = hobbies }, description = "Three hobbies that fit what the person said. When they said nothing about themselves, three that are very different from each other. Never one that they do not want." },
                    ["said_something"] = new { type = "boolean", description = "True when the person said anything about what they like, their time, place, money or mood." },
                    ["answer"] = new { type = "string", description = "In the answer language: for each hobby its name and in a few words why it fits what they said." }
                }, "hobbies", "answer")),
            new(ListHobbies, "Read the hobbies of HobbyHub: how many there are, which ones are in a category, or one hobby: what it is, how to start, what it needs. Not for classes, and not for hobbies that the person saved.",
                Schema(new Dictionary<string, object>
                {
                    ["category"] = new { type = "string", @enum = categories.Select(category => category.Id), description = "Only when the person names a category." },
                    ["hobby"] = new { type = "string", description = "Only when the person names one hobby, in English." }
                })),
            new(OpenPage, "Give the link of a page. Use it only when the person asks where a page is or tells you to open it. When they want to know or understand something, use explain.",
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
            new(Answer, "Answer a greeting, thanks, small talk, or a general question about hobbies that needs nothing from HobbyHub.",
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
                    ["hobby"] = new { type = "string", description = "When the question names a hobby and not the title of a class, in English: الشطرنج = chess, الفخار = pottery." },
                    ["state"] = new { type = "string", @enum = StatesFor(role), description = "Only when the question asks for one state." },
                    ["period"] = new { type = "string", @enum = HobiPeriod.Keys, description = "Only when the question names a time, such as this month or هذا الشهر." }
                }, "topic")));
        // Each role gets only its own actions. A visitor has none, so a visitor is never offered this tool.
        var actions = HobiActions.For(role);
        object actionNames = new { type = "string", @enum = actions.Keys, description = string.Join("; ", actions.Select(action => $"{action.Key} = {action.Value.Help}")) };
        const string WhenToDo = "now: when they tell you to, or when they answer your question about it. For two actions, call it twice. Not for a question about how something works.";
        if (role is AccountRoles.Admin or AccountRoles.Organizer)
            tools.Insert(0, new(DoAction, $"Do something for the {(role == AccountRoles.Admin ? "administrator" : "organizer")} {WhenToDo}",
                Schema(new Dictionary<string, object>
                {
                    ["action"] = actionNames,
                    ["name"] = new { type = "string", description = "The person, class, message or post that is meant, copied from the message." },
                    ["hobby"] = new { type = "string", description = "The hobby or the hobby of the community, in English. Only when the message names it." },
                    ["text"] = new { type = "string", description = "The words to send, or the new name. Copy the person's own words exactly. Leave it out when there are none." }
                }, "action")));
        if (role == AccountRoles.User)
            tools.Insert(0, new(DoAction, $"Do something for the member {WhenToDo}",
                Schema(new Dictionary<string, object>
                {
                    ["action"] = actionNames,
                    ["name"] = new { type = "string", description = "The class, goal, or writer of a post, copied from the message." },
                    ["hobby"] = new { type = "string", description = "The hobby of the community, goal or class, in English." },
                    ["text"] = new { type = "string", description = "The words of the post, reply, note, message, goal or new name. Copy the member's own words exactly. Leave it out when there are none." },
                    ["step"] = new { type = "string", description = "The words of the step that is meant." },
                    ["steps"] = new { type = "array", items = new { type = "string" }, description = "Always for add_goal, also when the member names no steps: write 3 to 5 yourself. For add_step only theirs. In the member's language." },
                    ["minutes"] = new { type = "integer", description = "An hour is 60." },
                    ["reaction"] = new { type = "string", @enum = ReactionKinds.All, description = "Love for like." },
                    ["kinds"] = new { type = "array", items = new { type = "string", @enum = Kinds } }
                }, "action")));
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
        new("contact", "Contact Us", "Write to the HobbyHub team", "/Contact?from=member"),
        new("about", "About Us", "The idea behind HobbyHub", "/About"),
        new("privacy", "Privacy Policy", "What HobbyHub keeps about you", "/Privacy"),
        new("terms", "Terms & Conditions", "The rules of HobbyHub", "/Terms")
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
        new("privacy", "Privacy Policy", "What HobbyHub keeps about you", "/Privacy"),
        new("terms", "Terms & Conditions", "The rules of HobbyHub", "/Terms"),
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
        new("privacy", "Privacy Policy", "What HobbyHub keeps about you", "/Privacy"),
        new("terms", "Terms & Conditions", "The rules of HobbyHub", "/Terms"),
        new("notifications", "Notifications", "What is new for you", "/notifications")
    ];
}
