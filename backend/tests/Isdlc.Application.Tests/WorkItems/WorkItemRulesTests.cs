using Isdlc.Application.Common;
using Isdlc.Application.Identity;
using Isdlc.Application.WorkItems;
using Isdlc.Domain.Identity;
using Isdlc.Domain.WorkItems;

namespace Isdlc.Application.Tests.WorkItems;

/// <summary>
/// Work item rules (no database): categories, waiting links, who may complete an item.
/// Expectations: docs/phase-8-plan.md → Kararlar 3, 7a, 7b, 21.
/// </summary>
public class WorkItemRulesTests
{
    private static readonly string[] Admins = ["Deniz Aydın"];

    private static readonly WorkItemStatus[] AllStatuses = Enum.GetValues<WorkItemStatus>();

    private static UserAccess As(params Permission[] permissions) => new(1, permissions.ToHashSet(), Admins);

    private static WorkItemRef Item(int id, WorkItemStatus status = WorkItemStatus.Backlog, int projectId = 1) =>
        new(id, projectId, $"GRV-{id:D3}", $"Görev {id}", status);

    // --- Categories (karar 3) ---

    [Theory]
    [InlineData(WorkItemStatus.Backlog, WorkItemStatusCategory.Waiting)]
    [InlineData(WorkItemStatus.Todo, WorkItemStatusCategory.NotStarted)]
    [InlineData(WorkItemStatus.InProgress, WorkItemStatusCategory.Started)]
    [InlineData(WorkItemStatus.InReview, WorkItemStatusCategory.Started)]
    [InlineData(WorkItemStatus.Done, WorkItemStatusCategory.Completed)]
    [InlineData(WorkItemStatus.Canceled, WorkItemStatusCategory.Canceled)]
    [InlineData(WorkItemStatus.Duplicate, WorkItemStatusCategory.Canceled)]
    public void CategoryOf_EveryStatus_HasItsCategory(WorkItemStatus status, WorkItemStatusCategory expected)
    {
        Assert.Equal(expected, WorkItemRules.CategoryOf(status));
    }

    [Fact]
    public void InitialStatus_IsBacklog()
    {
        Assert.Equal(WorkItemStatus.Backlog, WorkItemRules.InitialStatus);
    }

    [Theory]
    [InlineData(WorkItemStatus.Backlog, false)]
    [InlineData(WorkItemStatus.Todo, false)]
    [InlineData(WorkItemStatus.InProgress, false)]
    [InlineData(WorkItemStatus.InReview, false)]
    [InlineData(WorkItemStatus.Done, true)]
    [InlineData(WorkItemStatus.Canceled, true)]
    [InlineData(WorkItemStatus.Duplicate, true)]
    public void IsFinished_DoneCanceledAndDuplicate(WorkItemStatus status, bool expected)
    {
        Assert.Equal(expected, WorkItemRules.IsFinished(status));
    }

    // --- Waiting (karar 7a) ---

    [Fact]
    public void WhyWaiting_EveryCombination_RefusesOnlyStartingWhileAnAwaitedItemIsUnfinished()
    {
        foreach (var from in AllStatuses)
        {
            foreach (var to in AllStatuses)
            {
                foreach (var awaitedStatus in AllStatuses)
                {
                    var reason = WorkItemRules.WhyWaiting(from, to, [Item(3, awaitedStatus)]);

                    var refused = from != to
                        && to is WorkItemStatus.InProgress or WorkItemStatus.InReview or WorkItemStatus.Done
                        && awaitedStatus is not (WorkItemStatus.Done or WorkItemStatus.Canceled or WorkItemStatus.Duplicate);
                    Assert.True(refused == (reason is not null), $"{from} → {to}, awaited {awaitedStatus}: {reason}");
                }
            }
        }
    }

    [Fact]
    public void WhyWaiting_WaitsForNothing_IsAllowed()
    {
        Assert.Null(WorkItemRules.WhyWaiting(WorkItemStatus.Todo, WorkItemStatus.Done, []));
    }

    [Fact]
    public void WhyWaiting_Refused_NamesOnlyTheUnfinishedItemsInCodeOrder()
    {
        var awaited = new[]
        {
            Item(5, WorkItemStatus.Todo) with { Title = "Tasarım onaylanır" },
            Item(4, WorkItemStatus.Done),
            Item(3, WorkItemStatus.InReview) with { Title = "Kapsam onaylanır" },
        };

        var reason = WorkItemRules.WhyWaiting(WorkItemStatus.Todo, WorkItemStatus.InProgress, awaited);

        Assert.Equal("Bu görev başlamadan önce şu görevler bitmeli: GRV-003 Kapsam onaylanır, GRV-005 Tasarım onaylanır", reason);
    }

    [Fact]
    public void WhyWaiting_AlreadyStartedItem_IsNotMovedBackWhenTheAwaitedItemReopens()
    {
        // Saving an unchanged status is not a change, so it is never refused.
        Assert.Null(WorkItemRules.WhyWaiting(WorkItemStatus.InProgress, WorkItemStatus.InProgress, [Item(3, WorkItemStatus.Todo)]));
    }

    [Fact]
    public void WhyWaiting_BetweenStartedStatuses_IsStillChecked()
    {
        Assert.NotNull(WorkItemRules.WhyWaiting(WorkItemStatus.InProgress, WorkItemStatus.InReview, [Item(3, WorkItemStatus.Todo)]));
    }

    // --- Approval (karar 21) ---

    [Fact]
    public void WhyCannotChangeStatus_EveryCombination_OnlyDoneOnAnApprovalItemNeedsApproval()
    {
        foreach (var from in AllStatuses)
        {
            foreach (var to in AllStatuses)
            {
                foreach (var requiresApproval in new[] { false, true })
                {
                    Assert.Null(WorkItemRules.WhyCannotChangeStatus(from, to, requiresApproval, As(Permission.Approval)));

                    var refused = from != to && to == WorkItemStatus.Done && requiresApproval;
                    var reason = WorkItemRules.WhyCannotChangeStatus(from, to, requiresApproval, As(Permission.ProjectManagement));
                    Assert.True(refused == (reason is not null), $"{from} → {to}, approval {requiresApproval}: {reason}");
                }
            }
        }
    }

    [Fact]
    public void WhyCannotChangeStatus_Refused_NamesThePermissionAndTheAdmins()
    {
        var reason = WorkItemRules.WhyCannotChangeStatus(WorkItemStatus.InReview, WorkItemStatus.Done, true, As());

        Assert.Equal(
            $"Bu görevi tamamlamak için «{Permission.Approval.ToDisplayName()}» yetkisi gerekir. Şirket yöneticinizden isteyin: Deniz Aydın.",
            reason);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void WhyCannotChangeApprovalFlag_ChangeWithoutApproval_IsRefused(bool from, bool to)
    {
        Assert.NotNull(WorkItemRules.WhyCannotChangeApprovalFlag(from, to, As(Permission.ProjectManagement)));
        Assert.Null(WorkItemRules.WhyCannotChangeApprovalFlag(from, to, As(Permission.Approval)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhyCannotChangeApprovalFlag_Unchanged_IsAllowedForEveryone(bool flag)
    {
        Assert.Null(WorkItemRules.WhyCannotChangeApprovalFlag(flag, flag, As()));
    }

    // --- Links (karar 7b) ---

    [Fact]
    public void WhyCannotEditLinks_NeedsProjectManagement()
    {
        Assert.Null(WorkItemRules.WhyCannotEditLinks(As(Permission.ProjectManagement)));
        Assert.Equal(
            $"Görevler arasında bekleme bağlantısı kurmak ya da kaldırmak için «{Permission.ProjectManagement.ToDisplayName()}» yetkisi gerekir. Şirket yöneticinizden isteyin: Deniz Aydın.",
            WorkItemRules.WhyCannotEditLinks(As(Permission.Approval, Permission.Analysis)));
    }

    [Fact]
    public void WhyCannotLink_ItemItself_IsRefused()
    {
        Assert.Equal("Görev kendini bekleyemez.", WorkItemRules.WhyCannotLink(Item(1), Item(1), []));
    }

    [Fact]
    public void WhyCannotLink_ItemOfAnotherProject_IsRefused()
    {
        Assert.Equal(
            "Görev yalnızca aynı projedeki görevleri bekleyebilir.",
            WorkItemRules.WhyCannotLink(Item(1), Item(2, projectId: 2), []));
    }

    [Fact]
    public void WhyCannotLink_ExistingLink_IsRefused()
    {
        Assert.Equal(
            "Bu görev zaten GRV-002 görevini bekliyor.",
            WorkItemRules.WhyCannotLink(Item(1), Item(2), [new WorkItemLink(1, 2)]));
    }

    [Fact]
    public void WhyCannotLink_DirectLoop_IsRefused()
    {
        // 2 waits for 1, so 1 cannot wait for 2.
        Assert.Equal(
            "Bu bağlantı döngü oluşturur: GRV-002 zaten bu görevi bekliyor.",
            WorkItemRules.WhyCannotLink(Item(1), Item(2), [new WorkItemLink(2, 1)]));
    }

    [Fact]
    public void WhyCannotLink_IndirectLoop_IsRefused()
    {
        // 4 → 3 → 2 → 1: 1 cannot wait for 4.
        WorkItemLink[] links = [new(4, 3), new(3, 2), new(2, 1)];

        Assert.NotNull(WorkItemRules.WhyCannotLink(Item(1), Item(4), links));
    }

    [Fact]
    public void WhyCannotLink_SharedAwaitedItem_IsNotALoop()
    {
        // 2 and 3 both wait for 1; 3 may also wait for 2 (a diamond, no loop).
        WorkItemLink[] links = [new(2, 1), new(3, 1)];

        Assert.Null(WorkItemRules.WhyCannotLink(Item(3), Item(2), links));
    }

    [Fact]
    public void WhyCannotLink_LinksAlreadyHoldingALoopElsewhere_StillEnds()
    {
        // A loop that should never exist (5 ↔ 6) must not hang the search.
        WorkItemLink[] links = [new(5, 6), new(6, 5), new(2, 5)];

        Assert.Null(WorkItemRules.WhyCannotLink(Item(1), Item(2), links));
    }

    [Fact]
    public void Waits_FollowsLinksTransitively()
    {
        WorkItemLink[] links = [new(3, 2), new(2, 1)];

        Assert.True(WorkItemRules.Waits(3, 1, links));
        Assert.False(WorkItemRules.Waits(1, 3, links));
    }

    // --- Notification (B2) ---

    [Fact]
    public void JustFinished_EveryCombination_OnlyFromUnfinishedToFinished()
    {
        foreach (var from in AllStatuses)
        {
            foreach (var to in AllStatuses)
            {
                Assert.Equal(
                    !WorkItemRules.IsFinished(from) && WorkItemRules.IsFinished(to),
                    WorkItemRules.JustFinished(from, to));
            }
        }
    }

    [Fact]
    public void CanStartNow_AllAwaitedFinished_IsTrue()
    {
        Assert.True(WorkItemRules.CanStartNow([WorkItemStatus.Done, WorkItemStatus.Duplicate]));
        Assert.False(WorkItemRules.CanStartNow([WorkItemStatus.Done, WorkItemStatus.InReview]));
        Assert.False(WorkItemRules.CanStartNow([]));
    }

    // --- Timestamps ---

    private static readonly DateTime Earlier = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void TimestampsAfter_Done_SetsCompletedAt()
    {
        Assert.Equal(new WorkItemTimestamps(Now, null), WorkItemRules.TimestampsAfter(WorkItemStatus.Done, new(null, null), Now));
    }

    [Theory]
    [InlineData(WorkItemStatus.Canceled)]
    [InlineData(WorkItemStatus.Duplicate)]
    public void TimestampsAfter_CanceledCategory_SetsCanceledAtAndClearsCompletedAt(WorkItemStatus to)
    {
        Assert.Equal(new WorkItemTimestamps(null, Now), WorkItemRules.TimestampsAfter(to, new(Earlier, null), Now));
    }

    [Fact]
    public void TimestampsAfter_WithinTheCanceledCategory_KeepsTheFirstTime()
    {
        Assert.Equal(
            new WorkItemTimestamps(null, Earlier),
            WorkItemRules.TimestampsAfter(WorkItemStatus.Duplicate, new(null, Earlier), Now));
    }

    [Fact]
    public void TimestampsAfter_Reopened_ClearsBoth()
    {
        Assert.Equal(new WorkItemTimestamps(null, null), WorkItemRules.TimestampsAfter(WorkItemStatus.Todo, new(Earlier, null), Now));
    }
}
