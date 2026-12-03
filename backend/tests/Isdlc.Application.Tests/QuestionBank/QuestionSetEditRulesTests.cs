using Isdlc.Application.Common.Exceptions;
using Isdlc.Application.QuestionBank;
using Isdlc.Application.QuestionBank.Dtos;
using Isdlc.Domain.QuestionBank;

namespace Isdlc.Application.Tests.QuestionBank;

/// <summary>The pure rules of editing a question set (docs/question-bank-api.md → B6-2 – B6-4, B6-8).</summary>
public class QuestionSetEditRulesTests
{
    private static List<QuestionOptionInputDto> Options(int count) =>
        Enumerable.Range(1, count).Select(i => new QuestionOptionInputDto { Label = $"S{i}", Points = i }).ToList();

    private static SaveQuestionDto Question(string? section = null, int options = 0) =>
        new() { Text = "Soru?", Section = section, Options = options == 0 ? null : Options(options) };

    // ---- Questions ----

    [Theory]
    [InlineData("1", true)]
    [InlineData(" 2 ", true)]
    [InlineData("3", false)]
    [InlineData(null, false)]
    public void QuestionErrors_LevelSection_MustBe1Or2(string? section, bool valid)
    {
        var errors = QuestionSetEditRules.QuestionErrors("level", AnswerMode.QuestionOptions, Question(section, options: 3));

        Assert.Equal(valid, !errors.ContainsKey("section"));
        if (!valid)
        {
            Assert.Equal([QuestionSetEditRules.SectionMessage], errors["section"]);
        }
    }

    [Fact]
    public void QuestionErrors_SectionOfAnotherSet_IsFree() =>
        Assert.Empty(QuestionSetEditRules.QuestionErrors("customer-fit", AnswerMode.QuestionOptions, Question("Genel", options: 2)));

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(11, true)] // the customer fit survey's questions have 11 (0–10 points)
    [InlineData(20, true)]
    [InlineData(21, false)]
    public void QuestionErrors_OwnOptions_TwoToTwenty(int count, bool valid)
    {
        var errors = QuestionSetEditRules.QuestionErrors("customer-fit", AnswerMode.QuestionOptions, Question(options: count));

        Assert.Equal(valid, !errors.ContainsKey("options"));
        if (!valid)
        {
            Assert.Equal([QuestionSetEditRules.OptionCountMessage], errors["options"]);
        }
    }

    [Fact]
    public void QuestionErrors_OptionsInASharedSet_AreRefused()
    {
        var errors = QuestionSetEditRules.QuestionErrors("risk-analysis", AnswerMode.SharedOptions, Question(options: 2));

        Assert.Equal([QuestionSetEditRules.SharedOptionsMessage], errors["options"]);
        Assert.Empty(QuestionSetEditRules.QuestionErrors("risk-analysis", AnswerMode.SharedOptions, Question()));
    }

    [Fact]
    public void CustomKey_IsSetCustomAndNumber() =>
        Assert.Equal("level/custom/007", QuestionSetEditRules.CustomKey("level", 7));

    [Theory]
    [InlineData("risk-analysis", true)]
    [InlineData("request-analysis", false)]
    public void HasTopic_OnlyRiskAnalysis(string set, bool hasTopic) =>
        Assert.Equal(hasTopic, QuestionSetEditRules.HasTopic(set));

    [Fact]
    public void NextOptionNumber_AfterTheHighestEver_IgnoringOtherQuestions()
    {
        Assert.Equal(1, QuestionSetEditRules.NextOptionNumber("level/custom/001", []));
        Assert.Equal(6, QuestionSetEditRules.NextOptionNumber(
            "level/custom/001", ["level/custom/001/2", "level/custom/001/5", "level/custom/0011/9", "level/custom/002/8"]));
    }

    // ---- Bands ----

    [Theory]
    [InlineData(new[] { 1, 20, 21, 40 }, true)]
    [InlineData(new[] { 5, 5 }, true)]
    [InlineData(new[] { 1, 20, 22, 40 }, false)] // gap
    [InlineData(new[] { 1, 20, 20, 40 }, false)] // overlap
    [InlineData(new[] { 10, 1 }, false)]         // goes down
    [InlineData(new int[0], false)]
    public void AreContiguous_NoGapNoOverlap(int[] bounds, bool contiguous)
    {
        var ranges = bounds.Chunk(2).Select(p => (p[0], p[1])).ToList();

        Assert.Equal(contiguous, QuestionSetEditRules.AreContiguous(ranges));
    }

    private static readonly IReadOnlyList<BandEditDto> RiskBands =
    [
        new(null, "Risk derecesi", [new(1, 2, "Hafif", "C"), new(3, 9, "Yüksek", "A")]),
    ];

    private static BandInputDto Band(string? section, params int[] bounds) => new()
    {
        Section = section,
        Ranges = bounds.Chunk(2).Select(p => new BandRangeInputDto { Min = p[0], Max = p[1] }).ToList(),
    };

    [Fact]
    public void ApplyRanges_ChangesOnlyMinAndMax()
    {
        var bands = QuestionSetEditRules.ApplyRanges(RiskBands, [Band(null, 1, 4, 5, 9)]);

        Assert.Equal([new(1, 4, "Hafif", "C"), new(5, 9, "Yüksek", "A")], bands[0].Ranges);
        Assert.Equal("Risk derecesi", bands[0].Title);
    }

    [Fact]
    public void ApplyRanges_Gap_IsAFieldError()
    {
        var error = Assert.Throws<FieldValidationException>(() => QuestionSetEditRules.ApplyRanges(RiskBands, [Band(null, 1, 4, 6, 9)]));

        Assert.Equal([QuestionSetEditRules.BandsMessage], error.Errors["bands"]);
    }

    [Fact]
    public void ApplyRanges_OtherSectionOrRangeCount_IsAFieldError()
    {
        Assert.Throws<FieldValidationException>(() => QuestionSetEditRules.ApplyRanges(RiskBands, [Band("1", 1, 4, 5, 9)]));
        Assert.Throws<FieldValidationException>(() => QuestionSetEditRules.ApplyRanges(RiskBands, [Band(null, 1, 9)]));
        Assert.Throws<FieldValidationException>(() => QuestionSetEditRules.ApplyRanges(RiskBands, []));
    }

    // ---- Order ----

    [Fact]
    public void IsCompleteOrder_EveryQuestionOnce()
    {
        int[] questions = [1, 2, 3];

        Assert.True(QuestionSetEditRules.IsCompleteOrder(questions, [3, 1, 2]));
        Assert.False(QuestionSetEditRules.IsCompleteOrder(questions, [3, 1]));        // missing
        Assert.False(QuestionSetEditRules.IsCompleteOrder(questions, [3, 1, 1]));     // twice
        Assert.False(QuestionSetEditRules.IsCompleteOrder(questions, [3, 1, 2, 4]));  // not in the set
    }
}
