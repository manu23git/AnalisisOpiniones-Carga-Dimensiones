using AnalisisOpiniones.Daos.Interfaces;
using AnalisisOpiniones.Models;

namespace AnalisisOpiniones.Services;

public sealed class AnalyticsEtlService
{
    public async Task<AnalyticsLoadSummary> LoadAsync(
        PreparedEtlData data,
        IAnalyticsDao dao,
        CancellationToken cancellationToken = default)
    {
        var summary = new AnalyticsLoadSummary();
        var clientKeys = new Dictionary<int, int>();
        var productKeys = new Dictionary<int, int>();
        var dateKeys = new Dictionary<DateOnly, int>();
        var sourceKeys = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var sentimentKeys = new Dictionary<string, byte>(StringComparer.OrdinalIgnoreCase);

        var surveys = await PendingAsync(data.Surveys, "Encuesta", item => item.IdOpinion, dao, cancellationToken);
        var webReviews = await PendingAsync(data.WebReviews, "Web", item => item.IdReview, dao, cancellationToken);
        var socialComments = await PendingAsync(data.SocialComments, "Red social", item => item.IdComment, dao, cancellationToken);
        summary.OpinionesProcesadas = data.Surveys.Count + data.WebReviews.Count + data.SocialComments.Count;
        summary.OpinionesCandidatas = surveys.Length + webReviews.Length + socialComments.Length;
        summary.OpinionesOmitidas = summary.OpinionesProcesadas - summary.OpinionesCandidatas;

        if (summary.OpinionesCandidatas == 0)
            return summary;

        var unknownClient = new Cliente(0, "Cliente desconocido", null, true);
        clientKeys[0] = await dao.UpsertClientAsync(unknownClient, cancellationToken);

        foreach (var client in data.Clients
                     .Select(x => x.Value)
                     .GroupBy(x => x.IdCliente)
                     .Select(group => group.OrderBy(x => x.EsInferido).First()))
        {
            clientKeys[client.IdCliente] = await dao.UpsertClientAsync(client, cancellationToken);
        }
        summary.Clientes = clientKeys.Count;

        foreach (var product in data.Products
                     .Select(x => x.Value)
                     .GroupBy(x => x.IdProducto)
                     .Select(group => group.OrderBy(x => x.EsInferido).First()))
        {
            productKeys[product.IdProducto] = await dao.UpsertProductAsync(product, cancellationToken);
        }
        summary.Productos = productKeys.Count;

        foreach (var classification in new[] { "No clasificada", "Negativa", "Neutra", "Positiva" })
            sentimentKeys[classification] = await dao.GetSentimentKeyAsync(classification, cancellationToken);

        async Task<int> DateKey(DateOnly date)
        {
            if (!dateKeys.TryGetValue(date, out var key))
            {
                key = await dao.EnsureDateAsync(date, cancellationToken);
                dateKeys.Add(date, key);
            }
            return key;
        }

        async Task<int> SourceKey(string channel, string platform)
        {
            var naturalKey = $"{channel}|{platform}";
            if (!sourceKeys.TryGetValue(naturalKey, out var key))
            {
                key = await dao.EnsureSourceAsync(channel, platform, cancellationToken);
                sourceKeys.Add(naturalKey, key);
            }
            return key;
        }

        foreach (var item in surveys)
        {
            var value = item.Value;
            var classification = value.Clasificacion ?? SentimentClassifier.FromScore(value.PuntajeSatisfaccion);
            await InsertFactAsync(
                new AnalyticsFact(
                    "Encuesta",
                    value.IdOpinion,
                    clientKeys[value.IdCliente ?? 0],
                    productKeys[value.IdProducto],
                    await DateKey(value.Fecha),
                    await SourceKey("Encuesta", value.Fuente),
                    sentimentKeys[classification],
                    value.Comentario,
                    value.PuntajeSatisfaccion),
                summary,
                dao,
                cancellationToken);
        }

        foreach (var item in webReviews)
        {
            var value = item.Value;
            var classification = SentimentClassifier.FromScore(value.Rating);
            await InsertFactAsync(
                new AnalyticsFact(
                    "Web",
                    value.IdReview,
                    clientKeys[value.IdCliente ?? 0],
                    productKeys[value.IdProducto],
                    await DateKey(value.Fecha),
                    await SourceKey("Web", "Sitio web"),
                    sentimentKeys[classification],
                    value.Comentario,
                    value.Rating),
                summary,
                dao,
                cancellationToken);
        }

        foreach (var item in socialComments)
        {
            var value = item.Value;
            var classification = SentimentClassifier.FromSocialComment(value.Comentario);
            await InsertFactAsync(
                new AnalyticsFact(
                    "Red social",
                    value.IdComment,
                    clientKeys[value.IdCliente ?? 0],
                    productKeys[value.IdProducto],
                    await DateKey(value.Fecha),
                    await SourceKey("Red social", value.Fuente),
                    sentimentKeys[classification],
                    value.Comentario,
                    null),
                summary,
                dao,
                cancellationToken);
        }

        summary.Fechas = dateKeys.Count;
        summary.Fuentes = sourceKeys.Count;
        return summary;
    }

    private static async Task<PreparedRecord<T>[]> PendingAsync<T>(
        IReadOnlyList<PreparedRecord<T>> records,
        string sourceType,
        Func<T, string> getId,
        IAnalyticsDao dao,
        CancellationToken cancellationToken)
    {
        var existing = await dao.GetExistingFactIdsAsync(
            sourceType,
            records.Select(record => getId(record.Value)).ToArray(),
            cancellationToken);
        return records.Where(record => !existing.Contains(getId(record.Value))).ToArray();
    }

    private static async Task InsertFactAsync(
        AnalyticsFact fact,
        AnalyticsLoadSummary summary,
        IAnalyticsDao dao,
        CancellationToken cancellationToken)
    {
        if (await dao.InsertFactAsync(fact, cancellationToken))
            summary.OpinionesInsertadas++;
        else
            summary.OpinionesOmitidas++;
    }
}
