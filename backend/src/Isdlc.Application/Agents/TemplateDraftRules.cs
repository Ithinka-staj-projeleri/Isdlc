using Isdlc.Application.OpenIssues;
using Isdlc.Application.WorkItems;
using Isdlc.Application.WorkItems.Dtos;
using Isdlc.Domain.WorkItems;

namespace Isdlc.Application.Agents;

/// <summary>
/// Turns the template agent's draft into editor content that passes ProjectTemplateRules.Validate, so a suggestion never
/// breaks the editor. Pure: no database. The agent checks the same things; they are checked again here.
/// </summary>
public static class TemplateDraftRules
{
    public const int MaxName = 200;
    public const int MaxTitle = 300;
    public const int MaxText = 2000;

    public static (ProjectTemplateContentDto Content, List<string> Warnings) Clean(TemplateAgentDraft draft)
    {
        var warnings = draft.Warnings.Select(w => w.Trim()).Where(w => w.Length > 0).ToList();

        // Fresh keys: the agent's keys are only used to find what refers to what.
        var milestones = new List<TemplateMilestoneDto>();
        var milestoneKeys = new Dictionary<string, string>();
        foreach (var source in draft.Milestones)
        {
            if (Cut(source.Name, MaxName) is not { } name || milestoneKeys.ContainsKey(source.Key))
            {
                continue;
            }
            var key = $"m{milestones.Count + 1}";
            milestoneKeys[source.Key] = key;
            milestones.Add(new TemplateMilestoneDto { Key = key, Name = name, Description = Cut(source.Description, MaxText) });
        }

        var items = new List<TemplateWorkItemDto>();
        var itemKeys = new Dictionary<string, string>();
        foreach (var source in draft.WorkItems)
        {
            if (Cut(source.Title, MaxTitle) is not { } title || itemKeys.ContainsKey(source.Key))
            {
                continue;
            }
            var key = $"w{items.Count + 1}";
            itemKeys[source.Key] = key;
            items.Add(new TemplateWorkItemDto
            {
                Key = key,
                MilestoneKey = source.MilestoneKey is not null && milestoneKeys.TryGetValue(source.MilestoneKey, out var m) ? m : null,
                Title = title,
                Description = Cut(source.Description, MaxText),
                Priority = Enum.TryParse<WorkItemPriority>(source.Priority, out var priority) && Enum.IsDefined(priority)
                    ? priority
                    : WorkItemPriority.None,
                RequiresApproval = source.RequiresApproval,
            });
        }

        // Same rules as a project's links: none to itself, none twice, no loop.
        var index = items.Select((w, i) => (w.Key!, i)).ToDictionary(x => x.Item1, x => x.i);
        var accepted = new List<WorkItemLink>();
        var links = new List<TemplateLinkDto>();
        var dropped = 0;
        foreach (var source in draft.Links)
        {
            if (!itemKeys.TryGetValue(source.WorkItemKey, out var fromKey) || !itemKeys.TryGetValue(source.WaitsForKey, out var toKey))
            {
                dropped++;
                continue;
            }
            int from = index[fromKey], to = index[toKey];
            if (from == to || accepted.Any(l => l.WorkItemId == from && l.WaitsForId == to) || WorkItemRules.Waits(to, from, accepted))
            {
                dropped++;
                continue;
            }
            accepted.Add(new WorkItemLink(from, to));
            links.Add(new TemplateLinkDto { WorkItemKey = fromKey, WaitsForKey = toKey });
        }
        if (dropped > 0)
        {
            warnings.Add($"{dropped} bekleme bağlantısı geçersiz olduğu için alınmadı; sırayı kontrol edin.");
        }

        return (new ProjectTemplateContentDto { Milestones = milestones, WorkItems = items, Links = links }, warnings);
    }

    /// <summary>Trimmed and cut to the limit, or null when empty.</summary>
    public static string? Cut(string? text, int limit) =>
        OpenIssueRules.Clean(text) is { } value ? (value.Length > limit ? value[..limit].TrimEnd() : value) : null;
}
