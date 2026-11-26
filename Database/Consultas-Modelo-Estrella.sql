USE AnalisisOpinionesDW;
GO

-- 1. Total de opiniones procesadas
SELECT COUNT(*) AS TotalOpiniones
FROM dbo.FactOpinion;

-- 2. Promedio general de satisfacción
SELECT AVG(CAST(PuntajeSatisfaccion AS DECIMAL(10,2))) AS PromedioSatisfaccion
FROM dbo.FactOpinion
WHERE PuntajeSatisfaccion IS NOT NULL;

-- 3. Cantidad de opiniones por canal
SELECT
    fu.Canal,
    COUNT(*) AS TotalOpiniones
FROM dbo.FactOpinion f
INNER JOIN dbo.DimFuente fu ON fu.FuenteKey = f.FuenteKey
GROUP BY fu.Canal
ORDER BY TotalOpiniones DESC;

-- 4. Porcentaje de opiniones por sentimiento
SELECT
    s.Clasificacion,
    COUNT(*) AS TotalOpiniones,
    CAST(COUNT(*) * 100.0 / SUM(COUNT(*)) OVER () AS DECIMAL(6,2)) AS Porcentaje
FROM dbo.FactOpinion f
INNER JOIN dbo.DimSentimiento s ON s.SentimientoKey = f.SentimientoKey
GROUP BY s.Clasificacion
ORDER BY TotalOpiniones DESC;

-- 5. Producto con mayor número de comentarios
SELECT TOP 1
    p.IdProductoOrigen,
    p.Nombre,
    COUNT(*) AS TotalComentarios
FROM dbo.FactOpinion f
INNER JOIN dbo.DimProducto p ON p.ProductoKey = f.ProductoKey
GROUP BY p.IdProductoOrigen, p.Nombre
ORDER BY TotalComentarios DESC;

-- 6. Productos con mejor calificación promedio
SELECT TOP 10
    p.IdProductoOrigen,
    p.Nombre,
    AVG(CAST(f.PuntajeSatisfaccion AS DECIMAL(10,2))) AS Promedio
FROM dbo.FactOpinion f
INNER JOIN dbo.DimProducto p ON p.ProductoKey = f.ProductoKey
WHERE f.PuntajeSatisfaccion IS NOT NULL
GROUP BY p.IdProductoOrigen, p.Nombre
ORDER BY Promedio DESC;

-- 7. Productos con más opiniones negativas
SELECT TOP 10
    p.IdProductoOrigen,
    p.Nombre,
    COUNT(*) AS OpinionesNegativas
FROM dbo.FactOpinion f
INNER JOIN dbo.DimProducto p ON p.ProductoKey = f.ProductoKey
INNER JOIN dbo.DimSentimiento s ON s.SentimientoKey = f.SentimientoKey
WHERE s.Clasificacion = N'Negativa'
GROUP BY p.IdProductoOrigen, p.Nombre
ORDER BY OpinionesNegativas DESC;

-- 8. Tendencia mensual de satisfacción
SELECT
    d.Anio,
    d.Mes,
    d.NombreMes,
    COUNT(*) AS TotalOpiniones,
    AVG(CAST(f.PuntajeSatisfaccion AS DECIMAL(10,2))) AS PromedioSatisfaccion
FROM dbo.FactOpinion f
INNER JOIN dbo.DimFecha d ON d.FechaKey = f.FechaKey
GROUP BY d.Anio, d.Mes, d.NombreMes
ORDER BY d.Anio, d.Mes;

-- 9. Porcentaje de satisfacción por producto
SELECT
    p.IdProductoOrigen,
    p.Nombre,
    CAST(
        SUM(CASE WHEN s.Clasificacion = N'Positiva' THEN 1 ELSE 0 END) * 100.0 /
        NULLIF(COUNT(*), 0)
        AS DECIMAL(6,2)
    ) AS PorcentajeSatisfaccion
FROM dbo.FactOpinion f
INNER JOIN dbo.DimProducto p ON p.ProductoKey = f.ProductoKey
INNER JOIN dbo.DimSentimiento s ON s.SentimientoKey = f.SentimientoKey
GROUP BY p.IdProductoOrigen, p.Nombre
ORDER BY PorcentajeSatisfaccion DESC;

-- 10. Clientes que realizan más comentarios
SELECT TOP 10
    c.IdClienteOrigen,
    c.Nombre,
    COUNT(*) AS TotalOpiniones
FROM dbo.FactOpinion f
INNER JOIN dbo.DimCliente c ON c.ClienteKey = f.ClienteKey
WHERE c.IdClienteOrigen <> 0
GROUP BY c.IdClienteOrigen, c.Nombre
ORDER BY TotalOpiniones DESC;

-- 11. Comparación de tono entre canales
SELECT
    fu.Canal,
    s.Clasificacion,
    COUNT(*) AS TotalOpiniones,
    CAST(
        COUNT(*) * 100.0 /
        SUM(COUNT(*)) OVER (PARTITION BY fu.Canal)
        AS DECIMAL(6,2)
    ) AS PorcentajeEnCanal
FROM dbo.FactOpinion f
INNER JOIN dbo.DimFuente fu ON fu.FuenteKey = f.FuenteKey
INNER JOIN dbo.DimSentimiento s ON s.SentimientoKey = f.SentimientoKey
GROUP BY fu.Canal, s.Clasificacion
ORDER BY fu.Canal, TotalOpiniones DESC;

-- 12. Comprobación de integridad referencial
SELECT COUNT(*) AS OpinionesConReferenciasInvalidas
FROM dbo.FactOpinion f
LEFT JOIN dbo.DimCliente c ON c.ClienteKey = f.ClienteKey
LEFT JOIN dbo.DimProducto p ON p.ProductoKey = f.ProductoKey
LEFT JOIN dbo.DimFecha d ON d.FechaKey = f.FechaKey
LEFT JOIN dbo.DimFuente fu ON fu.FuenteKey = f.FuenteKey
LEFT JOIN dbo.DimSentimiento s ON s.SentimientoKey = f.SentimientoKey
LEFT JOIN dbo.DimEvento e ON e.EventoKey = f.EventoKey
WHERE c.ClienteKey IS NULL
   OR p.ProductoKey IS NULL
   OR d.FechaKey IS NULL
   OR fu.FuenteKey IS NULL
   OR s.SentimientoKey IS NULL
   OR (f.EventoKey IS NOT NULL AND e.EventoKey IS NULL);

-- 13. Análisis por segmento cuando se disponga de esos atributos
SELECT
    c.Pais,
    c.TipoCliente,
    CASE
        WHEN c.Edad BETWEEN 18 AND 25 THEN N'18-25'
        WHEN c.Edad BETWEEN 26 AND 40 THEN N'26-40'
        WHEN c.Edad BETWEEN 41 AND 60 THEN N'41-60'
        WHEN c.Edad > 60 THEN N'61 o más'
        ELSE N'Sin edad'
    END AS GrupoEdad,
    COUNT(*) AS TotalOpiniones,
    AVG(CAST(f.PuntajeSatisfaccion AS DECIMAL(10,2))) AS PromedioSatisfaccion
FROM dbo.FactOpinion f
INNER JOIN dbo.DimCliente c ON c.ClienteKey = f.ClienteKey
WHERE c.Pais IS NOT NULL OR c.TipoCliente IS NOT NULL OR c.Edad IS NOT NULL
GROUP BY
    c.Pais,
    c.TipoCliente,
    CASE
        WHEN c.Edad BETWEEN 18 AND 25 THEN N'18-25'
        WHEN c.Edad BETWEEN 26 AND 40 THEN N'26-40'
        WHEN c.Edad BETWEEN 41 AND 60 THEN N'41-60'
        WHEN c.Edad > 60 THEN N'61 o más'
        ELSE N'Sin edad'
    END
ORDER BY TotalOpiniones DESC;
