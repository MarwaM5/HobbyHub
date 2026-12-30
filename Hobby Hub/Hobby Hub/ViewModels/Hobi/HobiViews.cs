using Hobby_Hub.ViewModels.Site;

namespace Hobby_Hub.ViewModels.Hobi;

// What the chat window sends. Language is the language of the page.
public record HobiQuestion(string? Message, List<HobiLine>? History, string? Language);
// About = the class, goal or person of an answer. The website reads it for "and where is it?"; the model never gets it.
public record HobiLine(bool FromMe, string? Text, string? About = null);

// What the chat window shows. Understood = false gives Hobi his confused face.
// IsPrivate = the answer has data of this account, so the chat never sends it on to the model with the next question.
// Open = the person asked for a page, so the browser opens the first card.
// Changed = Hobi did something for the member. Remember = what the chat keeps in place of a private answer.
public record HobiAnswer(string Reply, bool Understood, List<HobiCard> Cards, List<string> Questions,
    bool IsPrivate = false, bool Changed = false, string? Remember = null, string? About = null, bool Open = false, SiteTheme? Theme = null);

// SiteText = the words are in shared/lang/ar.js, so the page may translate them. A class title stays as it was written.
// Kind = the small label on a card: class, event or training.
public record HobiCard(string Title, string More, string Href, bool SiteText = false, string? Kind = null);
