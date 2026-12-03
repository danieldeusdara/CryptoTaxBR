using CryptoTaxBR.Domain.Assets;

namespace CryptoTaxBR.Application.Features.Assets;

public sealed record AssetResponse(
    Guid Id,
    string CanonicalKey,
    AssetType AssetType,
    string Name,
    string Symbol,
    Guid? NetworkId,
    string? ContractAddress,
    string? MintAddress,
    int? Decimals,
    bool IsActive,
    string MetadataSource,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CreateAssetCommand(
    AssetType AssetType,
    string Name,
    string Symbol,
    string MetadataSource,
    Guid? NetworkId,
    string? NativeAssetIdentifier,
    string? ContractAddress,
    string? MintAddress,
    string? ProviderNamespace,
    string? ProviderAssetId,
    string? FiatCurrencyCode,
    int? Decimals);

public sealed record UpdateAssetCommand(
    Guid Id,
    string Name,
    string Symbol,
    int? Decimals,
    string MetadataSource,
    bool IsActive);

public sealed record GetAssetQuery(Guid Id);

public sealed record ListAssetsQuery;
