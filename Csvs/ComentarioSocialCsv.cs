namespace AnalisisOpiniones.Csvs;

public sealed record ComentarioSocialCsv(
    string IdComment,
    string IdCliente,
    string IdProducto,
    string Fuente,
    string Fecha,
    string Comentario)
{
    public const string FileName = "social_comments.csv";
    public static readonly string[] Headers = ["IdComment", "IdCliente", "IdProducto", "Fuente", "Fecha", "Comentario"];

    public static ComentarioSocialCsv From(CsvRow row) => new(
        row["IdComment"], row["IdCliente"], row["IdProducto"], row["Fuente"], row["Fecha"], row["Comentario"]);
}
