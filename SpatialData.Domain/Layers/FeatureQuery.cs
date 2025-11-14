using SpatialData.Domain.Geometry;

namespace SpatialData.Domain.Layers;

public sealed record FeatureQuery
{
    public BoundingBox? BoundingBox { get; init; }
    public int? Limit { get; init; }
    public double? DistanceMeters { get; init; }
    public bool EnsureGenerated { get; init; } = true;
    public string? Status { get; init; }
    public string? Search { get; init; }
}





