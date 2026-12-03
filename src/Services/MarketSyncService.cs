using System.Globalization;
using BdoOptimizer.Data;
using BdoOptimizer.Models;
using BdoOptimizer.Source;
using Microsoft.EntityFrameworkCore;

namespace BdoOptimizer.Services;

public sealed record MarketSyncResult(int Added, int Updated, int Skipped);

public interface IMarketSyncService
{
    Task<MarketSyncResult> SyncAsync(CancellationToken cancellationToken);
}

public sealed class MarketSyncService(AppDbContext db, IMarketSource marketSource) : IMarketSyncService
{
    public async Task<MarketSyncResult> SyncAsync(CancellationToken cancellationToken)
    {
        var sourceItems = await marketSource.FetchItemsAsync(cancellationToken);
        if (sourceItems.Count == 0)
            throw new MarketSourceUnavailableException("The market source returned no items.");

        var existingItems = await db.Items.ToDictionaryAsync(item => item.Id, cancellationToken);
        var seenIds = new HashSet<int>();
        var now = DateTimeOffset.UtcNow;
        var added = 0;
        var updated = 0;
        var skipped = 0;

        foreach (var sourceItem in sourceItems)
        {
            if (!int.TryParse(sourceItem.Id, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ||
                id <= 0 ||
                string.IsNullOrWhiteSpace(sourceItem.Name) ||
                !seenIds.Add(id))
            {
                skipped++;
                continue;
            }

            if (!existingItems.TryGetValue(id, out var item))
            {
                item = new Item
                {
                    Id = id,
                    Name = sourceItem.Name,
                    Price = sourceItem.Price,
                    PriceUpdatedAt = sourceItem.Price.HasValue ? now : null
                };
                db.Items.Add(item);
                existingItems.Add(id, item);
                added++;
                continue;
            }

            var nameChanged = item.Name != sourceItem.Name;
            var priceChanged = item.Price != sourceItem.Price;
            if (!nameChanged && !priceChanged)
            {
                skipped++;
                continue;
            }

            item.Name = sourceItem.Name;
            if (priceChanged)
            {
                item.Price = sourceItem.Price;
                item.PriceUpdatedAt = sourceItem.Price.HasValue ? now : null;
            }
            updated++;
        }

        await db.SaveChangesAsync(cancellationToken);
        return new MarketSyncResult(added, updated, skipped);
    }
}
