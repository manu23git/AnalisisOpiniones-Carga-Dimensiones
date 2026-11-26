namespace AnalisisOpiniones.Models;

public sealed record ResenaWeb(
    string IdReview,
    int? IdCliente,
    int IdProducto,
    DateOnly Fecha,
    string Comentario,
    byte? Rating);
