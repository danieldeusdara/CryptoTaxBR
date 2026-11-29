using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Application.Common;
using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Application.Features.Networks;

internal static class NetworkMapper
{
    public static NetworkResponse ToResponse(Network network) =>
        new(
            network.Id,
            network.Name,
            network.NetworkKey.Value,
            network.Family,
            network.ChainId,
            network.ExplorerBaseUrl,
            network.IsActive);
}

public sealed class CreateNetworkHandler(INetworkRepository networks, IUnitOfWork unitOfWork)
{
    public Task<Result<NetworkResponse>> HandleAsync(
        CreateNetworkCommand command,
        CancellationToken cancellationToken) =>
        Result<NetworkResponse>.CatchDomainAsync(() => CreateAsync(command, cancellationToken));

    private async Task<Result<NetworkResponse>> CreateAsync(
        CreateNetworkCommand command,
        CancellationToken cancellationToken)
    {
        var networkKey = NetworkKey.Create(command.NetworkKey);
        if (await networks.GetByKeyAsync(networkKey, cancellationToken) is not null)
        {
            return Result<NetworkResponse>.Failure(
                "NetworkKeyAlreadyExists",
                "A network with this key already exists.");
        }

        var network = Network.Create(
            Guid.NewGuid(),
            command.Name,
            networkKey,
            command.Family,
            command.ChainId,
            command.ExplorerBaseUrl);

        await networks.AddAsync(network, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<NetworkResponse>.Success(NetworkMapper.ToResponse(network));
    }
}

public sealed class UpdateNetworkHandler(INetworkRepository networks, IUnitOfWork unitOfWork)
{
    public Task<Result<NetworkResponse>> HandleAsync(
        UpdateNetworkCommand command,
        CancellationToken cancellationToken) =>
        Result<NetworkResponse>.CatchDomainAsync(() => UpdateAsync(command, cancellationToken));

    private async Task<Result<NetworkResponse>> UpdateAsync(
        UpdateNetworkCommand command,
        CancellationToken cancellationToken)
    {
        var network = await networks.GetByIdAsync(command.Id, cancellationToken);
        if (network is null)
        {
            return Result<NetworkResponse>.Failure("NetworkNotFound", "Network was not found.");
        }

        network.Update(command.Name, command.ChainId, command.ExplorerBaseUrl, command.IsActive);
        await networks.UpdateAsync(network, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<NetworkResponse>.Success(NetworkMapper.ToResponse(network));
    }
}

public sealed class GetNetworkHandler(INetworkRepository networks)
{
    public async Task<Result<NetworkResponse>> HandleAsync(
        GetNetworkQuery query,
        CancellationToken cancellationToken)
    {
        var network = await networks.GetByIdAsync(query.Id, cancellationToken);
        if (network is null)
        {
            return Result<NetworkResponse>.Failure("NetworkNotFound", "Network was not found.");
        }

        return Result<NetworkResponse>.Success(NetworkMapper.ToResponse(network));
    }
}

public sealed class ListNetworksHandler(INetworkRepository networks)
{
    public async Task<Result<IReadOnlyList<NetworkResponse>>> HandleAsync(
        ListNetworksQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var items = await networks.ListAsync(cancellationToken);
        return Result<IReadOnlyList<NetworkResponse>>.Success(items.Select(NetworkMapper.ToResponse).ToList());
    }
}
