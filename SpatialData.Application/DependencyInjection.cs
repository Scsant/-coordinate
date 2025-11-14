using Microsoft.Extensions.DependencyInjection;
using SpatialData.Application.Layers;

namespace SpatialData.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ILayerService, LayerService>();
        services.AddScoped<ISpatialQueryService, SpatialQueryService>();
        return services;
    }
}

