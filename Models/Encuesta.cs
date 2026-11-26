namespace AnalisisOpiniones.Models;

public sealed record Encuesta(
    string IdOpinion,
    int? IdCliente,
    int IdProducto,
    DateOnly Fecha,
    string Comentario,
    string? Clasificacion,
    byte? PuntajeSatisfaccion,
    string Fuente);
