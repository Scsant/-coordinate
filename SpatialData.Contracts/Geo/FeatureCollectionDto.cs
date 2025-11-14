namespace SpatialData.Contracts.Geo;

public sealed record FeatureCollectionDto(
    string Type,
    string Layer,
    string LayerDisplayName,
    IReadOnlyList<GeoFeatureDto> Features)
{
    public FeatureCollectionDto(string layer, string layerDisplayName, IReadOnlyList<GeoFeatureDto> features)
        : this("FeatureCollection", layer, layerDisplayName, features)
    {
    }
}



