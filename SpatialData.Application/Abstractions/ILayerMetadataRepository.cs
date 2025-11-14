using SpatialData.Domain.Layers;

namespace SpatialData.Application.Abstractions;

public interface ILayerMetadataRepository
{
    Task<IReadOnlyList<LayerMetadata>> GetAllAsync(CancellationToken cancellationToken);
    Task<LayerMetadata?> GetByLayerAsync(string layer, CancellationToken cancellationToken);
}

