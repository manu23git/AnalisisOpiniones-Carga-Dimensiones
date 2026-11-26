using System.Data;
using AnalisisOpiniones.Daos.Interfaces;
using AnalisisOpiniones.Models;
using Microsoft.Data.SqlClient;

namespace AnalisisOpiniones.Daos;

public sealed class EtlDao(string connectionString) : IEtlDao
{
    private readonly SqlConnection _connection = new(connectionString);

    public Task OpenAsync(CancellationToken cancellationToken = default) =>
        _connection.OpenAsync(cancellationToken);

    public async Task<long> StartRunAsync(string dataDirectory, CancellationToken cancellationToken)
    {
        await using var command = StoredProcedure("dbo.usp_IniciarCarga");
        Add(command, "@DirectorioDatos", SqlDbType.NVarChar, dataDirectory, 1000);
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(value);
    }

    public Task<InsertOutcome> InsertClientAsync(Cliente value, CancellationToken cancellationToken) =>
        ExecuteInsertAsync("dbo.usp_InsertarCliente", command =>
        {
            Add(command, "@IdCliente", SqlDbType.Int, value.IdCliente);
            Add(command, "@Nombre", SqlDbType.NVarChar, value.Nombre, 150);
            Add(command, "@Email", SqlDbType.NVarChar, value.Email, 255);
            Add(command, "@EsInferido", SqlDbType.Bit, value.EsInferido);
        }, cancellationToken);

    public Task<InsertOutcome> InsertProductAsync(Producto value, CancellationToken cancellationToken) =>
        ExecuteInsertAsync("dbo.usp_InsertarProducto", command =>
        {
            Add(command, "@IdProducto", SqlDbType.Int, value.IdProducto);
            Add(command, "@Nombre", SqlDbType.NVarChar, value.Nombre, 150);
            Add(command, "@Categoria", SqlDbType.NVarChar, value.Categoria, 100);
            Add(command, "@EsInferido", SqlDbType.Bit, value.EsInferido);
        }, cancellationToken);

    public Task<InsertOutcome> InsertSourceAsync(FuenteDato value, CancellationToken cancellationToken) =>
        ExecuteInsertAsync("dbo.usp_InsertarFuenteDato", command =>
        {
            Add(command, "@IdFuente", SqlDbType.VarChar, value.IdFuente, 50);
            Add(command, "@TipoFuente", SqlDbType.NVarChar, value.TipoFuente, 50);
            Add(command, "@FechaCarga", SqlDbType.Date, value.FechaCarga.ToDateTime(TimeOnly.MinValue));
        }, cancellationToken);

    public Task<InsertOutcome> InsertSurveyAsync(Encuesta value, CancellationToken cancellationToken) =>
        ExecuteInsertAsync("dbo.usp_InsertarEncuesta", command =>
        {
            Add(command, "@IdOpinion", SqlDbType.VarChar, value.IdOpinion, 50);
            Add(command, "@IdCliente", SqlDbType.Int, value.IdCliente);
            Add(command, "@IdProducto", SqlDbType.Int, value.IdProducto);
            Add(command, "@Fecha", SqlDbType.Date, value.Fecha.ToDateTime(TimeOnly.MinValue));
            Add(command, "@Comentario", SqlDbType.NVarChar, value.Comentario, -1);
            Add(command, "@Clasificacion", SqlDbType.NVarChar, value.Clasificacion, 20);
            Add(command, "@PuntajeSatisfaccion", SqlDbType.TinyInt, value.PuntajeSatisfaccion);
            Add(command, "@Fuente", SqlDbType.NVarChar, value.Fuente, 50);
        }, cancellationToken);

    public Task<InsertOutcome> InsertWebReviewAsync(ResenaWeb value, CancellationToken cancellationToken) =>
        ExecuteInsertAsync("dbo.usp_InsertarResenaWeb", command =>
        {
            Add(command, "@IdReview", SqlDbType.VarChar, value.IdReview, 50);
            Add(command, "@IdCliente", SqlDbType.Int, value.IdCliente);
            Add(command, "@IdProducto", SqlDbType.Int, value.IdProducto);
            Add(command, "@Fecha", SqlDbType.Date, value.Fecha.ToDateTime(TimeOnly.MinValue));
            Add(command, "@Comentario", SqlDbType.NVarChar, value.Comentario, -1);
            Add(command, "@Rating", SqlDbType.TinyInt, value.Rating);
        }, cancellationToken);

    public Task<InsertOutcome> InsertSocialCommentAsync(ComentarioSocial value, CancellationToken cancellationToken) =>
        ExecuteInsertAsync("dbo.usp_InsertarComentarioSocial", command =>
        {
            Add(command, "@IdComment", SqlDbType.VarChar, value.IdComment, 50);
            Add(command, "@IdCliente", SqlDbType.Int, value.IdCliente);
            Add(command, "@IdProducto", SqlDbType.Int, value.IdProducto);
            Add(command, "@Fuente", SqlDbType.NVarChar, value.Fuente, 50);
            Add(command, "@Fecha", SqlDbType.Date, value.Fecha.ToDateTime(TimeOnly.MinValue));
            Add(command, "@Comentario", SqlDbType.NVarChar, value.Comentario, -1);
        }, cancellationToken);

    public async Task RegisterRejectionAsync(long runId, Rejection rejection, CancellationToken cancellationToken)
    {
        await using var command = StoredProcedure("dbo.usp_RegistrarRechazo");
        Add(command, "@IdCarga", SqlDbType.BigInt, runId);
        Add(command, "@Archivo", SqlDbType.NVarChar, rejection.FileName, 260);
        Add(command, "@NumeroFila", SqlDbType.Int, rejection.RowNumber);
        Add(command, "@Campo", SqlDbType.NVarChar, rejection.Field, 100);
        Add(command, "@Valor", SqlDbType.NVarChar, Truncate(rejection.Value, 1000), 1000);
        Add(command, "@Motivo", SqlDbType.NVarChar, Truncate(rejection.Reason, 1000), 1000);
        Add(command, "@DatosOriginales", SqlDbType.NVarChar, rejection.RawData, -1);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task FinishRunAsync(
        long runId,
        string status,
        EtlSummary summary,
        string? error,
        CancellationToken cancellationToken)
    {
        await using var command = StoredProcedure("dbo.usp_FinalizarCarga");
        Add(command, "@IdCarga", SqlDbType.BigInt, runId);
        Add(command, "@Estado", SqlDbType.VarChar, status, 30);
        Add(command, "@Procesados", SqlDbType.Int, summary.Files.Sum(x => x.Processed));
        Add(command, "@Insertados", SqlDbType.Int, summary.Files.Sum(x => x.Inserted));
        Add(command, "@Omitidos", SqlDbType.Int, summary.Files.Sum(x => x.Skipped));
        Add(command, "@Rechazados", SqlDbType.Int, summary.Files.Sum(x => x.Rejected));
        Add(command, "@MensajeError", SqlDbType.NVarChar, Truncate(error, 2000), 2000);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<InsertOutcome> ExecuteInsertAsync(
        string procedure,
        Action<SqlCommand> configure,
        CancellationToken cancellationToken)
    {
        await using var command = StoredProcedure(procedure);
        configure(command);
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(value) == 1 ? InsertOutcome.Inserted : InsertOutcome.Duplicate;
    }

    private SqlCommand StoredProcedure(string name) => new(name, _connection)
    {
        CommandType = CommandType.StoredProcedure,
        CommandTimeout = 60
    };

    private static void Add(SqlCommand command, string name, SqlDbType type, object? value, int? size = null)
    {
        var parameter = command.Parameters.Add(name, type);
        if (size.HasValue)
            parameter.Size = size.Value;
        parameter.Value = value ?? DBNull.Value;
    }

    private static string? Truncate(string? value, int length) =>
        value is null || value.Length <= length ? value : value[..length];

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
