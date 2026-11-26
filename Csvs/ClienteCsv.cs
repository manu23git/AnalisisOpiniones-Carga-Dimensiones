namespace AnalisisOpiniones.Csvs;

public sealed record ClienteCsv(string IdCliente, string Nombre, string Email)
{
    public const string FileName = "clients.csv";
    public static readonly string[] Headers = ["IdCliente", "Nombre", "Email"];

    public static ClienteCsv From(CsvRow row) => new(row["IdCliente"], row["Nombre"], row["Email"]);
}
