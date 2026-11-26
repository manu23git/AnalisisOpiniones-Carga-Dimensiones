namespace AnalisisOpiniones.Csvs;

public sealed record ProductoCsv(string IdProducto, string Nombre, string Categoria)
{
    public const string FileName = "products.csv";
    public static readonly string[] Headers = ["IdProducto", "Nombre", "Categoría"];

    public static ProductoCsv From(CsvRow row) => new(row["IdProducto"], row["Nombre"], row["Categoría"]);
}
