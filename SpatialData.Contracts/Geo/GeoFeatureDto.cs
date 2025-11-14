using System.Text.Json;

namespace SpatialData.Contracts.Geo;

public sealed record GeoFeatureDto(
    string Type,
    string Id,
    JsonElement Geometry,
    JsonElement Properties)
{
    public GeoFeatureDto(string id, JsonElement geometry, JsonElement properties)
        : this("Feature", id, geometry, properties)
    {
    }
}



