USE AnalisisOpinionesDW;
GO

-- 1. Total de hechos por tipo de origen.
SELECT TipoOrigen, COUNT(*) AS OpinionesCargadas
FROM dbo.FactOpinion
GROUP BY TipoOrigen
ORDER BY TipoOrigen;

-- 2. Muestra de hechos con sus dimensiones.
SELECT TOP (20)
    f.OpinionKey,
    f.TipoOrigen,
    f.IdOpinionOrigen,
    c.IdClienteOrigen,
    p.IdProductoOrigen,
    d.Fecha,
    fu.Canal,
    fu.Plataforma,
    s.Clasificacion,
    f.PuntajeSatisfaccion,
    f.CantidadOpinion
FROM dbo.FactOpinion AS f
JOIN dbo.DimCliente AS c ON c.ClienteKey = f.ClienteKey
JOIN dbo.DimProducto AS p ON p.ProductoKey = f.ProductoKey
JOIN dbo.DimFecha AS d ON d.FechaKey = f.FechaKey
JOIN dbo.DimFuente AS fu ON fu.FuenteKey = f.FuenteKey
JOIN dbo.DimSentimiento AS s ON s.SentimientoKey = f.SentimientoKey
ORDER BY f.OpinionKey;

-- 3. Debe devolver 0. La restricción UNIQUE refuerza esta comprobación.
SELECT COUNT(*) AS GruposDuplicados
FROM
(
    SELECT TipoOrigen, IdOpinionOrigen
    FROM dbo.FactOpinion
    GROUP BY TipoOrigen, IdOpinionOrigen
    HAVING COUNT(*) > 1
) AS duplicados;

-- 4. Debe devolver 0: todas las claves de dimensión deben existir.
SELECT COUNT(*) AS ReferenciasInvalidas
FROM dbo.FactOpinion AS f
LEFT JOIN dbo.DimCliente AS c ON c.ClienteKey = f.ClienteKey
LEFT JOIN dbo.DimProducto AS p ON p.ProductoKey = f.ProductoKey
LEFT JOIN dbo.DimFecha AS d ON d.FechaKey = f.FechaKey
LEFT JOIN dbo.DimFuente AS fu ON fu.FuenteKey = f.FuenteKey
LEFT JOIN dbo.DimSentimiento AS s ON s.SentimientoKey = f.SentimientoKey
LEFT JOIN dbo.DimEvento AS e ON e.EventoKey = f.EventoKey
WHERE c.ClienteKey IS NULL
   OR p.ProductoKey IS NULL
   OR d.FechaKey IS NULL
   OR fu.FuenteKey IS NULL
   OR s.SentimientoKey IS NULL
   OR (f.EventoKey IS NOT NULL AND e.EventoKey IS NULL);

-- 5. Reconciliación con la base transaccional: Pendientes debe ser 0.
WITH Origen AS
(
    SELECT 'Encuesta' AS TipoOrigen, IdOpinion AS IdOpinionOrigen
    FROM AnalisisOpinionesBD.dbo.surveys_part1
    UNION ALL
    SELECT 'Web', IdReview
    FROM AnalisisOpinionesBD.dbo.web_reviews
    UNION ALL
    SELECT 'Red social', IdComment
    FROM AnalisisOpinionesBD.dbo.social_comments
)
SELECT
    o.TipoOrigen,
    COUNT(*) AS RegistrosOrigen,
    COUNT(f.OpinionKey) AS HechosEncontrados,
    COUNT(*) - COUNT(f.OpinionKey) AS Pendientes
FROM Origen AS o
LEFT JOIN dbo.FactOpinion AS f
    ON f.TipoOrigen = o.TipoOrigen
   AND f.IdOpinionOrigen = o.IdOpinionOrigen
GROUP BY o.TipoOrigen
ORDER BY o.TipoOrigen;

-- 6. El grano es una opinión por fila; la medida siempre vale 1.
SELECT COUNT(*) AS TotalHechos, SUM(CAST(CantidadOpinion AS BIGINT)) AS TotalOpiniones
FROM dbo.FactOpinion;
