using BdoOptimizer.Source;
using Microsoft.Extensions.Logging.Abstractions;

namespace BdoOptimizer.Tests;

public sealed class FileMarketSourceTests
{
    [Fact]
    public async Task FetchItemsMapsIdsNamesAndBaseListingPrices()
    {
        var path = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(path, """
                {
                  "items": {
                    "10": {
                      "main_key": 10,
                      "name": "Sample item",
                      "backup_name": "Backup name",
                      "sub_items": [
                        { "sub_key": 8, "price": 999, "stock": 1 },
                        { "sub_key": 0, "price": 123, "stock": 0 }
                      ]
                    },
                    "11": {
                      "main_key": 11,
                      "name": "",
                      "backup_name": "Fallback item",
                      "sub_items": []
                    }
                  }
                }
                """);
            var source = new FileMarketSource(path, NullLogger<FileMarketSource>.Instance);

            var items = await source.FetchItemsAsync(default);

            Assert.Equal(2, items.Count);
            Assert.Equal(new ExternalMarketItem("10", "Sample item", 123), items[0]);
            Assert.Equal(new ExternalMarketItem("11", "Fallback item", null), items[1]);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
