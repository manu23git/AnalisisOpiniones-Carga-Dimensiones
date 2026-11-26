namespace AnalisisOpiniones.Csvs;

public sealed record ResenaWebCsv(
    string IdReview,
    string IdCliente,
    string IdProducto,
    string Fecha,
    string Comentario,
    string Rating)
{
    public const string FileName = "web_reviews.csv";
    public static readonly string[] Headers = ["IdReview", "IdCliente", "IdProducto", "Fecha", "Comentario", "Rating"];

    public static ResenaWebCsv From(CsvRow row) => new(
        row["IdReview"], row["IdCliente"], row["IdProducto"], row["Fecha"], row["Comentario"], row["Rating"]);
}
