using SpatialData.Contracts.Geo;
using SpatialData.Domain.Geometry;

namespace SpatialData.Application.Layers;

public interface ISpatialQueryService
{
    Task<FeatureCollectionDto> GetPointsAsync(string layer, BoundingBox? bbox, int? limit, string? status, string? search, CancellationToken cancellationToken);
    Task<FeatureCollectionDto> GetBuffersAsync(string layer, double? distanceMeters, BoundingBox? bbox, bool regenerate, CancellationToken cancellationToken);
    Task<FeatureCollectionDto> GetVoronoiAsync(string layer, BoundingBox? bbox, bool regenerate, CancellationToken cancellationToken);
}





