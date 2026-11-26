using System.Text;
using System.Text.Json;

namespace AnalisisOpiniones.Csvs;

public sealed class CsvRecordReader
{
    public async Task<IReadOnlyList<CsvRow>> ReadAsync(
        string path,
        IReadOnlyList<string> expectedHeaders,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path))
            throw new CsvStructureException($"No se encontró el archivo requerido '{path}'.");

        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true);
        using var reader = new StreamReader(stream, new UTF8Encoding(false, true), true);
        var parsedRows = await ParseAsync(reader, path, cancellationToken);

        if (parsedRows.Count == 0)
            throw new CsvStructureException($"El archivo '{path}' está vacío.");

        var headers = parsedRows[0].Values
            .Select((value, index) => index == 0 ? value.TrimStart('\uFEFF').Trim() : value.Trim())
            .ToArray();

        ValidateHeaders(path, headers, expectedHeaders);
        var result = new List<CsvRow>(Math.Max(parsedRows.Count - 1, 0));

        for (var index = 1; index < parsedRows.Count; index++)
        {
            var parsed = parsedRows[index];
            if (parsed.Values.Count == 1 && string.IsNullOrWhiteSpace(parsed.Values[0]))
                continue;

            if (parsed.Values.Count != headers.Length)
            {
                throw new CsvStructureException(
                    $"'{path}', fila {parsed.RowNumber}: se esperaban {headers.Length} columnas y se encontraron {parsed.Values.Count}.");
            }

            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var fieldIndex = 0; fieldIndex < headers.Length; fieldIndex++)
                fields.Add(headers[fieldIndex], parsed.Values[fieldIndex]);

            result.Add(new CsvRow(parsed.RowNumber, fields, JsonSerializer.Serialize(fields)));
        }

        return result;
    }

    private static void ValidateHeaders(string path, string[] actual, IReadOnlyList<string> expected)
    {
        if (actual.Length != expected.Count)
        {
            throw new CsvStructureException(
                $"'{path}': encabezado inválido. Esperado: {string.Join(", ", expected)}. Recibido: {string.Join(", ", actual)}.");
        }

        for (var index = 0; index < expected.Count; index++)
        {
            if (!string.Equals(actual[index], expected[index], StringComparison.OrdinalIgnoreCase))
            {
                throw new CsvStructureException(
                    $"'{path}': la columna {index + 1} debe ser '{expected[index]}' y se recibió '{actual[index]}'.");
            }
        }

        if (actual.Distinct(StringComparer.OrdinalIgnoreCase).Count() != actual.Length)
            throw new CsvStructureException($"'{path}': el encabezado contiene columnas duplicadas.");
    }

    private static async Task<List<ParsedRow>> ParseAsync(
        TextReader reader,
        string path,
        CancellationToken cancellationToken)
    {
        var rows = new List<ParsedRow>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var physicalLine = 1;
        var rowStartLine = 1;
        var buffer = new char[1];

        while (await reader.ReadAsync(buffer.AsMemory(0, 1), cancellationToken) > 0)
        {
            var character = buffer[0];
            if (inQuotes)
            {
                if (character == '"')
                {
                    if (reader.Peek() == '"')
                    {
                        await reader.ReadAsync(buffer.AsMemory(0, 1), cancellationToken);
                        field.Append('"');
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(character);
                    if (character == '\n')
                        physicalLine++;
                }
                continue;
            }

            switch (character)
            {
                case '"' when field.Length == 0:
                    inQuotes = true;
                    break;
                case '"':
                    throw new CsvStructureException($"'{path}', fila {physicalLine}: comilla inesperada.");
                case ',':
                    fields.Add(field.ToString());
                    field.Clear();
                    break;
                case '\r':
                    if (reader.Peek() == '\n')
                        await reader.ReadAsync(buffer.AsMemory(0, 1), cancellationToken);
                    AddRow(rows, fields, field, rowStartLine);
                    physicalLine++;
                    rowStartLine = physicalLine;
                    break;
                case '\n':
                    AddRow(rows, fields, field, rowStartLine);
                    physicalLine++;
                    rowStartLine = physicalLine;
                    break;
                default:
                    field.Append(character);
                    break;
            }
        }

        if (inQuotes)
            throw new CsvStructureException($"'{path}', fila {rowStartLine}: campo entre comillas sin cerrar.");

        if (field.Length > 0 || fields.Count > 0)
            AddRow(rows, fields, field, rowStartLine);

        return rows;
    }

    private static void AddRow(List<ParsedRow> rows, List<string> fields, StringBuilder field, int rowNumber)
    {
        fields.Add(field.ToString());
        field.Clear();
        rows.Add(new ParsedRow(rowNumber, [.. fields]));
        fields.Clear();
    }

    private sealed record ParsedRow(int RowNumber, IReadOnlyList<string> Values);
}

public sealed class CsvRow(int rowNumber, IReadOnlyDictionary<string, string> fields, string rawData)
{
    public int RowNumber { get; } = rowNumber;
    public string RawData { get; } = rawData;
    public string this[string field] => fields[field];
}

public sealed class CsvStructureException(string message) : Exception(message);
