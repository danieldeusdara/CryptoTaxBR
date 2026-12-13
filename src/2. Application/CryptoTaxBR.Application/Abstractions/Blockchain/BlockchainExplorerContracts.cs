namespace CryptoTaxBR.Application.Abstractions.Blockchain;

/// <summary>
/// Read-only public explorer access. Implementations must not accept or store seed phrases or private keys.
/// </summary>
public interface IBlockchainExplorerClient
{
    /// <summary>Network key this client can read, for example ethereum-mainnet.</summary>
    string NetworkKey { get; }

    long ChainId { get; }

    Task<ExplorerAddressRead> ReadAddressAsync(
        string address,
        string? syncCursor,
        CancellationToken cancellationToken);
}

public enum ExplorerMovementKind
{
    Native = 1,
    Token = 2,
}

/// <summary>
/// One public explorer row. Quantities stay in base units (integer strings) until normalization.
/// </summary>
public sealed record ExplorerRawTransaction(
    string Hash,
    long BlockNumber,
    DateTimeOffset OccurredAt,
    string From,
    string? To,
    ExplorerMovementKind Kind,
    string? NativeAssetIdentifier,
    string? AssetSymbol,
    string? AssetName,
    string? ValueRaw,
    int? ValueDecimals,
    string? FeeRaw,
    int? FeeDecimals,
    string? TokenContract,
    int? EventIndex,
    bool? Succeeded,
    string RawJson);

public sealed record ExplorerAddressRead(
    IReadOnlyList<ExplorerRawTransaction> Transactions,
    bool HasMore,
    string NextCursor);

public sealed class BlockchainExplorerException : Exception
{
    public BlockchainExplorerException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
