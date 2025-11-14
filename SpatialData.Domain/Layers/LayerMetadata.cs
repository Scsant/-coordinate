namespace SpatialData.Domain.Layers;

public sealed record LayerMetadata
{
    public string Layer { get; init; } = default!;
    public string DisplayName { get; init; } = default!;
    public string SourceTable { get; init; } = default!;
    public string SourceIdColumn { get; init; } = default!;
    public string SourceNameColumn { get; init; } = default!;
    public string SourceStatusColumn { get; init; } = default!;
    public string SourceGeomColumn { get; init; } = default!;
    public double? DefaultBufferMeters { get; init; }
    public string? ColorHex { get; init; }
    public string? IconId { get; init; }
    public string? Category { get; init; }
    public bool IsActive { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
    public DateTimeOffset? LastBufferRefresh { get; init; }
    public DateTimeOffset? LastVoronoiRefresh { get; init; }
}




