using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using SpatialData.Application.Layers;
using SpatialData.Contracts.Geo;
using SpatialData.Contracts.Layers;
using SpatialData.Domain.Geometry;

namespace SpatialData.Api.Controllers;

[ApiController]
[Route("api/layers")]
public sealed class LayersController(
    ILayerService layerService,
    ISpatialQueryService spatialQueryService,
    ILogger<LayersController> logger) : ControllerBase
{
    private readonly ILayerService _layerService = layerService;
    private readonly ISpatialQueryService _spatialQueryService = spatialQueryService;
    private readonly ILogger<LayersController> _logger = logger;

    /// <summary>
    /// Lista metadados das camadas configuradas (tabelas origem, buffers padrão, ícones etc.).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LayerMetadataDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LayerMetadataDto>>> GetLayers(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching layer metadata");
        var layers = await _layerService.GetLayersAsync(cancellationToken);
        return Ok(layers);
    }

    [HttpGet("{layer}/points")]
    [ProducesResponseType(typeof(FeatureCollectionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FeatureCollectionDto>> GetLayerPoints(
        string layer,
        [FromQuery(Name = "bbox")] string? bboxRaw,
        [FromQuery] int? limit,
        [FromQuery] string? status,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        try
        {
            var bbox = ParseBoundingBox(bboxRaw);
            var result = await _spatialQueryService.GetPointsAsync(layer, bbox, limit, status, search, cancellationToken);
            return Ok(result);
        }
        catch (FormatException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("{layer}/buffers")]
    [ProducesResponseType(typeof(FeatureCollectionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FeatureCollectionDto>> GetLayerBuffers(
        string layer,
        [FromQuery(Name = "bbox")] string? bboxRaw,
        [FromQuery] double? distance,
        [FromQuery] bool regenerate = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var bbox = ParseBoundingBox(bboxRaw);
            var result = await _spatialQueryService.GetBuffersAsync(layer, distance, bbox, regenerate, cancellationToken);
            return Ok(result);
        }
        catch (FormatException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (NotSupportedException ex)
        {
            return StatusCode(StatusCodes.Status501NotImplemented, ex.Message);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("{layer}/voronoi")]
    [ProducesResponseType(typeof(FeatureCollectionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FeatureCollectionDto>> GetLayerVoronoi(
        string layer,
        [FromQuery(Name = "bbox")] string? bboxRaw,
        [FromQuery] bool regenerate = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var bbox = ParseBoundingBox(bboxRaw);
            var result = await _spatialQueryService.GetVoronoiAsync(layer, bbox, regenerate, cancellationToken);
            return Ok(result);
        }
        catch (FormatException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (NotSupportedException ex)
        {
            return StatusCode(StatusCodes.Status501NotImplemented, ex.Message);
        }
    }

    private static BoundingBox? ParseBoundingBox(string? bboxRaw)
    {
        if (string.IsNullOrWhiteSpace(bboxRaw))
        {
            return null;
        }

        var parts = bboxRaw.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 4)
        {
            throw new FormatException("Parâmetro bbox deve seguir o formato 'minLon,minLat,maxLon,maxLat'.");
        }

        if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var minLon) ||
            !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var minLat) ||
            !double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var maxLon) ||
            !double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var maxLat))
        {
            throw new FormatException("Parâmetro bbox contém valores inválidos.");
        }

        var bbox = new BoundingBox(minLon, minLat, maxLon, maxLat);
        if (!bbox.IsValid)
        {
            throw new FormatException("Parâmetro bbox inválido.");
        }

        return bbox;
    }
}

