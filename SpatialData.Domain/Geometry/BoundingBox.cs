namespace SpatialData.Domain.Geometry;

public sealed record BoundingBox(double MinLongitude, double MinLatitude, double MaxLongitude, double MaxLatitude)
{
    public bool IsValid =>
        MinLongitude < MaxLongitude &&
        MinLatitude < MaxLatitude &&
        MinLongitude >= -180 && MaxLongitude <= 180 &&
        MinLatitude >= -90 && MaxLatitude <= 90;

    public override string ToString() =>
        $"{MinLongitude},{MinLatitude},{MaxLongitude},{MaxLatitude}";
}





