# Guía para preparar las evidencias

Las capturas deben realizarse después de ejecutar el proyecto en tu propia instancia de SQL Server. No se incluyen imágenes con resultados inventados.

## Capturas recomendadas

1. `01-bases-creadas.png`
   - Explorador de objetos de SQL Server Management Studio.
   - Deben verse `AnalisisOpinionesBD` y `AnalisisOpinionesDW`.

2. `02-compilacion.png`
   - Salida de Visual Studio con `0 errores` y `0 advertencias`.
   - Esta captura demuestra que el proyecto compila, pero no sustituye la ejecución del ETL.

3. `03-resumen-etl.png`
   - Consola al terminar la aplicación.
   - Deben verse los registros procesados, insertados, omitidos y rechazados.
   - Incluye también el bloque `RESUMEN DE CARGA ANALÍTICA`.

4. `04-dimensiones-pobladas.png`
   - Ejecuta en SSMS:

   ```sql
   USE AnalisisOpinionesDW;

   SELECT TOP 20 * FROM dbo.DimCliente;
   SELECT TOP 20 * FROM dbo.DimProducto;
   SELECT TOP 20 * FROM dbo.DimFecha;
   SELECT TOP 20 * FROM dbo.DimFuente;
   SELECT * FROM dbo.DimSentimiento;
   ```

5. `05-tabla-hechos.png`
   - Ejecuta en SSMS:

   ```sql
   USE AnalisisOpinionesDW;

   SELECT TOP 20
       OpinionKey,
       TipoOrigen,
       IdOpinionOrigen,
       ClienteKey,
       ProductoKey,
       FechaKey,
       FuenteKey,
       SentimientoKey,
       PuntajeSatisfaccion
   FROM dbo.FactOpinion
   ORDER BY OpinionKey;
   ```

6. `06-consultas-analiticas.png`
   - Abre `Database/Consultas-Modelo-Estrella.sql`.
   - Ejecuta al menos cinco consultas y captura el SQL junto con sus resultados.
   - Se recomiendan las consultas 1, 3, 4, 6 y 8.

7. `07-integridad-referencial.png`
   - Ejecuta la consulta 12 del archivo de consultas.
   - El resultado esperado es `OpinionesConReferenciasInvalidas = 0`.

## Revisión antes de entregar

- Verifica que las capturas sean legibles y muestren el nombre de la base activa.
- No recortes los encabezados de columnas ni el resultado principal.
- Incluye el diagrama `Diagramas/Modelo-Estrella-Opiniones.png`.
- Entrega el proyecto completo, el script único de base de datos, las consultas, el informe PDF y las evidencias.

## Carga de hechos

1. Ejecuta `dotnet run -- --analytics-only` en la raíz del proyecto y captura el resumen de carga analítica. En la primera carga deben verse las opiniones insertadas; si ya cargaste los 900 hechos, una segunda ejecución debe mostrar cero pendientes e insertados y 900 omitidos.
2. Abre `Database/Verificacion-Carga-Hechos.sql` en SSMS y captura el recuento por origen, la muestra de `FactOpinion`, el resultado de duplicados y el de integridad referencial. Los dos últimos deben ser cero.
3. Incorpora esas capturas y una descripción breve del filtro de opiniones pendientes al PDF de la entrega de dimensiones. Conserva las capturas originales de dimensiones.
