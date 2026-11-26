namespace AnalisisOpiniones.Models;

public sealed record Producto(int IdProducto, string Nombre, string? Categoria, bool EsInferido = false);
