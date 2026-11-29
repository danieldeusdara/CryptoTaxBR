using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Application.Features.Networks;

public sealed record NetworkResponse(
    Guid Id,
    string Name,
    string NetworkKey,
    NetworkFamily Family,
    long? ChainId,
    string? ExplorerBaseUrl,
    bool IsActive);

public sealed record CreateNetworkCommand(
    string Name,
    string NetworkKey,
    NetworkFamily Family,
    long? ChainId,
    string? ExplorerBaseUrl);

public sealed record UpdateNetworkCommand(
    Guid Id,
    string Name,
    long? ChainId,
    string? ExplorerBaseUrl,
    bool IsActive);

public sealed record GetNetworkQuery(Guid Id);

public sealed record ListNetworksQuery;
