using System.Linq.Expressions;
using Isdlc.Application.Process.Dtos;
using Isdlc.Domain.Process;

namespace Isdlc.Application.Process;

/// <summary>
/// Entity → DTO conversions written as expressions, so EF Core turns them into SQL
/// and only the needed columns are read.
/// </summary>
public static class ProcessMappings
{
    public static readonly Expression<Func<ProcessStep, ProcessStepDto>> ToStepDto = step => new ProcessStepDto(
        step.Id,
        step.Code,
        step.Order,
        step.Text,
        step.IsDecision,
        step.NoBranchText,
        step.ResponsiblePermission,
        step.ApproverPermission,
        step.NoOutcome,
        step.NoJumps
            .OrderBy(jump => jump.TargetStep.Order)
            .Select(jump => new ProcessStepJumpDto(jump.TargetStepId, jump.TargetStep.Code, jump.Label))
            .ToList(),
        step.Conditions,
        step.Prerequisites,
        step.IsActive);

    /// <summary>The step's rule labels with the company's field names ("Bölge = Ege", not "bolge = Ege").</summary>
    public static ProcessStepDto WithFieldNames(this ProcessStepDto step, IReadOnlyDictionary<string, string> fieldNames) =>
        step with { ConditionLabels = StepConditions.Describe(step.Conditions, fieldNames) };

    public static ProcessFlowDto WithFieldNames(this ProcessFlowDto flow, IReadOnlyDictionary<string, string> fieldNames) =>
        flow with
        {
            Stages = flow.Stages
                .Select(stage => stage with { Steps = stage.Steps.Select(step => step.WithFieldNames(fieldNames)).ToList() })
                .ToList(),
        };
}
