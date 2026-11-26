using System.Text;
using AnalisisOpiniones.Models;

namespace AnalisisOpiniones.Services;

public static class RejectionReportWriter
{
    public static async Task<string?> WriteAsync(
        EtlSummary summary,
        string logDirectory,
        CancellationToken cancellationToken = default)
    {
        if (summary.Rejections.Count == 0)
            return null;

        Directory.CreateDirectory(logDirectory);
        var path = Path.Combine(logDirectory, $"rechazos-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        await using var writer = new StreamWriter(path, false, new UTF8Encoding(true));
        await writer.WriteLineAsync("Archivo,NumeroFila,Campo,Valor,Motivo,DatosOriginales");

        foreach (var rejection in summary.Rejections)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var values = new[]
            {
                rejection.FileName,
                rejection.RowNumber.ToString(),
                rejection.Field,
                rejection.Value ?? string.Empty,
                rejection.Reason,
                rejection.RawData
            };
            await writer.WriteLineAsync(string.Join(',', values.Select(Escape)));
        }

        return Path.GetFullPath(path);
    }

    private static string Escape(string value) =>
        $"\"{value.Replace("\"", "\"\"")}\"";
}
