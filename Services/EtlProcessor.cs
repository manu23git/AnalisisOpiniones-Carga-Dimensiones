using System.Text.Json;
using AnalisisOpiniones.Csvs;
using AnalisisOpiniones.Daos.Interfaces;
using AnalisisOpiniones.Models;
using AnalisisOpiniones.Models.Configurations;
using Microsoft.Data.SqlClient;

namespace AnalisisOpiniones.Services;

public sealed class EtlProcessor(EtlOptions options)
{
    private readonly CsvRecordReader _reader = new();

    public async Task<EtlExecution> PrepareAsync(CancellationToken cancellationToken = default)
    {
        var data = new PreparedEtlData();
        var summary = new EtlSummary();
        InitializeSummary(summary);

        var clientIds = await ReadClientsAsync(data, summary, cancellationToken);
        var productIds = await ReadProductsAsync(data, summary, cancellationToken);
        await ReadSourcesAsync(data, summary, cancellationToken);
        await ReadSurveysAsync(data, summary, clientIds, productIds, cancellationToken);
        await ReadWebReviewsAsync(data, summary, clientIds, productIds, cancellationToken);
        await ReadSocialCommentsAsync(data, summary, clientIds, productIds, cancellationToken);

        summary.FinishedAtUtc = DateTime.UtcNow;
        return new EtlExecution(data, summary);
    }

    public async Task LoadAsync(
        EtlExecution execution,
        IEtlDao repository,
        CancellationToken cancellationToken = default)
    {
        var summary = execution.Summary;
        summary.FinishedAtUtc = null;
        var runId = await repository.StartRunAsync(options.DataDirectory, cancellationToken);
        summary.DatabaseRunId = runId;

        try
        {
            await LoadCollectionAsync(execution.Data.Clients, summary, repository.InsertClientAsync, cancellationToken);
            await LoadCollectionAsync(execution.Data.Products, summary, repository.InsertProductAsync, cancellationToken);
            await LoadCollectionAsync(execution.Data.Sources, summary, repository.InsertSourceAsync, cancellationToken);
            await LoadCollectionAsync(execution.Data.Surveys, summary, repository.InsertSurveyAsync, cancellationToken);
            await LoadCollectionAsync(execution.Data.WebReviews, summary, repository.InsertWebReviewAsync, cancellationToken);
            await LoadCollectionAsync(execution.Data.SocialComments, summary, repository.InsertSocialCommentAsync, cancellationToken);

            foreach (var rejection in summary.Rejections)
                await repository.RegisterRejectionAsync(runId, rejection, cancellationToken);

            var status = summary.Rejections.Count == 0 ? "COMPLETADO" : "COMPLETADO_CON_RECHAZOS";
            await repository.FinishRunAsync(runId, status, summary, null, cancellationToken);
        }
        catch (Exception ex)
        {
            summary.HasFatalError = true;
            await repository.FinishRunAsync(runId, "FALLIDO", summary, ex.Message, cancellationToken);
            throw;
        }
        finally
        {
            summary.FinishedAtUtc = DateTime.UtcNow;
        }
    }

    private async Task<HashSet<int>> ReadClientsAsync(
        PreparedEtlData data,
        EtlSummary summary,
        CancellationToken cancellationToken)
    {
        const string fileName = ClienteCsv.FileName;
        var ids = new HashSet<int>();
        var emails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = await ReadFileAsync(fileName, ClienteCsv.Headers, cancellationToken);

        foreach (var csvRow in rows)
        {
            var row = ClienteCsv.From(csvRow);
            var result = summary.For(fileName);
            result.Processed++;
            var context = Context(fileName, csvRow);
            try
            {
                var id = ValueParser.RequiredExternalId(row.IdCliente, "IdCliente");
                var name = ValueParser.RequiredText(row.Nombre, "Nombre", 150);
                var email = ValueParser.OptionalEmail(row.Email, "Email");
                EnsureUnique(ids.Add(id), context, "IdCliente", row.IdCliente);
                if (email is not null)
                    EnsureUnique(emails.Add(email), context, "Email", email);

                data.Clients.Add(new PreparedRecord<Cliente>(new Cliente(id, name, email), context));
                result.Valid++;
            }
            catch (RowValidationException ex)
            {
                summary.Reject(context, ex.Field, ex.Value, ex.Message, ex.Message.Contains("duplicado", StringComparison.OrdinalIgnoreCase));
            }
        }

        return ids;
    }

    private async Task<HashSet<int>> ReadProductsAsync(
        PreparedEtlData data,
        EtlSummary summary,
        CancellationToken cancellationToken)
    {
        const string fileName = ProductoCsv.FileName;
        var ids = new HashSet<int>();
        var rows = await ReadFileAsync(fileName, ProductoCsv.Headers, cancellationToken);

        foreach (var csvRow in rows)
        {
            var row = ProductoCsv.From(csvRow);
            var result = summary.For(fileName);
            result.Processed++;
            var context = Context(fileName, csvRow);
            try
            {
                var id = ValueParser.RequiredExternalId(row.IdProducto, "IdProducto");
                var name = ValueParser.RequiredText(row.Nombre, "Nombre", 150);
                var category = ValueParser.OptionalText(row.Categoria, "Categoría", 100);
                EnsureUnique(ids.Add(id), context, "IdProducto", row.IdProducto);

                data.Products.Add(new PreparedRecord<Producto>(new Producto(id, name, category), context));
                result.Valid++;
            }
            catch (RowValidationException ex)
            {
                summary.Reject(context, ex.Field, ex.Value, ex.Message, ex.Message.Contains("duplicado", StringComparison.OrdinalIgnoreCase));
            }
        }

        return ids;
    }

    private async Task ReadSourcesAsync(
        PreparedEtlData data,
        EtlSummary summary,
        CancellationToken cancellationToken)
    {
        const string fileName = FuenteDatoCsv.FileName;
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = await ReadFileAsync(fileName, FuenteDatoCsv.Headers, cancellationToken);

        foreach (var csvRow in rows)
        {
            var row = FuenteDatoCsv.From(csvRow);
            var result = summary.For(fileName);
            result.Processed++;
            var context = Context(fileName, csvRow);
            try
            {
                var id = ValueParser.RequiredText(row.IdFuente, "IdFuente", 50);
                var type = ValueParser.RequiredText(row.TipoFuente, "TipoFuente", 50);
                var date = ValueParser.RequiredDate(row.FechaCarga, "FechaCarga");
                EnsureUnique(ids.Add(id), context, "IdFuente", row.IdFuente);

                data.Sources.Add(new PreparedRecord<FuenteDato>(new FuenteDato(id, type, date), context));
                result.Valid++;
            }
            catch (RowValidationException ex)
            {
                summary.Reject(context, ex.Field, ex.Value, ex.Message, ex.Message.Contains("duplicado", StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    private async Task ReadSurveysAsync(
        PreparedEtlData data,
        EtlSummary summary,
        HashSet<int> clientIds,
        HashSet<int> productIds,
        CancellationToken cancellationToken)
    {
        const string fileName = EncuestaCsv.FileName;
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = await ReadFileAsync(fileName, EncuestaCsv.Headers, cancellationToken);

        foreach (var csvRow in rows)
        {
            var row = EncuestaCsv.From(csvRow);
            var result = summary.For(fileName);
            result.Processed++;
            var context = Context(fileName, csvRow);
            try
            {
                var id = ValueParser.RequiredText(row.IdOpinion, "IdOpinion", 50);
                var clientId = ValueParser.OptionalExternalId(row.IdCliente, "IdCliente");
                var productId = ValueParser.RequiredExternalId(row.IdProducto, "IdProducto");
                var date = ValueParser.RequiredDate(row.Fecha, "Fecha");
                var comment = ValueParser.RequiredText(row.Comentario, "Comentario", 8000);
                var classification = NormalizeClassification(row.Clasificacion);
                var score = ValueParser.OptionalScore(row.PuntajeSatisfaccion, "PuntajeSatisfacción");
                var source = ValueParser.RequiredText(row.Fuente, "Fuente", 50);

                ValueParser.ValidateClassification(classification, score);
                EnsureUnique(ids.Add(id), context, "IdOpinion", row.IdOpinion);
                EnsureReferences(data, summary, clientIds, productIds, clientId, productId, context);

                data.Surveys.Add(new PreparedRecord<Encuesta>(
                    new Encuesta(id, clientId, productId, date, comment, classification, score, source), context));
                result.Valid++;
            }
            catch (RowValidationException ex)
            {
                summary.Reject(context, ex.Field, ex.Value, ex.Message, ex.Message.Contains("duplicado", StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    private async Task ReadWebReviewsAsync(
        PreparedEtlData data,
        EtlSummary summary,
        HashSet<int> clientIds,
        HashSet<int> productIds,
        CancellationToken cancellationToken)
    {
        const string fileName = ResenaWebCsv.FileName;
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = await ReadFileAsync(fileName, ResenaWebCsv.Headers, cancellationToken);

        foreach (var csvRow in rows)
        {
            var row = ResenaWebCsv.From(csvRow);
            var result = summary.For(fileName);
            result.Processed++;
            var context = Context(fileName, csvRow);
            try
            {
                var id = ValueParser.RequiredText(row.IdReview, "IdReview", 50);
                var clientId = ValueParser.OptionalExternalId(row.IdCliente, "IdCliente");
                var productId = ValueParser.RequiredExternalId(row.IdProducto, "IdProducto");
                var date = ValueParser.RequiredDate(row.Fecha, "Fecha");
                var comment = ValueParser.RequiredText(row.Comentario, "Comentario", 8000);
                var rating = ValueParser.OptionalScore(row.Rating, "Rating");

                EnsureUnique(ids.Add(id), context, "IdReview", row.IdReview);
                EnsureReferences(data, summary, clientIds, productIds, clientId, productId, context);

                data.WebReviews.Add(new PreparedRecord<ResenaWeb>(
                    new ResenaWeb(id, clientId, productId, date, comment, rating), context));
                result.Valid++;
            }
            catch (RowValidationException ex)
            {
                summary.Reject(context, ex.Field, ex.Value, ex.Message, ex.Message.Contains("duplicado", StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    private async Task ReadSocialCommentsAsync(
        PreparedEtlData data,
        EtlSummary summary,
        HashSet<int> clientIds,
        HashSet<int> productIds,
        CancellationToken cancellationToken)
    {
        const string fileName = ComentarioSocialCsv.FileName;
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = await ReadFileAsync(fileName, ComentarioSocialCsv.Headers, cancellationToken);

        foreach (var csvRow in rows)
        {
            var row = ComentarioSocialCsv.From(csvRow);
            var result = summary.For(fileName);
            result.Processed++;
            var context = Context(fileName, csvRow);
            try
            {
                var id = ValueParser.RequiredText(row.IdComment, "IdComment", 50);
                var clientId = ValueParser.OptionalExternalId(row.IdCliente, "IdCliente");
                var productId = ValueParser.RequiredExternalId(row.IdProducto, "IdProducto");
                var source = ValueParser.RequiredText(row.Fuente, "Fuente", 50);
                var date = ValueParser.RequiredDate(row.Fecha, "Fecha");
                var comment = ValueParser.RequiredText(row.Comentario, "Comentario", 8000);

                EnsureUnique(ids.Add(id), context, "IdComment", row.IdComment);
                EnsureReferences(data, summary, clientIds, productIds, clientId, productId, context);

                data.SocialComments.Add(new PreparedRecord<ComentarioSocial>(
                    new ComentarioSocial(id, clientId, productId, source, date, comment), context));
                result.Valid++;
            }
            catch (RowValidationException ex)
            {
                summary.Reject(context, ex.Field, ex.Value, ex.Message, ex.Message.Contains("duplicado", StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    private void EnsureReferences(
        PreparedEtlData data,
        EtlSummary summary,
        HashSet<int> clientIds,
        HashSet<int> productIds,
        int? clientId,
        int productId,
        RowContext origin)
    {
        if (clientId.HasValue && !clientIds.Contains(clientId.Value))
        {
            if (!options.CreateMissingReferences)
                throw new RowValidationException("IdCliente", clientId.ToString(), "No existe en clients.csv (integridad referencial).");

            clientIds.Add(clientId.Value);
            AddInferredClient(data, summary, clientId.Value, origin);
        }

        if (!productIds.Contains(productId))
        {
            if (!options.CreateMissingReferences)
                throw new RowValidationException("IdProducto", productId.ToString(), "No existe en products.csv (integridad referencial).");

            productIds.Add(productId);
            AddInferredProduct(data, summary, productId, origin);
        }
    }

    private static void AddInferredClient(PreparedEtlData data, EtlSummary summary, int id, RowContext origin)
    {
        const string group = "referencias_inferidas";
        var result = summary.For(group);
        result.Processed++;
        result.Valid++;
        var rawData = JsonSerializer.Serialize(new { Tipo = "Cliente", Id = id, Origen = origin.FileName, origin.RowNumber });
        data.Clients.Add(new PreparedRecord<Cliente>(
            new Cliente(id, $"Cliente pendiente {id}", null, true),
            new RowContext(group, result.Processed, rawData)));
    }

    private static void AddInferredProduct(PreparedEtlData data, EtlSummary summary, int id, RowContext origin)
    {
        const string group = "referencias_inferidas";
        var result = summary.For(group);
        result.Processed++;
        result.Valid++;
        var rawData = JsonSerializer.Serialize(new { Tipo = "Producto", Id = id, Origen = origin.FileName, origin.RowNumber });
        data.Products.Add(new PreparedRecord<Producto>(
            new Producto(id, $"Producto pendiente {id}", "Sin clasificar", true),
            new RowContext(group, result.Processed, rawData)));
    }

    private async Task<IReadOnlyList<CsvRow>> ReadFileAsync(
        string fileName,
        IReadOnlyList<string> headers,
        CancellationToken cancellationToken)
    {
        var path = Path.Combine(options.DataDirectory, fileName);
        return await _reader.ReadAsync(path, headers, cancellationToken);
    }

    private static async Task LoadCollectionAsync<T>(
        IEnumerable<PreparedRecord<T>> records,
        EtlSummary summary,
        Func<T, CancellationToken, Task<InsertOutcome>> insert,
        CancellationToken cancellationToken)
    {
        foreach (var record in records)
        {
            try
            {
                var outcome = await insert(record.Value, cancellationToken);
                var result = summary.For(record.Context.FileName);
                if (outcome == InsertOutcome.Inserted)
                {
                    result.Inserted++;
                }
                else
                {
                    result.Skipped++;
                    result.Duplicates++;
                }
            }
            catch (SqlException ex)
            {
                summary.Reject(record.Context, "BaseDeDatos", null, $"SQL {ex.Number}: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                summary.Reject(record.Context, "BaseDeDatos", null, ex.Message);
            }
        }
    }

    private static void EnsureUnique(
        bool isUnique,
        RowContext context,
        string field,
        string? value)
    {
        if (!isUnique)
            throw new RowValidationException(field, value, $"Registro duplicado en {context.FileName}.");
    }

    private static string? NormalizeClassification(string? originalValue)
    {
        var classification = ValueParser.OptionalText(originalValue, "Clasificación", 20);
        if (classification is null)
            return null;

        if (classification.Equals("Positiva", StringComparison.OrdinalIgnoreCase))
            return "Positiva";
        if (classification.Equals("Neutra", StringComparison.OrdinalIgnoreCase))
            return "Neutra";
        if (classification.Equals("Negativa", StringComparison.OrdinalIgnoreCase))
            return "Negativa";

        throw new RowValidationException("Clasificación", originalValue, "Debe ser Positiva, Neutra o Negativa.");
    }

    private static RowContext Context(string fileName, CsvRow row) =>
        new(fileName, row.RowNumber, row.RawData);

    private static void InitializeSummary(EtlSummary summary)
    {
        summary.For(ClienteCsv.FileName);
        summary.For(ProductoCsv.FileName);
        summary.For(FuenteDatoCsv.FileName);
        summary.For(EncuestaCsv.FileName);
        summary.For(ResenaWebCsv.FileName);
        summary.For(ComentarioSocialCsv.FileName);
    }
}
