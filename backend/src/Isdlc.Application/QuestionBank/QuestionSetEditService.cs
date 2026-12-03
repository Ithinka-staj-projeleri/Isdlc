using System.Text.Json;
using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.Common.Interfaces;
using Isdlc.Application.QuestionBank.Dtos;
using Isdlc.Application.Tenants;
using Isdlc.Domain.QuestionBank;
using Microsoft.EntityFrameworkCore;

namespace Isdlc.Application.QuestionBank;

/// <summary>
/// Editing the company's question sets (Faz 8 · B6-2 – B6-5): questions are added, edited, ordered and deactivated, never
/// deleted; shared option labels and band ranges change, their meanings do not. A set edited here is customized, so the
/// startup sync of the seed files leaves it alone. Concurrent edits: the last one saved wins.
/// </summary>
public class QuestionSetEditService(IApplicationDbContext db, ICurrentUserService currentUser) : IQuestionSetEditService
{
    // Bands are stored camelCase (the seed file's shape) and read case-insensitively, as ScoreBands does.
    private static readonly JsonSerializerOptions BandsJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task<QuestionSetEditDto> GetAsync(string setCode, CancellationToken cancellationToken)
    {
        RequireTenantAdmin();
        var set = await db.QuestionSets.AsNoTracking().SingleOrDefaultAsync(s => s.Code == setCode, cancellationToken)
            ?? throw new NotFoundException("Soru seti bulunamadı.");

        var answers = db.QuestionAnswers
            .Where(a => a.Question.QuestionSetId == set.Id && (a.OptionId != null || a.Text != null || a.Note != null));
        var byQuestion = await answers
            .GroupBy(a => a.QuestionId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);
        var byOption = await answers
            .Where(a => a.OptionId != null)
            .GroupBy(a => a.OptionId!.Value)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        var prefix = set.Code + "/";
        var options = await db.QuestionOptions
            .AsNoTracking()
            .Where(o => o.QuestionSetId == set.Id)
            .OrderBy(o => o.Order)
            .ToListAsync(cancellationToken);
        var questions = await db.Questions
            .AsNoTracking()
            .Where(q => q.QuestionSetId == set.Id)
            .OrderBy(q => q.Order)
            .ThenBy(q => q.No)
            .ToListAsync(cancellationToken);
        var optionsOf = options.Where(o => o.QuestionId != null).ToLookup(o => o.QuestionId!.Value);

        return new QuestionSetEditDto(
            new QuestionSetDto(set.Code, set.Name, set.SourceDocument, set.Version, set.AnswerMode),
            set.IsCustomized,
            options
                .Where(o => o.QuestionId == null)
                .Select(o => new SharedOptionEditDto(
                    o.Id, Code(o.Key, prefix), o.Label, o.Meaning, o.IsScored, o.RequiresNote, byOption.GetValueOrDefault(o.Id)))
                .ToList(),
            ReadBands(set.Bands),
            questions
                .Select(q => new QuestionEditDto(
                    q.Id, Code(q.Key, prefix), q.No, q.Order, q.Subcategory, q.Section, q.Group, q.Topic, q.Text, q.Requirement,
                    q.ExpectedInfo, q.RiskDescription, q.SuggestedAction, q.Reference, q.IsActive,
                    byQuestion.GetValueOrDefault(q.Id),
                    optionsOf[q.Id]
                        .Select(o => new QuestionOptionEditDto(o.Id, o.Label, o.Points, byOption.GetValueOrDefault(o.Id)))
                        .ToList()))
                .ToList());
    }

    public async Task<QuestionSetEditDto> UpdateSetAsync(
        string setCode, UpdateQuestionSetDto request, CancellationToken cancellationToken)
    {
        RequireTenantAdmin();
        var set = await LoadSetAsync(setCode, cancellationToken);

        if (request.SharedOptions is { } sharedOptions)
        {
            var shared = await db.QuestionOptions
                .Where(o => o.QuestionSetId == set.Id && o.QuestionId == null)
                .ToDictionaryAsync(o => o.Id, cancellationToken);
            foreach (var given in sharedOptions)
            {
                // [Required]: the API answers 400 before this runs.
                var option = shared.GetValueOrDefault(given.Id!.Value)
                    ?? throw QuestionSetEditRules.Field("sharedOptions", QuestionSetEditRules.UnknownSharedOptionMessage);
                option.Label = given.Label.Trim();
                option.RequiresNote = given.RequiresNote;
            }
        }

        if (request.Bands is { } bands)
        {
            var updated = QuestionSetEditRules.ApplyRanges(ReadBands(set.Bands), bands);
            set.Bands = updated.Count == 0 ? set.Bands : JsonSerializer.Serialize(updated, BandsJson);
        }

        return await SaveAsync(set, cancellationToken);
    }

    public async Task<QuestionSetEditDto> AddQuestionAsync(
        string setCode, SaveQuestionDto request, CancellationToken cancellationToken)
    {
        RequireTenantAdmin();
        var set = await LoadSetAsync(setCode, cancellationToken);
        Validate(set, request);

        var questions = db.Questions.Where(q => q.QuestionSetId == set.Id);
        var no = (await questions.MaxAsync(q => (int?)q.No, cancellationToken) ?? 0) + 1;

        var question = new Question
        {
            QuestionSetId = set.Id,
            Key = QuestionSetEditRules.CustomKey(set.Code, no),
            No = no,
            Order = (await questions.MaxAsync(q => (int?)q.Order, cancellationToken) ?? 0) + 1,
        };
        Apply(set, question, request);
        db.Questions.Add(question);
        SetOptions(set, question, request.Options ?? [], new Dictionary<int, QuestionOption>());

        return await SaveAsync(set, cancellationToken);
    }

    public async Task<QuestionSetEditDto> UpdateQuestionAsync(
        string setCode, int questionId, SaveQuestionDto request, CancellationToken cancellationToken)
    {
        RequireTenantAdmin();
        var set = await LoadSetAsync(setCode, cancellationToken);
        var question = await db.Questions
            .Include(q => q.Options)
            .SingleOrDefaultAsync(q => q.Id == questionId && q.QuestionSetId == set.Id, cancellationToken)
            ?? throw new NotFoundException("Soru bulunamadı.");
        Validate(set, request);
        Apply(set, question, request);

        if (set.AnswerMode == AnswerMode.QuestionOptions)
        {
            await ReplaceOptionsAsync(set, question, request.Options ?? [], cancellationToken);
        }

        return await SaveAsync(set, cancellationToken);
    }

    public async Task<QuestionSetEditDto> ReorderAsync(
        string setCode, ReorderQuestionsDto request, CancellationToken cancellationToken)
    {
        RequireTenantAdmin();
        var set = await LoadSetAsync(setCode, cancellationToken);
        var questions = await db.Questions.Where(q => q.QuestionSetId == set.Id).ToDictionaryAsync(q => q.Id, cancellationToken);

        if (!QuestionSetEditRules.IsCompleteOrder(questions.Keys, request.QuestionIds))
        {
            throw new BusinessRuleException(QuestionSetEditRules.OrderMessage);
        }

        for (var i = 0; i < request.QuestionIds.Count; i++)
        {
            questions[request.QuestionIds[i]].Order = i + 1;
        }

        return await SaveAsync(set, cancellationToken);
    }

    // ---- Helpers ----

    private void RequireTenantAdmin()
    {
        if (!currentUser.IsTenantAdmin || currentUser.TenantId is null)
        {
            throw new ForbiddenException(TenantSettingsService.TenantAdminRequired);
        }
    }

    /// <summary>The set, tracked; the query filter keeps it to the signed-in company. 404 for an unknown code.</summary>
    private async Task<QuestionSet> LoadSetAsync(string setCode, CancellationToken cancellationToken) =>
        await db.QuestionSets.SingleOrDefaultAsync(s => s.Code == setCode, cancellationToken)
        ?? throw new NotFoundException("Soru seti bulunamadı.");

    /// <summary>Edited: the startup sync of the seed files no longer follows it (B6-5). Then the fresh editing view.</summary>
    private async Task<QuestionSetEditDto> SaveAsync(QuestionSet set, CancellationToken cancellationToken)
    {
        set.IsCustomized = true;
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(set.Code, cancellationToken);
    }

    private static void Validate(QuestionSet set, SaveQuestionDto request)
    {
        var errors = QuestionSetEditRules.QuestionErrors(set.Code, set.AnswerMode, request);
        if (errors.Count > 0)
        {
            throw new FieldValidationException(errors);
        }
    }

    private static void Apply(QuestionSet set, Question question, SaveQuestionDto request)
    {
        question.Subcategory = request.Subcategory;
        question.Section = QuestionSetEditRules.Clean(request.Section);
        question.Group = QuestionSetEditRules.Clean(request.Group);
        question.Topic = QuestionSetEditRules.HasTopic(set.Code) ? QuestionSetEditRules.Clean(request.Topic) : null;
        question.Text = request.Text.Trim();
        question.Requirement = request.Requirement;
        question.ExpectedInfo = QuestionSetEditRules.Clean(request.ExpectedInfo);
        question.RiskDescription = QuestionSetEditRules.Clean(request.RiskDescription);
        question.SuggestedAction = QuestionSetEditRules.Clean(request.SuggestedAction);
        question.Reference = QuestionSetEditRules.Clean(request.Reference);
        question.IsActive = request.IsActive;
    }

    /// <summary>
    /// The question's options become the given list, in its order: listed ones are updated, new ones (no Id) added, the
    /// rest removed. An option with answers cannot be removed (409); the question can be deactivated instead.
    /// </summary>
    private async Task ReplaceOptionsAsync(
        QuestionSet set, Question question, List<QuestionOptionInputDto> given, CancellationToken cancellationToken)
    {
        var current = question.Options.ToDictionary(o => o.Id);
        if (given.Any(o => o.Id is { } id && !current.ContainsKey(id)))
        {
            throw QuestionSetEditRules.Field("options", QuestionSetEditRules.UnknownOptionMessage);
        }

        var keptIds = given.Where(o => o.Id is not null).Select(o => o.Id!.Value).ToHashSet();
        var removed = current.Values.Where(o => !keptIds.Contains(o.Id)).ToList();
        if (removed.Count > 0)
        {
            var removedIds = removed.Select(o => o.Id).ToList();
            if (await db.QuestionAnswers.AnyAsync(a => a.OptionId != null && removedIds.Contains(a.OptionId.Value), cancellationToken))
            {
                throw new ConflictException(QuestionSetEditRules.OptionInUseMessage);
            }

            // Reference data nobody answered with: nothing points at it, so it goes.
            foreach (var option in removed)
            {
                question.Options.Remove(option);
                db.QuestionOptions.Remove(option);
            }
        }

        SetOptions(set, question, given, current);
    }

    /// <summary>
    /// Labels, points and order from the list; an option without Id is added with a key after the highest the question's
    /// options ever had, so a removed option's key is never reused.
    /// </summary>
    private void SetOptions(
        QuestionSet set, Question question, List<QuestionOptionInputDto> given, IReadOnlyDictionary<int, QuestionOption> current)
    {
        var keys = current.Values.Select(o => o.Key).ToList();
        for (var i = 0; i < given.Count; i++)
        {
            var input = given[i];
            if (input.Id is not { } id || !current.TryGetValue(id, out var option))
            {
                var key = $"{question.Key}/{QuestionSetEditRules.NextOptionNumber(question.Key, keys)}";
                keys.Add(key);
                option = new QuestionOption { QuestionSetId = set.Id, Question = question, Key = key };
                question.Options.Add(option);
                db.QuestionOptions.Add(option);
            }

            option.Label = input.Label.Trim();
            option.Points = input.Points;
            option.Order = i + 1;
        }
    }

    private static IReadOnlyList<BandEditDto> ReadBands(string? json) =>
        string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<BandEditDto>>(json, BandsJson) ?? [];

    private static string Code(string key, string prefix) => key.StartsWith(prefix, StringComparison.Ordinal) ? key[prefix.Length..] : key;
}
