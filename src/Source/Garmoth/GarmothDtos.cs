using System.Text.Json.Serialization;

namespace BdoOptimizer.Source.Garmoth;

public sealed record GarmothMarketResponse(
    [property: JsonPropertyName("items")] Dictionary<string, GarmothItem>? Items);

public sealed record GarmothItem(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("backup_name")] string? BackupName,
    [property: JsonPropertyName("main_key")] long MainKey,
    [property: JsonPropertyName("sub_items")] List<GarmothSubItem>? SubItems);

public sealed record GarmothSubItem(
    [property: JsonPropertyName("sub_key")] int SubKey,
    [property: JsonPropertyName("price")] long? Price,
    [property: JsonPropertyName("stock")] long? Stock);
