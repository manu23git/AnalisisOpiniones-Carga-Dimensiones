namespace AnalisisOpiniones.Models;

public sealed class EtlSummary
{
    private readonly Dictionary<string, FileLoadResult> _files = new(StringComparer.OrdinalIgnoreCase);

    public DateTime StartedAtUtc { get; } = DateTime.UtcNow;
    public DateTime? FinishedAtUtc { get; set; }
    public long? DatabaseRunId { get; set; }
    public bool HasFatalError { get; set; }
    public List<Rejection> Rejections { get; } = [];
    public IReadOnlyCollection<FileLoadResult> Files => _files.Values;

    public FileLoadResult For(string fileName)
    {
        if (_files.TryGetValue(fileName, out var result))
            return result;

        result = new FileLoadResult(fileName);
        _files.Add(fileName, result);
        return result;
    }

    public void Reject(RowContext context, string field, string? value, string reason, bool duplicate = false)
    {
        var result = For(context.FileName);
        result.Rejected++;
        if (duplicate)
            result.Duplicates++;

        Rejections.Add(new Rejection(
            context.FileName,
            context.RowNumber,
            field,
            value,
            reason,
            context.RawData));
    }

    public void Print(bool validateOnly)
    {
        FinishedAtUtc ??= DateTime.UtcNow;
        var title = validateOnly ? "RESUMEN DE VALIDACIÓN" : "RESUMEN DE CARGA";
        Console.WriteLine();
        Console.WriteLine(title);
        Console.WriteLine(new string('=', 103));
        Console.WriteLine($"{"Archivo",-27} {"Procesados",10} {"Válidos",8} {"Insertados",10} {"Omitidos",9} {"Duplicados",10} {"Rechazados",10}");
        Console.WriteLine(new string('-', 103));

        foreach (var item in _files.Values)
        {
            Console.WriteLine($"{item.FileName,-27} {item.Processed,10} {item.Valid,8} {item.Inserted,10} {item.Skipped,9} {item.Duplicates,10} {item.Rejected,10}");
        }

        Console.WriteLine(new string('-', 103));
        Console.WriteLine($"{"TOTAL",-27} {_files.Values.Sum(x => x.Processed),10} {_files.Values.Sum(x => x.Valid),8} {_files.Values.Sum(x => x.Inserted),10} {_files.Values.Sum(x => x.Skipped),9} {_files.Values.Sum(x => x.Duplicates),10} {_files.Values.Sum(x => x.Rejected),10}");
        Console.WriteLine($"Duración: {(FinishedAtUtc.Value - StartedAtUtc).TotalSeconds:N2} segundos");
        if (DatabaseRunId.HasValue)
            Console.WriteLine($"Id de ejecución en base de datos: {DatabaseRunId}");
        Console.WriteLine();
    }
}

public sealed class FileLoadResult(string fileName)
{
    public string FileName { get; } = fileName;
    public int Processed { get; set; }
    public int Valid { get; set; }
    public int Inserted { get; set; }
    public int Skipped { get; set; }
    public int Duplicates { get; set; }
    public int Rejected { get; set; }
}

public sealed record Rejection(
    string FileName,
    int RowNumber,
    string Field,
    string? Value,
    string Reason,
    string RawData);

public sealed record EtlExecution(PreparedEtlData Data, EtlSummary Summary);

public enum InsertOutcome
{
    Inserted,
    Duplicate
}
