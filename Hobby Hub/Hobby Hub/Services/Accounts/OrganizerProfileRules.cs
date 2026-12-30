namespace Hobby_Hub.Services.Accounts;

// The rules of an organizer's names. The profile page and Hobi use the same ones.
public static class OrganizerProfileRules
{
    public static bool IsValidBusinessName(string? name) => name is { Length: >= 2 and <= 150 };
    public static bool IsValidContactName(string? name) => name is { Length: >= 2 and <= 120 };
}
