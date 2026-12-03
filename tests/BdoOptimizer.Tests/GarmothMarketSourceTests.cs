using System.Net;
using System.Text;
using BdoOptimizer.Source;
using BdoOptimizer.Source.Garmoth;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BdoOptimizer.Tests;

public sealed class GarmothMarketSourceTests
{
    [Fact]
    public async Task FetchItemsMapsBackupNamesAndFiltersUnavailableBaseListings()
    {
        const string payload = """
            {
              "items": {
                "10": {
                  "name": "",
                  "backup_name": "Fallback item",
                  "main_key": 10,
                  "sub_items": [
                    { "sub_key": 0, "price": 100, "stock": 0 },
                    { "sub_key": 8, "price": 200, "stock": 5 }
                  ]
                },
                "11": {
                  "name": "Available item",
                  "backup_name": "Unused fallback",
                  "main_key": 11,
                  "sub_items": [
                    { "sub_key": 0, "price": 300, "stock": 2 }
                  ]
                },
                "invalid": {
                  "name": "Invalid item",
                  "backup_name": "Invalid item",
                  "main_key": 0,
                  "sub_items": []
                }
              }
            }
            """;
        var source = CreateSource(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        });

        var items = await source.FetchItemsAsync(default);

        Assert.Equal(2, items.Count);
        Assert.Equal(new ExternalMarketItem("10", "Fallback item", null), items[0]);
        Assert.Equal(new ExternalMarketItem("11", "Available item", 300), items[1]);
    }

    [Fact]
    public async Task FetchItemsRejectsHtmlResponses()
    {
        var source = CreateSource(new HttpResponseMessage(HttpStatusCode.Forbidden)
        {
            Content = new StringContent("<html>challenge</html>", Encoding.UTF8, "text/html")
        });

        await Assert.ThrowsAsync<MarketSourceUnavailableException>(
            () => source.FetchItemsAsync(default));
    }

    [Fact]
    public async Task FetchItemsRejectsEmptyItemCollections()
    {
        var source = CreateSource(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"items\":{}}", Encoding.UTF8, "application/json")
        });

        await Assert.ThrowsAsync<MarketSourceUnavailableException>(
            () => source.FetchItemsAsync(default));
    }

    private static GarmothMarketSource CreateSource(HttpResponseMessage response)
    {
        var http = new HttpClient(new StubHttpMessageHandler(response))
        {
            BaseAddress = new Uri("https://garmoth.test/")
        };
        return new GarmothMarketSource(
            http,
            Options.Create(new GarmothOptions { MinStock = 1 }),
            NullLogger<GarmothMarketSource>.Instance);
    }

    private sealed class StubHttpMessageHandler(HttpResponseMessage response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(response);
    }
}
