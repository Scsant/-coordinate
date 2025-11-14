namespace SpatialData.Contracts.Layers;

public sealed record LayerMetadataDto(
    string Layer,
    string DisplayName,
    string SourceTable,
    string SourceIdColumn,
    string SourceNameColumn,
    string SourceStatusColumn,
    string SourceGeomColumn,
    double? DefaultBufferMeters,
    string? ColorHex,
    string? IconId,
    string? Category,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? LastBufferRefresh,
    DateTimeOffset? LastVoronoiRefresh);

