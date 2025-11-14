using SpatialData.Application.Abstractions;
using SpatialData.Contracts.Layers;

namespace SpatialData.Application.Layers;

internal sealed class LayerService(ILayerMetadataRepository repository) : ILayerService
{
    private readonly ILayerMetadataRepository _repository = repository;

    public async Task<IReadOnlyList<LayerMetadataDto>> GetLayersAsync(CancellationToken cancellationToken)
    {
        var items = await _repository.GetAllAsync(cancellationToken);

        return items
            .OrderBy(x => x.DisplayName, StringComparer.InvariantCultureIgnoreCase)
            .Select(x => new LayerMetadataDto(
                x.Layer,
                x.DisplayName,
                x.SourceTable,
                x.SourceIdColumn,
                x.SourceNameColumn,
                x.SourceStatusColumn,
                x.SourceGeomColumn,
                x.DefaultBufferMeters,
                x.ColorHex,
                x.IconId,
                x.Category,
                x.IsActive,
                x.CreatedAt,
                x.UpdatedAt,
                x.LastBufferRefresh,
                x.LastVoronoiRefresh))
            .ToList();
    }
}




