# ETL para el Sistema de Análisis de Opiniones

Aplicación de consola en .NET 10 que valida, transforma y carga los seis CSV del proyecto en SQL Server. El proceso alimenta la base transaccional `AnalisisOpinionesBD` y el modelo dimensional `AnalisisOpinionesDW`. La carga es idempotente: una segunda ejecución reconoce las claves ya existentes y las omite sin duplicarlas.

## Requisitos cubiertos

| Requisito de la práctica | Implementación |
|---|---|
| Leer una fuente de datos | Lector CSV propio compatible con comas, comillas escapadas y campos multilínea. |
| Validar estructura | Verifica archivo, encabezados, orden y cantidad de columnas. |
| Limpiar/transformar | Recorta textos, normaliza emails y convierte `C007`/`P016` a claves enteras. |
| Campos y tipos válidos | Comprueba obligatorios, longitudes, enteros, email, fecha ISO y puntajes 1–5. |
| Duplicados | Detecta duplicados dentro del CSV y en la base de datos. |
| Integridad referencial | Carga primero maestros; en modo normal crea miembros inferidos auditables y en modo estricto rechaza las FK ausentes. |
| Excepciones | Manejo diferenciado de configuración, estructura CSV, filas inválidas, archivos y SQL Server. |
| Resumen | Muestra procesados, válidos, insertados, omitidos, duplicados y rechazados por archivo. |
| Auditoría | Guarda ejecuciones y rechazos en `etl_cargas`/`etl_rechazos`; genera además un CSV local de rechazos. |
| Procedimientos y vistas | Nueve procedimientos de carga/auditoría, tres vistas transaccionales y tres vistas del modelo estrella. |
| Modelo analítico | Esquema estrella con una tabla de hechos y seis dimensiones. |

## Preparación

1. Ejecute [Script-BaseDatos.sql](Database/Script-BaseDatos.sql) en SQL Server Management Studio. El mismo archivo crea `AnalisisOpinionesBD` y `AnalisisOpinionesDW`, junto con sus tablas, llaves, procedimientos, vistas e índices. Debe ejecutarse una sola vez sobre bases nuevas.

2. Ajuste `ConnectionString` y `AnalyticsConnectionString` en `appsettings.json`. Como alternativa, defina `ETL_CONNECTION_STRING` y `ETL_ANALYTICS_CONNECTION_STRING`.

3. Los seis CSV ya están incluidos en `Datos` y se copian automáticamente junto al ejecutable. Para usar otros archivos, pase su ubicación con `--data-dir`.

## Ejecución

Validar sin modificar SQL Server:

```powershell
dotnet run -- --validate-only --data-dir "C:\ruta\a\Datos"
```

Cargar en SQL Server, conservando las opiniones con referencias tardías mediante maestros inferidos:

```powershell
dotnet run -- --data-dir "C:\ruta\a\Datos"
```

La ejecución anterior carga primero la base transaccional y luego el modelo estrella. Para cargar únicamente la base transaccional:

```powershell
dotnet run -- --skip-analytics --data-dir "C:\ruta\a\Datos"
```

Para continuar la práctica de hechos sin repetir la carga transaccional:

```powershell
dotnet run -- --analytics-only --data-dir "C:\ruta\a\Datos"
```

Este modo valida los CSV y actualiza el modelo dimensional. Antes de cargar `FactOpinion`, compara por lotes los pares `(TipoOrigen, IdOpinionOrigen)` con los que ya existen en el DW. Solo prepara e inserta los hechos pendientes; si no hay ninguno, termina sin actualizar dimensiones. La restricción única de la tabla y la comprobación en el `INSERT` protegen contra duplicados. El resumen indica opiniones procesadas, pendientes, insertadas y omitidas. Para comprobar el resultado en SSMS, ejecute [Verificacion-Carga-Hechos.sql](Database/Verificacion-Carga-Hechos.sql).

Rechazar toda fila cuya FK no exista en los archivos maestros:

```powershell
dotnet run -- --validate-only --strict-references --data-dir "C:\ruta\a\Datos"
```

Consulte `dotnet run -- --help` para ver todas las opciones. Los parámetros tienen prioridad sobre las variables de entorno y `appsettings.json`.

## Hallazgo en los datos entregados

`clients.csv` contiene IDs 1–500 y `products.csv` IDs 1–200. Sin embargo, `surveys_part1.csv` referencia clientes hasta 9983 y productos hasta 997. Solo 6 de sus 500 filas tienen las dos FK presentes en los maestros originales.

Por eso el modo predeterminado usa el patrón de *late-arriving dimensions*: crea 465 clientes y 302 productos inferidos, con `EsInferido = 1`, y conserva las 500 encuestas. Esos registros no inventan atributos: usan nombres claramente pendientes y pueden reemplazarse cuando llegue el maestro real. Con `--strict-references` se rechazan 494 encuestas y se documenta cada causa.

Las claves `Cnnn` y `Pnnn` de `web_reviews.csv` y `social_comments.csv` sí se normalizan sin pérdida y todas encuentran su maestro.

## Modelo dimensional

`AnalisisOpinionesDW` usa el siguiente grano: **una fila de `FactOpinion` por opinión recibida**. Las dimensiones permiten analizar cada opinión por cliente, producto, fecha, fuente, sentimiento y, cuando exista esa información, evento.

- `DimCliente`: datos del cliente y atributos preparados para segmentación.
- `DimProducto`: nombre, categoría e identificador de origen.
- `DimFecha`: día, mes, trimestre, año y día de semana.
- `DimFuente`: canal y plataforma de procedencia.
- `DimSentimiento`: positiva, neutra, negativa o no clasificada.
- `DimEvento`: campañas o situaciones que puedan afectar las opiniones.
- `FactOpinion`: comentario, puntaje, cantidad, trazabilidad y claves foráneas.

El diagrama se encuentra en [Modelo-Estrella-Opiniones.png](Diagramas/Modelo-Estrella-Opiniones.png) y las consultas de análisis en [Consultas-Modelo-Estrella.sql](Database/Consultas-Modelo-Estrella.sql).

## Mejoras realizadas al script original

El script original necesitaba cambios para cumplir completamente la práctica:

- separa `CREATE DATABASE` en su propio lote y selecciona la base con `USE`;
- conserva PK/FK y agrega restricciones `CHECK` e índices sobre las relaciones principales;
- agrega auditoría de cargas y rechazos;
- agrega procedimientos almacenados usados realmente por la aplicación;
- agrega las vistas `vw_OpinionesUnificadas`, `vw_ResumenOpinionesProducto` y `vw_ResumenEjecucionesETL`;
- soporta maestros inferidos de forma explícita mediante `EsInferido`.
- crea el modelo estrella completo en `AnalisisOpinionesDW` dentro del mismo archivo.

`fuente_datos` continúa como metadato independiente porque sus IDs `F001...F100` no aparecen en ninguno de los archivos de opiniones. Para relacionarla correctamente en una siguiente versión, los CSV de hechos deben incluir `IdFuente`; no es seguro inferir esa relación a partir de textos como `Web`, `EncuestaInterna`, `Instagram` o `Twitter`.

## Arquitectura del proyecto

La solución sigue la arquitectura por capas mostrada en la referencia del proyecto:

```text
AnalisisOpiniones/
├── Csvs/
│   ├── ClienteCsv.cs
│   ├── ProductoCsv.cs
│   ├── FuenteDatoCsv.cs
│   ├── EncuestaCsv.cs
│   ├── ResenaWebCsv.cs
│   ├── ComentarioSocialCsv.cs
│   └── CsvRecordReader.cs
├── Daos/
│   ├── Interfaces/
│   │   ├── IEtlDao.cs
│   │   └── IAnalyticsDao.cs
│   ├── EtlDao.cs
│   └── AnalyticsDao.cs
├── Models/
│   ├── Configurations/
│   │   └── EtlOptions.cs
│   ├── Cliente.cs
│   ├── Producto.cs
│   ├── FuenteDato.cs
│   ├── Encuesta.cs
│   ├── ResenaWeb.cs
│   ├── ComentarioSocial.cs
│   ├── EtlBatch.cs
│   ├── EtlSummary.cs
│   └── AnalyticsModels.cs
├── Services/
│   ├── AppService.cs
│   ├── EtlProcessor.cs
│   ├── AnalyticsEtlService.cs
│   ├── SentimentClassifier.cs
│   ├── ValueParser.cs
│   └── RejectionReportWriter.cs
├── Database/
│   ├── Script-BaseDatos.sql
│   └── Consultas-Modelo-Estrella.sql
├── Diagramas/
│   ├── Modelo-Estrella-Opiniones.png
│   └── Modelo-Estrella-Opiniones.mmd
├── Documentacion/
│   └── Informe-Modelo-Estrella.docx
├── output/pdf/
│   └── Informe-Modelo-Estrella.pdf
├── appsettings.json
└── Program.cs
```

- `Csvs` representa y lee las fuentes de entrada.
- `Models` contiene las entidades del dominio y la configuración.
- `Daos` aísla completamente SQL Server detrás de `IEtlDao`.
- `Services` contiene la lógica de aplicación, validación y transformación.
- `Program.cs` solo configura el arranque y delega el trabajo a `AppService`.

## Verificación realizada

- Compilación: 0 errores y 0 advertencias.
- Revisión visual del informe y el diagrama: completada.
- Ejecución del SQL y carga de datos: pendiente para que el estudiante la realice en su instancia de SQL Server y capture las evidencias.
