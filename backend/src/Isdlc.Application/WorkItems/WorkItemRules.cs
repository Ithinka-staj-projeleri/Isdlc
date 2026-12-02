using Isdlc.Application.Identity;
using Isdlc.Domain.Identity;
using Isdlc.Domain.WorkItems;

namespace Isdlc.Application.WorkItems;

/// <summary>A work item as the rules see it: enough to name it in a message.</summary>
public record WorkItemRef(int Id, int ProjectId, string Code, string Title, WorkItemStatus Status);

/// <summary>A waiting link: <paramref name="WorkItemId"/> waits for <paramref name="WaitsForId"/>.</summary>
public record WorkItemLink(int WorkItemId, int WaitsForId);

/// <summary>When the item was completed and canceled; each is set only while the item is in that category.</summary>
public record WorkItemTimestamps(DateTime? CompletedAt, DateTime? CanceledAt);

/// <summary>
/// Pure rules for work items: status categories, waiting links and who may complete an item. No database access, so
/// every combination is unit tested directly. Rules: docs/phase-8-plan.md → Kararlar 3, 7a, 7b, 21.
/// A status change is checked in this order: permission (403), then waiting links (400).
/// </summary>
public static class WorkItemRules
{
    public const string CodePrefix = "GRV";

    public const WorkItemStatus InitialStatus = WorkItemStatus.Backlog;

    public static WorkItemStatusCategory CategoryOf(WorkItemStatus status) => status switch
    {
        WorkItemStatus.Backlog => WorkItemStatusCategory.Waiting,
        WorkItemStatus.Todo => WorkItemStatusCategory.NotStarted,
        WorkItemStatus.InProgress or WorkItemStatus.InReview => WorkItemStatusCategory.Started,
        WorkItemStatus.Done => WorkItemStatusCategory.Completed,
        _ => WorkItemStatusCategory.Canceled,
    };

    /// <summary>Done, canceled or duplicate: an item that waits for it may start.</summary>
    public static bool IsFinished(WorkItemStatus status) =>
        CategoryOf(status) is WorkItemStatusCategory.Completed or WorkItemStatusCategory.Canceled;

    /// <summary>In Progress, In Review and Done need every awaited item finished; Backlog and Todo do not (karar 7a).</summary>
    public static bool NeedsAwaitedItemsFinished(WorkItemStatus status) =>
        status is WorkItemStatus.InProgress or WorkItemStatus.InReview or WorkItemStatus.Done;

    /// <summary>
    /// Why the item cannot move to <paramref name="to"/> because of the items it waits for; null when it can.
    /// Only a change is checked: an item already started stays so when an awaited item is reopened.
    /// </summary>
    public static string? WhyWaiting(WorkItemStatus from, WorkItemStatus to, IEnumerable<WorkItemRef> awaitedItems)
    {
        if (from == to || !NeedsAwaitedItemsFinished(to))
        {
            return null;
        }

        var unfinished = awaitedItems.Where(i => !IsFinished(i.Status)).OrderBy(i => i.Code, StringComparer.Ordinal).ToList();
        return unfinished.Count == 0
            ? null
            : $"Bu görev başlamadan önce şu görevler bitmeli: {string.Join(", ", unfinished.Select(i => $"{i.Code} {i.Title}"))}";
    }

    /// <summary>
    /// Why the user cannot move the item to <paramref name="to"/>; null when they can (karar 21). An item marked
    /// "Onay gerekir" is moved to Done only with the approval permission, from whatever status; any other change is open to all.
    /// </summary>
    public static string? WhyCannotChangeStatus(
        WorkItemStatus from, WorkItemStatus to, bool requiresApproval, UserAccess user) =>
        from != to && to == WorkItemStatus.Done && requiresApproval && !user.Has(Permission.Approval)
            ? PermissionMessages.ForCompletingWorkItem(user.TenantAdmins)
            : null;

    /// <summary>Setting or clearing "Onay gerekir" needs the approval permission; otherwise anyone could clear it and close the item.</summary>
    public static string? WhyCannotChangeApprovalFlag(bool from, bool to, UserAccess user) =>
        from != to && !user.Has(Permission.Approval) ? PermissionMessages.ForApprovalFlag(user.TenantAdmins) : null;

    /// <summary>Adding and removing waiting links needs project management; otherwise anyone could remove one and skip the rule (karar 7b).</summary>
    public static string? WhyCannotEditLinks(UserAccess user) =>
        user.Has(Permission.ProjectManagement) ? null : PermissionMessages.ForWorkItemLinks(user.TenantAdmins);

    /// <summary>
    /// Why <paramref name="item"/> cannot wait for <paramref name="awaited"/>; null when the link may be added.
    /// Refused: the item itself, an item of another project, a link that exists, a link that closes a loop (karar 7b).
    /// </summary>
    public static string? WhyCannotLink(WorkItemRef item, WorkItemRef awaited, IReadOnlyCollection<WorkItemLink> links)
    {
        if (item.Id == awaited.Id)
        {
            return "Görev kendini bekleyemez.";
        }

        if (item.ProjectId != awaited.ProjectId)
        {
            return "Görev yalnızca aynı projedeki görevleri bekleyebilir.";
        }

        if (links.Any(l => l.WorkItemId == item.Id && l.WaitsForId == awaited.Id))
        {
            return $"Bu görev zaten {awaited.Code} görevini bekliyor.";
        }

        return Waits(awaited.Id, item.Id, links)
            ? $"Bu bağlantı döngü oluşturur: {awaited.Code} zaten bu görevi bekliyor."
            : null;
    }

    /// <summary>Whether <paramref name="from"/> waits for <paramref name="target"/>, directly or through other items.</summary>
    public static bool Waits(int from, int target, IReadOnlyCollection<WorkItemLink> links)
    {
        var seen = new HashSet<int> { from };
        var queue = new Queue<int>([from]);
        while (queue.TryDequeue(out var current))
        {
            foreach (var next in links.Where(l => l.WorkItemId == current).Select(l => l.WaitsForId))
            {
                if (next == target)
                {
                    return true;
                }

                if (seen.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The item has just finished, so the items waiting for it may be told (B2: bildirim). A move between
    /// finished statuses (Done → Canceled) does not count again.
    /// </summary>
    public static bool JustFinished(WorkItemStatus from, WorkItemStatus to) => !IsFinished(from) && IsFinished(to);

    /// <summary>A waiting item can start now: every item it waits for is finished. False when it waits for nothing.</summary>
    public static bool CanStartNow(IReadOnlyCollection<WorkItemStatus> awaitedStatuses) =>
        awaitedStatuses.Count > 0 && awaitedStatuses.All(IsFinished);

    /// <summary>
    /// CompletedAt is set on moving to Done and CanceledAt on moving to Canceled or Duplicate; moving out clears it.
    /// A move inside the same category keeps the first time.
    /// </summary>
    public static WorkItemTimestamps TimestampsAfter(WorkItemStatus to, WorkItemTimestamps current, DateTime now)
    {
        var category = CategoryOf(to);
        return new WorkItemTimestamps(
            category == WorkItemStatusCategory.Completed ? current.CompletedAt ?? now : null,
            category == WorkItemStatusCategory.Canceled ? current.CanceledAt ?? now : null);
    }
}
