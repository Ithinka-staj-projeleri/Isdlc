namespace Isdlc.Application.QuestionBank;

/// <summary>
/// The five fixed question set types every company has (docs/question-bank-api.md → B6-1): level, customer fit, request
/// analysis, risk analysis and internal approval. A company without them gets them empty: name, answer mode, shared options
/// and bands as in the seed files, no questions. Implemented in Infrastructure, which holds the seed files.
/// </summary>
public interface IQuestionSetDefaults
{
    /// <summary>
    /// Adds to the DbContext the sets the company in ITenantContext lacks (matched by code); the caller saves. Returns how
    /// many were added.
    /// </summary>
    Task<int> AddMissingAsync(CancellationToken cancellationToken);
}
