namespace Hobby_Hub.ViewModels.Accounts;

public record MemberIdentityViewModel(string Name, string Email)
{
    public string Initial => Name[..1].ToUpperInvariant();
}
