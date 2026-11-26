CREATE DATABASE AnalisisOpinionesBD;
GO

USE AnalisisOpinionesBD;
GO

-- TABLAS

CREATE TABLE dbo.clients
(
    IdCliente INT NOT NULL,
    Nombre NVARCHAR(150) NOT NULL,
    Email NVARCHAR(255) NULL,
    EsInferido BIT NOT NULL DEFAULT 0,

    CONSTRAINT PK_clients PRIMARY KEY (IdCliente),
    CONSTRAINT CK_clients_IdCliente CHECK (IdCliente > 0)
);

CREATE TABLE dbo.products
(
    IdProducto INT NOT NULL,
    Nombre NVARCHAR(150) NOT NULL,
    [Categoría] NVARCHAR(100) NULL,
    EsInferido BIT NOT NULL DEFAULT 0,

    CONSTRAINT PK_products PRIMARY KEY (IdProducto),
    CONSTRAINT CK_products_IdProducto CHECK (IdProducto > 0)
);

CREATE TABLE dbo.fuente_datos
(
    IdFuente VARCHAR(50) NOT NULL,
    TipoFuente NVARCHAR(50) NOT NULL,
    FechaCarga DATE NOT NULL,

    CONSTRAINT PK_fuente_datos PRIMARY KEY (IdFuente)
);

CREATE TABLE dbo.surveys_part1
(
    IdOpinion VARCHAR(50) NOT NULL,
    IdCliente INT NULL,
    IdProducto INT NOT NULL,
    Fecha DATE NOT NULL,
    Comentario NVARCHAR(MAX) NOT NULL,
    [Clasificación] NVARCHAR(20) NULL,
    [PuntajeSatisfacción] TINYINT NULL,
    Fuente NVARCHAR(50) NOT NULL,

    CONSTRAINT PK_surveys_part1 PRIMARY KEY (IdOpinion),
    CONSTRAINT FK_surveys_clients FOREIGN KEY (IdCliente)
        REFERENCES dbo.clients(IdCliente),
    CONSTRAINT FK_surveys_products FOREIGN KEY (IdProducto)
        REFERENCES dbo.products(IdProducto),
    CONSTRAINT CK_surveys_Puntaje CHECK
        ([PuntajeSatisfacción] IS NULL OR [PuntajeSatisfacción] BETWEEN 1 AND 5),
    CONSTRAINT CK_surveys_Clasificacion CHECK
        ([Clasificación] IS NULL OR [Clasificación] IN (N'Positiva', N'Neutra', N'Negativa'))
);

CREATE TABLE dbo.web_reviews
(
    IdReview VARCHAR(50) NOT NULL,
    IdCliente INT NULL,
    IdProducto INT NOT NULL,
    Fecha DATE NOT NULL,
    Comentario NVARCHAR(MAX) NOT NULL,
    Rating TINYINT NULL,

    CONSTRAINT PK_web_reviews PRIMARY KEY (IdReview),
    CONSTRAINT FK_web_reviews_clients FOREIGN KEY (IdCliente)
        REFERENCES dbo.clients(IdCliente),
    CONSTRAINT FK_web_reviews_products FOREIGN KEY (IdProducto)
        REFERENCES dbo.products(IdProducto),
    CONSTRAINT CK_web_reviews_Rating CHECK
        (Rating IS NULL OR Rating BETWEEN 1 AND 5)
);

CREATE TABLE dbo.social_comments
(
    IdComment VARCHAR(50) NOT NULL,
    IdCliente INT NULL,
    IdProducto INT NOT NULL,
    Fuente NVARCHAR(50) NOT NULL,
    Fecha DATE NOT NULL,
    Comentario NVARCHAR(MAX) NOT NULL,

    CONSTRAINT PK_social_comments PRIMARY KEY (IdComment),
    CONSTRAINT FK_social_comments_clients FOREIGN KEY (IdCliente)
        REFERENCES dbo.clients(IdCliente),
    CONSTRAINT FK_social_comments_products FOREIGN KEY (IdProducto)
        REFERENCES dbo.products(IdProducto)
);

CREATE TABLE dbo.etl_cargas
(
    IdCarga BIGINT IDENTITY(1,1) NOT NULL,
    FechaInicio DATETIME2 NOT NULL DEFAULT GETDATE(),
    FechaFin DATETIME2 NULL,
    Estado VARCHAR(30) NOT NULL,
    DirectorioDatos NVARCHAR(1000) NOT NULL,
    RegistrosProcesados INT NOT NULL DEFAULT 0,
    RegistrosInsertados INT NOT NULL DEFAULT 0,
    RegistrosOmitidos INT NOT NULL DEFAULT 0,
    RegistrosRechazados INT NOT NULL DEFAULT 0,
    MensajeError NVARCHAR(2000) NULL,

    CONSTRAINT PK_etl_cargas PRIMARY KEY (IdCarga)
);

CREATE TABLE dbo.etl_rechazos
(
    IdRechazo BIGINT IDENTITY(1,1) NOT NULL,
    IdCarga BIGINT NOT NULL,
    Archivo NVARCHAR(260) NOT NULL,
    NumeroFila INT NOT NULL,
    Campo NVARCHAR(100) NOT NULL,
    Valor NVARCHAR(1000) NULL,
    Motivo NVARCHAR(1000) NOT NULL,
    DatosOriginales NVARCHAR(MAX) NULL,
    FechaRegistro DATETIME2 NOT NULL DEFAULT GETDATE(),

    CONSTRAINT PK_etl_rechazos PRIMARY KEY (IdRechazo),
    CONSTRAINT FK_etl_rechazos_cargas FOREIGN KEY (IdCarga)
        REFERENCES dbo.etl_cargas(IdCarga)
);
GO

-- PROCEDIMIENTOS ALMACENADOS

CREATE PROCEDURE dbo.usp_IniciarCarga
    @DirectorioDatos NVARCHAR(1000)
AS
BEGIN
    INSERT INTO dbo.etl_cargas (Estado, DirectorioDatos)
    VALUES ('EN_PROCESO', @DirectorioDatos);

    SELECT SCOPE_IDENTITY();
END;
GO

CREATE PROCEDURE dbo.usp_FinalizarCarga
    @IdCarga BIGINT,
    @Estado VARCHAR(30),
    @Procesados INT,
    @Insertados INT,
    @Omitidos INT,
    @Rechazados INT,
    @MensajeError NVARCHAR(2000) = NULL
AS
BEGIN
    UPDATE dbo.etl_cargas
    SET FechaFin = GETDATE(),
        Estado = @Estado,
        RegistrosProcesados = @Procesados,
        RegistrosInsertados = @Insertados,
        RegistrosOmitidos = @Omitidos,
        RegistrosRechazados = @Rechazados,
        MensajeError = @MensajeError
    WHERE IdCarga = @IdCarga;
END;
GO

CREATE PROCEDURE dbo.usp_RegistrarRechazo
    @IdCarga BIGINT,
    @Archivo NVARCHAR(260),
    @NumeroFila INT,
    @Campo NVARCHAR(100),
    @Valor NVARCHAR(1000) = NULL,
    @Motivo NVARCHAR(1000),
    @DatosOriginales NVARCHAR(MAX) = NULL
AS
BEGIN
    INSERT INTO dbo.etl_rechazos
        (IdCarga, Archivo, NumeroFila, Campo, Valor, Motivo, DatosOriginales)
    VALUES
        (@IdCarga, @Archivo, @NumeroFila, @Campo, @Valor, @Motivo, @DatosOriginales);
END;
GO

CREATE PROCEDURE dbo.usp_InsertarCliente
    @IdCliente INT,
    @Nombre NVARCHAR(150),
    @Email NVARCHAR(255) = NULL,
    @EsInferido BIT = 0
AS
BEGIN
    INSERT INTO dbo.clients (IdCliente, Nombre, Email, EsInferido)
    SELECT @IdCliente, @Nombre, @Email, @EsInferido
    WHERE NOT EXISTS
    (
        SELECT 1 FROM dbo.clients WHERE IdCliente = @IdCliente
    );

    SELECT @@ROWCOUNT;
END;
GO

CREATE PROCEDURE dbo.usp_InsertarProducto
    @IdProducto INT,
    @Nombre NVARCHAR(150),
    @Categoria NVARCHAR(100) = NULL,
    @EsInferido BIT = 0
AS
BEGIN
    INSERT INTO dbo.products (IdProducto, Nombre, [Categoría], EsInferido)
    SELECT @IdProducto, @Nombre, @Categoria, @EsInferido
    WHERE NOT EXISTS
    (
        SELECT 1 FROM dbo.products WHERE IdProducto = @IdProducto
    );

    SELECT @@ROWCOUNT;
END;
GO

CREATE PROCEDURE dbo.usp_InsertarFuenteDato
    @IdFuente VARCHAR(50),
    @TipoFuente NVARCHAR(50),
    @FechaCarga DATE
AS
BEGIN
    INSERT INTO dbo.fuente_datos (IdFuente, TipoFuente, FechaCarga)
    SELECT @IdFuente, @TipoFuente, @FechaCarga
    WHERE NOT EXISTS
    (
        SELECT 1 FROM dbo.fuente_datos WHERE IdFuente = @IdFuente
    );

    SELECT @@ROWCOUNT;
END;
GO

CREATE PROCEDURE dbo.usp_InsertarEncuesta
    @IdOpinion VARCHAR(50),
    @IdCliente INT = NULL,
    @IdProducto INT,
    @Fecha DATE,
    @Comentario NVARCHAR(MAX),
    @Clasificacion NVARCHAR(20) = NULL,
    @PuntajeSatisfaccion TINYINT = NULL,
    @Fuente NVARCHAR(50)
AS
BEGIN
    INSERT INTO dbo.surveys_part1
        (IdOpinion, IdCliente, IdProducto, Fecha, Comentario,
         [Clasificación], [PuntajeSatisfacción], Fuente)
    SELECT
        @IdOpinion, @IdCliente, @IdProducto, @Fecha, @Comentario,
        @Clasificacion, @PuntajeSatisfaccion, @Fuente
    WHERE NOT EXISTS
    (
        SELECT 1 FROM dbo.surveys_part1 WHERE IdOpinion = @IdOpinion
    );

    SELECT @@ROWCOUNT;
END;
GO

CREATE PROCEDURE dbo.usp_InsertarResenaWeb
    @IdReview VARCHAR(50),
    @IdCliente INT = NULL,
    @IdProducto INT,
    @Fecha DATE,
    @Comentario NVARCHAR(MAX),
    @Rating TINYINT = NULL
AS
BEGIN
    INSERT INTO dbo.web_reviews
        (IdReview, IdCliente, IdProducto, Fecha, Comentario, Rating)
    SELECT
        @IdReview, @IdCliente, @IdProducto, @Fecha, @Comentario, @Rating
    WHERE NOT EXISTS
    (
        SELECT 1 FROM dbo.web_reviews WHERE IdReview = @IdReview
    );

    SELECT @@ROWCOUNT;
END;
GO

CREATE PROCEDURE dbo.usp_InsertarComentarioSocial
    @IdComment VARCHAR(50),
    @IdCliente INT = NULL,
    @IdProducto INT,
    @Fuente NVARCHAR(50),
    @Fecha DATE,
    @Comentario NVARCHAR(MAX)
AS
BEGIN
    INSERT INTO dbo.social_comments
        (IdComment, IdCliente, IdProducto, Fuente, Fecha, Comentario)
    SELECT
        @IdComment, @IdCliente, @IdProducto, @Fuente, @Fecha, @Comentario
    WHERE NOT EXISTS
    (
        SELECT 1 FROM dbo.social_comments WHERE IdComment = @IdComment
    );

    SELECT @@ROWCOUNT;
END;
GO

-- VISTAS

CREATE VIEW dbo.vw_OpinionesUnificadas
AS
    SELECT
        'Encuesta' AS TipoOrigen,
        s.IdOpinion AS IdRegistro,
        s.IdCliente,
        c.Nombre AS NombreCliente,
        s.IdProducto,
        p.Nombre AS NombreProducto,
        p.[Categoría] AS Categoria,
        s.Fecha,
        s.Comentario,
        s.[Clasificación] AS Clasificacion,
        s.[PuntajeSatisfacción] AS Puntaje,
        s.Fuente
    FROM dbo.surveys_part1 s
    LEFT JOIN dbo.clients c ON c.IdCliente = s.IdCliente
    INNER JOIN dbo.products p ON p.IdProducto = s.IdProducto

    UNION ALL

    SELECT
        'Reseña web',
        w.IdReview,
        w.IdCliente,
        c.Nombre,
        w.IdProducto,
        p.Nombre,
        p.[Categoría],
        w.Fecha,
        w.Comentario,
        CASE
            WHEN w.Rating <= 2 THEN 'Negativa'
            WHEN w.Rating = 3 THEN 'Neutra'
            WHEN w.Rating >= 4 THEN 'Positiva'
        END,
        w.Rating,
        'Web'
    FROM dbo.web_reviews w
    LEFT JOIN dbo.clients c ON c.IdCliente = w.IdCliente
    INNER JOIN dbo.products p ON p.IdProducto = w.IdProducto

    UNION ALL

    SELECT
        'Red social',
        sc.IdComment,
        sc.IdCliente,
        c.Nombre,
        sc.IdProducto,
        p.Nombre,
        p.[Categoría],
        sc.Fecha,
        sc.Comentario,
        NULL,
        NULL,
        sc.Fuente
    FROM dbo.social_comments sc
    LEFT JOIN dbo.clients c ON c.IdCliente = sc.IdCliente
    INNER JOIN dbo.products p ON p.IdProducto = sc.IdProducto;
GO

CREATE VIEW dbo.vw_ResumenOpinionesProducto
AS
    SELECT
        IdProducto,
        NombreProducto,
        Categoria,
        COUNT(*) AS TotalOpiniones,
        AVG(CAST(Puntaje AS DECIMAL(10,2))) AS PuntajePromedio,
        SUM(CASE WHEN Clasificacion = 'Positiva' THEN 1 ELSE 0 END) AS Positivas,
        SUM(CASE WHEN Clasificacion = 'Neutra' THEN 1 ELSE 0 END) AS Neutras,
        SUM(CASE WHEN Clasificacion = 'Negativa' THEN 1 ELSE 0 END) AS Negativas
    FROM dbo.vw_OpinionesUnificadas
    GROUP BY IdProducto, NombreProducto, Categoria;
GO

CREATE VIEW dbo.vw_ResumenEjecucionesETL
AS
    SELECT
        c.IdCarga,
        c.FechaInicio,
        c.FechaFin,
        c.Estado,
        c.RegistrosProcesados,
        c.RegistrosInsertados,
        c.RegistrosOmitidos,
        c.RegistrosRechazados,
        COUNT(r.IdRechazo) AS RechazosRegistrados
    FROM dbo.etl_cargas c
    LEFT JOIN dbo.etl_rechazos r ON r.IdCarga = c.IdCarga
    GROUP BY
        c.IdCarga,
        c.FechaInicio,
        c.FechaFin,
        c.Estado,
        c.RegistrosProcesados,
        c.RegistrosInsertados,
        c.RegistrosOmitidos,
        c.RegistrosRechazados;
GO

-- MODELO ANALÍTICO TIPO ESTRELLA

CREATE DATABASE AnalisisOpinionesDW;
GO

USE AnalisisOpinionesDW;
GO

CREATE TABLE dbo.DimCliente
(
    ClienteKey INT IDENTITY(1,1) NOT NULL,
    IdClienteOrigen INT NOT NULL,
    Nombre NVARCHAR(150) NOT NULL,
    Email NVARCHAR(255) NULL,
    Pais NVARCHAR(80) NULL,
    Edad TINYINT NULL,
    TipoCliente NVARCHAR(50) NULL,
    EsInferido BIT NOT NULL DEFAULT 0,

    CONSTRAINT PK_DimCliente PRIMARY KEY (ClienteKey),
    CONSTRAINT UQ_DimCliente_Origen UNIQUE (IdClienteOrigen),
    CONSTRAINT CK_DimCliente_Edad CHECK (Edad IS NULL OR Edad BETWEEN 18 AND 120)
);

CREATE TABLE dbo.DimProducto
(
    ProductoKey INT IDENTITY(1,1) NOT NULL,
    IdProductoOrigen INT NOT NULL,
    Nombre NVARCHAR(150) NOT NULL,
    Categoria NVARCHAR(100) NULL,
    EsInferido BIT NOT NULL DEFAULT 0,

    CONSTRAINT PK_DimProducto PRIMARY KEY (ProductoKey),
    CONSTRAINT UQ_DimProducto_Origen UNIQUE (IdProductoOrigen)
);

CREATE TABLE dbo.DimFecha
(
    FechaKey INT NOT NULL,
    Fecha DATE NOT NULL,
    Dia TINYINT NOT NULL,
    Mes TINYINT NOT NULL,
    NombreMes NVARCHAR(20) NOT NULL,
    Trimestre TINYINT NOT NULL,
    Anio SMALLINT NOT NULL,
    DiaSemana NVARCHAR(20) NOT NULL,

    CONSTRAINT PK_DimFecha PRIMARY KEY (FechaKey),
    CONSTRAINT UQ_DimFecha_Fecha UNIQUE (Fecha),
    CONSTRAINT CK_DimFecha_Mes CHECK (Mes BETWEEN 1 AND 12),
    CONSTRAINT CK_DimFecha_Trimestre CHECK (Trimestre BETWEEN 1 AND 4)
);

CREATE TABLE dbo.DimFuente
(
    FuenteKey INT IDENTITY(1,1) NOT NULL,
    Canal NVARCHAR(30) NOT NULL,
    Plataforma NVARCHAR(50) NOT NULL,
    Descripcion NVARCHAR(200) NULL,

    CONSTRAINT PK_DimFuente PRIMARY KEY (FuenteKey),
    CONSTRAINT UQ_DimFuente UNIQUE (Canal, Plataforma)
);

CREATE TABLE dbo.DimSentimiento
(
    SentimientoKey TINYINT NOT NULL,
    Clasificacion NVARCHAR(20) NOT NULL,
    Descripcion NVARCHAR(150) NULL,

    CONSTRAINT PK_DimSentimiento PRIMARY KEY (SentimientoKey),
    CONSTRAINT UQ_DimSentimiento UNIQUE (Clasificacion)
);

CREATE TABLE dbo.DimEvento
(
    EventoKey INT IDENTITY(1,1) NOT NULL,
    NombreEvento NVARCHAR(150) NOT NULL,
    TipoEvento NVARCHAR(50) NULL,
    FechaInicio DATE NOT NULL,
    FechaFin DATE NULL,
    Descripcion NVARCHAR(500) NULL,

    CONSTRAINT PK_DimEvento PRIMARY KEY (EventoKey),
    CONSTRAINT CK_DimEvento_Fechas CHECK (FechaFin IS NULL OR FechaFin >= FechaInicio)
);

CREATE TABLE dbo.FactOpinion
(
    OpinionKey BIGINT IDENTITY(1,1) NOT NULL,
    TipoOrigen VARCHAR(20) NOT NULL,
    IdOpinionOrigen VARCHAR(50) NOT NULL,
    ClienteKey INT NOT NULL,
    ProductoKey INT NOT NULL,
    FechaKey INT NOT NULL,
    FuenteKey INT NOT NULL,
    SentimientoKey TINYINT NOT NULL,
    EventoKey INT NULL,
    Comentario NVARCHAR(MAX) NOT NULL,
    PuntajeSatisfaccion TINYINT NULL,
    CantidadOpinion TINYINT NOT NULL DEFAULT 1,
    FechaCarga DATETIME2 NOT NULL DEFAULT GETDATE(),

    CONSTRAINT PK_FactOpinion PRIMARY KEY (OpinionKey),
    CONSTRAINT UQ_FactOpinion_Origen UNIQUE (TipoOrigen, IdOpinionOrigen),
    CONSTRAINT FK_FactOpinion_Cliente FOREIGN KEY (ClienteKey)
        REFERENCES dbo.DimCliente(ClienteKey),
    CONSTRAINT FK_FactOpinion_Producto FOREIGN KEY (ProductoKey)
        REFERENCES dbo.DimProducto(ProductoKey),
    CONSTRAINT FK_FactOpinion_Fecha FOREIGN KEY (FechaKey)
        REFERENCES dbo.DimFecha(FechaKey),
    CONSTRAINT FK_FactOpinion_Fuente FOREIGN KEY (FuenteKey)
        REFERENCES dbo.DimFuente(FuenteKey),
    CONSTRAINT FK_FactOpinion_Sentimiento FOREIGN KEY (SentimientoKey)
        REFERENCES dbo.DimSentimiento(SentimientoKey),
    CONSTRAINT FK_FactOpinion_Evento FOREIGN KEY (EventoKey)
        REFERENCES dbo.DimEvento(EventoKey),
    CONSTRAINT CK_FactOpinion_Puntaje CHECK
        (PuntajeSatisfaccion IS NULL OR PuntajeSatisfaccion BETWEEN 1 AND 5),
    CONSTRAINT CK_FactOpinion_Cantidad CHECK (CantidadOpinion = 1)
);

INSERT INTO dbo.DimSentimiento
    (SentimientoKey, Clasificacion, Descripcion)
VALUES
    (0, N'No clasificada', N'Opinión sin clasificación disponible'),
    (1, N'Negativa', N'Puntaje de 1 o 2 o comentario con términos negativos'),
    (2, N'Neutra', N'Puntaje de 3 o comentario sin polaridad clara'),
    (3, N'Positiva', N'Puntaje de 4 o 5 o comentario con términos positivos');
GO

CREATE INDEX IX_FactOpinion_ProductoFecha
    ON dbo.FactOpinion (ProductoKey, FechaKey);

CREATE INDEX IX_FactOpinion_FuenteSentimiento
    ON dbo.FactOpinion (FuenteKey, SentimientoKey);

CREATE INDEX IX_FactOpinion_Cliente
    ON dbo.FactOpinion (ClienteKey);
GO

CREATE VIEW dbo.vw_ResumenOpinionesCanal
AS
    SELECT
        fu.Canal,
        fu.Plataforma,
        COUNT_BIG(*) AS TotalOpiniones,
        AVG(CAST(f.PuntajeSatisfaccion AS DECIMAL(10,2))) AS PuntajePromedio,
        SUM(CASE WHEN s.Clasificacion = N'Positiva' THEN 1 ELSE 0 END) AS Positivas,
        SUM(CASE WHEN s.Clasificacion = N'Neutra' THEN 1 ELSE 0 END) AS Neutras,
        SUM(CASE WHEN s.Clasificacion = N'Negativa' THEN 1 ELSE 0 END) AS Negativas
    FROM dbo.FactOpinion f
    INNER JOIN dbo.DimFuente fu ON fu.FuenteKey = f.FuenteKey
    INNER JOIN dbo.DimSentimiento s ON s.SentimientoKey = f.SentimientoKey
    GROUP BY fu.Canal, fu.Plataforma;
GO

CREATE VIEW dbo.vw_ResumenProductoDW
AS
    SELECT
        p.IdProductoOrigen,
        p.Nombre,
        p.Categoria,
        COUNT_BIG(*) AS TotalOpiniones,
        AVG(CAST(f.PuntajeSatisfaccion AS DECIMAL(10,2))) AS PuntajePromedio,
        SUM(CASE WHEN s.Clasificacion = N'Positiva' THEN 1 ELSE 0 END) AS Positivas,
        SUM(CASE WHEN s.Clasificacion = N'Negativa' THEN 1 ELSE 0 END) AS Negativas
    FROM dbo.FactOpinion f
    INNER JOIN dbo.DimProducto p ON p.ProductoKey = f.ProductoKey
    INNER JOIN dbo.DimSentimiento s ON s.SentimientoKey = f.SentimientoKey
    GROUP BY p.IdProductoOrigen, p.Nombre, p.Categoria;
GO

CREATE VIEW dbo.vw_TendenciaMensual
AS
    SELECT
        d.Anio,
        d.Mes,
        d.NombreMes,
        COUNT_BIG(*) AS TotalOpiniones,
        AVG(CAST(f.PuntajeSatisfaccion AS DECIMAL(10,2))) AS PuntajePromedio,
        SUM(CASE WHEN s.Clasificacion = N'Positiva' THEN 1 ELSE 0 END) AS Positivas,
        SUM(CASE WHEN s.Clasificacion = N'Negativa' THEN 1 ELSE 0 END) AS Negativas
    FROM dbo.FactOpinion f
    INNER JOIN dbo.DimFecha d ON d.FechaKey = f.FechaKey
    INNER JOIN dbo.DimSentimiento s ON s.SentimientoKey = f.SentimientoKey
    GROUP BY d.Anio, d.Mes, d.NombreMes;
GO
