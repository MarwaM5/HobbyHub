namespace Hobby_Hub.ViewModels.Hobi;

// What the chat window sends. Language is the language of the page.
public record HobiQuestion(string? Message, List<HobiLine>? History, string? Language);
public record HobiLine(bool FromMe, string? Text);

// What the chat window shows. Understood = false gives Hobi his confused face.
// IsPrivate = the answer has data of this account, so the chat never sends it on to the model with the next question.
public record HobiAnswer(string Reply, bool Understood, List<HobiCard> Cards, List<string> Questions,
    bool IsPrivate = false);

// SiteText = the words are in shared/lang/ar.js, so the page may translate them. A class title stays as it was written.
// Kind = the small label on a card: class, event or training.
public record HobiCard(string Title, string More, string Href, bool SiteText = false, string? Kind = null);
