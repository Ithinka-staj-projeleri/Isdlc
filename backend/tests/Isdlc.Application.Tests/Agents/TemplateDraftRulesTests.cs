using Isdlc.Application.Agents;
using Isdlc.Application.WorkItems;
using Isdlc.Domain.WorkItems;

namespace Isdlc.Application.Tests.Agents;

/// <summary>The template agent's draft made safe for the editor (no database).</summary>
public class TemplateDraftRulesTests
{
    private static TemplateAgentDraft Draft(
        IReadOnlyList<TemplateAgentMilestone>? milestones = null,
        IReadOnlyList<TemplateAgentWorkItem>? items = null,
        IReadOnlyList<TemplateAgentLink>? links = null) =>
        new("Depo projesi", null,
            milestones ?? [new("m1", "Keşif", null), new("m2", "Pilot", null)],
            items ??
            [
                new("w1", "m1", "Depoyu yerinde gör", null, "None", false),
                new("w2", "m1", "Maliyeti onayla", null, "High", true),
                new("w3", "m2", "Tek koridorda pilot", null, "None", false),
            ],
            links ?? [new("w2", "w1"), new("w3", "w2")],
            [], "test-model");

    [Fact]
    public void Clean_ValidDraft_KeepsEverythingAndPassesTheTemplateRules()
    {
        var (content, warnings) = TemplateDraftRules.Clean(Draft());

        Assert.Equal(["Keşif", "Pilot"], content.Milestones.Select(m => m.Name));
        Assert.Equal(["m1", "m1", "m2"], content.WorkItems.Select(w => w.MilestoneKey));
        Assert.Equal(WorkItemPriority.High, content.WorkItems[1].Priority);
        Assert.True(content.WorkItems[1].RequiresApproval);
        Assert.Equal(2, content.Links.Count);
        Assert.Empty(warnings);
        Assert.Empty(ProjectTemplateRules.Validate(content, new HashSet<int>()));
    }

    [Fact]
    public void Clean_LinkThatMakesALoop_IsDroppedWithAWarning()
    {
        var (content, warnings) = TemplateDraftRules.Clean(Draft(links: [new("w2", "w1"), new("w3", "w2"), new("w1", "w3")]));

        Assert.Equal([("w2", "w1"), ("w3", "w2")], content.Links.Select(l => (l.WorkItemKey!, l.WaitsForKey!)));
        Assert.Equal(["1 bekleme bağlantısı geçersiz olduğu için alınmadı; sırayı kontrol edin."], warnings);
    }

    [Fact]
    public void Clean_LinkToItselfRepeatedOrUnknown_IsDropped()
    {
        var (content, warnings) = TemplateDraftRules.Clean(
            Draft(links: [new("w2", "w2"), new("w2", "w1"), new("w2", "w1"), new("w3", "w9")]));

        Assert.Equal([("w2", "w1")], content.Links.Select(l => (l.WorkItemKey!, l.WaitsForKey!)));
        Assert.Contains(warnings, w => w.StartsWith("3 bekleme bağlantısı"));
    }

    [Fact]
    public void Clean_UntitledItemOrUnnamedMilestone_IsLeftOutAndKeysAreRenumbered()
    {
        var (content, _) = TemplateDraftRules.Clean(Draft(
            milestones: [new("m1", " ", null), new("m2", "Pilot", null)],
            items:
            [
                new("w1", "m1", "  ", null, "None", false),
                new("w2", "m2", "Tek koridorda pilot", null, "None", false),
            ],
            links: [new("w2", "w1")]));

        var milestone = Assert.Single(content.Milestones);
        Assert.Equal(("m1", "Pilot"), (milestone.Key, milestone.Name));
        var item = Assert.Single(content.WorkItems);
        Assert.Equal(("w1", "m1"), (item.Key, item.MilestoneKey));
        Assert.Empty(content.Links);
    }

    [Theory]
    [InlineData("Critical")]
    [InlineData("9")]
    [InlineData(null)]
    public void Clean_UnknownPriority_IsNone(string? priority)
    {
        var (content, _) = TemplateDraftRules.Clean(Draft(items: [new("w1", "m1", "Depoyu yerinde gör", null, priority, false)], links: []));

        Assert.Equal(WorkItemPriority.None, content.WorkItems[0].Priority);
    }

    [Fact]
    public void Clean_UnknownMilestone_LeavesTheItemWithoutOne()
    {
        var (content, _) = TemplateDraftRules.Clean(Draft(items: [new("w1", "m7", "Depoyu yerinde gör", null, "None", false)], links: []));

        Assert.Null(content.WorkItems[0].MilestoneKey);
    }

    [Fact]
    public void Clean_LongTitle_IsCutToTheTemplatesLimit()
    {
        var (content, _) = TemplateDraftRules.Clean(Draft(items: [new("w1", "m1", new string('a', 400), null, "None", false)], links: []));

        Assert.Equal(TemplateDraftRules.MaxTitle, content.WorkItems[0].Title!.Length);
    }
}
