using System.Data;
using AnalisisOpiniones.Daos.Interfaces;
using AnalisisOpiniones.Models;
using Microsoft.Data.SqlClient;

namespace AnalisisOpiniones.Daos;

public sealed class AnalyticsDao(string connectionString) : IAnalyticsDao
{
    private readonly SqlConnection _connection = new(connectionString);

    public Task OpenAsync(CancellationToken cancellationToken = default) =>
        _connection.OpenAsync(cancellationToken);

    public async Task<int> UpsertClientAsync(Cliente value, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.DimCliente
               SET Nombre = @Nombre,
                   Email = @Email,
                   EsInferido = @EsInferido
             WHERE IdClienteOrigen = @IdClienteOrigen;

            IF @@ROWCOUNT = 0
            BEGIN
                INSERT INTO dbo.DimCliente
                    (IdClienteOrigen, Nombre, Email, EsInferido)
                VALUES
                    (@IdClienteOrigen, @Nombre, @Email, @EsInferido);
            END;

            SELECT ClienteKey
              FROM dbo.DimCliente
             WHERE IdClienteOrigen = @IdClienteOrigen;
            """;

        await using var command = TextCommand(sql);
        Add(command, "@IdClienteOrigen", SqlDbType.Int, value.IdCliente);
        Add(command, "@Nombre", SqlDbType.NVarChar, value.Nombre, 150);
        Add(command, "@Email", SqlDbType.NVarChar, value.Email, 255);
        Add(command, "@EsInferido", SqlDbType.Bit, value.EsInferido);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task<int> UpsertProductAsync(Producto value, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.DimProducto
               SET Nombre = @Nombre,
                   Categoria = @Categoria,
                   EsInferido = @EsInferido
             WHERE IdProductoOrigen = @IdProductoOrigen;

            IF @@ROWCOUNT = 0
            BEGIN
                INSERT INTO dbo.DimProducto
                    (IdProductoOrigen, Nombre, Categoria, EsInferido)
                VALUES
                    (@IdProductoOrigen, @Nombre, @Categoria, @EsInferido);
            END;

            SELECT ProductoKey
              FROM dbo.DimProducto
             WHERE IdProductoOrigen = @IdProductoOrigen;
            """;

        await using var command = TextCommand(sql);
        Add(command, "@IdProductoOrigen", SqlDbType.Int, value.IdProducto);
        Add(command, "@Nombre", SqlDbType.NVarChar, value.Nombre, 150);
        Add(command, "@Categoria", SqlDbType.NVarChar, value.Categoria, 100);
        Add(command, "@EsInferido", SqlDbType.Bit, value.EsInferido);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task<int> EnsureDateAsync(DateOnly value, CancellationToken cancellationToken)
    {
        var dateKey = value.Year * 10000 + value.Month * 100 + value.Day;
        const string sql = """
            INSERT INTO dbo.DimFecha
                (FechaKey, Fecha, Dia, Mes, NombreMes, Trimestre, Anio, DiaSemana)
            SELECT
                @FechaKey, @Fecha, DAY(@Fecha), MONTH(@Fecha),
                DATENAME(MONTH, @Fecha), DATEPART(QUARTER, @Fecha),
                YEAR(@Fecha), DATENAME(WEEKDAY, @Fecha)
            WHERE NOT EXISTS
                (SELECT 1 FROM dbo.DimFecha WHERE FechaKey = @FechaKey);

            SELECT @FechaKey;
            """;

        await using var command = TextCommand(sql);
        Add(command, "@FechaKey", SqlDbType.Int, dateKey);
        Add(command, "@Fecha", SqlDbType.Date, value.ToDateTime(TimeOnly.MinValue));
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task<int> EnsureSourceAsync(string channel, string platform, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.DimFuente (Canal, Plataforma)
            SELECT @Canal, @Plataforma
            WHERE NOT EXISTS
            (
                SELECT 1
                  FROM dbo.DimFuente
                 WHERE Canal = @Canal AND Plataforma = @Plataforma
            );

            SELECT FuenteKey
              FROM dbo.DimFuente
             WHERE Canal = @Canal AND Plataforma = @Plataforma;
            """;

        await using var command = TextCommand(sql);
        Add(command, "@Canal", SqlDbType.NVarChar, channel, 30);
        Add(command, "@Plataforma", SqlDbType.NVarChar, platform, 50);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task<byte> GetSentimentKeyAsync(string classification, CancellationToken cancellationToken)
    {
        const string sql = "SELECT SentimientoKey FROM dbo.DimSentimiento WHERE Clasificacion = @Clasificacion;";
        await using var command = TextCommand(sql);
        Add(command, "@Clasificacion", SqlDbType.NVarChar, classification, 20);
        var value = await command.ExecuteScalarAsync(cancellationToken);
        if (value is null)
            throw new InvalidOperationException($"No existe el sentimiento '{classification}' en AnalisisOpinionesDW.");
        return Convert.ToByte(value);
    }

    public async Task<IReadOnlySet<string>> GetExistingFactIdsAsync(
        string sourceType,
        IReadOnlyList<string> sourceIds,
        CancellationToken cancellationToken)
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var batch in sourceIds.Distinct(StringComparer.OrdinalIgnoreCase).Chunk(500))
        {
            var parameters = string.Join(", ", Enumerable.Range(0, batch.Length).Select(index => $"@Id{index}"));
            var sql = $"SELECT IdOpinionOrigen FROM dbo.FactOpinion WHERE TipoOrigen = @TipoOrigen AND IdOpinionOrigen IN ({parameters});";
            await using var command = TextCommand(sql);
            Add(command, "@TipoOrigen", SqlDbType.VarChar, sourceType, 20);
            for (var index = 0; index < batch.Length; index++)
                Add(command, $"@Id{index}", SqlDbType.VarChar, batch[index], 50);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                existing.Add(reader.GetString(0));
        }

        return existing;
    }

    public async Task<bool> InsertFactAsync(AnalyticsFact value, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.FactOpinion
                (TipoOrigen, IdOpinionOrigen, ClienteKey, ProductoKey, FechaKey,
                 FuenteKey, SentimientoKey, Comentario, PuntajeSatisfaccion)
            SELECT
                @TipoOrigen, @IdOpinionOrigen, @ClienteKey, @ProductoKey, @FechaKey,
                @FuenteKey, @SentimientoKey, @Comentario, @PuntajeSatisfaccion
            WHERE NOT EXISTS
            (
                SELECT 1
                  FROM dbo.FactOpinion WITH (UPDLOCK, HOLDLOCK)
                 WHERE TipoOrigen = @TipoOrigen
                   AND IdOpinionOrigen = @IdOpinionOrigen
            );

            SELECT @@ROWCOUNT;
            """;

        await using var command = TextCommand(sql);
        Add(command, "@TipoOrigen", SqlDbType.VarChar, value.TipoOrigen, 20);
        Add(command, "@IdOpinionOrigen", SqlDbType.VarChar, value.IdOpinionOrigen, 50);
        Add(command, "@ClienteKey", SqlDbType.Int, value.ClienteKey);
        Add(command, "@ProductoKey", SqlDbType.Int, value.ProductoKey);
        Add(command, "@FechaKey", SqlDbType.Int, value.FechaKey);
        Add(command, "@FuenteKey", SqlDbType.Int, value.FuenteKey);
        Add(command, "@SentimientoKey", SqlDbType.TinyInt, value.SentimientoKey);
        Add(command, "@Comentario", SqlDbType.NVarChar, value.Comentario, -1);
        Add(command, "@PuntajeSatisfaccion", SqlDbType.TinyInt, value.PuntajeSatisfaccion);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) == 1;
    }

    private SqlCommand TextCommand(string sql) => new(sql, _connection)
    {
        CommandType = CommandType.Text,
        CommandTimeout = 60
    };

    private static void Add(SqlCommand command, string name, SqlDbType type, object? value, int? size = null)
    {
        var parameter = command.Parameters.Add(name, type);
        if (size.HasValue)
            parameter.Size = size.Value;
        parameter.Value = value ?? DBNull.Value;
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
