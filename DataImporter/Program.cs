using System.Data;
using System.Linq;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.SqlServer.Types;

var connectionString = ResolveConnectionString(args);
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Defina a connection string via argumento '--connection-string=\"...\"' ou variável de ambiente 'SQLSERVER_CONNECTION'.");
    return 1;
}

var datasets = new[]
{
    new Dataset("ambulatorios_de_especialidades.json", "dbo.ambulatorios_de_especialidades"),
    new Dataset("bibliotecas.json", "dbo.bibliotecas"),
    new Dataset("bosques_e_pontos_de_leitura.json", "dbo.bosques_e_pontos_de_leitura"),
    new Dataset("hospitais.json", "dbo.hospitais"),
    new Dataset("museus.json", "dbo.museus"),
    new Dataset("pronto-socorros.json", "dbo.pronto_socorros"),
    new Dataset("ubs.json", "dbo.ubs")
};

await using var connection = new SqlConnection(connectionString);
await connection.OpenAsync();

foreach (var dataset in datasets)
{
    var filePath = ResolveDatasetPath(dataset.FileName);
    if (filePath is null)
    {
        Console.Error.WriteLine($"[WARN] Arquivo '{dataset.FileName}' não encontrado. Ignorando.");
        continue;
    }

    Console.WriteLine($"Importando '{dataset.FileName}' para '{dataset.TableName}'...");

    await using var stream = File.OpenRead(filePath);
    using var document = await JsonDocument.ParseAsync(stream);
    if (document.RootElement.ValueKind != JsonValueKind.Array)
    {
        Console.Error.WriteLine($"[ERRO] Conteúdo de '{dataset.FileName}' não é um array JSON.");
        continue;
    }

    var rows = new List<RowData>();
    foreach (var element in document.RootElement.EnumerateArray())
    {
        try
        {
            var row = ParseRow(element);
            if (row is not null)
            {
                rows.Add(row.Value);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[ERRO] Falha ao preparar item JSON: {ex.Message}");
        }
    }

    if (rows.Count == 0)
    {
        Console.WriteLine($"Nenhum registro válido encontrado em '{dataset.FileName}'.");
        continue;
    }

    await InsertRowsAsync(connection, dataset.TableName, rows);
    Console.WriteLine($"Concluído: {rows.Count} registros em '{dataset.TableName}'.");
}

return 0;

static string? ResolveConnectionString(string[] args)
{
    var fromArg = args
        .FirstOrDefault(a => a.StartsWith("--connection-string=", StringComparison.OrdinalIgnoreCase));
    if (!string.IsNullOrWhiteSpace(fromArg))
    {
        return fromArg[(fromArg.IndexOf('=') + 1)..].Trim();
    }

    var envCandidates = new[]
    {
        Environment.GetEnvironmentVariable("SQLSERVER_CONNECTION"),
        Environment.GetEnvironmentVariable("SUPABASE_DB_CONNECTION") // fallback caso variável antiga ainda esteja setada
    };

    return envCandidates.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
}

static string? ResolveDatasetPath(string fileName)
{
    var candidates = new[]
    {
        Path.Combine(Directory.GetCurrentDirectory(), fileName),
        Path.Combine(Directory.GetCurrentDirectory(), "..", fileName),
        Path.Combine(AppContext.BaseDirectory, fileName),
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", fileName),
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", fileName)
    };

    return candidates.FirstOrDefault(File.Exists);
}

static RowData? ParseRow(JsonElement element)
{
    if (!element.TryGetProperty("id", out var idElement) || idElement.ValueKind != JsonValueKind.Number)
    {
        return null;
    }

    var id = idElement.GetInt32();
    var nome = element.GetPropertyOrDefault("nome");
    if (string.IsNullOrWhiteSpace(nome))
    {
        throw new InvalidOperationException($"Registro {id} sem nome.");
    }

    var latitude = element.GetDoubleOrNull("latitude");
    var longitude = element.GetDoubleOrNull("longitude");
    if (latitude is null || longitude is null)
    {
        throw new InvalidOperationException($"Registro {id} sem latitude/longitude.");
    }

    if (latitude.Value is < -90 or > 90)
    {
        throw new InvalidOperationException($"Registro {id} possui latitude inválida ({latitude.Value}).");
    }

    if (longitude.Value is < -180 or > 180)
    {
        throw new InvalidOperationException($"Registro {id} possui longitude inválida ({longitude.Value}).");
    }

    var row = new RowData(
        id,
        nome,
        element.GetPropertyOrDefault("descricao"),
        element.GetPropertyOrDefault("status"),
        element.GetPropertyOrDefault("tipoOperacao"),
        element.GetUnixDateOrNull("dataCadastro"),
        ResolveSubCategoriaId(element),
        ResolveCategoriaId(element),
        latitude.Value,
        longitude.Value,
        element.GetRawText());

    return row;
}

static int? ResolveSubCategoriaId(JsonElement element)
{
    if (element.TryGetProperty("idSubCategoria", out var idSub))
    {
        if (idSub.TryGetInt32(out var value))
        {
            return value;
        }
    }

    if (element.TryGetProperty("subCategoria", out var sub) && sub.TryGetProperty("id", out var subId))
    {
        if (subId.TryGetInt32(out var value))
        {
            return value;
        }
    }

    return null;
}

static int? ResolveCategoriaId(JsonElement element)
{
    if (element.TryGetProperty("subCategoria", out var sub) &&
        sub.TryGetProperty("categoria", out var cat) &&
        cat.TryGetProperty("id", out var catId) &&
        catId.TryGetInt32(out var value))
    {
        return value;
    }

    return null;
}

static async Task InsertRowsAsync(SqlConnection connection, string tableName, List<RowData> rows)
{
    const string sqlTemplate = """
        MERGE {0} AS target
        USING (VALUES (@id, @nome, @descricao, @status, @tipo_operacao, @data_cadastro, @subcategoria_id, @categoria_id, @geom, @raw))
            AS source (id, nome, descricao, status, tipo_operacao, data_cadastro, subcategoria_id, categoria_id, geom, raw)
        ON target.id = source.id
        WHEN MATCHED THEN
            UPDATE SET
                nome = source.nome,
                descricao = source.descricao,
                status = source.status,
                tipo_operacao = source.tipo_operacao,
                data_cadastro = source.data_cadastro,
                subcategoria_id = source.subcategoria_id,
                categoria_id = source.categoria_id,
                geom = source.geom,
                raw = source.raw,
                updated_at = SYSDATETIME()
        WHEN NOT MATCHED THEN
            INSERT (id, nome, descricao, status, tipo_operacao, data_cadastro, subcategoria_id, categoria_id, geom, raw)
            VALUES (source.id, source.nome, source.descricao, source.status, source.tipo_operacao, source.data_cadastro, source.subcategoria_id, source.categoria_id, source.geom, source.raw);
        """;

    var commandText = string.Format(sqlTemplate, QuoteTableName(tableName));

    await using var transaction = await connection.BeginTransactionAsync();

    foreach (var row in rows)
    {
        using var command = new SqlCommand(commandText, connection, (SqlTransaction)transaction);
        command.Parameters.AddWithValue("@id", row.Id);
        command.Parameters.AddWithValue("@nome", row.Nome);
        command.Parameters.AddWithNullableValue("@descricao", row.Descricao);
        command.Parameters.AddWithNullableValue("@status", row.Status);
        command.Parameters.AddWithNullableValue("@tipo_operacao", row.TipoOperacao);
        command.Parameters.AddWithNullableValue("@data_cadastro", row.DataCadastro);
        command.Parameters.AddWithNullableValue("@subcategoria_id", row.SubCategoriaId);
        command.Parameters.AddWithNullableValue("@categoria_id", row.CategoriaId);

        var geography = SqlGeography.Point(row.Latitude, row.Longitude, 4326);
        var geomParam = command.Parameters.Add("@geom", SqlDbType.Udt);
        geomParam.UdtTypeName = "geography";
        geomParam.Value = geography;

        var rawParam = command.Parameters.Add("@raw", SqlDbType.NVarChar, -1);
        rawParam.Value = row.RawJson;

        await command.ExecuteNonQueryAsync();
    }

    await transaction.CommitAsync();
}

static string QuoteTableName(string tableName)
{
    if (string.IsNullOrWhiteSpace(tableName))
    {
        throw new ArgumentException("Nome da tabela inválido.", nameof(tableName));
    }

    var parts = tableName.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    return string.Join(".", parts.Select(part => $"[{part}]"));
}

readonly record struct Dataset(string FileName, string TableName);

readonly record struct RowData(
    int Id,
    string Nome,
    string? Descricao,
    string? Status,
    string? TipoOperacao,
    DateTime? DataCadastro,
    int? SubCategoriaId,
    int? CategoriaId,
    double Latitude,
    double Longitude,
    string RawJson);

static class JsonElementExtensions
{
    public static string? GetPropertyOrDefault(this JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var value))
        {
            return value.ValueKind switch
            {
                JsonValueKind.Null => null,
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.TryGetInt64(out var number)
                    ? number.ToString()
                    : value.TryGetDouble(out var dbl)
                        ? dbl.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        : value.GetRawText(),
                _ => value.GetRawText()
            };
        }

        return null;
    }

    public static double? GetDoubleOrNull(this JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number))
        {
            return number;
        }

        if (value.ValueKind == JsonValueKind.String && double.TryParse(value.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out number))
        {
            return number;
        }

        return null;
    }

    public static DateTime? GetUnixDateOrNull(this JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var milliseconds))
        {
            return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).UtcDateTime;
        }

        if (value.ValueKind == JsonValueKind.String && long.TryParse(value.GetString(), out var parsed))
        {
            return DateTimeOffset.FromUnixTimeMilliseconds(parsed).UtcDateTime;
        }

        return null;
    }

    public static bool TryGetInt32(this JsonElement element, out int value)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Number when element.TryGetInt32(out value):
                return true;
            case JsonValueKind.String when int.TryParse(element.GetString(), out value):
                return true;
            default:
                value = default;
                return false;
        }
    }

    public static void AddWithNullableValue(this SqlParameterCollection collection, string parameterName, object? value)
    {
        if (value is null)
        {
            collection.AddWithValue(parameterName, DBNull.Value);
            return;
        }

        if (value is DateTime dateTime)
        {
            var parameter = new SqlParameter(parameterName, SqlDbType.DateTime2) { Value = dateTime };
            collection.Add(parameter);
            return;
        }

        collection.AddWithValue(parameterName, value);
    }
}

