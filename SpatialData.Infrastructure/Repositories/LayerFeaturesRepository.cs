using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;
using SpatialData.Application.Abstractions;
using SpatialData.Contracts.Geo;
using SpatialData.Domain.Geometry;
using SpatialData.Domain.Layers;

namespace SpatialData.Infrastructure.Repositories;

internal sealed class LayerFeaturesRepository(SqlConnectionFactory connectionFactory, ILogger<LayerFeaturesRepository> logger) : ILayerFeaturesRepository
{
    static LayerFeaturesRepository() =>
        DefaultTypeMap.MatchNamesWithUnderscores = true;

    private readonly SqlConnectionFactory _connectionFactory = connectionFactory;
    private readonly ILogger<LayerFeaturesRepository> _logger = logger;

    private const int DefaultLimit = 500;

    public async Task<FeatureCollectionDto> GetPointsAsync(LayerMetadata metadata, FeatureQuery query, CancellationToken cancellationToken)
    {
        var tableIdentifier = QuoteTableName(metadata.SourceTable);
        var geomColumn = QuoteIdentifier(metadata.SourceGeomColumn);
        var idColumn = QuoteIdentifier(metadata.SourceIdColumn);
        var nameColumn = QuoteIdentifier(metadata.SourceNameColumn);
        var statusColumn = QuoteIdentifier(metadata.SourceStatusColumn);

        var sqlBuilder = new StringBuilder();
        sqlBuilder.Append("select top (@limit) ")
            .Append($"CAST(src.{idColumn} AS NVARCHAR(128)) as feature_id, ")
            .Append($"src.{geomColumn}.STAsBinary() as geometry_wkb, ")
            .Append("src.raw as raw_properties ")
            .Append($"from {tableIdentifier} as src");

        var parameters = BuildCommonParameters(query);
        var conditions = BuildCommonConditions(query, "src", geomColumn, nameColumn, statusColumn, includeSearch: true);

        if (conditions.Count > 0)
        {
            sqlBuilder.Append(" where ").Append(string.Join(" and ", conditions));
        }

        if (!string.IsNullOrWhiteSpace(metadata.SourceNameColumn))
        {
            sqlBuilder.Append($" order by src.{nameColumn}");
        }
        else
        {
            sqlBuilder.Append(" order by feature_id");
        }

        var rows = await QueryFeaturesAsync(sqlBuilder.ToString(), parameters, cancellationToken);
        return MapToFeatureCollection(metadata.Layer, metadata.DisplayName, rows);
    }

    public Task<FeatureCollectionDto> GetBuffersAsync(LayerMetadata metadata, FeatureQuery query, CancellationToken cancellationToken) =>
        Task.FromException<FeatureCollectionDto>(new NotSupportedException("Buffers are not yet implemented for SQL Server."));

    public Task<FeatureCollectionDto> GetVoronoiAsync(LayerMetadata metadata, FeatureQuery query, CancellationToken cancellationToken) =>
        Task.FromException<FeatureCollectionDto>(new NotSupportedException("Voronoi diagrams are not yet implemented for SQL Server."));

    private async Task<IReadOnlyList<FeatureRow>> QueryFeaturesAsync(string sql, DynamicParameters parameters, CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        LogSql(sql, parameters);
        var command = new CommandDefinition(sql, parameters, cancellationToken: cancellationToken);
        var result = await connection.QueryAsync<FeatureRow>(command);
        return result.ToList();
    }

    private static readonly NtsGeometryServices GeometryServices = NetTopologySuite.NtsGeometryServices.Instance;
    private static readonly GeometryFactory GeometryFactory = GeometryServices.CreateGeometryFactory(srid: 4326);
    private static readonly GeoJsonWriter GeoJsonWriter = new();
    private static readonly WKBReader WkbReader = new(GeometryServices);

    private static FeatureCollectionDto MapToFeatureCollection(string layer, string displayName, IReadOnlyList<FeatureRow> rows)
    {
        var features = rows
            .Select(row =>
            {
                var geometryElement = ParseGeometry(row.GeometryWkb);
                var propsElement = string.IsNullOrWhiteSpace(row.RawProperties)
                    ? JsonDocument.Parse("{}").RootElement.Clone()
                    : JsonDocument.Parse(row.RawProperties).RootElement.Clone();

                return new GeoFeatureDto(row.FeatureId, geometryElement, propsElement);
            })
            .ToList();

        return new FeatureCollectionDto(layer, displayName, features);
    }

    private static DynamicParameters BuildCommonParameters(FeatureQuery query)
    {
        var parameters = new DynamicParameters();
        parameters.Add("limit", query.Limit ?? DefaultLimit);
        parameters.Add("status", query.Status);
        parameters.Add("search", string.IsNullOrWhiteSpace(query.Search) ? null : $"%{query.Search}%");

        if (query.BoundingBox is { } bbox)
        {
            parameters.Add("bbox", BuildBoundingBoxWkt(bbox));
        }

        return parameters;
    }

    private static List<string> BuildCommonConditions(
        FeatureQuery query,
        string tableAlias,
        string geomColumn,
        string? nameColumn,
        string? statusColumn,
        bool includeBoundingBox = true,
        bool includeStatus = true,
        bool includeSearch = true)
    {
        var conditions = new List<string>();

        if (includeStatus && !string.IsNullOrWhiteSpace(statusColumn) && !string.IsNullOrWhiteSpace(query.Status))
        {
            conditions.Add($"{tableAlias}.{statusColumn} = @status");
        }

        if (includeSearch && !string.IsNullOrWhiteSpace(nameColumn) && !string.IsNullOrWhiteSpace(query.Search))
        {
            conditions.Add($"{tableAlias}.{nameColumn} COLLATE Latin1_General_CI_AI LIKE @search");
        }

        if (includeBoundingBox && query.BoundingBox is { } bbox && bbox.IsValid)
        {
            conditions.Add($"{tableAlias}.{geomColumn}.STIntersects(geography::STPolyFromText(@bbox, 4326)) = 1");
        }

        return conditions;
    }

    private static string QuoteIdentifier(string? identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return identifier ?? string.Empty;
        }

        return identifier.StartsWith("[", StringComparison.Ordinal) && identifier.EndsWith("]", StringComparison.Ordinal)
            ? identifier
            : $"[{identifier}]";
    }

    private static string QuoteTableName(string tableName)
    {
        if (string.IsNullOrWhiteSpace(tableName))
        {
            throw new ArgumentException("Invalid table name", nameof(tableName));
        }

        var parts = tableName.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(".", parts.Select(QuoteIdentifier));
    }

    private static string BuildBoundingBoxWkt(BoundingBox bbox)
    {
        var invariant = CultureInfo.InvariantCulture;
        var minLon = bbox.MinLongitude.ToString(invariant);
        var minLat = bbox.MinLatitude.ToString(invariant);
        var maxLon = bbox.MaxLongitude.ToString(invariant);
        var maxLat = bbox.MaxLatitude.ToString(invariant);

        return $"POLYGON (({minLon} {minLat}, {maxLon} {minLat}, {maxLon} {maxLat}, {minLon} {maxLat}, {minLon} {minLat}))";
    }

    private static JsonElement ParseGeometry(byte[] geometryWkb)
    {
        if (geometryWkb is null || geometryWkb.Length == 0)
        {
            return JsonDocument.Parse("null").RootElement.Clone();
        }

        Geometry geometry;
        try
        {
            geometry = WkbReader.Read(geometryWkb);
        }
        catch
        {
            return JsonDocument.Parse("null").RootElement.Clone();
        }

        var geoJson = GeoJsonWriter.Write(geometry);
        return JsonDocument.Parse(geoJson).RootElement.Clone();
    }

    private void LogSql(string sql, DynamicParameters parameters)
    {
        if (!_logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        var paramValues = parameters.ParameterNames.ToDictionary(
            name => name,
            name => parameters.Get<dynamic>(name));

        _logger.LogInformation("Executing spatial query: {Sql} with params {@Params}", sql, paramValues);
    }

    private sealed record FeatureRow(string FeatureId, byte[] GeometryWkb, string RawProperties);
}

