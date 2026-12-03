using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using BdoOptimizer.Source;
using Microsoft.Extensions.Options;

namespace BdoOptimizer.Source.Garmoth;

public sealed class GarmothMarketSource(
    HttpClient http,
    IOptions<GarmothOptions> options,
    ILogger<GarmothMarketSource> logger) : IMarketSource
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public async Task<IReadOnlyList<ExternalMarketItem>> FetchItemsAsync(
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/market?region={Uri.EscapeDataString(settings.Region)}");

        if (!string.IsNullOrWhiteSpace(settings.CloudflareClearance))
        {
            request.Headers.TryAddWithoutValidation(
                "Cookie",
                $"cf_clearance={settings.CloudflareClearance}");
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Could not reach the Garmoth market endpoint");
            throw new MarketSourceUnavailableException(
                "Could not reach the Garmoth market endpoint.",
                ex);
        }

        using (response)
        {
            var mediaType = response.Content.Headers.ContentType?.MediaType;
            if (!response.IsSuccessStatusCode ||
                !string.Equals(
                    mediaType,
                    "application/json",
                    StringComparison.OrdinalIgnoreCase))
            {
                var cfRay = response.Headers.TryGetValues("cf-ray", out var values)
                    ? values.FirstOrDefault()
                    : null;
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                var bodyPreview = body[..Math.Min(body.Length, 500)];

                logger.LogWarning(
                    "Garmoth market request failed: status {StatusCode}, content type {ContentType}, cf-ray {CfRay}, body preview {BodyPreview}",
                    (int)response.StatusCode,
                    mediaType ?? "unknown",
                    cfRay ?? "n/a",
                    bodyPreview);

                throw new MarketSourceUnavailableException(
                    $"Garmoth returned {(int)response.StatusCode} " +
                    $"({mediaType ?? "unknown content type"}); cf-ray={cfRay ?? "n/a"}");
            }

            GarmothMarketResponse? payload;
            try
            {
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                payload = await JsonSerializer.DeserializeAsync<GarmothMarketResponse>(
                    stream,
                    JsonOptions,
                    cancellationToken);
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "Garmoth returned JSON that could not be parsed");
                throw new MarketSourceUnavailableException(
                    "Garmoth returned JSON that does not match the expected market format.",
                    ex);
            }

            var sourceItems = payload?.Items;
            if (sourceItems is null || sourceItems.Count == 0)
            {
                throw new MarketSourceUnavailableException(
                    "Garmoth returned no market items.");
            }

            var items = new List<ExternalMarketItem>(sourceItems.Count);
            foreach (var (key, sourceItem) in sourceItems)
            {
                var id = sourceItem.MainKey > 0
                    ? sourceItem.MainKey.ToString(CultureInfo.InvariantCulture)
                    : key;

                if (!long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var numericId) ||
                    numericId <= 0)
                {
                    continue;
                }

                var name = !string.IsNullOrWhiteSpace(sourceItem.Name)
                    ? sourceItem.Name
                    : !string.IsNullOrWhiteSpace(sourceItem.BackupName)
                        ? sourceItem.BackupName
                        : $"Item {numericId}";

                var baseListing = sourceItem.SubItems?.FirstOrDefault(subItem => subItem.SubKey == 0);
                long? price = null;
                if (baseListing is { Price: > 0 } listing &&
                    listing.Stock is { } stock &&
                    stock >= settings.MinStock)
                {
                    price = listing.Price;
                }

                items.Add(new ExternalMarketItem(id, name, price));
            }

            if (items.Count == 0)
            {
                throw new MarketSourceUnavailableException(
                    "Garmoth returned market data, but no usable item records were found.");
            }

            logger.LogInformation(
                "Fetched {ItemCount} market items from Garmoth for region {Region}",
                items.Count,
                settings.Region);

            return items;
        }
    }
}
