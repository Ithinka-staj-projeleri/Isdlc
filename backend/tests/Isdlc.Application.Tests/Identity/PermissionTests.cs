using Isdlc.Application.Common;
using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Identity;
using Isdlc.Application.Identity.Dtos;
using Isdlc.Application.Projects;
using Isdlc.Application.Projects.Dtos;
using Isdlc.Application.Tenants;
using Isdlc.Application.Tests.Common;
using Isdlc.Domain.Identity;
using Isdlc.Domain.Projects;
using Isdlc.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Isdlc.Application.Tests.Identity;

/// <summary>
/// Faz 7 · A2: permissions in place of titles. The messages and lists are pure; the rest runs on a real database with users
/// made by these tests, so seed users are never changed. Contract: docs/work-items.md → Kim ne yapabilir (Faz 8 · B9).
/// </summary>
[Collection("Database")]
public class PermissionTests(DatabaseFixture database)
{
    // ---- Messages (karar 2b) ----

    [Fact]
    public void Messages_NameThePermissionAndTheAdministrators()
    {
        string[] admins = ["Deniz Aydın", "Mert Kaya"];

        const string ask = "Şirket yöneticinizden isteyin: Deniz Aydın, Mert Kaya.";

        // The names settled for Faz 8 (docs/work-items.md → Açık konular 3): Analiz, Proje Yönetimi, Onay.
        Assert.Equal($"Talep açmak için «Analiz» yetkisi gerekir. {ask}", PermissionMessages.ForNewRequest(admins));
        Assert.Equal($"Bu görevi tamamlamak için «Onay» yetkisi gerekir. {ask}", PermissionMessages.ForCompletingWorkItem(admins));
        Assert.Equal($"«Onay gerekir» işaretini değiştirmek için «Onay» yetkisi gerekir. {ask}", PermissionMessages.ForApprovalFlag(admins));
        Assert.Equal(
            $"Görevler arasında bekleme bağlantısı kurmak ya da kaldırmak için «Proje Yönetimi» yetkisi gerekir. {ask}",
            PermissionMessages.ForWorkItemLinks(admins));
        Assert.Equal($"Aşama eklemek ve düzenlemek için «Proje Yönetimi» yetkisi gerekir. {ask}", PermissionMessages.ForMilestones(admins));
    }

    [Fact]
    public void Messages_CompanyWithoutAdministrators_EndsTheSentence()
    {
        Assert.Equal("Talep açmak için «Analiz» yetkisi gerekir. Şirket yöneticinizden isteyin.",
            PermissionMessages.ForNewRequest([]));
    }

    [Theory]
    [InlineData(Permission.Analysis, "Seçilen kişinin «Analiz» yetkisi yok.")]
    [InlineData(Permission.ProjectManagement, "Seçilen kişinin «Proje Yönetimi» yetkisi yok.")]
    public void Messages_SelectedUserLacks(Permission permission, string expected)
    {
        Assert.Equal(expected, PermissionMessages.SelectedUserLacks(permission));
    }

    // ---- The list and the ready-made sets ----

    [Fact]
    public void Catalog_HasTheThreePermissionsWithTheirNames_AndTheUsualJobs()
    {
        var catalog = PermissionCatalogDto.Build();

        Assert.Equal(
            [
                (Permission.Analysis, "Analiz"),
                (Permission.ProjectManagement, "Proje Yönetimi"),
                (Permission.Approval, "Onay"),
            ],
            catalog.Permissions.Select(p => (p.Value, p.Name)));
        Assert.Equal(
            [
                ("İş Analisti", "Analysis"),
                ("Proje Yöneticisi", "ProjectManagement"),
                ("Yazılım Departman Yöneticisi", "Approval"),
                ("Ekip üyesi", ""), // developers, testers, sales: work items need no permission
            ],
            catalog.Presets.Select(p => (p.Name, string.Join(",", p.Permissions))));
    }

    // ---- What the seed and the migration left ----

    [Theory]
    [InlineData(TestProjects.Analyst, Permission.Analysis)]
    [InlineData(TestProjects.Manager, Permission.Approval)]
    [InlineData(TestProjects.ProjectManager, Permission.ProjectManagement)]
    [InlineData(TestProjects.Developer, null)]
    [InlineData(TestProjects.Sales, null)]
    [InlineData("burak.sahin@isdlc.local", null)]
    public async Task Seed_EveryUserHasThePermissionOfTheirJob_TeamMembersNone(string email, Permission? expected)
    {
        await using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var permissions = await db.UserPermissions.AsNoTracking()
            .Where(p => p.User.Email == email)
            .Select(p => p.Permission)
            .ToListAsync();

        Assert.Equal(expected is { } one ? [one] : [], permissions);
    }

    // ---- Acting with a permission (Faz 8: closing a project needs Project Management, karar 17b) ----

    [Fact]
    public async Task Close_WithoutThePermission_Is403NamingTheAdministrators()
    {
        var projectId = await TestProjects.CreateAsync(database);
        var tester = await TestUsers.CreateAsync(database, password: null, permission: Permission.Approval);

        var error = await Assert.ThrowsAsync<ForbiddenException>(() => CloseAsync(tester.Id, projectId));

        Assert.StartsWith(
            $"Projeyi «Devam Ediyor» durumundan «Tamamlandı» durumuna almak için «{Permission.ProjectManagement.ToDisplayName()}» " +
            "yetkisi gerekir. Şirket yöneticinizden isteyin: ", error.Message);
        Assert.Contains("Mert Kaya", error.Message);
    }

    [Fact]
    public async Task Close_PermissionGivenByTheAdministrator_CountsFromTheNextRequest()
    {
        // Permissions are not in the token: the administrator's change counts without signing in again.
        var projectId = await TestProjects.CreateAsync(database);
        var user = await TestUsers.CreateAsync(database, password: null, permission: null);
        var admin = await TestUsers.CreateAsync(database, password: null, permission: null, isTenantAdmin: true);
        await Assert.ThrowsAsync<ForbiddenException>(() => CloseAsync(user.Id, projectId));

        await using (var scope = database.CreateScope())
        {
            var service = new UserAdminService(
                scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(),
                new TestUser(admin.Id, Tenant.IthinkaId, isTenantAdmin: true),
                scope.ServiceProvider.GetRequiredService<IPasswordHasher>(),
                new NoAccountStatusCache(),
                TimeProvider.System);
            await service.UpdateAsync(user.Id, new UpdateUserDto
            {
                FullName = user.FullName, Permissions = [Permission.ProjectManagement], IsActive = true,
            }, default);
        }

        var result = await CloseAsync(user.Id, projectId);

        Assert.Equal(ProjectStatus.Closed, result.Status);
    }

    // ---- The signed-in user and the company ----

    [Fact]
    public async Task GetMe_ReturnsThePermissionsAsTheyAreNow()
    {
        var user = await TestUsers.CreateAsync(
            database, password: null, permissions: [Permission.Approval, Permission.Analysis], isTenantAdmin: true);

        await using var scope = database.CreateScope();
        var me = await new AuthService(
                scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(),
                scope.ServiceProvider.GetRequiredService<IPasswordHasher>(),
                new UnusedTokenService())
            .GetMeAsync(user.Id);

        Assert.Equal((user.Id, true, false, Tenant.IthinkaId), (me.Id, me.IsTenantAdmin, me.IsPlatformAdmin, me.Tenant?.Id));
        Assert.Equal([Permission.Analysis, Permission.Approval], me.Permissions);
    }

    [Fact]
    public async Task GetMe_PlatformAdmin_HasNoCompanyAndNoPermissions()
    {
        var admin = await TestUsers.CreateAsync(database, password: null, isPlatformAdmin: true);

        await using var scope = database.CreateScope();
        var me = await new AuthService(
                scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(),
                scope.ServiceProvider.GetRequiredService<IPasswordHasher>(),
                new UnusedTokenService())
            .GetMeAsync(admin.Id);

        Assert.True(me.IsPlatformAdmin);
        Assert.Null(me.Tenant);
        Assert.Empty(me.Permissions);
    }

    [Fact]
    public async Task CurrentTenant_ListsTheActiveAdministrators()
    {
        var inactive = await TestUsers.CreateAsync(
            database, password: null, isTenantAdmin: true, isActive: false, fullName: "Pasif Yönetici");

        await using var scope = database.CreateScope();
        var current = await scope.ServiceProvider.GetRequiredService<ITenantService>().GetCurrentAsync(default);

        Assert.Contains("Mert Kaya", current.Admins);
        Assert.DoesNotContain(inactive.FullName, current.Admins);
    }

    private async Task<ProjectDto> CloseAsync(int userId, int projectId)
    {
        await using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var user = new TestUser(userId);
        var service = new ProjectStatusService(
            db, user, new RecordingNotificationService(), new ProjectService(db, user, new RecordingNotificationService()));
        return await service.ChangeStatusAsync(projectId, new ChangeProjectStatusDto { Status = ProjectStatus.Closed }, default);
    }

    private sealed class NoAccountStatusCache : IAccountStatusCache
    {
        public void Forget(int userId, int? tenantId) { }
    }

    private sealed class UnusedTokenService : ITokenService
    {
        public TokenResult Create(User user) => throw new InvalidOperationException("GetMe makes no token.");
    }
}
