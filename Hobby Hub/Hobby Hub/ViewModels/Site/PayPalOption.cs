namespace Hobby_Hub.ViewModels.Site;

// What the PayPal button needs on a payment page. IsStarted opens the page on PayPal.
// CliqIsOpen means a CliQ payment is unfinished, and choosing PayPal closes it.
public record PayPalOption(string ClientId, string Url, string PaidUrl, long TotalFils, bool IsStarted, bool CliqIsOpen);
