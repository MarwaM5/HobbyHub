namespace Hobby_Hub.ViewModels.Communities;

public record CommunityCard(string HobbySlug, string Hobby, string CategorySlug, string Category,
    string? Icon, string Tint, string Name, string Description, int Members, bool Joined);
// Reactions has one name for each person who reacted, such as ["Love", "Love", "Fire"]. MyReaction is the reader's own.
public record DiscussionReply(int Id, string Author, string Body, DateTime CreatedAt, string Status,
    int? AvatarAuthorId, bool HasPhoto, bool IsMine, string? MyReaction, List<string> Reactions);
public record DiscussionPost(int Id, string Author, string Body, DateTime CreatedAt, string Status,
    int? AvatarAuthorId, bool HasPhoto, bool IsMine, string? MyReaction, List<string> Reactions, List<DiscussionReply> Replies);
public record CommunityPerson(string Name, int? AvatarAuthorId);
public record CommunityFeed(CommunityCard Community, List<CommunityPerson> People, List<DiscussionPost> Posts);
public record CommunityMembershipInput(bool Joined);
// Kind is null when the member takes the reaction back.
public record CommunityReactionInput(string? Kind);
public record CommunityVisibilityInput(bool Visible);
public record CommunityDetailsInput(string? Name, string? Description);
