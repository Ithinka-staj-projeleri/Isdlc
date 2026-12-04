using System.Text;
using Isdlc.Application.Agents;
using Isdlc.Application.Agents.Dtos;
using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.Tests.Common;
using Isdlc.Domain.Agents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Isdlc.Application.Tests.Agents;

/// <summary>
/// "Yapay zekâ ile oluştur" in the template editor, with the AI service replaced by FakeAgentClient (no model is called).
/// Expectations: docs/work-items.md → "Yapay zekâ: metinden şablon taslağı".
/// </summary>
[Collection("Database")]
public class TemplateDraftTests(DatabaseFixture database)
{
    private const string Process = "  Önce depo yerinde görülür, sonra maliyet onaylanır.  ";

    private async Task<AgentService> ServiceAsync(AsyncServiceScope scope, FakeAgentClient agent, string? email, bool isTenantAdmin)
    {
        var userId = email is null ? (int?)null : await TestProjects.UserIdAsync(database, email);
        return new AgentService(
            scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(), new TestUser(userId, isTenantAdmin: isTenantAdmin), agent);
    }

    private async Task<TemplateDraftDto> DraftAsync(FakeAgentClient agent, string? email = TestProjects.Manager, bool isTenantAdmin = true)
    {
        await using var scope = database.CreateScope();
        var service = await ServiceAsync(scope, agent, email, isTenantAdmin);
        return await service.DraftTemplateAsync(new DraftTemplateDto { SourceText = Process }, CancellationToken.None);
    }

    private async Task<DocumentTextDto> ReadAsync(string text, string fileName, bool isTenantAdmin = true)
    {
        await using var scope = database.CreateScope();
        var service = await ServiceAsync(scope, new FakeAgentClient(), TestProjects.Manager, isTenantAdmin);
        using var file = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return await service.ReadDocumentTextAsync(file, fileName, file.Length, CancellationToken.None);
    }

    private static TemplateAgentDraft Draft() => new(
        " Depo projesi ", null,
        [new("m1", "Keşif", null)],
        [new("w1", "m1", "Depoyu yerinde gör", null, "None", false), new("w2", "m1", "Maliyeti onayla", null, "High", true)],
        [new("w2", "w1"), new("w1", "w2")],
        ["Sorumlular metinde yok."], "gemini-test",
        new AgentUsage("gemini-test", 120, 80, null));

    [Fact]
    public async Task Draft_CompanyAdministrator_GetsEditorContentAndOnlyTheTrimmedTextIsSent()
    {
        var agent = new FakeAgentClient { TemplateDraft = Draft() };

        var draft = await DraftAsync(agent);

        Assert.Equal("Depo projesi", draft.Name);
        Assert.Equal(["Depoyu yerinde gör", "Maliyeti onayla"], draft.Content.WorkItems.Select(w => w.Title));
        // The second link would make a loop: dropped, and the person is told.
        Assert.Equal([("w2", "w1")], draft.Content.Links.Select(l => (l.WorkItemKey!, l.WaitsForKey!)));
        Assert.Equal(2, draft.Warnings.Count);
        Assert.Equal("gemini-test", draft.ModelName);
        Assert.Equal(Process.Trim(), agent.LastTemplateRequest!.SourceText);
    }

    [Fact]
    public async Task Draft_IsRecordedInTheCompanysAiUsage()
    {
        var managerId = await TestProjects.UserIdAsync(database, TestProjects.Manager);
        int Count(IApplicationDbContext db) =>
            db.AiUsages.AsNoTracking().Count(u => u.UserId == managerId && u.Assistant == AiAssistant.TemplateDraft);
        int before;
        await using (var scope = database.CreateScope())
        {
            before = Count(scope.ServiceProvider.GetRequiredService<IApplicationDbContext>());
        }

        await DraftAsync(new FakeAgentClient { TemplateDraft = Draft() });

        await using (var scope = database.CreateScope())
        {
            Assert.Equal(before + 1, Count(scope.ServiceProvider.GetRequiredService<IApplicationDbContext>()));
        }
    }

    [Theory]
    [InlineData(TestProjects.Analyst)]
    [InlineData(null)]
    public async Task Draft_NotACompanyAdministrator_IsForbiddenAndTheServiceIsNotCalled(string? email)
    {
        var agent = new FakeAgentClient();

        await Assert.ThrowsAsync<ForbiddenException>(() => DraftAsync(agent, email, isTenantAdmin: false));

        Assert.False(agent.WasCalled);
    }

    [Fact]
    public async Task Draft_ServiceNotConfigured_Is503()
    {
        await Assert.ThrowsAsync<ServiceUnavailableException>(() => DraftAsync(new FakeAgentClient { IsConfigured = false }));
    }

    [Fact]
    public async Task ReadDocumentText_Markdown_GivesItsText()
    {
        var result = await ReadAsync("# Akış\n1. Talep alınır", "akis.md");

        Assert.Equal(new DocumentTextDto("# Akış\n1. Talep alınır", false), result);
    }

    [Fact]
    public async Task ReadDocumentText_LongerThanTheLimit_IsCut()
    {
        var result = await ReadAsync(new string('a', TemplateDraftLimits.MaxSource + 10), "akis.txt");

        Assert.True(result.Truncated);
        Assert.Equal(TemplateDraftLimits.MaxSource, result.Text.Length);
    }

    [Fact]
    public async Task ReadDocumentText_NotACompanyAdministrator_IsForbidden()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => ReadAsync("metin", "akis.txt", isTenantAdmin: false));
    }

    [Fact]
    public async Task ReadDocumentText_NoFile_Is400()
    {
        await using var scope = database.CreateScope();
        var service = await ServiceAsync(scope, new FakeAgentClient(), TestProjects.Manager, isTenantAdmin: true);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => service.ReadDocumentTextAsync(null, null, 0, CancellationToken.None));
    }
}
