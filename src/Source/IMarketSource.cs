namespace BdoOptimizer.Source;

public sealed record ExternalMarketItem(string Id, string Name, long? Price);

public interface IMarketSource
{
    Task<IReadOnlyList<ExternalMarketItem>> FetchItemsAsync(CancellationToken cancellationToken);
}

public sealed class MarketSourceUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
