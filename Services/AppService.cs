using AnalisisOpiniones.Daos;
using AnalisisOpiniones.Models.Configurations;
using AnalisisOpiniones.Models;

namespace AnalisisOpiniones.Services;

public sealed class AppService(EtlOptions options)
{
    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        PrintExecutionMode();

        var processor = new EtlProcessor(options);
        var execution = await processor.PrepareAsync(cancellationToken);
        AnalyticsLoadSummary? analyticsSummary = null;

        if (!options.ValidateOnly)
        {
            if (!options.AnalyticsOnly)
            {
                await using var dao = new EtlDao(options.ConnectionString!);
                await dao.OpenAsync(cancellationToken);
                await processor.LoadAsync(execution, dao, cancellationToken);
            }

            if (options.LoadAnalytics)
            {
                await using var analyticsDao = new AnalyticsDao(options.AnalyticsConnectionString!);
                await analyticsDao.OpenAsync(cancellationToken);
                analyticsSummary = await new AnalyticsEtlService().LoadAsync(
                    execution.Data,
                    analyticsDao,
                    cancellationToken);
            }
        }

        var reportPath = await RejectionReportWriter.WriteAsync(
            execution.Summary,
            options.LogDirectory,
            cancellationToken);

        execution.Summary.Print(options.ValidateOnly);
        analyticsSummary?.Print();
        if (reportPath is not null)
            Console.WriteLine($"Detalle de rechazos: {reportPath}");

        return execution.Summary.HasFatalError ? 1 : 0;
    }

    private void PrintExecutionMode()
    {
        Console.WriteLine("ETL - Sistema de Análisis de Opiniones");
        Console.WriteLine($"Directorio de datos: {options.DataDirectory}");
        Console.WriteLine($"Modo: {(options.ValidateOnly ? "solo validación" : options.AnalyticsOnly ? "solo modelo analítico" : "carga a SQL Server")}");
        Console.WriteLine($"Referencias ausentes: {(options.CreateMissingReferences ? "crear miembros inferidos" : "rechazar registro")}");
        Console.WriteLine($"Modelo analítico: {(options.LoadAnalytics ? "habilitado" : "omitido")}");
        Console.WriteLine();
    }
}
