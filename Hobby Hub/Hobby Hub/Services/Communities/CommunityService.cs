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
        var people = community.Joined ? await PeopleAsync(slug, token) : [];
        return new CommunityFeed(community, people, posts);
    }

    // The newest members, for the faces at the top of the page.
    private Task<List<CommunityPerson>> PeopleAsync(string slug, CancellationToken token) =>
        (from membership in database.CommunityMemberships.AsNoTracking()
         join community in ActiveCommunities() on membership.CommunityId equals community.CommunityId
         join person in database.UserProfiles on membership.UserId equals person.UserId
         where community.Hobby.Slug == slug
         orderby membership.JoinedAt descending, membership.UserId descending
         select new CommunityPerson(person.FullName, person.ProfileImage != null ? person.UserId : null))
        .Take(6).ToListAsync(token);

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

    public async Task<int> WriteAsync(string slug, int memberId, int? postId, string body, string? imageFile,
        CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var (communityId, problem) = await OpenForMemberAsync(slug, memberId, token);
        if (problem is not null) return problem.Value;

        if (postId is { } parentId)
        {
            if (!await VisiblePostAsync(communityId, parentId, token)) return 404;
            database.CommunityPostReplies.Add(new CommunityPostReply
            {
                PostId = parentId, AuthorUserId = memberId, Body = body, ImageFile = imageFile, Status = "Visible"
            });
        }
        else
        {
            database.CommunityPosts.Add(new CommunityPost
            {
                CommunityId = communityId, AuthorUserId = memberId, Body = body, ImageFile = imageFile, Status = "Visible"
            });
        }
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return 204;
    }

    // Each member has one reaction to a post. Choosing another kind replaces it, and null takes it back.
    public async Task<int> ReactToPostAsync(string slug, int memberId, int postId, string? kind, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var (communityId, problem) = await OpenForMemberAsync(slug, memberId, token);
        if (problem is not null) return problem.Value;
        if (!await VisiblePostAsync(communityId, postId, token)) return 404;

        var reaction = await database.PostReactions.FindAsync([postId, memberId], token);
        if (kind is null)
        {
            if (reaction is not null) database.PostReactions.Remove(reaction);
        }
        else if (reaction is null)
            database.PostReactions.Add(new PostReaction { PostId = postId, UserId = memberId, Kind = kind });
        else
            reaction.Kind = kind;

        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return 204;
    }

    public async Task<int> ReactToReplyAsync(string slug, int memberId, int postId, int replyId, string? kind,
        CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var (communityId, problem) = await OpenForMemberAsync(slug, memberId, token);
        if (problem is not null) return problem.Value;
        if (!await VisiblePostAsync(communityId, postId, token) ||
            !await database.CommunityPostReplies.AnyAsync(reply =>
                reply.ReplyId == replyId && reply.PostId == postId && reply.Status == "Visible", token))
            return 404;

        var reaction = await database.CommunityReplyReactions.FindAsync([replyId, memberId], token);
        if (kind is null)
        {
            if (reaction is not null) database.CommunityReplyReactions.Remove(reaction);
        }
        else if (reaction is null)
            database.CommunityReplyReactions.Add(new CommunityReplyReaction { ReplyId = replyId, UserId = memberId, Kind = kind });
        else
            reaction.Kind = kind;

        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return 204;
    }

    // A member deletes their own post or reply. The row stays as history with the status Removed, and nobody sees it
    // on the site again. The photo file is deleted for real.
    public async Task<int> RemoveAsync(string slug, int memberId, int postId, int? replyId, CancellationToken token)
    {
        var post = await (from item in database.CommunityPosts
                          join community in ActiveCommunities() on item.CommunityId equals community.CommunityId
                          where item.PostId == postId && item.Status == "Visible" && community.Hobby.Slug == slug
                          select item).SingleOrDefaultAsync(token);
        if (post is null) return 404;

        var photos = new List<string?>();
        if (replyId is { } id)
        {
            var reply = await database.CommunityPostReplies.SingleOrDefaultAsync(item => item.ReplyId == id &&
                item.PostId == postId && item.AuthorUserId == memberId && item.Status == "Visible", token);
            if (reply is null) return 404;
            photos.Add(reply.ImageFile);
            reply.Status = "Removed";
            reply.ImageFile = null;
        }
        else
        {
            if (post.AuthorUserId != memberId) return 404;
            photos.Add(post.ImageFile);
            post.Status = "Removed";
            post.ImageFile = null;
        }

        await database.SaveChangesAsync(token);
        photos.ForEach(CommunityPhotoStorage.Delete);
        return 204;
    }

    // The photo of a visible post or reply, for the members of that community only.
    public async Task<string?> PhotoAsync(string slug, int memberId, int postId, int? replyId, CancellationToken token)
    {
        var post = from item in database.CommunityPosts
                   join community in ActiveCommunities() on item.CommunityId equals community.CommunityId
                   where item.PostId == postId && item.Status == "Visible" && community.Hobby.Slug == slug &&
                       database.CommunityMemberships.Any(row => row.CommunityId == item.CommunityId && row.UserId == memberId)
                   select item;
        if (replyId is null) return await post.Select(item => item.ImageFile).SingleOrDefaultAsync(token);
        return await (from item in post
                      join reply in database.CommunityPostReplies on item.PostId equals reply.PostId
                      where reply.ReplyId == replyId && reply.Status == "Visible"
                      select reply.ImageFile).SingleOrDefaultAsync(token);
    }

    // Locks the community and checks the membership. Problem is the status to answer with when the member cannot go on.
    private async Task<(int CommunityId, int? Problem)> OpenForMemberAsync(string slug, int memberId, CancellationToken token)
    {
        var communityId = await FindActiveIdAsync(slug, token);
        if (communityId is null) return (0, 404);
        return await HasMembershipAsync(communityId.Value, memberId, token) ? (communityId.Value, null) : (0, 403);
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
             (database.CommunityMemberships.Any(row => row.CommunityId == community.CommunityId && row.UserId == authorId) ||
              database.CommunityPosts.Any(post => post.CommunityId == community.CommunityId &&
                 post.AuthorUserId == authorId && post.Status == "Visible") ||
              (from reply in database.CommunityPostReplies
               join post in database.CommunityPosts on reply.PostId equals post.PostId
               where post.CommunityId == community.CommunityId && post.Status == "Visible" &&
                   reply.AuthorUserId == authorId && reply.Status == "Visible"
               select reply.ReplyId).Any())
         select author.ProfileImage).SingleOrDefaultAsync(token);

    // The administrator hides a post or a reply, or shows it again. What a member deleted stays deleted. Zero = it is not there.
    public Task<int> SetVisibleAsync(int id, bool isReply, bool visible, CancellationToken token)
    {
        var status = visible ? "Visible" : "Hidden";
        return isReply
            ? database.CommunityPostReplies.Where(item => item.ReplyId == id && item.Status != "Removed").ExecuteUpdateAsync(update => update.SetProperty(item => item.Status, status), token)
            : database.CommunityPosts.Where(item => item.PostId == id && item.Status != "Removed").ExecuteUpdateAsync(update => update.SetProperty(item => item.Status, status), token);
    }

    // Hides a whole community from the members, or shows it again.
    public static bool IsValidDetails(string? name, string description) => name is { Length: >= 1 and <= 150 } && description.Length <= 2000;

    public Task<int> SetDetailsAsync(int id, string name, string description, CancellationToken token) =>
        database.Communities.Where(item => item.CommunityId == id)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.Name, name).SetProperty(item => item.Description, description), token);

    public Task<int> SetStatusAsync(int id, bool visible, CancellationToken token)
    {
        var status = visible ? "Active" : "Archived";
        return database.Communities.Where(item => item.CommunityId == id).ExecuteUpdateAsync(update => update.SetProperty(item => item.Status, status), token);
    }

    public Task<List<DiscussionPost>> ModerationAsync(int id, CancellationToken token) =>
        ReadPostsAsync(database.CommunityPosts.Where(post => post.CommunityId == id), null, moderation: true, token);

    private Task<List<DiscussionPost>> ReadPostsAsync(IQueryable<CommunityPost> posts, int? memberId,
        bool moderation, CancellationToken token) =>
        (from post in posts.AsNoTracking()
         join author in database.UserProfiles on post.AuthorUserId equals author.UserId
         where moderation || post.Status == "Visible"
         orderby post.CreatedAt descending, post.PostId descending
         select new DiscussionPost(post.PostId, author.FullName, post.Body, post.CreatedAt, post.Status,
             author.ProfileImage != null ? author.UserId : null, post.ImageFile != null, post.AuthorUserId == memberId,
             database.PostReactions.Where(reaction => reaction.PostId == post.PostId && reaction.UserId == memberId)
                 .Select(reaction => reaction.Kind).FirstOrDefault(),
             database.PostReactions.Where(reaction => reaction.PostId == post.PostId)
                 .Select(reaction => reaction.Kind).ToList(),
             (from reply in database.CommunityPostReplies
              join responder in database.UserProfiles on reply.AuthorUserId equals responder.UserId
              where reply.PostId == post.PostId && (moderation || reply.Status == "Visible")
              orderby reply.CreatedAt, reply.ReplyId
              select new DiscussionReply(reply.ReplyId, responder.FullName, reply.Body, reply.CreatedAt, reply.Status,
                  responder.ProfileImage != null ? responder.UserId : null, reply.ImageFile != null,
                  reply.AuthorUserId == memberId,
                  database.CommunityReplyReactions.Where(reaction => reaction.ReplyId == reply.ReplyId &&
                      reaction.UserId == memberId).Select(reaction => reaction.Kind).FirstOrDefault(),
                  database.CommunityReplyReactions.Where(reaction => reaction.ReplyId == reply.ReplyId)
                      .Select(reaction => reaction.Kind).ToList())).ToList()))
        // One query for each list. In a single query every reply would repeat for every reaction.
        .AsSplitQuery().ToListAsync(token);
}
