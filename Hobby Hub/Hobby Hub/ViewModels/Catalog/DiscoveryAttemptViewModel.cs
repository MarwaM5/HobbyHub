namespace Hobby_Hub.ViewModels.Catalog;

public record DiscoveryAttemptViewModel(int Step, Dictionary<string, string[]> Answers, string? BankVersion = null);
