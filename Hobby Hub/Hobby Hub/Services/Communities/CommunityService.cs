using System.Data;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.ViewModels.Communities;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Communities;

public class CommunityService(ApplicationDbContext database)
{
    private IQueryable<Community> ActiveCommunities() =>
        database.Communities.Where(item => item.Status == "Active" &&
            item.Hobby.IsActive && item.Hobby.Category.IsActive);

    public async Task<int?> MemberIdAsync(string? accountId, CancellationToken token)
    {
        if (accountId is null) return null;
        return await database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(token);
    }

    public Task<List<CommunityCard>> BrowseAsync(int? memberId, CancellationToken token) =>
        Cards(memberId).ToListAsync(token);

    public async Task<CommunityFeed?> ReadAsync(string slug, int memberId, CancellationToken token)
    {
        var community = await CardAsync(slug, memberId, token);
        if (community is null) return null;
        var posts = !community.Joined ? [] : await ReadPostsAsync(
            from post in database.CommunityPosts
            join communityRow in ActiveCommunities() on post.CommunityId equals communityRow.CommunityId
            where communityRow.Hobby.Slug == slug && database.CommunityMemberships.Any(membership =>
                membership.CommunityId == communityRow.CommunityId && membership.UserId == memberId)
            select post, memberId, moderation: false, token);
        return new CommunityFeed(community, posts);
    }

    public Task<CommunityCard?> CardAsync(string slug, int memberId, CancellationToken token) =>
        Cards(memberId, slug).SingleOrDefaultAsync(token);

    private IQueryable<CommunityCard> Cards(int? memberId, string? slug = null) =>
        from community in ActiveCommunities().AsNoTracking()
        let hobby = community.Hobby
        where slug == null || hobby.Slug == slug
        orderby hobby.Category.SortOrder, hobby.Name
        select new CommunityCard(hobby.Slug, hobby.Name, hobby.Category.Slug, hobby.Category.Name,
            hobby.IconKey ?? hobby.Category.IconKey, hobby.Category.TintColor, community.Name, community.Description,
            database.CommunityMemberships.Count(row => row.CommunityId == community.CommunityId),
            database.CommunityMemberships.Any(row => row.CommunityId == community.CommunityId && row.UserId == memberId));

    public async Task<bool> SetMembershipAsync(string slug, int memberId, bool joined, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var communityId = await FindActiveIdAsync(slug, token);
        if (communityId is null) return false;
        var membership = await database.CommunityMemberships.FindAsync([memberId, communityId.Value], token);
        if (joined && membership is null)
            database.CommunityMemberships.Add(new CommunityMembership { CommunityId = communityId.Value, UserId = memberId });
        else if (!joined && membership is not null)
            database.CommunityMemberships.Remove(membership);
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return true;
    }

    public async Task<int> WriteAsync(string slug, int memberId, int? postId, string body, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var communityId = await FindActiveIdAsync(slug, token);
        if (communityId is null) return 404;
        if (!await HasMembershipAsync(communityId.Value, memberId, token)) return 403;

        if (postId is { } parentId)
        {
            if (!await VisiblePostAsync(communityId.Value, parentId, token)) return 404;
            database.CommunityPostReplies.Add(new CommunityPostReply
            {
                PostId = parentId, AuthorUserId = memberId, Body = body, Status = "Visible"
            });
        }
        else
        {
            database.CommunityPosts.Add(new CommunityPost
            {
                CommunityId = communityId.Value, AuthorUserId = memberId, Body = body, Status = "Visible"
            });
        }
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return 204;
    }

    public async Task<int> SetHelpfulAsync(string slug, int memberId, int postId, bool helpful, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var communityId = await FindActiveIdAsync(slug, token);
        if (communityId is null) return 404;
        if (!await HasMembershipAsync(communityId.Value, memberId, token)) return 403;
        if (!await VisiblePostAsync(communityId.Value, postId, token)) return 404;

        var reaction = await database.PostReactions.FindAsync([postId, memberId], token);
        if (helpful && reaction is null)
            database.PostReactions.Add(new PostReaction { PostId = postId, UserId = memberId });
        else if (!helpful && reaction is not null)
            database.PostReactions.Remove(reaction);
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return 204;
    }

    public async Task<int> SetReplyHelpfulAsync(string slug, int memberId, int postId, int replyId,
        bool helpful, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var communityId = await FindActiveIdAsync(slug, token);
        if (communityId is null) return 404;
        if (!await HasMembershipAsync(communityId.Value, memberId, token)) return 403;
        if (!await VisiblePostAsync(communityId.Value, postId, token) ||
            !await database.CommunityPostReplies.AnyAsync(reply =>
                reply.ReplyId == replyId && reply.PostId == postId && reply.Status == "Visible", token))
            return 404;

        var reaction = await database.CommunityReplyReactions.FindAsync([replyId, memberId], token);
        if (helpful && reaction is null)
            database.CommunityReplyReactions.Add(new CommunityReplyReaction { ReplyId = replyId, UserId = memberId });
        else if (!helpful && reaction is not null)
            database.CommunityReplyReactions.Remove(reaction);

        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return 204;
    }

    private async Task<int?> FindActiveIdAsync(string slug, CancellationToken token)
    {
        // Serialize updates to this community before checking membership or writing a reaction.
        var group = await database.Communities.FromSqlInterpolated(
            $"SELECT c.* FROM dbo.Communities c WITH (UPDLOCK, HOLDLOCK) JOIN dbo.Hobbies h ON c.HobbyId=h.HobbyId WHERE h.Slug={slug}")
            .AsNoTracking().SingleOrDefaultAsync(token);
        return group is not null && await ActiveCommunities().AnyAsync(item => item.CommunityId == group.CommunityId, token)
            ? group.CommunityId : null;
    }

    private Task<bool> HasMembershipAsync(int id, int userId, CancellationToken token) =>
        database.CommunityMemberships.AnyAsync(row => row.CommunityId == id && row.UserId == userId, token);

    private Task<bool> VisiblePostAsync(int communityId, int postId, CancellationToken token) =>
        database.CommunityPosts.AnyAsync(post => post.CommunityId == communityId && post.PostId == postId &&
            post.Status == "Visible", token);

    public Task<string?> AvatarAsync(string slug, int memberId, int authorId, CancellationToken token) =>
        (from community in ActiveCommunities()
         from author in database.UserProfiles
         where community.Hobby.Slug == slug && author.UserId == authorId &&
             database.CommunityMemberships.Any(row => row.CommunityId == community.CommunityId && row.UserId == memberId) &&
             (database.CommunityPosts.Any(post => post.CommunityId == community.CommunityId &&
                 post.AuthorUserId == authorId && post.Status == "Visible") ||
              (from reply in database.CommunityPostReplies
               join post in database.CommunityPosts on reply.PostId equals post.PostId
               where post.CommunityId == community.CommunityId && post.Status == "Visible" &&
                   reply.AuthorUserId == authorId && reply.Status == "Visible"
               select reply.ReplyId).Any())
         select author.ProfileImage).SingleOrDefaultAsync(token);

    public Task<List<DiscussionPost>> ModerationAsync(int id, CancellationToken token) =>
        ReadPostsAsync(database.CommunityPosts.Where(post => post.CommunityId == id), null, moderation: true, token);

    private Task<List<DiscussionPost>> ReadPostsAsync(IQueryable<CommunityPost> posts, int? memberId,
        bool moderation, CancellationToken token) =>
        (from post in posts.AsNoTracking()
         join author in database.UserProfiles on post.AuthorUserId equals author.UserId
         where moderation || post.Status == "Visible"
         orderby post.CreatedAt descending, post.PostId descending
         select new DiscussionPost(post.PostId, author.FullName, post.Body, post.CreatedAt, post.Status,
             database.PostReactions.Count(reaction => reaction.PostId == post.PostId),
             database.PostReactions.Any(reaction => reaction.PostId == post.PostId && reaction.UserId == memberId),
             author.ProfileImage != null ? author.UserId : null,
             (from reply in database.CommunityPostReplies
              join responder in database.UserProfiles on reply.AuthorUserId equals responder.UserId
              where reply.PostId == post.PostId && (moderation || reply.Status == "Visible")
              orderby reply.CreatedAt, reply.ReplyId
              select new DiscussionReply(reply.ReplyId, responder.FullName, reply.Body, reply.CreatedAt, reply.Status,
                  responder.ProfileImage != null ? responder.UserId : null,
                  database.CommunityReplyReactions.Count(reaction => reaction.ReplyId == reply.ReplyId),
                  database.CommunityReplyReactions.Any(reaction =>
                      reaction.ReplyId == reply.ReplyId && reaction.UserId == memberId))).ToList()))
        .ToListAsync(token);
}
