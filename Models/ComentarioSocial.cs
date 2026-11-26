namespace AnalisisOpiniones.Models;

public sealed record ComentarioSocial(
    string IdComment,
    int? IdCliente,
    int IdProducto,
    string Fuente,
    DateOnly Fecha,
    string Comentario);
