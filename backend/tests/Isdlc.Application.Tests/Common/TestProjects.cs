using Isdlc.Application.Common.Interfaces;
using Isdlc.Domain.Identity;
using Isdlc.Domain.Meetings;
using Isdlc.Domain.Process;
using Isdlc.Domain.Projects;
using Isdlc.Domain.Risks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Isdlc.Application.Tests.Common;

/// <summary>
/// Creates projects for tests that change data, so seed projects stay as they are (AGENTS.md → Bölüm 9).
/// Seed users: the e-mails in Isdlc.Infrastructure/Seed/users.json.
/// </summary>
public static class TestProjects
{
    public const string Analyst = "elif.yilmaz@isdlc.local";        // BusinessAnalyst
    public const string Manager = "mert.kaya@isdlc.local";          // SoftwareDepartmentManager
    public const string ProjectManager = "ayse.demir@isdlc.local";  // ProjectManager
    public const string Developer = "can.ozturk@isdlc.local";       // SoftwareDeveloper
    public const string Sales = "selin.koc@isdlc.local";            // SalesRepresentative

    /// <summary>
    /// A new active project that waits at no step (Faz 8): for tests of work items and of any record that does not need
    /// the flow. In another company (tenantId) with its own analyst and project manager.
    /// </summary>
    public static Task<int> CreateAsync(DatabaseFixture database, int? tenantId = null) =>
        CreateAsync(database, stepCode: null, ProjectStatus.Active, tenantId: tenantId);

    /// <summary>
    /// A new project. Active and waiting at the given step, or closed with the given status (no current step).
    /// The analyst is Elif Yılmaz and the project manager Ayşe Demir; in another company (tenantId) its first
    /// Business Analyst and Project Manager, and the company's copy of the flow.
    /// By default an internal request with an offer in the new software project flow; the other values are
    /// for tests of conditional steps (docs/process-api.md → "Adım koşulları") and of the other flows.
    /// </summary>
    public static async Task<int> CreateAsync(
        DatabaseFixture database, string? stepCode, ProjectStatus status = ProjectStatus.Active,
        RequestSource source = RequestSource.Internal, bool requiresOffer = true, int? level = null,
        string flowCode = ProcessFlowCodes.NewRequest, int? tenantId = null)
    {
        await using var scope = Scope(database, tenantId);
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var project = new Project
        {
            // Not an ISDLC code, so the year numbering of real requests is not affected.
            Code = $"T-{Guid.NewGuid():N}"[..14],
            Name = $"Test projesi ({stepCode ?? status.ToString()})",
            Description = "Test için oluşturuldu.",
            Source = source,
            RequestChannel = RequestChannel.Email,
            RequestType = RequestType.NewProject,
            CustomerName = "Test",
            RequesterName = "Test",
            BusinessAnalystId = tenantId is null
                ? await UserIdAsync(database, Analyst)
                : await FirstUserIdAsync(db, Permission.Analysis),
            ProjectManagerId = tenantId is null
                ? await UserIdAsync(database, ProjectManager)
                : await FirstUserIdAsync(db, Permission.ProjectManagement),
            Level = level,
            Status = status,
            ProcessFlowId = await FlowIdAsync(database, flowCode, tenantId),
            RequiresOffer = requiresOffer,
            CurrentStepId = stepCode is null ? null : await StepIdAsync(database, stepCode, flowCode, tenantId),
            RequestDate = new DateOnly(2026, 11, 1),
        };

        db.Projects.Add(project);
        await db.SaveChangesAsync();
        return project.Id;
    }

    /// <summary>
    /// Does the work a step prerequisite asks for (Faz 7 · A4), so a test can complete the step: a level, a meeting, a risk.
    /// Forms, requirements and documents are filled through their own services where a test needs them.
    /// </summary>
    public static async Task SatisfyAsync(DatabaseFixture database, int projectId, PrerequisiteKind kind)
    {
        await using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var analystId = await UserIdAsync(database, Analyst);

        switch (kind)
        {
            case PrerequisiteKind.LevelApplied:
                var project = await db.Projects.SingleAsync(p => p.Id == projectId);
                project.Level = 2;
                break;
            case PrerequisiteKind.MeetingExists:
                db.Meetings.Add(new Meeting
                {
                    ProjectId = projectId, Code = "TT-001", Type = MeetingType.AnalysisSession,
                    Date = new DateOnly(2026, 11, 2), RecordedById = analystId, Agenda = "Test toplantısı",
                });
                break;
            case PrerequisiteKind.RiskExists:
                db.Risks.Add(new Risk
                {
                    ProjectId = projectId, Code = "RSK-001", Title = "Test riski", Category = RiskCategory.Technical,
                    Probability = 2, Impact = 2, OwnerUserId = analystId,
                });
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not supported by the test helper.");
        }

        await db.SaveChangesAsync();
    }

    public static async Task<Project> GetAsync(DatabaseFixture database, int projectId)
    {
        await using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        return await db.Projects.AsNoTracking().Include(p => p.CurrentStep).SingleAsync(p => p.Id == projectId);
    }

    /// <summary>A flow by its code; by default the one new requests follow. In another company: its copy.</summary>
    public static async Task<int> FlowIdAsync(
        DatabaseFixture database, string flowCode = ProcessFlowCodes.NewRequest, int? tenantId = null)
    {
        await using var scope = Scope(database, tenantId);
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        return await db.ProcessFlows.Where(f => f.Code == flowCode).Select(f => f.Id).SingleAsync();
    }

    /// <summary>A step of a flow (step codes repeat across flows); by default of the flow new requests follow.</summary>
    public static async Task<int> StepIdAsync(
        DatabaseFixture database, string stepCode, string flowCode = ProcessFlowCodes.NewRequest, int? tenantId = null)
    {
        await using var scope = Scope(database, tenantId);
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        return await db.ProcessSteps
            .Where(s => s.Code == stepCode && s.ProcessFlow.Code == flowCode)
            .Select(s => s.Id)
            .SingleAsync();
    }

    /// <summary>A user by e-mail; a user of another company is found only with its tenantId (the query filter).</summary>
    public static async Task<int> UserIdAsync(DatabaseFixture database, string email, int? tenantId = null)
    {
        await using var scope = Scope(database, tenantId);
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        return await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
    }

    private static AsyncServiceScope Scope(DatabaseFixture database, int? tenantId) =>
        tenantId is { } id ? database.CreateScope(id) : database.CreateScope();

    private static Task<int> FirstUserIdAsync(IApplicationDbContext db, Permission permission) =>
        db.Users.Where(u => u.IsActive && u.Permissions.Any(p => p.Permission == permission))
            .OrderBy(u => u.Id).Select(u => u.Id).FirstAsync();

    /// <summary>A seed project by its code (read-only use).</summary>
    public static async Task<int> SeedProjectIdAsync(DatabaseFixture database, string code)
    {
        await using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        return await db.Projects.Where(p => p.Code == code).Select(p => p.Id).SingleAsync();
    }
}
