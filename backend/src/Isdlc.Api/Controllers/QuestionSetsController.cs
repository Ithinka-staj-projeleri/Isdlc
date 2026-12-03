using Isdlc.Api.Common;
using Isdlc.Application.QuestionBank;
using Isdlc.Application.QuestionBank.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Isdlc.Api.Controllers;

/// <summary>The company's forms and their questions: /api/v1/question-sets. Contract: docs/question-bank-api.md</summary>
public class QuestionSetsController(
    IQuestionBankService questionBankService, IQuestionSetEditService editService) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<QuestionSetDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<QuestionSetDto>> List(CancellationToken cancellationToken)
    {
        return await questionBankService.ListSetsAsync(cancellationToken);
    }

    /// <summary>?subcategory=External</summary>
    [HttpGet("{setCode}/questions")]
    [ProducesResponseType<IReadOnlyList<QuestionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IReadOnlyList<QuestionDto>> Questions(
        string setCode, [FromQuery] QuestionFilter filter, CancellationToken cancellationToken)
    {
        return await questionBankService.ListQuestionsAsync(setCode, filter, cancellationToken);
    }

    // ---- Editing (Faz 8 · B6-7): Şirket Yöneticisi only ----

    /// <summary>The editing view: shared options, bands, every question (inactive ones too) and answer counts.</summary>
    [HttpGet("{setCode}/edit")]
    [ProducesResponseType<QuestionSetEditDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<QuestionSetEditDto> Edit(string setCode, CancellationToken cancellationToken)
    {
        return await editService.GetAsync(setCode, cancellationToken);
    }

    /// <summary>Shared option labels and "açıklama beklenir"; band ranges.</summary>
    [HttpPut("{setCode}")]
    [ProducesResponseType<QuestionSetEditDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<QuestionSetEditDto> Update(
        string setCode, UpdateQuestionSetDto request, CancellationToken cancellationToken)
    {
        return await editService.UpdateSetAsync(setCode, request, cancellationToken);
    }

    /// <summary>Adds a question at the end of the set.</summary>
    [HttpPost("{setCode}/questions")]
    [ProducesResponseType<QuestionSetEditDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuestionSetEditDto>> AddQuestion(
        string setCode, SaveQuestionDto request, CancellationToken cancellationToken)
    {
        var edited = await editService.AddQuestionAsync(setCode, request, cancellationToken);
        return Created($"/api/v1/question-sets/{setCode}/edit", edited);
    }

    /// <summary>Edits a question; its own options come as the whole list.</summary>
    [HttpPut("{setCode}/questions/{questionId:int}")]
    [ProducesResponseType<QuestionSetEditDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<QuestionSetEditDto> UpdateQuestion(
        string setCode, int questionId, SaveQuestionDto request, CancellationToken cancellationToken)
    {
        return await editService.UpdateQuestionAsync(setCode, questionId, request, cancellationToken);
    }

    /// <summary>{ "questionIds": [...] }: every question of the set in the new order.</summary>
    [HttpPut("{setCode}/order")]
    [ProducesResponseType<QuestionSetEditDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<QuestionSetEditDto> Reorder(
        string setCode, ReorderQuestionsDto request, CancellationToken cancellationToken)
    {
        return await editService.ReorderAsync(setCode, request, cancellationToken);
    }
}
