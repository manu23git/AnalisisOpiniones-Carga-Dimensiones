using AnalisisOpiniones.Models;

namespace AnalisisOpiniones.Daos.Interfaces;

public interface IAnalyticsDao : IAsyncDisposable
{
    Task OpenAsync(CancellationToken cancellationToken = default);
    Task<int> UpsertClientAsync(Cliente value, CancellationToken cancellationToken);
    Task<int> UpsertProductAsync(Producto value, CancellationToken cancellationToken);
    Task<int> EnsureDateAsync(DateOnly value, CancellationToken cancellationToken);
    Task<int> EnsureSourceAsync(string channel, string platform, CancellationToken cancellationToken);
    Task<byte> GetSentimentKeyAsync(string classification, CancellationToken cancellationToken);
    Task<IReadOnlySet<string>> GetExistingFactIdsAsync(
        string sourceType,
        IReadOnlyList<string> sourceIds,
        CancellationToken cancellationToken);
    Task<bool> InsertFactAsync(AnalyticsFact value, CancellationToken cancellationToken);
}
