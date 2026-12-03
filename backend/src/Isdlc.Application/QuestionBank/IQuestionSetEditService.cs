using Isdlc.Application.QuestionBank.Dtos;

namespace Isdlc.Application.QuestionBank;

/// <summary>
/// The company administrator edits the company's question sets (Faz 8 · B6). Every method needs the Şirket Yöneticisi
/// (403 otherwise) and returns the whole editing view. Contract: docs/question-bank-api.md → B6-7.
/// </summary>
public interface IQuestionSetEditService
{
    Task<QuestionSetEditDto> GetAsync(string setCode, CancellationToken cancellationToken);

    Task<QuestionSetEditDto> UpdateSetAsync(string setCode, UpdateQuestionSetDto request, CancellationToken cancellationToken);

    Task<QuestionSetEditDto> AddQuestionAsync(string setCode, SaveQuestionDto request, CancellationToken cancellationToken);

    Task<QuestionSetEditDto> UpdateQuestionAsync(
        string setCode, int questionId, SaveQuestionDto request, CancellationToken cancellationToken);

    Task<QuestionSetEditDto> ReorderAsync(string setCode, ReorderQuestionsDto request, CancellationToken cancellationToken);
}
