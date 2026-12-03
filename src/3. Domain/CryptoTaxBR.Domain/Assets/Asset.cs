using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Domain.Assets;

public sealed class Asset : Entity
{
    private Asset()
    {
    }

    private Asset(
        Guid id,
        CanonicalKey canonicalKey,
        AssetType assetType,
        string name,
        string symbol,
        Guid? networkId,
        ContractAddress? contractAddress,
        MintAddress? mintAddress,
        int? decimals,
        string metadataSource,
        DateTimeOffset createdAt)
        : base(id)
    {
        CanonicalKey = canonicalKey;
        AssetType = assetType;
        Name = name;
        Symbol = symbol;
        NetworkId = networkId;
        ContractAddress = contractAddress;
        MintAddress = mintAddress;
        Decimals = decimals;
        MetadataSource = metadataSource;
        IsActive = true;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public CanonicalKey CanonicalKey { get; private set; } = null!;

    public AssetType AssetType { get; private set; }

    public string Name { get; private set; } = null!;

    public string Symbol { get; private set; } = null!;

    public Guid? NetworkId { get; private set; }

    public ContractAddress? ContractAddress { get; private set; }

    public MintAddress? MintAddress { get; private set; }

    /// <summary>
    /// Token scale when known. Null means unknown and is never treated as zero.
    /// </summary>
    public int? Decimals { get; private set; }

    public bool IsActive { get; private set; }

    public string MetadataSource { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Asset CreateNative(
        Guid id,
        Network network,
        string nativeAssetIdentifier,
        string name,
        string symbol,
        int? decimals,
        string metadataSource,
        DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(network);
        ValidateAssetType(AssetType.Native);

        return new Asset(
            id,
            CanonicalKey.ForNative(network.NetworkKey, nativeAssetIdentifier),
            AssetType.Native,
            ValidateName(name),
            ValidateSymbol(symbol),
            network.Id,
            contractAddress: null,
            mintAddress: null,
            ValidateDecimals(decimals),
            ValidateMetadataSource(metadataSource),
            Guard.Required(createdAt, "TimestampRequired", "Timestamp is required."));
    }

    public static Asset CreateToken(
        Guid id,
        Network network,
        string? contractAddress,
        string? mintAddress,
        string name,
        string symbol,
        int? decimals,
        string metadataSource,
        DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(network);

        var hasContract = !string.IsNullOrWhiteSpace(contractAddress);
        var hasMint = !string.IsNullOrWhiteSpace(mintAddress);
        if (!hasContract && !hasMint)
        {
            throw new DomainException(
                "TokenAddressRequired",
                "A token must have a contract address or a mint address.");
        }

        if (hasContract && hasMint)
        {
            throw new DomainException(
                "TokenAddressAmbiguous",
                "A token must not have both a contract address and a mint address.");
        }

        var contract = hasContract
            ? ContractAddress.Create(contractAddress!, network.Family)
            : null;
        var mint = hasMint
            ? MintAddress.Create(mintAddress!, network.Family)
            : null;

        return new Asset(
            id,
            CanonicalKey.ForToken(network.NetworkKey, contract?.Value ?? mint!.Value),
            AssetType.Token,
            ValidateName(name),
            ValidateSymbol(symbol),
            network.Id,
            contract,
            mint,
            ValidateDecimals(decimals),
            ValidateMetadataSource(metadataSource),
            Guard.Required(createdAt, "TimestampRequired", "Timestamp is required."));
    }

    public static Asset CreateExchangeAsset(
        Guid id,
        string providerNamespace,
        string providerAssetId,
        string name,
        string symbol,
        int? decimals,
        string metadataSource,
        DateTimeOffset createdAt)
    {
        return new Asset(
            id,
            CanonicalKey.ForExchangeAsset(providerNamespace, providerAssetId),
            AssetType.ExchangeAsset,
            ValidateName(name),
            ValidateSymbol(symbol),
            networkId: null,
            contractAddress: null,
            mintAddress: null,
            ValidateDecimals(decimals),
            ValidateMetadataSource(metadataSource),
            Guard.Required(createdAt, "TimestampRequired", "Timestamp is required."));
    }

    public static Asset CreateFiat(
        Guid id,
        string currencyCode,
        string name,
        string symbol,
        int? decimals,
        string metadataSource,
        DateTimeOffset createdAt)
    {
        return new Asset(
            id,
            CanonicalKey.ForFiat(currencyCode),
            AssetType.Fiat,
            ValidateName(name),
            ValidateSymbol(symbol),
            networkId: null,
            contractAddress: null,
            mintAddress: null,
            ValidateDecimals(decimals),
            ValidateMetadataSource(metadataSource),
            Guard.Required(createdAt, "TimestampRequired", "Timestamp is required."));
    }

    public void UpdateDetails(
        string name,
        string symbol,
        int? decimals,
        string metadataSource,
        bool isActive,
        DateTimeOffset updatedAt)
    {
        var timestamp = Guard.Required(updatedAt, "TimestampRequired", "Timestamp is required.");
        if (timestamp < CreatedAt)
        {
            throw new DomainException(
                "TimestampInvalid",
                "Updated time cannot be earlier than creation time.");
        }

        Name = ValidateName(name);
        Symbol = ValidateSymbol(symbol);
        Decimals = ValidateDecimals(decimals);
        MetadataSource = ValidateMetadataSource(metadataSource);
        IsActive = isActive;
        UpdatedAt = timestamp;
    }

    private static void ValidateAssetType(AssetType assetType)
    {
        if (!Enum.IsDefined(assetType))
        {
            throw new DomainException("AssetTypeInvalid", "Asset type is invalid.");
        }
    }

    private static string ValidateName(string name) =>
        Guard.Required(name, "AssetNameRequired", "Asset name is required.");

    private static string ValidateSymbol(string symbol) =>
        Guard.Required(symbol, "AssetSymbolRequired", "Asset symbol is required.");

    private static string ValidateMetadataSource(string metadataSource) =>
        Guard.Required(metadataSource, "MetadataSourceRequired", "Metadata source is required.");

    private static int? ValidateDecimals(int? decimals)
    {
        if (decimals is < 0)
        {
            throw new DomainException("DecimalsInvalid", "Asset decimals cannot be negative.");
        }

        return decimals;
    }
}
