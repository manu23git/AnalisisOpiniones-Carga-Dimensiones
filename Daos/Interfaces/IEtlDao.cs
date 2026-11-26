using AnalisisOpiniones.Models;

namespace AnalisisOpiniones.Daos.Interfaces;

public interface IEtlDao : IAsyncDisposable
{
    Task OpenAsync(CancellationToken cancellationToken = default);
    Task<long> StartRunAsync(string dataDirectory, CancellationToken cancellationToken);
    Task<InsertOutcome> InsertClientAsync(Cliente value, CancellationToken cancellationToken);
    Task<InsertOutcome> InsertProductAsync(Producto value, CancellationToken cancellationToken);
    Task<InsertOutcome> InsertSourceAsync(FuenteDato value, CancellationToken cancellationToken);
    Task<InsertOutcome> InsertSurveyAsync(Encuesta value, CancellationToken cancellationToken);
    Task<InsertOutcome> InsertWebReviewAsync(ResenaWeb value, CancellationToken cancellationToken);
    Task<InsertOutcome> InsertSocialCommentAsync(ComentarioSocial value, CancellationToken cancellationToken);
    Task RegisterRejectionAsync(long runId, Rejection rejection, CancellationToken cancellationToken);
    Task FinishRunAsync(
        long runId,
        string status,
        EtlSummary summary,
        string? error,
        CancellationToken cancellationToken);
}
