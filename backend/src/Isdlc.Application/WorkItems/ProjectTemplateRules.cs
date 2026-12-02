using Isdlc.Application.OpenIssues;
using Isdlc.Application.WorkItems.Dtos;
using Isdlc.Domain.WorkItems;

namespace Isdlc.Application.WorkItems;

/// <summary>
/// Checking a template and turning it into a project's milestones and work items (docs/work-items.md → ProjectTemplate,
/// 3.8). Pure: no database, so every case is tested without one.
/// </summary>
public static class ProjectTemplateRules
{
    public const string KeyRepeated = "Bu anahtar şablonda birden fazla kez geçiyor.";
    public const string NoSuchMilestone = "Şablonda bu anahtarla bir aşama yok.";
    public const string NoSuchWorkItem = "Şablonda bu anahtarla bir görev yok.";
    public const string LinkRepeated = "Bu bağlantı şablonda zaten var.";
    public const string NoSuchLabel = "Etiket bulunamadı.";

    /// <summary>
    /// Field errors of the content, keyed by JSON path ("content.workItems[1].milestoneKey"); empty when it is valid.
    /// Labels must be the company's (inactive ones may stay: they are skipped when the template is applied).
    /// </summary>
    public static Dictionary<string, string[]> Validate(ProjectTemplateContentDto content, IReadOnlySet<int> companyLabelIds)
    {
        var errors = new Dictionary<string, string[]>();
        void Add(string path, string message) => errors.TryAdd(path, [message]);

        var milestoneKeys = new HashSet<string>();
        for (var i = 0; i < content.Milestones.Count; i++)
        {
            if (!milestoneKeys.Add(content.Milestones[i].Key!))
            {
                Add($"content.milestones[{i}].key", KeyRepeated);
            }
        }

        var itemIndex = new Dictionary<string, int>();
        for (var i = 0; i < content.WorkItems.Count; i++)
        {
            var item = content.WorkItems[i];
            if (!itemIndex.TryAdd(item.Key!, i))
            {
                Add($"content.workItems[{i}].key", KeyRepeated);
            }
            if (item.MilestoneKey is not null && !milestoneKeys.Contains(item.MilestoneKey))
            {
                Add($"content.workItems[{i}].milestoneKey", NoSuchMilestone);
            }
            if (item.LabelIds.Any(id => !companyLabelIds.Contains(id)))
            {
                Add($"content.workItems[{i}].labelIds", NoSuchLabel);
            }
        }

        // Links are checked one by one against the ones before them, with the same rules as a project's links.
        var accepted = new List<WorkItemLink>();
        for (var i = 0; i < content.Links.Count; i++)
        {
            var link = content.Links[i];
            if (!itemIndex.TryGetValue(link.WorkItemKey!, out var from))
            {
                Add($"content.links[{i}].workItemKey", NoSuchWorkItem);
                continue;
            }
            if (!itemIndex.TryGetValue(link.WaitsForKey!, out var to))
            {
                Add($"content.links[{i}].waitsForKey", NoSuchWorkItem);
                continue;
            }

            var reason = from == to ? "Görev kendini bekleyemez."
                : accepted.Any(l => l.WorkItemId == from && l.WaitsForId == to) ? LinkRepeated
                : WorkItemRules.Waits(to, from, accepted)
                    ? $"Bu bağlantı döngü oluşturur: «{content.WorkItems[to].Title?.Trim()}» zaten bu görevi bekliyor."
                : null;
            if (reason is null)
            {
                accepted.Add(new WorkItemLink(from, to));
            }
            else
            {
                Add($"content.links[{i}].waitsForKey", reason);
            }
        }

        return errors;
    }

    /// <summary>A project's milestones, work items, labels and links made from a valid template.</summary>
    public record Built(List<Milestone> Milestones, List<WorkItem> WorkItems, List<WorkItemDependency> Links);

    /// <summary>
    /// The new project's records: milestones in order; items in Backlog, numbered GRV-001 onwards in the template's
    /// order and placed at the end of their group; only active labels; the links. The template is not changed by this.
    /// </summary>
    public static Built Build(ProjectTemplateContentDto content, int projectId, IReadOnlySet<int> activeLabelIds)
    {
        var milestones = content.Milestones
            .Select((m, i) => new Milestone
            {
                ProjectId = projectId,
                Name = m.Name!.Trim(),
                Description = Clean(m.Description),
                SortOrder = i + 1,
            })
            .ToList();
        var milestoneByKey = content.Milestones
            .Select((m, i) => (m.Key!, milestones[i]))
            .ToDictionary(x => x.Item1, x => x.Item2);

        var sortOrders = new Dictionary<string, int>();
        var items = new List<WorkItem>();
        var itemByKey = new Dictionary<string, WorkItem>();
        foreach (var source in content.WorkItems)
        {
            var group = source.MilestoneKey ?? string.Empty;
            sortOrders[group] = sortOrders.GetValueOrDefault(group) + 1;

            var item = new WorkItem
            {
                ProjectId = projectId,
                Code = OpenIssueRules.FormatCode(WorkItemRules.CodePrefix, items.Count + 1),
                Title = source.Title!.Trim(),
                Description = Clean(source.Description),
                Status = WorkItemRules.InitialStatus,
                Priority = source.Priority,
                // A template's flag does not depend on who applies it (docs/work-items.md → 3.2).
                RequiresApproval = source.RequiresApproval,
                Milestone = source.MilestoneKey is null ? null : milestoneByKey[source.MilestoneKey],
                SortOrder = sortOrders[group],
            };
            foreach (var labelId in source.LabelIds.Distinct().Where(activeLabelIds.Contains))
            {
                item.Labels.Add(new WorkItemLabel { ProjectId = projectId, LabelId = labelId });
            }
            items.Add(item);
            itemByKey[source.Key!] = item;
        }

        var links = content.Links
            .Select(l => new WorkItemDependency
            {
                ProjectId = projectId,
                WorkItem = itemByKey[l.WorkItemKey!],
                WaitsFor = itemByKey[l.WaitsForKey!],
            })
            .ToList();

        return new Built(milestones, items, links);
    }

    /// <summary>
    /// A template from a project's active milestones and its items that are not canceled, in their order, with labels
    /// and the links between them. Assignees, due dates and statuses stay with the project.
    /// </summary>
    public static ProjectTemplateContentDto FromProject(
        IReadOnlyList<Milestone> milestones, IReadOnlyList<WorkItem> items, IReadOnlyList<WorkItemLink> links)
    {
        var milestoneKeys = milestones.Select((m, i) => (m.Id, Key: $"m{i + 1}")).ToDictionary(x => x.Id, x => x.Key);
        var itemKeys = items.Select((w, i) => (w.Id, Key: $"w{i + 1}")).ToDictionary(x => x.Id, x => x.Key);

        return new ProjectTemplateContentDto
        {
            Milestones = milestones
                .Select(m => new TemplateMilestoneDto { Key = milestoneKeys[m.Id], Name = m.Name, Description = m.Description })
                .ToList(),
            WorkItems = items
                .Select(w => new TemplateWorkItemDto
                {
                    Key = itemKeys[w.Id],
                    MilestoneKey = w.MilestoneId is { } id && milestoneKeys.TryGetValue(id, out var key) ? key : null,
                    Title = w.Title,
                    Description = w.Description,
                    Priority = w.Priority,
                    RequiresApproval = w.RequiresApproval,
                    LabelIds = w.Labels.Select(l => l.LabelId).ToList(),
                })
                .ToList(),
            Links = links
                .Where(l => itemKeys.ContainsKey(l.WorkItemId) && itemKeys.ContainsKey(l.WaitsForId))
                .Select(l => new TemplateLinkDto { WorkItemKey = itemKeys[l.WorkItemId], WaitsForKey = itemKeys[l.WaitsForId] })
                .ToList(),
        };
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
