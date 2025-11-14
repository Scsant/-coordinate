using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SpatialData.Application.Abstractions;
using SpatialData.Infrastructure.Repositories;

namespace SpatialData.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<SqlConnectionFactory>(sp =>
        {
            var connectionString = ResolveConnectionString(configuration);
            var logger = sp.GetRequiredService<ILogger<SqlConnectionFactory>>();
            var builder = new SqlConnectionStringBuilder(connectionString);

            logger.LogInformation(
                "Connecting to SQL Server data source={DataSource} initial catalog={InitialCatalog}",
                builder.DataSource,
                builder.InitialCatalog);

            return new SqlConnectionFactory(builder.ConnectionString);
        });

        services.AddScoped<ILayerMetadataRepository, LayerMetadataRepository>();
        services.AddScoped<ILayerFeaturesRepository, LayerFeaturesRepository>();

        return services;
    }

    private static string ResolveConnectionString(IConfiguration configuration)
    {
        var candidates = new[]
        {
            configuration.GetConnectionString("Database"),
            configuration["Database:ConnectionString"],
            configuration["SQLSERVER_CONNECTION"],
            Environment.GetEnvironmentVariable("SQLSERVER_CONNECTION")
        };

        var connectionString = candidates.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Database connection string not configured. Set 'ConnectionStrings:Database' or 'SQLSERVER_CONNECTION'.");
        }

        return connectionString;
    }
}

internal sealed class SqlConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(string connectionString)
        => _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));

    public SqlConnection Create() => new(_connectionString);
}

