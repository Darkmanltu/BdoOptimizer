using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using BdoOptimizer.Source.Garmoth;

namespace BdoOptimizer.Source;

public sealed class FileMarketSource(string filePath, ILogger<FileMarketSource> logger) : IMarketSource
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public async Task<IReadOnlyList<ExternalMarketItem>> FetchItemsAsync(CancellationToken cancellationToken)
    {
        GarmothMarketResponse? payload;
        try
        {
            await using var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 64 * 1024,
                options: FileOptions.Asynchronous | FileOptions.SequentialScan);
            payload = await JsonSerializer.DeserializeAsync<GarmothMarketResponse>(
                stream, JsonOptions, cancellationToken);
        }
        catch (IOException ex)
        {
            logger.LogError(ex, "Could not read market data file {FilePath}", filePath);
            throw new MarketSourceUnavailableException("Could not read the market data file.", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogError(ex, "Access denied reading market data file {FilePath}", filePath);
            throw new MarketSourceUnavailableException("Could not read the market data file.", ex);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Market data file {FilePath} contains invalid JSON", filePath);
            throw new MarketSourceUnavailableException("The market data file contains invalid JSON.", ex);
        }

        if (payload?.Items is not { Count: > 0 } sourceItems)
            throw new MarketSourceUnavailableException("The market data file contains no items.");

        var items = new List<ExternalMarketItem>(sourceItems.Count);
        var skipped = 0;
        foreach (var (key, sourceItem) in sourceItems)
        {
            var id = sourceItem.MainKey > 0
                ? sourceItem.MainKey
                : long.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var keyId)
                    ? keyId
                    : 0;
            if (id <= 0 || id > int.MaxValue)
            {
                skipped++;
                continue;
            }

            var name = !string.IsNullOrWhiteSpace(sourceItem.Name)
                ? sourceItem.Name
                : !string.IsNullOrWhiteSpace(sourceItem.BackupName)
                    ? sourceItem.BackupName
                    : $"Item {id}";
            var baseListing = sourceItem.SubItems?.FirstOrDefault(listing => listing.SubKey == 0);
            var price = baseListing?.Price is > 0 ? baseListing.Price : null;
            items.Add(new ExternalMarketItem(
                id.ToString(CultureInfo.InvariantCulture), name, price));
        }

        if (items.Count == 0)
            throw new MarketSourceUnavailableException("The market data file contains no usable item records.");

        logger.LogInformation(
            "Loaded {ItemCount} market items from file; skipped {SkippedCount} invalid IDs",
            items.Count,
            skipped);
        return items;
    }
}
