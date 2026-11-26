using AnalisisOpiniones.Csvs;
using AnalisisOpiniones.Models.Configurations;
using AnalisisOpiniones.Services;
using Microsoft.Data.SqlClient;

Console.OutputEncoding = System.Text.Encoding.UTF8;

try
{
    var options = EtlOptions.Load(args);
    if (options.ShowHelp)
    {
        Console.WriteLine(EtlOptions.HelpText);
        return 0;
    }

    var appService = new AppService(options);
    return await appService.RunAsync();
}
catch (EtlConfigurationException ex)
{
    Console.Error.WriteLine($"Error de configuración: {ex.Message}");
    Console.Error.WriteLine("Use --help para ver las opciones disponibles.");
    return 2;
}
catch (CsvStructureException ex)
{
    Console.Error.WriteLine($"Estructura CSV inválida: {ex.Message}");
    return 3;
}
catch (SqlException ex)
{
    Console.Error.WriteLine($"No fue posible completar la carga en SQL Server: {ex.Message}");
    Console.Error.WriteLine("Verifique la conexión y ejecute primero Database/Script-BaseDatos.sql.");
    return 4;
}
catch (IOException ex)
{
    Console.Error.WriteLine($"Error al leer o escribir archivos: {ex.Message}");
    return 5;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error no controlado: {ex.Message}");
    return 99;
}
