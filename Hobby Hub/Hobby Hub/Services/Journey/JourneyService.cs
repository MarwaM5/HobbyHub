using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.ViewModels.Journey;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Journey;

public class JourneyService(ApplicationDbContext database, TimeProvider timeProvider)
{
    public const int MaxMilestones = 30;
    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public Task<int?> FindMemberAsync(string accountId, CancellationToken token) =>
        database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(token);

    public Task<List<JourneyGoalCard>> ListAsync(int memberId, CancellationToken token) =>
        (from goal in database.Goals.AsNoTracking()
         join hobby in database.Hobbies on goal.HobbyId equals hobby.HobbyId
         where goal.UserId == memberId
         orderby goal.CreatedAt descending, goal.GoalId descending
         select new JourneyGoalCard(goal.GoalId, hobby.Name, hobby.IconKey, goal.Title, goal.PlannedSessionMinutes,
             database.GoalMilestones.Count(step => step.GoalId == goal.GoalId && step.IsCompleted),
             database.GoalMilestones.Count(step => step.GoalId == goal.GoalId))).ToListAsync(token);

    public async Task<JourneyGoalDetails?> ReadAsync(int memberId, int id, CancellationToken token)
    {
        var details = await (from goal in database.Goals.AsNoTracking()
                             join hobby in database.Hobbies on goal.HobbyId equals hobby.HobbyId
                             where goal.UserId == memberId && goal.GoalId == id
                             select new { goal.Title, goal.Description, goal.PlannedSessionMinutes, hobby.Name })
            .SingleOrDefaultAsync(token);
        if (details is null) return null;

        var steps = await ReadMilestonesAsync(id, token);
        var notes = await database.GoalNotes.Where(note => note.GoalId == id)
            .OrderByDescending(note => note.CreatedAt).ThenByDescending(note => note.NoteId)
            .Select(note => new JourneyNote(note.Body, note.CreatedAt)).ToListAsync(token);
        var sessions = await database.PracticeSessions.AsNoTracking()
            .Where(session => session.GoalId == id && session.Status == "Ended")
            .OrderByDescending(session => session.SessionId).Take(20)
            .Select(session => new JourneySession(session.SessionId, session.Status, session.PlannedMinutes,
                session.PracticedSeconds)).ToListAsync(token);
        var active = await ActiveSession(id).AsNoTracking().FirstOrDefaultAsync(token);

        return new JourneyGoalDetails(id, details.Name, details.Title, details.Description,
            details.PlannedSessionMinutes, steps, notes, sessions,
            active is null ? null : PracticeSessionTiming.Snapshot(active, UtcNow));
    }

    public static string? ValidateGoal(CreateJourneyGoal form)
    {
        if (string.IsNullOrWhiteSpace(form.HobbyId) || string.IsNullOrWhiteSpace(form.Title) ||
            form.Title.Trim().Length > 100)
            return "Choose a hobby and enter a goal of up to 100 characters.";
        if (!PracticeSessionTiming.ValidDuration(form.PlannedMinutes))
            return "Choose a session length from 5 to 480 whole minutes.";
        if (form.Milestones is not { Count: >= 1 and <= MaxMilestones } ||
            form.Milestones.Any(step => string.IsNullOrWhiteSpace(step) || step.Trim().Length > 100))
            return "Enter 1–30 milestones of up to 100 characters each.";
        return null;
    }

    public async Task<int?> CreateAsync(int memberId, CreateJourneyGoal form, CancellationToken token,
        string source = "Manual", string description = "A personal goal, one milestone at a time.", IReadOnlyList<string?>? details = null)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var hobbyId = await database.Hobbies
            .Where(hobby => hobby.Slug == form.HobbyId && hobby.IsActive && hobby.Category.IsActive)
            .Select(hobby => (int?)hobby.HobbyId).SingleOrDefaultAsync(token);
        if (hobbyId is null) return null;

        var goal = new Goal
        {
            UserId = memberId, HobbyId = hobbyId.Value, Title = form.Title!.Trim(), Description = description,
            PlannedSessionMinutes = (short)form.PlannedMinutes, Source = source
        };
        database.Goals.Add(goal);
        await database.SaveChangesAsync(token);
        database.GoalMilestones.AddRange(form.Milestones!.Select((step, order) =>
            new GoalMilestone { GoalId = goal.GoalId, Title = step!.Trim(), Description = details?[order], SortOrder = order }));
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return goal.GoalId;
    }

    public async Task<bool> SetCompletedAsync(int memberId, int id, int milestoneId, bool done,
        CancellationToken token)
    {
        var now = UtcNow;
        var changed = await database.GoalMilestones.Where(step => step.MilestoneId == milestoneId &&
                step.GoalId == id && database.Goals.Any(goal => goal.GoalId == id && goal.UserId == memberId))
            .ExecuteUpdateAsync(setters => setters.SetProperty(step => step.IsCompleted, done)
                .SetProperty(step => step.CompletedAt, step => done ? step.CompletedAt ?? now : null), token);
        return changed == 1;
    }

    public static bool IsValidPlan(JourneyPlanInput? plan)
    {
        if (plan is not { MilestoneCount: >= 0, Steps.Count: >= 1 and <= MaxMilestones } ||
            plan.Steps.Any(step => step is null || step.Id is <= 0 ||
                string.IsNullOrWhiteSpace(step.Text) || step.Text.Trim().Length > 250))
            return false;

        var existingIds = plan.Steps.Where(step => step.Id.HasValue).Select(step => step.Id).ToList();
        return existingIds.Count <= plan.MilestoneCount && existingIds.Distinct().Count() == existingIds.Count;
    }

    public async Task<(List<JourneyMilestone>? Milestones, string? Error)> UpdatePlanAsync(
        int memberId, int id, JourneyPlanInput plan, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        if (await LockGoalAsync(memberId, id, token) is null) return (null, null);

        const string stalePlan = "The remaining steps have changed. Refresh and try again.";
        var milestones = database.GoalMilestones.Where(step => step.GoalId == id);
        var count = await milestones.CountAsync(token);
        // A repeated save with the old count cannot append the same steps twice.
        if (count != plan.MilestoneCount) return (null, stalePlan);

        var additions = plan.Steps!.Where(step => step.Id is null).ToList();
        if (additions.Count > 0 && count + additions.Count > MaxMilestones)
            return (null, $"A goal can have up to {MaxMilestones} milestones.");

        foreach (var item in plan.Steps!.Where(step => step.Id.HasValue).OrderBy(step => step.Id))
        {
            var changed = await milestones.Where(step => step.MilestoneId == item.Id && !step.IsCompleted)
                .ExecuteUpdateAsync(setters => setters.SetProperty(step => step.Title, item.Text!.Trim()), token);
            if (changed != 1) return (null, stalePlan);
        }

        if (additions.Count > 0)
        {
            var lastOrder = await milestones.MaxAsync(step => (int?)step.SortOrder, token) ?? -1;
            database.GoalMilestones.AddRange(additions.Select((item, index) => new GoalMilestone
            {
                GoalId = id, Title = item.Text!.Trim(), SortOrder = lastOrder + index + 1
            }));
            await database.SaveChangesAsync(token);
        }

        var updated = await ReadMilestonesAsync(id, token);
        await transaction.CommitAsync(token);
        return (updated, null);
    }

    private Task<List<JourneyMilestone>> ReadMilestonesAsync(int id, CancellationToken token) =>
        database.GoalMilestones.Where(step => step.GoalId == id)
            .OrderBy(step => step.SortOrder)
            .Select(step => new JourneyMilestone(step.MilestoneId, step.Title, step.IsCompleted, step.Description))
            .ToListAsync(token);

    public async Task<JourneyNote?> AddNoteAsync(int memberId, int id, string body, CancellationToken token)
    {
        if (!await database.Goals.AnyAsync(goal => goal.UserId == memberId && goal.GoalId == id, token))
            return null;
        var note = new GoalNote { GoalId = id, Body = body.Trim(), CreatedAt = UtcNow };
        database.GoalNotes.Add(note);
        await database.SaveChangesAsync(token);
        return new JourneyNote(note.Body, note.CreatedAt);
    }

    public async Task<(JourneySession? Session, string? Error)> UpdateSessionAsync(
        int memberId, int id, JourneySessionInput input, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var goal = await LockGoalAsync(memberId, id, token);
        if (goal is null) return (null, null);

        var currentTime = UtcNow;
        var now = currentTime.AddTicks(-(currentTime.Ticks % TimeSpan.TicksPerSecond));
        var session = await ActiveSession(id).FirstOrDefaultAsync(token);
        if (input.Action == "start")
        {
            if (session is not null) return (PracticeSessionTiming.Snapshot(session, now), null);
            if (!PracticeSessionTiming.ValidDuration(input.Minutes))
                return (null, "Choose a session length from 5 to 480 whole minutes.");

            session = new PracticeSession
            {
                GoalId = id, Status = "Running", PlannedMinutes = (short)input.Minutes,
                StartedAt = now, LastResumedAt = now
            };
            database.PracticeSessions.Add(session);
        }
        else
        {
            if (session is null || session.SessionId != input.SessionId)
                return (null, "This session has changed. Refresh the page and try again.");
            var error = PracticeSessionTiming.Apply(session, input.Action, input.Minutes, now);
            if (error is not null) return (null, error);
        }

        goal.PlannedSessionMinutes = session.PlannedMinutes;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return (PracticeSessionTiming.Snapshot(session, now), null);
    }

    private IQueryable<PracticeSession> ActiveSession(int id) =>
        database.PracticeSessions.Where(session => session.GoalId == id && session.Status != "Ended")
            .OrderByDescending(session => session.SessionId);

    // Serialize session transitions and multi-step edits for this goal.
    private Task<Goal?> LockGoalAsync(int memberId, int id, CancellationToken token) =>
        database.Goals.FromSqlInterpolated(
                $"SELECT * FROM dbo.Goals WITH (UPDLOCK, HOLDLOCK) WHERE GoalId = {id} AND UserId = {memberId}")
            .SingleOrDefaultAsync(token);
}
