using SpatialData.Application.Abstractions;
using SpatialData.Contracts.Geo;
using SpatialData.Domain.Geometry;
using SpatialData.Domain.Layers;

namespace SpatialData.Application.Layers;

internal sealed class SpatialQueryService(
    ILayerMetadataRepository metadataRepository,
    ILayerFeaturesRepository featuresRepository) : ISpatialQueryService
{
    private readonly ILayerMetadataRepository _metadataRepository = metadataRepository;
    private readonly ILayerFeaturesRepository _featuresRepository = featuresRepository;

    public async Task<FeatureCollectionDto> GetPointsAsync(string layer, BoundingBox? bbox, int? limit, string? status, string? search, CancellationToken cancellationToken)
    {
        var metadata = await ResolveLayerMetadata(layer, cancellationToken);

        var query = new FeatureQuery
        {
            BoundingBox = bbox,
            Limit = limit,
            Status = status,
            Search = search,
            EnsureGenerated = false
        };

        return await _featuresRepository.GetPointsAsync(metadata, query, cancellationToken);
    }

    public async Task<FeatureCollectionDto> GetBuffersAsync(string layer, double? distanceMeters, BoundingBox? bbox, bool regenerate, CancellationToken cancellationToken)
    {
        var metadata = await ResolveLayerMetadata(layer, cancellationToken);

        var query = new FeatureQuery
        {
            BoundingBox = bbox,
            DistanceMeters = distanceMeters,
            EnsureGenerated = regenerate
        };

        return await _featuresRepository.GetBuffersAsync(metadata, query, cancellationToken);
    }

    public async Task<FeatureCollectionDto> GetVoronoiAsync(string layer, BoundingBox? bbox, bool regenerate, CancellationToken cancellationToken)
    {
        var metadata = await ResolveLayerMetadata(layer, cancellationToken);

        var query = new FeatureQuery
        {
            BoundingBox = bbox,
            EnsureGenerated = regenerate
        };

        return await _featuresRepository.GetVoronoiAsync(metadata, query, cancellationToken);
    }

    private async Task<LayerMetadata> ResolveLayerMetadata(string layer, CancellationToken cancellationToken)
    {
        var metadata = await _metadataRepository.GetByLayerAsync(layer, cancellationToken);
        if (metadata is null || !metadata.IsActive)
        {
            throw new KeyNotFoundException($"Layer '{layer}' não encontrado ou inativo.");
        }

        return metadata;
    }
}





