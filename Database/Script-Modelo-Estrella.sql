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
    CONSTRAINT CK_DimCliente_Edad
        CHECK (Edad IS NULL OR Edad BETWEEN 18 AND 120)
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
    CONSTRAINT CK_DimEvento_Fechas
        CHECK (FechaFin IS NULL OR FechaFin >= FechaInicio)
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
    CONSTRAINT UQ_FactOpinion_Origen
        UNIQUE (TipoOrigen, IdOpinionOrigen),

    CONSTRAINT FK_FactOpinion_Cliente
        FOREIGN KEY (ClienteKey) REFERENCES dbo.DimCliente(ClienteKey),

    CONSTRAINT FK_FactOpinion_Producto
        FOREIGN KEY (ProductoKey) REFERENCES dbo.DimProducto(ProductoKey),

    CONSTRAINT FK_FactOpinion_Fecha
        FOREIGN KEY (FechaKey) REFERENCES dbo.DimFecha(FechaKey),

    CONSTRAINT FK_FactOpinion_Fuente
        FOREIGN KEY (FuenteKey) REFERENCES dbo.DimFuente(FuenteKey),

    CONSTRAINT FK_FactOpinion_Sentimiento
        FOREIGN KEY (SentimientoKey)
        REFERENCES dbo.DimSentimiento(SentimientoKey),

    CONSTRAINT FK_FactOpinion_Evento
        FOREIGN KEY (EventoKey) REFERENCES dbo.DimEvento(EventoKey),

    CONSTRAINT CK_FactOpinion_Puntaje
        CHECK (PuntajeSatisfaccion IS NULL OR PuntajeSatisfaccion BETWEEN 1 AND 5),

    CONSTRAINT CK_FactOpinion_Cantidad
        CHECK (CantidadOpinion = 1)
);
GO
