using Isdlc.Application.WorkItems;
using Isdlc.Application.WorkItems.Dtos;
using Isdlc.Domain.WorkItems;

namespace Isdlc.Application.Tests.WorkItems;

/// <summary>Checking a template and building a project from it, without a database (docs/work-items.md → ProjectTemplate, 3.8).</summary>
public class ProjectTemplateRulesTests
{
    private static readonly IReadOnlySet<int> Labels = new HashSet<int> { 3, 4 };

    private static TemplateWorkItemDto Item(string key, string? milestoneKey = "m1", params int[] labelIds) =>
        new() { Key = key, MilestoneKey = milestoneKey, Title = $"Görev {key}", LabelIds = [.. labelIds] };

    private static TemplateLinkDto Link(string from, string to) => new() { WorkItemKey = from, WaitsForKey = to };

    private static ProjectTemplateContentDto Content(
        IEnumerable<TemplateWorkItemDto>? items = null, IEnumerable<TemplateLinkDto>? links = null) => new()
    {
        Milestones =
        [
            new TemplateMilestoneDto { Key = "m1", Name = "Analiz" },
            new TemplateMilestoneDto { Key = "m2", Name = "Geliştirme" },
        ],
        WorkItems = [.. items ?? [Item("w1"), Item("w2"), Item("w3", "m2")]],
        Links = [.. links ?? []],
    };

    [Fact]
    public void Validate_ValidTemplate_HasNoErrors()
    {
        var content = Content(
            [Item("w1", "m1", 3), Item("w2"), Item("w3", null)],
            [Link("w2", "w1"), Link("w3", "w2")]);

        Assert.Empty(ProjectTemplateRules.Validate(content, Labels));
    }

    [Fact]
    public void Validate_RepeatedKeys_AreRefusedOnTheSecond()
    {
        var content = Content([Item("w1"), Item("w1")]);
        content.Milestones.Add(new TemplateMilestoneDto { Key = "m1", Name = "Tekrar" });

        var errors = ProjectTemplateRules.Validate(content, Labels);

        Assert.Equal([ProjectTemplateRules.KeyRepeated], errors["content.milestones[2].key"]);
        Assert.Equal([ProjectTemplateRules.KeyRepeated], errors["content.workItems[1].key"]);
    }

    [Fact]
    public void Validate_UnknownMilestoneOrLabel_IsRefusedOnTheItem()
    {
        var errors = ProjectTemplateRules.Validate(Content([Item("w1", "m9"), Item("w2", "m1", 3, 99)]), Labels);

        Assert.Equal([ProjectTemplateRules.NoSuchMilestone], errors["content.workItems[0].milestoneKey"]);
        Assert.Equal([ProjectTemplateRules.NoSuchLabel], errors["content.workItems[1].labelIds"]);
    }

    [Theory]
    [InlineData("w9", "w1", "content.links[0].workItemKey", ProjectTemplateRules.NoSuchWorkItem)]
    [InlineData("w1", "w9", "content.links[0].waitsForKey", ProjectTemplateRules.NoSuchWorkItem)]
    [InlineData("w1", "w1", "content.links[0].waitsForKey", "Görev kendini bekleyemez.")]
    public void Validate_BrokenLink_IsRefused(string from, string to, string path, string message)
    {
        var errors = ProjectTemplateRules.Validate(Content(links: [Link(from, to)]), Labels);

        Assert.Equal([message], errors[path]);
    }

    [Fact]
    public void Validate_RepeatedLinkAndCycle_AreRefused()
    {
        var errors = ProjectTemplateRules.Validate(
            Content(links: [Link("w2", "w1"), Link("w2", "w1"), Link("w3", "w2"), Link("w1", "w3")]), Labels);

        Assert.Equal([ProjectTemplateRules.LinkRepeated], errors["content.links[1].waitsForKey"]);
        Assert.Equal(["Bu bağlantı döngü oluşturur: «Görev w3» zaten bu görevi bekliyor."], errors["content.links[3].waitsForKey"]);
        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public void Build_NumbersItemsInOrderInBacklog_WithTheirGroupsLabelsAndLinks()
    {
        var content = Content(
            [Item("w1", "m1", 3, 4), Item("w2", null), Item("w3", "m1"), Item("w4", "m2")],
            [Link("w3", "w1")]);
        content.WorkItems[2] = content.WorkItems[2] with { Priority = WorkItemPriority.High, RequiresApproval = true };

        var built = ProjectTemplateRules.Build(content, projectId: 7, activeLabelIds: new HashSet<int> { 3 });

        Assert.Equal(["Analiz", "Geliştirme"], built.Milestones.Select(m => m.Name));
        Assert.Equal([1, 2], built.Milestones.Select(m => m.SortOrder));
        Assert.Equal(["GRV-001", "GRV-002", "GRV-003", "GRV-004"], built.WorkItems.Select(w => w.Code));
        Assert.All(built.WorkItems, w => Assert.Equal((7, WorkItemStatus.Backlog), (w.ProjectId, w.Status)));
        // Sort order counts within each group: m1 has w1 and w3, the group without a milestone has w2.
        Assert.Equal([1, 1, 2, 1], built.WorkItems.Select(w => w.SortOrder));
        Assert.Same(built.Milestones[0], built.WorkItems[2].Milestone);
        Assert.Null(built.WorkItems[1].Milestone);
        Assert.Equal((WorkItemPriority.High, true), (built.WorkItems[2].Priority, built.WorkItems[2].RequiresApproval));
        // The inactive label 4 is skipped.
        Assert.Equal([3], built.WorkItems[0].Labels.Select(l => l.LabelId));
        var link = Assert.Single(built.Links);
        Assert.Same(built.WorkItems[2], link.WorkItem);
        Assert.Same(built.WorkItems[0], link.WaitsFor);
    }

    [Fact]
    public void FromProject_KeepsOrderLabelsAndLinks_LeavesOutLinksToItemsNotTaken()
    {
        var milestone = new Milestone { Id = 10, Name = "Analiz" };
        var first = new WorkItem { Id = 1, Title = "Talep alınır", MilestoneId = 10, Priority = WorkItemPriority.Low };
        first.Labels.Add(new WorkItemLabel { LabelId = 3 });
        var second = new WorkItem { Id = 2, Title = "Kapsam onaylanır", RequiresApproval = true };

        var content = ProjectTemplateRules.FromProject(
            [milestone], [first, second], [new WorkItemLink(2, 1), new WorkItemLink(2, 99)]);

        Assert.Equal("m1", Assert.Single(content.Milestones).Key);
        Assert.Equal(["w1", "w2"], content.WorkItems.Select(w => w.Key));
        Assert.Equal(("m1", WorkItemPriority.Low), (content.WorkItems[0].MilestoneKey, content.WorkItems[0].Priority));
        Assert.Equal([3], content.WorkItems[0].LabelIds);
        Assert.Equal((null, true), (content.WorkItems[1].MilestoneKey, content.WorkItems[1].RequiresApproval));
        var link = Assert.Single(content.Links);
        Assert.Equal(("w2", "w1"), (link.WorkItemKey, link.WaitsForKey));
        Assert.Empty(ProjectTemplateRules.Validate(content, Labels));
    }
}
