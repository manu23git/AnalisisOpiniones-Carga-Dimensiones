namespace AnalisisOpiniones.Models;

public sealed record RowContext(string FileName, int RowNumber, string RawData);

public sealed record PreparedRecord<T>(T Value, RowContext Context);

public sealed class PreparedEtlData
{
    public List<PreparedRecord<Cliente>> Clients { get; } = [];
    public List<PreparedRecord<Producto>> Products { get; } = [];
    public List<PreparedRecord<FuenteDato>> Sources { get; } = [];
    public List<PreparedRecord<Encuesta>> Surveys { get; } = [];
    public List<PreparedRecord<ResenaWeb>> WebReviews { get; } = [];
    public List<PreparedRecord<ComentarioSocial>> SocialComments { get; } = [];
}
