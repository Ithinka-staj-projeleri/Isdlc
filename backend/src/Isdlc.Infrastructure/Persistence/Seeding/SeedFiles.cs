using System.Text.Json;
using System.Text.Json.Serialization;
using Isdlc.Domain.Identity;
using Isdlc.Domain.Projects;

namespace Isdlc.Infrastructure.Persistence.Seeding;

/// <summary>
/// Shapes of the JSON files in Isdlc.Infrastructure/Seed. They are embedded in the assembly.
/// </summary>
internal static class SeedFiles
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static T Read<T>(string fileName)
    {
        var resourceName = $"Isdlc.Infrastructure.Seed.{fileName}";
        using var stream = typeof(SeedFiles).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Seed file '{fileName}' is not embedded.");

        return JsonSerializer.Deserialize<T>(stream, JsonOptions)
            ?? throw new InvalidOperationException($"Seed file '{fileName}' is empty.");
    }

    public record UsersFile(List<UserSeed> Users);

    /// <summary>
    /// Permissions: the user's permissions (Faz 7 · A2; Faz 8 meanings). IsTenantAdmin: Ithinka's company administrator
    /// (Faz 6 · T4); optional in the file.
    /// </summary>
    public record UserSeed(string FullName, string Email, List<Permission> Permissions, bool IsTenantAdmin = false);

    public record SampleProjectsFile(List<ProjectSeed> Projects);

    /// <summary>A sample record in its status. With ParentCode it is an add-on of that project (listed before it).</summary>
    public record ProjectSeed(
        string Code,
        string? ParentCode,
        string Name,
        string Description,
        RequestSource Source,
        RequestChannel RequestChannel,
        string? RequestChannelOther,
        RequestType RequestType,
        string CustomerName,
        string RequesterName,
        string? RequesterContact,
        string? Notes,
        string? BusinessAnalystEmail,
        string? ProjectManagerEmail,
        int? Level,
        ProjectPriority? Priority,
        ProjectStatus Status,
        DateOnly RequestDate,
        DateOnly? DueDate,
        DecisionSeed? Decision);

    /// <summary>
    /// The Talep Ret / Erteleme Formu of a rejected, lost or postponed sample project.
    /// </summary>
    public record DecisionSeed(
        RequestDecisionKind Decision,
        DateOnly DecisionDate,
        string DecidedBy,
        List<DecisionReason> Reasons,
        string? ReasonOther,
        string Explanation,
        DateOnly? ReevaluationDate);
}
