using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Assets;
using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Application.Features.Assets;

internal static class AssetMapper
{
    public static AssetResponse ToResponse(Asset asset) =>
        new(
            asset.Id,
            asset.CanonicalKey.Value,
            asset.AssetType,
            asset.Name,
            asset.Symbol,
            asset.NetworkId,
            asset.ContractAddress?.Value,
            asset.MintAddress?.Value,
            asset.Decimals,
            asset.IsActive,
            asset.MetadataSource,
            asset.CreatedAt,
            asset.UpdatedAt);
}

public sealed class CreateAssetHandler(
    IAssetRepository assets,
    INetworkRepository networks,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public Task<Result<AssetResponse>> HandleAsync(
        CreateAssetCommand command,
        CancellationToken cancellationToken) =>
        Result<AssetResponse>.CatchDomainAsync(() => CreateAsync(command, cancellationToken));

    private async Task<Result<AssetResponse>> CreateAsync(
        CreateAssetCommand command,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(command.AssetType))
        {
            return Result<AssetResponse>.Failure("AssetTypeInvalid", "Asset type is invalid.");
        }

        var createdAt = timeProvider.GetUtcNow();
        var asset = command.AssetType switch
        {
            AssetType.Native => await CreateNativeAsync(command, createdAt, cancellationToken),
            AssetType.Token => await CreateTokenAsync(command, createdAt, cancellationToken),
            AssetType.ExchangeAsset => CreateExchange(command, createdAt),
            AssetType.Fiat => CreateFiat(command, createdAt),
            _ => throw new DomainException("AssetTypeInvalid", "Asset type is invalid."),
        };

        if (await assets.GetByCanonicalKeyAsync(asset.CanonicalKey, cancellationToken) is not null)
        {
            return Result<AssetResponse>.Failure(
                "CanonicalKeyAlreadyExists",
                "An asset with this canonical key already exists.");
        }

        await assets.AddAsync(asset, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<AssetResponse>.Success(AssetMapper.ToResponse(asset));
    }

    private async Task<Asset> CreateNativeAsync(
        CreateAssetCommand command,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken)
    {
        RejectIfPresent(command.ContractAddress, "A native asset has no contract address.");
        RejectIfPresent(command.MintAddress, "A native asset has no mint address.");
        RejectIfPresent(command.ProviderNamespace, "A native asset has no provider namespace.");
        RejectIfPresent(command.ProviderAssetId, "A native asset has no provider asset id.");
        RejectIfPresent(command.FiatCurrencyCode, "A native asset has no fiat currency code.");
        var network = await RequireNetworkAsync(command.NetworkId, cancellationToken);

        return Asset.CreateNative(
            Guid.NewGuid(),
            network,
            command.NativeAssetIdentifier ?? string.Empty,
            command.Name,
            command.Symbol,
            command.Decimals,
            command.MetadataSource,
            createdAt);
    }

    private async Task<Asset> CreateTokenAsync(
        CreateAssetCommand command,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken)
    {
        RejectIfPresent(command.NativeAssetIdentifier, "A token does not use a native asset identifier.");
        RejectIfPresent(command.ProviderNamespace, "A token has no provider namespace.");
        RejectIfPresent(command.ProviderAssetId, "A token has no provider asset id.");
        RejectIfPresent(command.FiatCurrencyCode, "A token has no fiat currency code.");
        var network = await RequireNetworkAsync(command.NetworkId, cancellationToken);

        return Asset.CreateToken(
            Guid.NewGuid(),
            network,
            command.ContractAddress,
            command.MintAddress,
            command.Name,
            command.Symbol,
            command.Decimals,
            command.MetadataSource,
            createdAt);
    }

    private static Asset CreateExchange(CreateAssetCommand command, DateTimeOffset createdAt)
    {
        RejectNetwork(command.NetworkId);
        RejectIfPresent(command.NativeAssetIdentifier, "An exchange asset does not use a native asset identifier.");
        RejectIfPresent(command.ContractAddress, "An exchange asset has no contract address.");
        RejectIfPresent(command.MintAddress, "An exchange asset has no mint address.");
        RejectIfPresent(command.FiatCurrencyCode, "An exchange asset has no fiat currency code.");

        return Asset.CreateExchangeAsset(
            Guid.NewGuid(),
            command.ProviderNamespace ?? string.Empty,
            command.ProviderAssetId ?? string.Empty,
            command.Name,
            command.Symbol,
            command.Decimals,
            command.MetadataSource,
            createdAt);
    }

    private static Asset CreateFiat(CreateAssetCommand command, DateTimeOffset createdAt)
    {
        RejectNetwork(command.NetworkId);
        RejectIfPresent(command.NativeAssetIdentifier, "A fiat asset does not use a native asset identifier.");
        RejectIfPresent(command.ContractAddress, "A fiat asset has no contract address.");
        RejectIfPresent(command.MintAddress, "A fiat asset has no mint address.");
        RejectIfPresent(command.ProviderNamespace, "A fiat asset has no provider namespace.");
        RejectIfPresent(command.ProviderAssetId, "A fiat asset has no provider asset id.");

        return Asset.CreateFiat(
            Guid.NewGuid(),
            command.FiatCurrencyCode ?? string.Empty,
            command.Name,
            command.Symbol,
            command.Decimals,
            command.MetadataSource,
            createdAt);
    }

    private async Task<Network> RequireNetworkAsync(Guid? networkId, CancellationToken cancellationToken)
    {
        if (networkId is null || networkId == Guid.Empty)
        {
            throw new DomainException("NetworkRequired", "Network is required for this asset.");
        }

        var network = await networks.GetByIdAsync(networkId.Value, cancellationToken);
        if (network is null)
        {
            throw new DomainException("NetworkNotFound", "Network was not found.");
        }

        return network;
    }

    private static void RejectNetwork(Guid? networkId)
    {
        if (networkId is not null)
        {
            throw new DomainException("NetworkNotApplicable", "This asset type is not bound to a network.");
        }
    }

    private static void RejectIfPresent(string? value, string message)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("UnexpectedAssetField", message);
        }
    }
}

public sealed class UpdateAssetHandler(
    IAssetRepository assets,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public Task<Result<AssetResponse>> HandleAsync(
        UpdateAssetCommand command,
        CancellationToken cancellationToken) =>
        Result<AssetResponse>.CatchDomainAsync(() => UpdateAsync(command, cancellationToken));

    private async Task<Result<AssetResponse>> UpdateAsync(
        UpdateAssetCommand command,
        CancellationToken cancellationToken)
    {
        var asset = await assets.GetByIdAsync(command.Id, cancellationToken);
        if (asset is null)
        {
            return Result<AssetResponse>.Failure("AssetNotFound", "Asset was not found.");
        }

        asset.UpdateDetails(
            command.Name,
            command.Symbol,
            command.Decimals,
            command.MetadataSource,
            command.IsActive,
            timeProvider.GetUtcNow());
        await assets.UpdateAsync(asset, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<AssetResponse>.Success(AssetMapper.ToResponse(asset));
    }
}

public sealed class GetAssetHandler(IAssetRepository assets)
{
    public async Task<Result<AssetResponse>> HandleAsync(
        GetAssetQuery query,
        CancellationToken cancellationToken)
    {
        var asset = await assets.GetByIdAsync(query.Id, cancellationToken);
        if (asset is null)
        {
            return Result<AssetResponse>.Failure("AssetNotFound", "Asset was not found.");
        }

        return Result<AssetResponse>.Success(AssetMapper.ToResponse(asset));
    }
}

public sealed class ListAssetsHandler(IAssetRepository assets)
{
    public async Task<Result<IReadOnlyList<AssetResponse>>> HandleAsync(
        ListAssetsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var items = await assets.ListAsync(cancellationToken);
        return Result<IReadOnlyList<AssetResponse>>.Success(items.Select(AssetMapper.ToResponse).ToList());
    }
}
