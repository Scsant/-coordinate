using SpatialData.Contracts.Layers;

namespace SpatialData.Application.Layers;

public interface ILayerService
{
    Task<IReadOnlyList<LayerMetadataDto>> GetLayersAsync(CancellationToken cancellationToken);
}




