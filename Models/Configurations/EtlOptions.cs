using System.Text.Json;

namespace AnalisisOpiniones.Models.Configurations;

public sealed class EtlOptions
{
    public string? ConnectionString { get; private init; }
    public string? AnalyticsConnectionString { get; private init; }
    public string DataDirectory { get; private init; } = string.Empty;
    public string LogDirectory { get; private init; } = string.Empty;
    public bool CreateMissingReferences { get; private init; }
    public bool LoadAnalytics { get; private init; }
    public bool AnalyticsOnly { get; private init; }
    public bool ValidateOnly { get; private init; }
    public bool ShowHelp { get; private init; }

    public static string HelpText => """
        Uso:
          dotnet run -- [opciones]

        Opciones:
          --data-dir <ruta>           Directorio que contiene los seis archivos CSV.
          --connection-string <valor> Cadena de conexión de SQL Server.
          --analytics-connection <v>  Cadena de conexión del modelo analítico.
          --log-dir <ruta>            Directorio para el reporte local de rechazos.
          --validate-only             Valida y transforma sin conectarse a la base de datos.
          --strict-references         Rechaza FK ausentes en lugar de crear miembros inferidos.
          --create-missing-references Crea miembros inferidos para FK ausentes (predeterminado).
          --skip-analytics            Omite la carga del modelo estrella.
          --analytics-only            Carga solo el modelo estrella desde los CSV validados.
          --help                      Muestra esta ayuda.

        Variables de entorno equivalentes:
          ETL_CONNECTION_STRING, ETL_ANALYTICS_CONNECTION_STRING,
          ETL_DATA_DIRECTORY, ETL_LOG_DIRECTORY
        """;

    public static EtlOptions Load(string[] args)
    {
        var settings = ReadSettings();
        string? connectionString = Environment.GetEnvironmentVariable("ETL_CONNECTION_STRING")
                                   ?? settings.ConnectionString;
        string? analyticsConnectionString = Environment.GetEnvironmentVariable("ETL_ANALYTICS_CONNECTION_STRING")
                                            ?? settings.AnalyticsConnectionString;
        var dataDirectory = Environment.GetEnvironmentVariable("ETL_DATA_DIRECTORY")
                            ?? settings.DataDirectory
                            ?? "Datos";
        var logDirectory = Environment.GetEnvironmentVariable("ETL_LOG_DIRECTORY")
                           ?? settings.LogDirectory
                           ?? "logs";
        var createMissingReferences = settings.CreateMissingReferences ?? true;
        var loadAnalytics = settings.LoadAnalytics ?? true;
        var validateOnly = false;
        var analyticsOnly = false;
        var showHelp = false;

        for (var index = 0; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--data-dir":
                    dataDirectory = RequireValue(args, ref index, "--data-dir");
                    break;
                case "--connection-string":
                    connectionString = RequireValue(args, ref index, "--connection-string");
                    break;
                case "--analytics-connection":
                    analyticsConnectionString = RequireValue(args, ref index, "--analytics-connection");
                    break;
                case "--log-dir":
                    logDirectory = RequireValue(args, ref index, "--log-dir");
                    break;
                case "--validate-only":
                    validateOnly = true;
                    break;
                case "--strict-references":
                    createMissingReferences = false;
                    break;
                case "--create-missing-references":
                    createMissingReferences = true;
                    break;
                case "--skip-analytics":
                    loadAnalytics = false;
                    break;
                case "--analytics-only":
                    analyticsOnly = true;
                    break;
                case "--help" or "-h" or "/?":
                    showHelp = true;
                    break;
                default:
                    throw new EtlConfigurationException($"Opción desconocida: {args[index]}");
            }
        }

        var resolvedDataDirectory = ResolveDataDirectory(dataDirectory);
        var resolvedLogDirectory = Path.GetFullPath(logDirectory);

        if (!showHelp && !Directory.Exists(resolvedDataDirectory))
            throw new EtlConfigurationException($"No existe el directorio de datos '{resolvedDataDirectory}'.");

        if (analyticsOnly && !loadAnalytics)
            throw new EtlConfigurationException("--analytics-only no se puede combinar con --skip-analytics.");

        if (analyticsOnly && validateOnly)
            throw new EtlConfigurationException("--analytics-only no se puede combinar con --validate-only.");

        if (!showHelp && !validateOnly && !analyticsOnly && string.IsNullOrWhiteSpace(connectionString))
            throw new EtlConfigurationException("Debe configurar ConnectionString o ETL_CONNECTION_STRING.");

        if (!showHelp && !validateOnly && loadAnalytics && string.IsNullOrWhiteSpace(analyticsConnectionString))
            throw new EtlConfigurationException("Debe configurar AnalyticsConnectionString o usar --skip-analytics.");

        return new EtlOptions
        {
            ConnectionString = connectionString,
            AnalyticsConnectionString = analyticsConnectionString,
            DataDirectory = resolvedDataDirectory,
            LogDirectory = resolvedLogDirectory,
            CreateMissingReferences = createMissingReferences,
            LoadAnalytics = loadAnalytics,
            AnalyticsOnly = analyticsOnly,
            ValidateOnly = validateOnly,
            ShowHelp = showHelp
        };
    }

    private static string RequireValue(string[] args, ref int index, string option)
    {
        if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
            throw new EtlConfigurationException($"Falta el valor de {option}.");
        return args[index];
    }

    private static string ResolveDataDirectory(string dataDirectory)
    {
        if (Path.IsPathRooted(dataDirectory))
            return Path.GetFullPath(dataDirectory);

        var candidates = new[]
        {
            Path.GetFullPath(dataDirectory, Directory.GetCurrentDirectory()),
            Path.GetFullPath(dataDirectory, AppContext.BaseDirectory)
        };

        return candidates.FirstOrDefault(Directory.Exists) ?? candidates[0];
    }

    private static SettingsFile ReadSettings()
    {
        var candidates = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json"),
            Path.Combine(AppContext.BaseDirectory, "appsettings.json")
        };
        var path = candidates.FirstOrDefault(File.Exists);
        if (path is null)
            return new SettingsFile();

        try
        {
            return JsonSerializer.Deserialize<SettingsFile>(File.ReadAllText(path), new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            }) ?? new SettingsFile();
        }
        catch (JsonException ex)
        {
            throw new EtlConfigurationException($"El archivo '{path}' no contiene JSON válido: {ex.Message}");
        }
    }

    private sealed class SettingsFile
    {
        public string? ConnectionString { get; init; }
        public string? AnalyticsConnectionString { get; init; }
        public string? DataDirectory { get; init; }
        public string? LogDirectory { get; init; }
        public bool? CreateMissingReferences { get; init; }
        public bool? LoadAnalytics { get; init; }
    }
}

public sealed class EtlConfigurationException(string message) : Exception(message);
