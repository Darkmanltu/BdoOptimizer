using BdoOptimizer.Data;
using BdoOptimizer.Models;
using BdoOptimizer.Services;
using BdoOptimizer.Source;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BdoOptimizer.Tests;

public sealed class MarketSyncServiceTests
{
    [Fact]
    public async Task SyncAddsUpdatesAndSkipsInvalidDuplicateAndUnchangedItems()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var oldTimestamp = new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);
        db.Items.Add(new Item { Id = 2, Name = "Old name", Price = 40, PriceUpdatedAt = oldTimestamp });
        await db.SaveChangesAsync();

        var source = new FakeMarketSource(
        [
            new ExternalMarketItem("1", "New item", 100),
            new ExternalMarketItem("2", "Updated item", 60),
            new ExternalMarketItem("bad-id", "Invalid item", 1),
            new ExternalMarketItem("1", "Duplicate item", 200)
        ]);
        var service = new MarketSyncService(db, source);

        var firstSync = await service.SyncAsync(default);

        Assert.Equal(new MarketSyncResult(1, 1, 2), firstSync);
        var items = await db.Items.AsNoTracking().OrderBy(item => item.Id).ToListAsync();
        Assert.Equal(2, items.Count);
        Assert.Equal("New item", items[0].Name);
        Assert.Equal(100, items[0].Price);
        Assert.Equal("Updated item", items[1].Name);
        Assert.Equal(60, items[1].Price);
        Assert.NotEqual(oldTimestamp, items[1].PriceUpdatedAt);

        var repeatedSync = await service.SyncAsync(default);

        Assert.Equal(new MarketSyncResult(0, 0, 4), repeatedSync);
    }

    private sealed class FakeMarketSource(IReadOnlyList<ExternalMarketItem> items) : IMarketSource
    {
        public Task<IReadOnlyList<ExternalMarketItem>> FetchItemsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(items);
    }
}
