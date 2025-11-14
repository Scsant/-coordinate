-- Run this script on a SQL Server instance (2019+ recommended)
-- It creates the SpatialData database, schemas, tables and indexes required by the application.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF DB_ID('SpatialData') IS NULL
BEGIN
    PRINT 'Creating database SpatialData...';
    CREATE DATABASE SpatialData;
END
GO

USE SpatialData;
GO

IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'analysis')
BEGIN
    EXEC('CREATE SCHEMA analysis AUTHORIZATION dbo;');
END
GO

PRINT 'Creating layer metadata table...';
IF OBJECT_ID('analysis.layer_metadata', 'U') IS NOT NULL DROP TABLE analysis.layer_metadata;
CREATE TABLE analysis.layer_metadata (
    layer NVARCHAR(128) NOT NULL PRIMARY KEY,
    display_name NVARCHAR(256) NOT NULL,
    source_table NVARCHAR(256) NOT NULL,
    source_id_column NVARCHAR(128) NOT NULL DEFAULT 'id',
    source_name_column NVARCHAR(128) NOT NULL DEFAULT 'nome',
    source_status_column NVARCHAR(128) NOT NULL DEFAULT 'status',
    source_geom_column NVARCHAR(128) NOT NULL DEFAULT 'geom',
    default_buffer_m FLOAT NULL,
    color_hex NVARCHAR(16) NULL,
    icon_id NVARCHAR(128) NULL,
    category NVARCHAR(128) NULL,
    is_active BIT NOT NULL DEFAULT 1,
    created_at DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    updated_at DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    last_buffer_refresh DATETIME2 NULL,
    last_voronoi_refresh DATETIME2 NULL
);
GO

PRINT 'Creating buffers table...';
IF OBJECT_ID('analysis.buffers', 'U') IS NOT NULL DROP TABLE analysis.buffers;
CREATE TABLE analysis.buffers (
    layer NVARCHAR(128) NOT NULL,
    feature_id NVARCHAR(128) NOT NULL,
    distance_m FLOAT NOT NULL,
    geom geography NOT NULL,
    metadata NVARCHAR(MAX) NULL,
    created_at DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_analysis_buffers PRIMARY KEY (layer, feature_id, distance_m)
);
GO
CREATE SPATIAL INDEX SIDX_analysis_buffers_geom
    ON analysis.buffers(geom)
    USING GEOGRAPHY_GRID;
GO

PRINT 'Creating voronoi table...';
IF OBJECT_ID('analysis.voronoi', 'U') IS NOT NULL DROP TABLE analysis.voronoi;
CREATE TABLE analysis.voronoi (
    layer NVARCHAR(128) NOT NULL,
    feature_id NVARCHAR(128) NOT NULL,
    geom geography NOT NULL,
    metadata NVARCHAR(MAX) NULL,
    created_at DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT PK_analysis_voronoi PRIMARY KEY (layer, feature_id)
);
GO
CREATE SPATIAL INDEX SIDX_analysis_voronoi_geom
    ON analysis.voronoi(geom)
    USING GEOGRAPHY_GRID;
GO

PRINT 'Creating base tables for datasets...';
DECLARE @tables TABLE(name NVARCHAR(128));
INSERT INTO @tables(name)
VALUES
    ('ambulatorios_de_especialidades'),
    ('bibliotecas'),
    ('bosques_e_pontos_de_leitura'),
    ('hospitais'),
    ('museus'),
    ('pronto_socorros'),
    ('ubs');

DECLARE @table NVARCHAR(128);
WHILE EXISTS (SELECT 1 FROM @tables)
BEGIN
    SELECT TOP (1) @table = name FROM @tables;

    DECLARE @sql NVARCHAR(MAX) = N'
    IF OBJECT_ID(''' + QUOTENAME(@table) + ''', ''U'') IS NOT NULL DROP TABLE ' + QUOTENAME(@table) + ';
    CREATE TABLE ' + QUOTENAME(@table) + ' (
        id INT NOT NULL PRIMARY KEY,
        nome NVARCHAR(256) NOT NULL,
        descricao NVARCHAR(MAX) NULL,
        status NVARCHAR(64) NULL,
        tipo_operacao NVARCHAR(64) NULL,
        data_cadastro DATETIME2 NULL,
        subcategoria_id INT NULL,
        categoria_id INT NULL,
        geom geography NOT NULL,
        raw NVARCHAR(MAX) NOT NULL,
        created_at DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
        updated_at DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
    CREATE SPATIAL INDEX SIDX_' + @table + '_geom
        ON ' + QUOTENAME(@table) + '(geom)
        USING GEOGRAPHY_GRID;
    ';

    EXEC (@sql);

    DELETE FROM @tables WHERE name = @table;
END
GO

PRINT 'Creating triggers to maintain updated_at fields...';
IF OBJECT_ID('dbo.tr_ambulatorios_rowversion', 'TR') IS NOT NULL DROP TRIGGER dbo.tr_ambulatorios_rowversion;
GO
CREATE TRIGGER dbo.tr_ambulatorios_rowversion
ON dbo.ambulatorios_de_especialidades
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE t
        SET updated_at = SYSDATETIME()
    FROM dbo.ambulatorios_de_especialidades t
    INNER JOIN inserted i ON t.id = i.id;
END
GO

IF OBJECT_ID('dbo.tr_bibliotecas_rowversion', 'TR') IS NOT NULL DROP TRIGGER dbo.tr_bibliotecas_rowversion;
GO
CREATE TRIGGER dbo.tr_bibliotecas_rowversion
ON dbo.bibliotecas
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE t
        SET updated_at = SYSDATETIME()
    FROM dbo.bibliotecas t
    INNER JOIN inserted i ON t.id = i.id;
END
GO

IF OBJECT_ID('dbo.tr_bosques_rowversion', 'TR') IS NOT NULL DROP TRIGGER dbo.tr_bosques_rowversion;
GO
CREATE TRIGGER dbo.tr_bosques_rowversion
ON dbo.bosques_e_pontos_de_leitura
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE t
        SET updated_at = SYSDATETIME()
    FROM dbo.bosques_e_pontos_de_leitura t
    INNER JOIN inserted i ON t.id = i.id;
END
GO

IF OBJECT_ID('dbo.tr_hospitais_rowversion', 'TR') IS NOT NULL DROP TRIGGER dbo.tr_hospitais_rowversion;
GO
CREATE TRIGGER dbo.tr_hospitais_rowversion
ON dbo.hospitais
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE t
        SET updated_at = SYSDATETIME()
    FROM dbo.hospitais t
    INNER JOIN inserted i ON t.id = i.id;
END
GO

IF OBJECT_ID('dbo.tr_museus_rowversion', 'TR') IS NOT NULL DROP TRIGGER dbo.tr_museus_rowversion;
GO
CREATE TRIGGER dbo.tr_museus_rowversion
ON dbo.museus
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE t
        SET updated_at = SYSDATETIME()
    FROM dbo.museus t
    INNER JOIN inserted i ON t.id = i.id;
END
GO

IF OBJECT_ID('dbo.tr_pronto_socorros_rowversion', 'TR') IS NOT NULL DROP TRIGGER dbo.tr_pronto_socorros_rowversion;
GO
CREATE TRIGGER dbo.tr_pronto_socorros_rowversion
ON dbo.pronto_socorros
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE t
        SET updated_at = SYSDATETIME()
    FROM dbo.pronto_socorros t
    INNER JOIN inserted i ON t.id = i.id;
END
GO

IF OBJECT_ID('dbo.tr_ubs_rowversion', 'TR') IS NOT NULL DROP TRIGGER dbo.tr_ubs_rowversion;
GO
CREATE TRIGGER dbo.tr_ubs_rowversion
ON dbo.ubs
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE t
        SET updated_at = SYSDATETIME()
    FROM dbo.ubs t
    INNER JOIN inserted i ON t.id = i.id;
END
GO

PRINT 'Creating trigger for analysis.layer_metadata updated_at...';
IF OBJECT_ID('analysis.tr_layer_metadata_rowversion', 'TR') IS NOT NULL DROP TRIGGER analysis.tr_layer_metadata_rowversion;
GO
CREATE TRIGGER analysis.tr_layer_metadata_rowversion
ON analysis.layer_metadata
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE m
        SET updated_at = SYSDATETIME()
    FROM analysis.layer_metadata m
    INNER JOIN inserted i ON m.layer = i.layer;
END
GO

PRINT 'Schema preparation complete.';

PRINT 'Seeding layer metadata...';
MERGE analysis.layer_metadata AS target
USING (VALUES
    ('hospitais', 'Hospitais', 'dbo.hospitais', 1000.0, '#ef476f', 'hospital', 'saude'),
    ('ubs', 'Unidades Básicas de Saúde', 'dbo.ubs', 600.0, '#ff7f11', 'ubs', 'saude'),
    ('pronto_socorros', 'Prontos-Socorros', 'dbo.pronto_socorros', 800.0, '#ff4d6d', 'pronto-socorro', 'saude'),
    ('ambulatorios_de_especialidades', 'Ambulatórios de Especialidades', 'dbo.ambulatorios_de_especialidades', 700.0, '#ffb703', 'ambulatorio', 'saude'),
    ('bibliotecas', 'Bibliotecas', 'dbo.bibliotecas', 400.0, '#06d6a0', 'biblioteca', 'cultura'),
    ('bosques_e_pontos_de_leitura', 'Bosques e Pontos de Leitura', 'dbo.bosques_e_pontos_de_leitura', 300.0, '#118ab2', 'bosque', 'cultura'),
    ('museus', 'Museus', 'dbo.museus', 500.0, '#073b4c', 'museu', 'cultura')
) AS source(layer, display_name, source_table, default_buffer_m, color_hex, icon_id, category)
ON target.layer = source.layer
WHEN MATCHED THEN
    UPDATE SET
        display_name = source.display_name,
        source_table = source.source_table,
        default_buffer_m = source.default_buffer_m,
        color_hex = source.color_hex,
        icon_id = source.icon_id,
        category = source.category,
        is_active = 1
WHEN NOT MATCHED THEN
    INSERT (layer, display_name, source_table, default_buffer_m, color_hex, icon_id, category, is_active)
    VALUES (source.layer, source.display_name, source.source_table, source.default_buffer_m, source.color_hex, source.icon_id, source.category, 1);
GO

PRINT 'Seed completed.';

