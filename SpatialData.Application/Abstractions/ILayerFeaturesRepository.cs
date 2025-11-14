using SpatialData.Contracts.Geo;
using SpatialData.Domain.Layers;

namespace SpatialData.Application.Abstractions;

public interface ILayerFeaturesRepository
{
    Task<FeatureCollectionDto> GetPointsAsync(LayerMetadata metadata, FeatureQuery query, CancellationToken cancellationToken);
    Task<FeatureCollectionDto> GetBuffersAsync(LayerMetadata metadata, FeatureQuery query, CancellationToken cancellationToken);
    Task<FeatureCollectionDto> GetVoronoiAsync(LayerMetadata metadata, FeatureQuery query, CancellationToken cancellationToken);
}




