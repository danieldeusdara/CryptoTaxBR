using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Networks;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Application.Features.Wallets;

internal static class WalletMapper
{
    public static WalletResponse ToResponse(Wallet wallet) =>
        new(
            wallet.Id,
            wallet.OwnerId,
            wallet.Name,
            wallet.WalletType,
            wallet.ProviderLabel,
            wallet.IsOwnedByUser,
            wallet.IsActive,
            wallet.TaxCustodyScope,
            wallet.CreatedAt,
            wallet.Addresses.Select(ToAddressResponse).ToList());

    public static WalletAddressResponse ToAddressResponse(WalletAddress address) =>
        new(
            address.Id,
            address.WalletId,
            address.NetworkId,
            address.Address.Value,
            address.AddressLabel,
            address.IsOwnedByUser,
            address.FirstSeenAt,
            address.LastSyncedAt,
            address.SyncCursor);
}

public sealed class CreateWalletHandler(
    IWalletRepository wallets,
    INetworkRepository networks,
    IOwnerProfileRepository owners,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public Task<Result<WalletResponse>> HandleAsync(
        CreateWalletCommand command,
        CancellationToken cancellationToken) =>
        Result<WalletResponse>.CatchDomainAsync(() => CreateAsync(command, cancellationToken));

    private async Task<Result<WalletResponse>> CreateAsync(
        CreateWalletCommand command,
        CancellationToken cancellationToken)
    {
        if (!await owners.ExistsAsync(command.OwnerId, cancellationToken))
        {
            return Result<WalletResponse>.Failure("OwnerNotFound", "Owner profile was not found.");
        }

        var wallet = Wallet.Create(
            Guid.NewGuid(),
            command.OwnerId,
            command.Name,
            command.WalletType,
            command.ProviderLabel,
            command.IsOwnedByUser,
            timeProvider.GetUtcNow(),
            isActive: true,
            taxCustodyScope: command.TaxCustodyScope);

        foreach (var input in command.Addresses ?? [])
        {
            var network = await RequireNetworkAsync(input.NetworkId, cancellationToken);
            await EnsureAddressIsAvailableAsync(network, input.Address, cancellationToken);
            wallet.AddAddress(Guid.NewGuid(), network, input.Address, input.AddressLabel, input.IsOwnedByUser);
        }

        await wallets.AddAsync(wallet, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<WalletResponse>.Success(WalletMapper.ToResponse(wallet));
    }

    private async Task<Network> RequireNetworkAsync(Guid networkId, CancellationToken cancellationToken)
    {
        var network = await networks.GetByIdAsync(networkId, cancellationToken);
        if (network is null)
        {
            throw new DomainException("NetworkNotFound", "Network was not found.");
        }

        return network;
    }

    private async Task EnsureAddressIsAvailableAsync(
        Network network,
        string address,
        CancellationToken cancellationToken)
    {
        var normalized = PublicAddress.Create(address, network.Family);
        if (await wallets.AddressExistsOnNetworkAsync(network.Id, normalized.Value, cancellationToken))
        {
            throw new DomainException(
                "AddressAlreadyExists",
                "This address is already registered on the network.");
        }
    }
}

public sealed class UpdateWalletHandler(IWalletRepository wallets, IUnitOfWork unitOfWork)
{
    public Task<Result<WalletResponse>> HandleAsync(
        UpdateWalletCommand command,
        CancellationToken cancellationToken) =>
        Result<WalletResponse>.CatchDomainAsync(() => UpdateAsync(command, cancellationToken));

    private async Task<Result<WalletResponse>> UpdateAsync(
        UpdateWalletCommand command,
        CancellationToken cancellationToken)
    {
        var wallet = await wallets.GetByIdAsync(command.Id, cancellationToken);
        if (wallet is null)
        {
            return Result<WalletResponse>.Failure("WalletNotFound", "Wallet was not found.");
        }

        wallet.Update(
            command.Name,
            command.WalletType,
            command.ProviderLabel,
            command.IsOwnedByUser,
            command.IsActive,
            command.TaxCustodyScope);
        await wallets.UpdateAsync(wallet, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<WalletResponse>.Success(WalletMapper.ToResponse(wallet));
    }
}

public sealed class GetWalletHandler(IWalletRepository wallets)
{
    public async Task<Result<WalletResponse>> HandleAsync(
        GetWalletQuery query,
        CancellationToken cancellationToken)
    {
        var wallet = await wallets.GetByIdAsync(query.Id, cancellationToken);
        if (wallet is null)
        {
            return Result<WalletResponse>.Failure("WalletNotFound", "Wallet was not found.");
        }

        return Result<WalletResponse>.Success(WalletMapper.ToResponse(wallet));
    }
}

public sealed class ListWalletsHandler(IWalletRepository wallets)
{
    public async Task<Result<IReadOnlyList<WalletResponse>>> HandleAsync(
        ListWalletsQuery query,
        CancellationToken cancellationToken)
    {
        var items = await wallets.ListByOwnerAsync(query.OwnerId, cancellationToken);
        return Result<IReadOnlyList<WalletResponse>>.Success(items.Select(WalletMapper.ToResponse).ToList());
    }
}

public sealed class AddWalletAddressHandler(
    IWalletRepository wallets,
    INetworkRepository networks,
    IUnitOfWork unitOfWork)
{
    public Task<Result<WalletAddressResponse>> HandleAsync(
        AddWalletAddressCommand command,
        CancellationToken cancellationToken) =>
        Result<WalletAddressResponse>.CatchDomainAsync(() => AddAsync(command, cancellationToken));

    private async Task<Result<WalletAddressResponse>> AddAsync(
        AddWalletAddressCommand command,
        CancellationToken cancellationToken)
    {
        var wallet = await wallets.GetByIdAsync(command.WalletId, cancellationToken);
        if (wallet is null)
        {
            return Result<WalletAddressResponse>.Failure("WalletNotFound", "Wallet was not found.");
        }

        var network = await networks.GetByIdAsync(command.NetworkId, cancellationToken);
        if (network is null)
        {
            return Result<WalletAddressResponse>.Failure("NetworkNotFound", "Network was not found.");
        }

        var normalized = PublicAddress.Create(command.Address, network.Family);
        if (await wallets.AddressExistsOnNetworkAsync(network.Id, normalized.Value, cancellationToken))
        {
            return Result<WalletAddressResponse>.Failure(
                "AddressAlreadyExists",
                "This address is already registered on the network.");
        }

        var address = wallet.AddAddress(
            Guid.NewGuid(),
            network,
            command.Address,
            command.AddressLabel,
            command.IsOwnedByUser);
        await wallets.UpdateAsync(wallet, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<WalletAddressResponse>.Success(WalletMapper.ToAddressResponse(address));
    }
}

public sealed class UpdateWalletAddressHandler(IWalletRepository wallets, IUnitOfWork unitOfWork)
{
    public Task<Result<WalletAddressResponse>> HandleAsync(
        UpdateWalletAddressCommand command,
        CancellationToken cancellationToken) =>
        Result<WalletAddressResponse>.CatchDomainAsync(() => UpdateAsync(command, cancellationToken));

    private async Task<Result<WalletAddressResponse>> UpdateAsync(
        UpdateWalletAddressCommand command,
        CancellationToken cancellationToken)
    {
        var wallet = await wallets.GetByIdAsync(command.WalletId, cancellationToken);
        if (wallet is null)
        {
            return Result<WalletAddressResponse>.Failure("WalletNotFound", "Wallet was not found.");
        }

        var address = wallet.Addresses.FirstOrDefault(item => item.Id == command.WalletAddressId);
        if (address is null)
        {
            return Result<WalletAddressResponse>.Failure("WalletAddressNotFound", "Wallet address was not found.");
        }

        address.UpdateDetails(command.AddressLabel, command.IsOwnedByUser);
        await wallets.UpdateAsync(wallet, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<WalletAddressResponse>.Success(WalletMapper.ToAddressResponse(address));
    }
}
