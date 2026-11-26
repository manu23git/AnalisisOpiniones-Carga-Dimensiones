namespace AnalisisOpiniones.Csvs;

public sealed record FuenteDatoCsv(string IdFuente, string TipoFuente, string FechaCarga)
{
    public const string FileName = "fuente_datos.csv";
    public static readonly string[] Headers = ["IdFuente", "TipoFuente", "FechaCarga"];

    public static FuenteDatoCsv From(CsvRow row) => new(row["IdFuente"], row["TipoFuente"], row["FechaCarga"]);
}
