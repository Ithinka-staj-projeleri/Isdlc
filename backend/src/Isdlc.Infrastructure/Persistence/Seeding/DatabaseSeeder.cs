using Isdlc.Domain.Identity;
using Isdlc.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using static Isdlc.Infrastructure.Persistence.Seeding.SeedFiles;

namespace Isdlc.Infrastructure.Persistence.Seeding;

/// <summary>
/// Loads Ithinka's development data from the JSON seed files into the company in ITenantContext. Rules: docs/data-model.md,
/// "Seed verisi". Every part can run again, so restarting the API is safe. Faz 8: there are no flow or document type
/// templates any more; a new company starts empty (karar 15).
/// </summary>
public class DatabaseSeeder(IsdlcDbContext db, TimeProvider timeProvider, ILogger<DatabaseSeeder> logger)
{
    /// <summary>
    /// Ithinka's development data: the users of Seed/users.json and, in development, the sample projects.
    /// Each part runs only when the company has none yet. Never for another company (docs/multi-tenancy.md → Seed ve şablon).
    /// </summary>
    public async Task SeedDevelopmentCompanyAsync(bool includeSampleProjects, CancellationToken cancellationToken = default)
    {
        await SeedUsersAsync(cancellationToken);
        if (includeSampleProjects)
        {
            await SeedSampleProjectsAsync(cancellationToken);
        }
    }

    private async Task SeedUsersAsync(CancellationToken cancellationToken)
    {
        var file = Read<UsersFile>("users.json");
        if (await db.Users.AnyAsync(cancellationToken))
        {
            await EnsureTenantAdminAsync(file, cancellationToken);
            return;
        }

        db.Users.AddRange(file.Users.Select(u => new User
        {
            FullName = u.FullName,
            Email = u.Email,
            IsTenantAdmin = u.IsTenantAdmin,
            Permissions = u.Permissions.Select(p => new UserPermission { Permission = p }).ToList(),
        }));
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded {Users} users.", file.Users.Count);
    }

    /// <summary>
    /// A database seeded before Faz 6 has Ithinka's users but no company administrator, so nobody could open the user and
    /// settings pages. Only then the users marked in the file become administrators; an administrator the company chose
    /// is never changed.
    /// </summary>
    private async Task EnsureTenantAdminAsync(UsersFile file, CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(u => u.IsTenantAdmin && u.IsActive, cancellationToken))
        {
            return;
        }

        var emails = file.Users.Where(u => u.IsTenantAdmin).Select(u => u.Email).ToList();
        var admins = await db.Users.Where(u => emails.Contains(u.Email) && u.IsActive).ToListAsync(cancellationToken);
        if (admins.Count == 0)
        {
            return;
        }

        admins.ForEach(u => u.IsTenantAdmin = true);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Made {Users} seed user(s) the company administrator.", admins.Count);
    }

    /// <summary>
    /// The sample requests and projects, each in the status the file gives it. A rejected, lost or postponed one has its
    /// Talep Ret / Erteleme Formu, recorded on the decision date by the first user with the approval permission.
    /// </summary>
    private async Task SeedSampleProjectsAsync(CancellationToken cancellationToken)
    {
        if (await db.Projects.AnyAsync(cancellationToken))
        {
            return;
        }

        var file = Read<SampleProjectsFile>("sample-projects.json");
        var projectsByCode = new Dictionary<string, Project>();
        var users = await db.Users.Include(u => u.Permissions).OrderBy(u => u.Id).ToListAsync(cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var seed in file.Projects)
        {
            var parent = seed.ParentCode is null
                ? null
                : projectsByCode.GetValueOrDefault(seed.ParentCode)
                    ?? throw new InvalidOperationException(
                        $"Sample project {seed.Code}: parent {seed.ParentCode} must be listed before it.");

            var businessAnalyst = FindUser(users, seed.BusinessAnalystEmail, seed.Code);
            var projectManager = FindUser(users, seed.ProjectManagerEmail, seed.Code);
            var createdById = businessAnalyst?.Id ?? FirstUserWith(users, Permission.Analysis).Id;
            var createdAt = Min(ToUtc(seed.RequestDate), now);

            var project = new Project
            {
                Code = seed.Code,
                Name = seed.Name,
                Description = seed.Description,
                Kind = ProjectKind.Request,
                Source = seed.Source,
                RequestChannel = seed.RequestChannel,
                RequestChannelOther = seed.RequestChannelOther,
                RequestType = seed.RequestType,
                CustomerName = seed.CustomerName,
                RequesterName = seed.RequesterName,
                RequesterContact = seed.RequesterContact,
                Notes = seed.Notes,
                BusinessAnalystId = businessAnalyst?.Id,
                ProjectManagerId = projectManager?.Id,
                Level = seed.Level,
                Priority = seed.Priority,
                Status = seed.Status,
                ParentProject = parent,
                RequestDate = seed.RequestDate,
                DueDate = seed.DueDate,
                CreatedAt = createdAt,
                CreatedById = createdById,
            };

            if (seed.Decision is { } decision)
            {
                if (seed.Status is not (ProjectStatus.Rejected or ProjectStatus.Lost or ProjectStatus.Postponed))
                {
                    throw new InvalidOperationException(
                        $"Sample project {seed.Code}: only a rejected, lost or postponed project has a decision.");
                }

                var approverId = FirstUserWith(users, Permission.Approval).Id;
                var decidedAt = Min(ToUtc(decision.DecisionDate), now);
                db.RequestDecisions.Add(new RequestDecision
                {
                    Project = project,
                    Decision = decision.Decision,
                    DecisionDate = decision.DecisionDate,
                    DecidedBy = decision.DecidedBy,
                    Reasons = decision.Reasons,
                    ReasonOther = decision.ReasonOther,
                    Explanation = decision.Explanation,
                    ReevaluationDate = decision.ReevaluationDate,
                    CreatedAt = decidedAt,
                    CreatedById = approverId,
                });
                project.UpdatedAt = decidedAt;
                project.UpdatedById = approverId;
            }

            db.Projects.Add(project);
            projectsByCode[seed.Code] = project;
        }

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded {Projects} sample projects.", file.Projects.Count);
    }

    private static User? FindUser(List<User> users, string? email, string projectCode) =>
        email is null
            ? null
            : users.SingleOrDefault(u => u.Email == email)
                ?? throw new InvalidOperationException($"Sample project {projectCode}: user '{email}' does not exist.");

    private static User FirstUserWith(List<User> users, Permission permission) =>
        users.FirstOrDefault(u => u.Permissions.Any(p => p.Permission == permission))
            ?? throw new InvalidOperationException($"Seed error: no user with permission {permission}.");

    private static DateTime ToUtc(DateOnly date) => date.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc);

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
}
