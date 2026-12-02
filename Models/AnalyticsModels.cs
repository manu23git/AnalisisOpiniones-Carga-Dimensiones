namespace AnalisisOpiniones.Models;

public sealed record AnalyticsFact(
    string TipoOrigen,
    string IdOpinionOrigen,
    int ClienteKey,
    int ProductoKey,
    int FechaKey,
    int FuenteKey,
    byte SentimientoKey,
    string Comentario,
    byte? PuntajeSatisfaccion);

public sealed class AnalyticsLoadSummary
{
    public int Clientes { get; set; }
    public int Productos { get; set; }
    public int Fechas { get; set; }
    public int Fuentes { get; set; }
    public int OpinionesProcesadas { get; set; }
    public int OpinionesCandidatas { get; set; }
    public int OpinionesInsertadas { get; set; }
    public int OpinionesOmitidas { get; set; }

    public void Print()
    {
        Console.WriteLine();
        Console.WriteLine("RESUMEN DE CARGA ANALÍTICA");
        Console.WriteLine(new string('=', 54));
        Console.WriteLine($"Clientes preparados:       {Clientes,8}");
        Console.WriteLine($"Productos preparados:      {Productos,8}");
        Console.WriteLine($"Fechas preparadas:         {Fechas,8}");
        Console.WriteLine($"Fuentes preparadas:        {Fuentes,8}");
        Console.WriteLine($"Opiniones procesadas:      {OpinionesProcesadas,8}");
        Console.WriteLine($"Opiniones pendientes:      {OpinionesCandidatas,8}");
        Console.WriteLine($"Opiniones insertadas:      {OpinionesInsertadas,8}");
        Console.WriteLine($"Opiniones omitidas:        {OpinionesOmitidas,8}");
        Console.WriteLine();
    }
}
