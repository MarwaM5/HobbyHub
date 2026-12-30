using Hobby_Hub.ViewModels.Hobi;
using static Hobby_Hub.Services.Hobi.HobiText;

namespace Hobby_Hub.Services.Hobi;

// One order of an organizer or the administrator. Written = the message, and the messages before it when Hobi asked something.
public record HobiJob(string Role, string AccountId, HobiOrder Order, HobiRequest Request, string Message, string Written, bool Arabic, CancellationToken Token)
{
    // What the last answer was about, such as one message that was shown.
    public string? About { get; init; }

    public string Say(string english, string arabic) => HobiText.Say(Arabic, english, arabic);

    // The message without the words that have to be sent. A name inside those words is not the person who is meant.
    public string WithoutText => HobiActions.HasText(Order.Action) && HobiActions.OwnText(Order, Message, Written) is { } text ? Written.Replace(text, " ") : Written;
}

// The answers after an action. The model learns only that it was done, never the private words.
public static class HobiReplies
{
    private const int MostChoices = 6;

    public static HobiAnswer Done(HobiOrder order, string reply, params HobiCard[] cards) =>
        new(reply, true, [.. cards], [], IsPrivate: true, Changed: true, Remember: $"(Done: {order.Action}. Do not do it again.)",
            About: cards.FirstOrDefault()?.Title is { Length: <= 200 } title ? title : null);

    public static HobiAnswer Same(string reply, params HobiCard[] cards) =>
        new(reply, true, [.. cards], [], IsPrivate: true, Remember: "(Nothing was changed.)");

    public static HobiAnswer Ask(bool arabic, string english, string arabicText, IEnumerable<string>? choices = null) =>
        new(Say(arabic, english, arabicText), true, [], choices?.Distinct().Take(MostChoices).ToList() ?? [], IsPrivate: true, Remember: $"{HobiActions.AskedMark} {english})");

    // The same for an organizer or the administrator. The line also keeps which action waits for the answer, and if the answer is the text to send.
    public static HobiAnswer Ask(HobiJob job, string english, string arabicText, IEnumerable<string>? choices = null, bool wantsText = false) =>
        Ask(job.Arabic, english, arabicText, choices) with { Remember = $"{HobiActions.AskedMark} {english}) [{job.Order.Action}{(wantsText ? " text" : "")}]" };

    // The page opens by itself, because the person asked for it.
    public static HobiAnswer Open(string reply, params HobiCard[] cards) => Same(reply, cards) with { Open = cards.Length > 0 };

    // The next step as a button. Its words are an order that Hobi understands.
    public static HobiAnswer Then(this HobiAnswer answer, params string?[] orders) =>
        answer with { Questions = [.. answer.Questions, .. orders.OfType<string>().Where(order => order.Length <= 480)] };

    // A rule of the page said no. The reason is the one that the page shows.
    public static HobiAnswer Refused(HobiJob job, string error, params HobiCard[] cards) => Same(job.Say(error, HobiErrors.Arabic(error)), cards);

    public static HobiCard Page(string role, string key)
    {
        var page = HobiTools.PagesFor(role).First(page => page.Key == key);
        return new HobiCard(page.Title, page.More, page.Href, true);
    }

    // The start of a post or message, for a button. Without ":" and quotes, because the words after them are the ones that Hobi sends.
    public static string Snippet(string body)
    {
        var line = System.Text.RegularExpressions.Regex.Replace(body, "[\\s:\"“”«»]+", " ").Trim();
        return line.Length > 60 ? line[..60].TrimEnd() + "…" : line;
    }

    // The title of the class that is meant, or the subject as it was written.
    public static string Topic(string about, IEnumerable<string> titles)
    {
        var named = HobiDetails.Named(titles.Distinct().Select(title => new HobiRecord(title, "", [])).ToList(), about, (string?)null).Found;
        return named.Count == 1 ? named[0].Title : about.Length > 150 ? about[..150] : about;
    }

    // Two orders in one message get one answer.
    public static HobiAnswer Together(List<HobiAnswer> answers) => answers.Count == 1 ? answers[0] :
        new HobiAnswer(string.Join("\n", answers.Select(answer => answer.Reply).Distinct()), answers.Any(answer => answer.Understood),
            answers.SelectMany(answer => answer.Cards).DistinctBy(card => card.Href).ToList(), answers.SelectMany(answer => answer.Questions).Distinct().ToList(),
            IsPrivate: true, Changed: answers.Any(answer => answer.Changed), Open: answers.All(answer => answer.Open), Remember: string.Join(" ", answers.Select(answer => answer.Remember)));

    // Finds the one thing that is meant. Null and a problem = nothing or more than one fits, so he asks and changes nothing.
    // newestFirst = the list is sorted by date, so "the last one" has a meaning.
    public static (int? Id, HobiAnswer? Problem) Pick(HobiJob job, List<HobiRecord> records, string english, string arabic, bool newestFirst = false)
    {
        var search = job.WithoutText;
        var (found, asked) = HobiDetails.Named(records, search, job.Request);
        if (found.Count == 0 && !asked && records.Count == 1) found = records;
        return found.Count == 1 ? (int.Parse(found[0].Href), null) : Choose(job, records, found, asked, search, english, arabic, newestFirst);
    }

    // The same for the administrator, whose orders are about other people: only a name that is really written counts, never one that only sounds like it.
    public static (int? Id, HobiAnswer? Problem) PickWritten(HobiJob job, List<HobiRecord> records, string english, string arabic, bool newestFirst = false)
    {
        // The newest message first: "Which member?" "Sami Khalil".
        foreach (var text in new[] { job.Message, job.WithoutText })
        {
            var words = $" {HobiDetails.Plain(text == job.Message && job.Message == job.Written ? job.WithoutText : text)} ";
            var match = records.Select(record => (Record: record, Length: record.OtherNames.Split('|').Append(record.Title).Select(HobiDetails.Plain)
                .Where(name => name.Length > 1 && words.Contains($" {name} ")).Select(name => name.Length).DefaultIfEmpty(0).Max())).Where(item => item.Length > 0).ToList();
            if (match.Count == 0) continue;
            // "Digital drawing" also has "drawing" in it, so the longest name wins.
            var full = match.Where(item => item.Length == match.Max(other => other.Length)).Select(item => item.Record).ToList();
            return full.Count == 1 ? (int.Parse(full[0].Href), null) : Choose(job, records, full, true, job.WithoutText, english, arabic, newestFirst);
        }
        var (near, asked) = HobiDetails.Named(records, job.WithoutText, job.Request);
        return Choose(job, records, near, asked, near.Count > 0 ? "" : job.WithoutText, english, arabic, newestFirst);
    }

    private static (int? Id, HobiAnswer? Problem) Choose(HobiJob job, List<HobiRecord> records, List<HobiRecord> found, bool asked, string search,
        string english, string arabic, bool newestFirst)
    {
        var newest = newestFirst && HobiActions.Has(search, @"\b(last|latest|newest|recent)\b|آخر|اخر|أحدث|احدث|الأخير|الاخير");
        if (newest && (found.Count > 0 || !asked) && records.Count > 0) return (int.Parse((found.Count > 0 ? found : records)[0].Href), null);
        if (newestFirst && found.Count > 1 && found.All(record => record.Title == found[0].Title)) return (int.Parse(found[0].Href), null);
        var missing = found.Count == 0 && asked;
        // Buttons only for what fits, or for a short list. Six names out of a hundred would be a guess.
        return (null, Ask(job, missing ? $"I can’t find that. Which {english}? Write the full name." : $"Which {english}?", missing ? $"لم أجد ذلك. أي {arabic}؟ اكتب الاسم كاملًا." : $"أي {arabic}؟",
            found.Count > 0 ? found.Select(record => record.Title) : newestFirst || records.Count <= MostChoices ? records.Select(record => record.Title) : []));
    }

    // Money, prices and answers to an offer never move in the chat. He opens the page where the person reads the details and decides.
    public static HobiAnswer OnPage(HobiJob job, HobiAction action, HobiCard? card = null) => Open(job.Say(
        "This one is done on its page. I’m opening it for you.", "هذا يتم من صفحته. سأفتحها لك."), card ?? Page(job.Role, action.Page));
}
