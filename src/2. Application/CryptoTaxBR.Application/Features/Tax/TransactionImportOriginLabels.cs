using CryptoTaxBR.Domain.Imports;
using CryptoTaxBR.Domain.Tax;
using CryptoTaxBR.Domain.Transactions;

namespace CryptoTaxBR.Application.Features.Tax;

public static class TransactionImportOriginLabels
{
    public static string? Resolve(Transaction transaction, ImportBatch? importBatch)
    {
        if (importBatch is null)
        {
            return transaction.NetworkId is not null ? "Blockchain" : null;
        }

        if (ForeignExchangeImportSourceKeys.DefaultForeignExchangeKeys.Contains(importBatch.SourceKey))
        {
            return importBatch.SourceKey.Equals(
                ForeignExchangeImportSourceKeys.BinanceSpotTrades,
                StringComparison.OrdinalIgnoreCase)
                ? "Binance"
                : "Exchange (CSV)";
        }

        if (BlockchainExplorerImportSourceKeys.IsExplorerSourceKey(importBatch.SourceKey))
        {
            return "Blockchain";
        }

        return importBatch.SourceType switch
        {
            ImportSourceType.ExchangeCsv => "Exchange (CSV)",
            ImportSourceType.WalletProvider => "Blockchain",
            _ => importBatch.SourceKey,
        };
    }
}