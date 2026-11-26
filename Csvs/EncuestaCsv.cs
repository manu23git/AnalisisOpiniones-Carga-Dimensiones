namespace AnalisisOpiniones.Csvs;

public sealed record EncuestaCsv(
    string IdOpinion,
    string IdCliente,
    string IdProducto,
    string Fecha,
    string Comentario,
    string Clasificacion,
    string PuntajeSatisfaccion,
    string Fuente)
{
    public const string FileName = "surveys_part1.csv";
    public static readonly string[] Headers =
        ["IdOpinion", "IdCliente", "IdProducto", "Fecha", "Comentario", "Clasificación", "PuntajeSatisfacción", "Fuente"];

    public static EncuestaCsv From(CsvRow row) => new(
        row["IdOpinion"], row["IdCliente"], row["IdProducto"], row["Fecha"],
        row["Comentario"], row["Clasificación"], row["PuntajeSatisfacción"], row["Fuente"]);
}
