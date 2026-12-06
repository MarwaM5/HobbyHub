namespace Hobby_Hub.ViewModels.Communities;

public record CommunityCard(string HobbySlug, string Hobby, string CategorySlug, string Category,
    string? Icon, string Tint, string Name, string Description, int Members, bool Joined);
public record DiscussionReply(int Id, string Author, string Body, DateTime CreatedAt, string Status,
    int? AvatarAuthorId, int Helpful, bool IsHelpful);
public record DiscussionPost(int Id, string Author, string Body, DateTime CreatedAt, string Status,
    int Helpful, bool IsHelpful, int? AvatarAuthorId, List<DiscussionReply> Replies);
public record CommunityFeed(CommunityCard Community, List<DiscussionPost> Posts);
public record CommunityMembershipInput(bool Joined);
public record CommunityTextInput(string? Body);
public record CommunityHelpfulInput(bool Helpful);
public record CommunityVisibilityInput(bool Visible);
public record CommunityDetailsInput(string? Name, string? Description);
