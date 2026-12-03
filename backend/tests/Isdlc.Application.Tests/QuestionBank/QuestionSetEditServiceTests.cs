using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.QuestionBank;
using Isdlc.Application.QuestionBank.Dtos;
using Isdlc.Application.Tests.Common;
using Isdlc.Application.Tests.Identity;
using Isdlc.Domain.Identity;
using Isdlc.Domain.Projects;
using Isdlc.Domain.Tenants;
using Isdlc.Infrastructure.Persistence;
using Isdlc.Infrastructure.QuestionBank;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Isdlc.Application.Tests.QuestionBank;

/// <summary>
/// Editing question sets on a real database (Faz 8 · B6). Each test opens its own company, so Ithinka's seed sets, which
/// other tests read, are never changed. Contract: docs/question-bank-api.md → B6-2 – B6-9.
/// </summary>
[Collection("Database")]
public class QuestionSetEditServiceTests(DatabaseFixture database)
{
    private const string Level = "level";
    private const string Risk = "risk-analysis";

    private sealed record Company(int TenantId, int AdminId);

    /// <summary>A company with the five empty sets (or, seeded, a copy of the seed files) and its administrator.</summary>
    private async Task<Company> NewCompanyAsync(bool seeded = false)
    {
        int tenantId;
        await using (var scope = database.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IsdlcDbContext>();
            var tenant = new Tenant
            {
                Code = $"soru-{Guid.NewGuid():N}"[..20], Name = "Soru A.Ş.", IsActive = true, CreatedAt = DateTime.UtcNow,
            };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync();
            tenantId = tenant.Id;
        }

        await using (var scope = database.CreateScope(tenantId))
        {
            if (seeded)
            {
                await scope.ServiceProvider.GetRequiredService<QuestionSetSeeder>().SeedAsync();
            }
            else
            {
                await scope.ServiceProvider.GetRequiredService<IQuestionSetDefaults>().AddMissingAsync(default);
                await scope.ServiceProvider.GetRequiredService<IsdlcDbContext>().SaveChangesAsync();
            }
        }

        var admin = await TestUsers.CreateAsync(
            database, password: null, tenantId: tenantId, isTenantAdmin: true,
            permissions: [Permission.Analysis, Permission.ProjectManagement]);
        return new Company(tenantId, admin.Id);
    }

    private async Task<T> EditAsync<T>(Company company, Func<IQuestionSetEditService, Task<T>> action, bool isTenantAdmin = true)
    {
        await using var scope = database.CreateScope(company.TenantId);
        var service = new QuestionSetEditService(
            scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(),
            new TestUser(company.AdminId, company.TenantId, isTenantAdmin: isTenantAdmin));
        return await action(service);
    }

    private async Task<T> FormsAsync<T>(Company company, Func<IQuestionnaireService, Task<T>> action)
    {
        await using var scope = database.CreateScope(company.TenantId);
        var service = new QuestionnaireService(
            scope.ServiceProvider.GetRequiredService<IApplicationDbContext>(), new TestUser(company.AdminId, company.TenantId));
        return await action(service);
    }

    private static SaveQuestionDto LevelQuestion(string text = "Kapsam belli mi?", string section = "1", params int[] points) => new()
    {
        Text = text,
        Section = section,
        Options = (points.Length == 0 ? [0, 5, 10] : points)
            .Select(p => new QuestionOptionInputDto { Label = $"{p} puan", Points = p })
            .ToList(),
    };

    private static SaveQuestionDto Edited(QuestionEditDto question, IEnumerable<QuestionOptionInputDto>? options = null, bool? isActive = null) => new()
    {
        Text = question.Text,
        Section = question.Section,
        Subcategory = question.Subcategory,
        IsActive = isActive ?? question.IsActive,
        Options = (options ?? question.Options.Select(o => new QuestionOptionInputDto { Id = o.Id, Label = o.Label, Points = o.Points }))
            .ToList(),
    };

    // ---- Who ----

    [Fact]
    public async Task Edit_NotTenantAdmin_IsForbidden()
    {
        var company = await NewCompanyAsync();

        var error = await Assert.ThrowsAsync<ForbiddenException>(() =>
            EditAsync(company, s => s.GetAsync(Level, default), isTenantAdmin: false));
        Assert.Equal("Bu işlem için şirket yöneticisi olmalısınız.", error.Message);
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            EditAsync(company, s => s.AddQuestionAsync(Level, LevelQuestion(), default), isTenantAdmin: false));
    }

    [Fact]
    public async Task Edit_UnknownSet_IsNotFound()
    {
        var company = await NewCompanyAsync();

        var error = await Assert.ThrowsAsync<NotFoundException>(() => EditAsync(company, s => s.GetAsync("no-such-set", default)));
        Assert.Equal("Soru seti bulunamadı.", error.Message);
    }

    // ---- The view ----

    [Fact]
    public async Task Get_NewCompany_EmptySetWithSharedOptionsAndBands()
    {
        var company = await NewCompanyAsync();

        var risk = await EditAsync(company, s => s.GetAsync(Risk, default));

        Assert.Empty(risk.Questions);
        Assert.False(risk.IsCustomized);
        Assert.Equal(["risk-present", "uncertain", "no-risk", "not-applicable"], risk.SharedOptions.Select(o => o.Code));
        Assert.Equal(5, Assert.Single(risk.Bands).Ranges.Count);
    }

    // ---- Questions ----

    [Fact]
    public async Task AddQuestion_TakesTheNextNumberACustomKeyAndItsOptions()
    {
        var company = await NewCompanyAsync();

        await EditAsync(company, s => s.AddQuestionAsync(Level, LevelQuestion("Birinci?"), default));
        var view = await EditAsync(company, s => s.AddQuestionAsync(Level, LevelQuestion("İkinci?", "2", 1, 2, 3, 4), default));

        Assert.True(view.IsCustomized);
        Assert.Equal(
            [("custom/001", 1, 1, "Birinci?", 3), ("custom/002", 2, 2, "İkinci?", 4)],
            view.Questions.Select(q => (q.Code, q.No, q.Order, q.Text, q.Options.Count)));
        Assert.Equal([1, 2, 3, 4], view.Questions[1].Options.Select(o => o.Points!.Value));
    }

    [Fact]
    public async Task AddQuestion_IsListedOnTheCompanysForms()
    {
        var company = await NewCompanyAsync();
        await EditAsync(company, s => s.AddQuestionAsync(Risk, new SaveQuestionDto { Text = "Bütçe belli mi?", Topic = "Bütçe" }, default));
        await EditAsync(company, s => s.AddQuestionAsync(Risk, new SaveQuestionDto
        {
            Text = "Yalnızca dış talepte?", Subcategory = RequestSource.External,
        }, default));
        var projectId = await TestProjects.CreateAsync(database, tenantId: company.TenantId);

        var form = await FormsAsync(company, s => s.GetAsync(projectId, Risk, default));

        var question = Assert.Single(form.Questions).Question;
        Assert.Equal(("Bütçe belli mi?", "Bütçe"), (question.Text, question.Topic));
        Assert.Equal(4, question.Options.Count); // the set's shared options
    }

    [Fact]
    public async Task AddQuestion_LevelWithoutSection_IsAFieldError()
    {
        var company = await NewCompanyAsync();

        var error = await Assert.ThrowsAsync<FieldValidationException>(() =>
            EditAsync(company, s => s.AddQuestionAsync(Level, LevelQuestion(section: "3"), default)));
        Assert.Equal(["Bölüm 1 ya da 2 olmalıdır."], error.Errors["section"]);
    }

    [Fact]
    public async Task AddQuestion_OptionsInASharedSet_AreAFieldError()
    {
        var company = await NewCompanyAsync();

        var error = await Assert.ThrowsAsync<FieldValidationException>(() =>
            EditAsync(company, s => s.AddQuestionAsync(Risk, LevelQuestion(), default)));
        Assert.Equal(["Bu sette seçenekler ortaktır; soruya seçenek eklenmez."], error.Errors["options"]);
    }

    [Fact]
    public async Task AddQuestion_TopicOutsideRiskAnalysis_IsNotKept()
    {
        var company = await NewCompanyAsync();

        var view = await EditAsync(company, s => s.AddQuestionAsync(
            "request-analysis", new SaveQuestionDto { Text = "Hedef ne?", Topic = "Konu" }, default));

        Assert.Null(Assert.Single(view.Questions).Topic);
    }

    [Fact]
    public async Task UpdateQuestion_Deactivated_IsNoLongerListed_ButKept()
    {
        var company = await NewCompanyAsync();
        var question = (await EditAsync(company, s => s.AddQuestionAsync(Level, LevelQuestion(), default))).Questions[0];

        var view = await EditAsync(company, s => s.UpdateQuestionAsync(Level, question.Id, Edited(question, isActive: false), default));
        var projectId = await TestProjects.CreateAsync(database, tenantId: company.TenantId);
        var form = await FormsAsync(company, s => s.GetAsync(projectId, Level, default));

        Assert.False(Assert.Single(view.Questions).IsActive);
        Assert.Empty(form.Questions);
    }

    [Fact]
    public async Task UpdateQuestion_Options_UpdatedAddedRemovedAndOrdered()
    {
        var company = await NewCompanyAsync();
        var question = (await EditAsync(company, s => s.AddQuestionAsync(Level, LevelQuestion(points: [0, 5, 10]), default))).Questions[0];
        var (zero, five) = (question.Options[0], question.Options[1]);

        var view = await EditAsync(company, s => s.UpdateQuestionAsync(Level, question.Id, Edited(question,
        [
            new QuestionOptionInputDto { Id = five.Id, Label = "Orta", Points = 6 },
            new QuestionOptionInputDto { Label = "Yeni", Points = 20 },
            new QuestionOptionInputDto { Id = zero.Id, Label = "Yok", Points = 0 },
        ]), default));

        var options = Assert.Single(view.Questions).Options;
        Assert.Equal([("Orta", 6), ("Yeni", 20), ("Yok", 0)], options.Select(o => (o.Label, o.Points!.Value)));
        Assert.Equal(five.Id, options[0].Id);
        Assert.Equal(zero.Id, options[2].Id);
    }

    [Fact]
    public async Task UpdateQuestion_RemovingAnAnsweredOption_IsAConflict()
    {
        var company = await NewCompanyAsync();
        var question = (await EditAsync(company, s => s.AddQuestionAsync(Level, LevelQuestion(points: [0, 5, 10]), default))).Questions[0];
        var projectId = await TestProjects.CreateAsync(database, tenantId: company.TenantId);
        await FormsAsync(company, s => s.SaveAnswerAsync(
            projectId, Level, question.Id, new SaveAnswerDto { OptionId = question.Options[1].Id }, default));

        var view = await EditAsync(company, s => s.GetAsync(Level, default));
        Assert.Equal(1, view.Questions[0].AnswerCount);
        Assert.Equal([0, 1, 0], view.Questions[0].Options.Select(o => o.AnswerCount));

        var error = await Assert.ThrowsAsync<ConflictException>(() => EditAsync(company, s => s.UpdateQuestionAsync(
            Level, question.Id, Edited(question, question.Options.Where((_, i) => i != 1)
                .Select(o => new QuestionOptionInputDto { Id = o.Id, Label = o.Label, Points = o.Points })), default)));
        Assert.Equal("Bu seçenek cevaplarda kullanılıyor; kaldırılamaz. Soruyu pasife alabilirsiniz.", error.Message);

        // An option nobody chose goes; a new point value changes the result, which is never stored.
        view = await EditAsync(company, s => s.UpdateQuestionAsync(Level, question.Id, Edited(question,
        [
            new QuestionOptionInputDto { Id = question.Options[1].Id, Label = "Beş", Points = 50 },
            new QuestionOptionInputDto { Id = question.Options[2].Id, Label = "On", Points = 10 },
        ]), default));
        Assert.Equal(2, view.Questions[0].Options.Count);
    }

    [Fact]
    public async Task UpdateQuestion_QuestionOfAnotherSet_IsNotFound()
    {
        var company = await NewCompanyAsync();
        var question = (await EditAsync(company, s => s.AddQuestionAsync(Level, LevelQuestion(), default))).Questions[0];

        var error = await Assert.ThrowsAsync<NotFoundException>(() =>
            EditAsync(company, s => s.UpdateQuestionAsync("customer-fit", question.Id, Edited(question), default)));
        Assert.Equal("Soru bulunamadı.", error.Message);
    }

    [Fact]
    public async Task UpdateQuestion_AnotherCompanysQuestion_IsNotFound()
    {
        var owner = await NewCompanyAsync();
        var other = await NewCompanyAsync();
        var question = (await EditAsync(owner, s => s.AddQuestionAsync(Level, LevelQuestion(), default))).Questions[0];

        await Assert.ThrowsAsync<NotFoundException>(() =>
            EditAsync(other, s => s.UpdateQuestionAsync(Level, question.Id, Edited(question), default)));
        Assert.Empty((await EditAsync(other, s => s.GetAsync(Level, default))).Questions);
    }

    // ---- Order ----

    [Fact]
    public async Task Reorder_EveryQuestion_TakesTheNewOrder_NumbersStay()
    {
        var company = await NewCompanyAsync();
        await EditAsync(company, s => s.AddQuestionAsync(Risk, new SaveQuestionDto { Text = "A?" }, default));
        await EditAsync(company, s => s.AddQuestionAsync(Risk, new SaveQuestionDto { Text = "B?" }, default));
        var ids = (await EditAsync(company, s => s.AddQuestionAsync(Risk, new SaveQuestionDto { Text = "C?" }, default)))
            .Questions.Select(q => q.Id).ToList();

        var view = await EditAsync(company, s => s.ReorderAsync(
            Risk, new ReorderQuestionsDto { QuestionIds = [ids[2], ids[0], ids[1]] }, default));

        Assert.Equal([("C?", 3), ("A?", 1), ("B?", 2)], view.Questions.Select(q => (q.Text, q.No)));
    }

    [Fact]
    public async Task Reorder_MissingAQuestion_IsRefused()
    {
        var company = await NewCompanyAsync();
        await EditAsync(company, s => s.AddQuestionAsync(Risk, new SaveQuestionDto { Text = "A?" }, default));
        var ids = (await EditAsync(company, s => s.AddQuestionAsync(Risk, new SaveQuestionDto { Text = "B?" }, default)))
            .Questions.Select(q => q.Id).ToList();

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            EditAsync(company, s => s.ReorderAsync(Risk, new ReorderQuestionsDto { QuestionIds = [ids[0]] }, default)));
        Assert.Equal("Sıra listesi setin bütün sorularını bir kez içermelidir.", error.Message);
    }

    // ---- Shared options and bands ----

    [Fact]
    public async Task UpdateSet_SharedOptionLabelsAndBands_MeaningsAndResultsStay()
    {
        var company = await NewCompanyAsync();
        var before = await EditAsync(company, s => s.GetAsync(Risk, default));
        var option = before.SharedOptions[0];

        var view = await EditAsync(company, s => s.UpdateSetAsync(Risk, new UpdateQuestionSetDto
        {
            SharedOptions = [new SharedOptionInputDto { Id = option.Id, Label = "Risk mevcut", RequiresNote = true }],
            Bands =
            [
                new BandInputDto
                {
                    Ranges = [new() { Min = 1, Max = 2 }, new() { Min = 3, Max = 3 }, new() { Min = 4, Max = 5 },
                        new() { Min = 6, Max = 8 }, new() { Min = 9, Max = 9 }],
                },
            ],
        }, default));

        var changed = view.SharedOptions[0];
        Assert.Equal(("Risk mevcut", true, option.Meaning, option.IsScored), (changed.Label, changed.RequiresNote, changed.Meaning, changed.IsScored));
        var ranges = Assert.Single(view.Bands).Ranges;
        Assert.Equal([(1, 2), (3, 3), (4, 5), (6, 8), (9, 9)], ranges.Select(r => (r.Min, r.Max)));
        Assert.Equal(before.Bands[0].Ranges.Select(r => (r.Result, r.Priority)), ranges.Select(r => (r.Result, r.Priority)));
    }

    [Fact]
    public async Task UpdateSet_BandsWithAGap_IsAFieldError_AndNothingChanges()
    {
        var company = await NewCompanyAsync();

        var error = await Assert.ThrowsAsync<FieldValidationException>(() => EditAsync(company, s => s.UpdateSetAsync(
            "customer-fit", new UpdateQuestionSetDto
            {
                Bands = [new BandInputDto { Ranges = [new() { Min = 0, Max = 49 }, new() { Min = 51, Max = 69 },
                    new() { Min = 70, Max = 84 }, new() { Min = 85, Max = 100 }] }],
            }, default)));

        Assert.Equal(["Aralıklar boşluksuz ve çakışmasız olmalıdır."], error.Errors["bands"]);
        Assert.False((await EditAsync(company, s => s.GetAsync("customer-fit", default))).IsCustomized);
    }

    [Fact]
    public async Task UpdateSet_OptionOfAnotherSet_IsAFieldError()
    {
        var company = await NewCompanyAsync();
        var other = (await EditAsync(company, s => s.GetAsync("request-analysis", default))).SharedOptions[0];

        var error = await Assert.ThrowsAsync<FieldValidationException>(() => EditAsync(company, s => s.UpdateSetAsync(
            Risk, new UpdateQuestionSetDto { SharedOptions = [new SharedOptionInputDto { Id = other.Id, Label = "x" }] }, default)));
        Assert.Equal(["Seçenek bu sette yok."], error.Errors["sharedOptions"]);
    }

    // ---- Seed copies (Ithinka) ----

    [Fact]
    public async Task Edit_SeededSet_IsCustomized_AndTheStartupSyncLeavesIt()
    {
        var company = await NewCompanyAsync(seeded: true);
        var question = (await EditAsync(company, s => s.GetAsync(Risk, default))).Questions[0];

        await EditAsync(company, s => s.UpdateQuestionAsync(Risk, question.Id, new SaveQuestionDto { Text = "Değişti?" }, default));
        await using (var scope = database.CreateScope(company.TenantId))
        {
            await scope.ServiceProvider.GetRequiredService<QuestionSetSeeder>().SeedAsync();
        }

        var view = await EditAsync(company, s => s.GetAsync(Risk, default));
        Assert.True(view.IsCustomized);
        Assert.Equal("Değişti?", view.Questions.Single(q => q.Id == question.Id).Text);
        // The seeded key does not change.
        Assert.Equal(question.Code, view.Questions.Single(q => q.Id == question.Id).Code);
    }
}
