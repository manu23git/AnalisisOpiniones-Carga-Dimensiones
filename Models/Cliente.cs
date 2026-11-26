namespace AnalisisOpiniones.Models;

public sealed record Cliente(int IdCliente, string Nombre, string? Email, bool EsInferido = false);
