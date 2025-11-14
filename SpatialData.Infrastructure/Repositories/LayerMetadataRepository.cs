using Dapper;
using Microsoft.Data.SqlClient;
using SpatialData.Application.Abstractions;
using SpatialData.Domain.Layers;

namespace SpatialData.Infrastructure.Repositories;

internal sealed class LayerMetadataRepository(SqlConnectionFactory connectionFactory) : ILayerMetadataRepository
{
    static LayerMetadataRepository() =>
        DefaultTypeMap.MatchNamesWithUnderscores = true;

    private readonly SqlConnectionFactory _connectionFactory = connectionFactory;

    private const string BaseSelect = """
        select
            layer,
            display_name,
            source_table,
            source_id_column,
            source_name_column,
            source_status_column,
            source_geom_column,
            default_buffer_m,
            color_hex,
            icon_id,
            category,
            is_active,
            created_at AT TIME ZONE 'UTC' as created_at,
            updated_at AT TIME ZONE 'UTC' as updated_at,
            case when last_buffer_refresh is null then null else last_buffer_refresh AT TIME ZONE 'UTC' end as last_buffer_refresh,
            case when last_voronoi_refresh is null then null else last_voronoi_refresh AT TIME ZONE 'UTC' end as last_voronoi_refresh
        from analysis.layer_metadata
        """;

    private const string SqlAll = BaseSelect + "\norder by display_name;";
    private const string SqlSingle = """
        select top (1)
            layer,
            display_name,
            source_table,
            source_id_column,
            source_name_column,
            source_status_column,
            source_geom_column,
            default_buffer_m,
            color_hex,
            icon_id,
            category,
            is_active,
            created_at,
            updated_at,
            last_buffer_refresh,
            last_voronoi_refresh
        from analysis.layer_metadata
        where layer = @layer;
        """;

    public async Task<IReadOnlyList<LayerMetadata>> GetAllAsync(CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(SqlAll, cancellationToken: cancellationToken);
        var result = await connection.QueryAsync<LayerMetadata>(command);

        return result.ToList();
    }

    public async Task<LayerMetadata?> GetByLayerAsync(string layer, CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(SqlSingle, new { layer }, cancellationToken: cancellationToken);
        return await connection.QueryFirstOrDefaultAsync<LayerMetadata>(command);
    }
}

