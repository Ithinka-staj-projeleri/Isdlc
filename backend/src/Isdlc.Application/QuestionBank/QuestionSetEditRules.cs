using Isdlc.Application.Assessment;
using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.QuestionBank.Dtos;
using Isdlc.Domain.QuestionBank;

namespace Isdlc.Application.QuestionBank;

/// <summary>
/// The rules of editing a question set (docs/question-bank-api.md → B6-2 – B6-4, B6-8). Pure: no database, every case
/// unit tested.
/// </summary>
public static class QuestionSetEditRules
{
    public const string RiskAnalysisSetCode = "risk-analysis";
    public const int MinOptions = 2;
    public const int MaxOptions = 20;

    public const string SectionMessage = "Bölüm 1 ya da 2 olmalıdır.";
    public const string OptionCountMessage = "En az 2, en çok 20 seçenek girilmelidir.";
    public const string SharedOptionsMessage = "Bu sette seçenekler ortaktır; soruya seçenek eklenmez.";
    public const string BandsMessage = "Aralıklar boşluksuz ve çakışmasız olmalıdır.";
    public const string BandsShapeMessage = "Eşiklerin bölümleri ve aralık sayıları değiştirilemez; yalnızca aralıklar değişir.";
    public const string UnknownSharedOptionMessage = "Seçenek bu sette yok.";
    public const string OrderMessage = "Sıra listesi setin bütün sorularını bir kez içermelidir.";
    public const string OptionInUseMessage =
        "Bu seçenek cevaplarda kullanılıyor; kaldırılamaz. Soruyu pasife alabilirsiniz.";
    public const string UnknownOptionMessage = "Seçenek bu soruda yok.";

    /// <summary>The key of a question added on screen: "level/custom/007". Seeded keys never change.</summary>
    public static string CustomKey(string setCode, int no) => $"{setCode}/custom/{no:000}";

    /// <summary>Topic belongs to risk analysis only; in the other sets it is not kept.</summary>
    public static bool HasTopic(string setCode) => setCode == RiskAnalysisSetCode;

    /// <summary>Field errors of a question for the set (400 with errors.section / errors.options); none when fine.</summary>
    public static Dictionary<string, string[]> QuestionErrors(string setCode, AnswerMode answerMode, SaveQuestionDto question)
    {
        var errors = new Dictionary<string, string[]>();

        if (setCode == LevelRules.SetCode
            && question.Section?.Trim() is not (LevelRules.DocumentLevelSection or LevelRules.ResearchSection))
        {
            errors["section"] = [SectionMessage];
        }

        var options = question.Options ?? [];
        if (answerMode == AnswerMode.QuestionOptions && options.Count is < MinOptions or > MaxOptions)
        {
            errors["options"] = [OptionCountMessage];
        }
        else if (answerMode == AnswerMode.SharedOptions && options.Count > 0)
        {
            errors["options"] = [SharedOptionsMessage];
        }

        return errors;
    }

    /// <summary>Ranges in order, each going up, every one starting right after the previous: no gap, no overlap.</summary>
    public static bool AreContiguous(IReadOnlyList<(int Min, int Max)> ranges)
    {
        for (var i = 0; i < ranges.Count; i++)
        {
            if (ranges[i].Min > ranges[i].Max || (i > 0 && ranges[i].Min != ranges[i - 1].Max + 1))
            {
                return false;
            }
        }

        return ranges.Count > 0;
    }

    /// <summary>
    /// The set's bands with the new ranges; only Min and Max change, results stay. Throws 400 (errors.bands) when the
    /// sections or range counts differ or a section's ranges leave a gap or overlap.
    /// </summary>
    public static IReadOnlyList<BandEditDto> ApplyRanges(IReadOnlyList<BandEditDto> current, IReadOnlyList<BandInputDto> input)
    {
        var sameShape = current.Count == input.Count
            && current.Zip(input).All(p => p.First.Section == p.Second.Section && p.First.Ranges.Count == p.Second.Ranges.Count);
        if (!sameShape)
        {
            throw Field("bands", BandsShapeMessage);
        }

        var bands = new List<BandEditDto>();
        foreach (var (band, given) in current.Zip(input))
        {
            var ranges = given.Ranges.Select(r => (Min: r.Min!.Value, Max: r.Max!.Value)).ToList();
            if (!AreContiguous(ranges))
            {
                throw Field("bands", BandsMessage);
            }

            bands.Add(band with
            {
                Ranges = band.Ranges.Zip(ranges).Select(p => p.First with { Min = p.Second.Min, Max = p.Second.Max }).ToList(),
            });
        }

        return bands;
    }

    /// <summary>The new order holds every question of the set exactly once.</summary>
    public static bool IsCompleteOrder(IReadOnlyCollection<int> questionIds, IReadOnlyList<int> order) =>
        order.Count == questionIds.Count && order.Distinct().Count() == order.Count && order.All(questionIds.Contains);

    /// <summary>
    /// The number of a new option of a question: after the highest one its keys ever had ("{question key}/{n}"), so a
    /// removed option's key is never reused.
    /// </summary>
    public static int NextOptionNumber(string questionKey, IEnumerable<string> optionKeys) =>
        optionKeys
            .Where(k => k.StartsWith(questionKey + "/", StringComparison.Ordinal))
            .Select(k => int.TryParse(k[(questionKey.Length + 1)..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

    /// <summary>Trimmed text, or null when empty.</summary>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static FieldValidationException Field(string key, string message) => new(new Dictionary<string, string[]> { [key] = [message] });
}
