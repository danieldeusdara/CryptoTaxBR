using CryptoTaxBR.Domain.Tax;
using CryptoTaxBR.Domain.Wallets;

namespace CryptoTaxBR.Application.Features.Wallets;

public sealed record WalletAddressResponse(
    Guid Id,
    Guid WalletId,
    Guid NetworkId,
    string Address,
    string? AddressLabel,
    bool IsOwnedByUser,
    DateTimeOffset? FirstSeenAt,
    DateTimeOffset? LastSyncedAt,
    string? SyncCursor);

public sealed record WalletResponse(
    Guid Id,
    Guid OwnerId,
    string Name,
    WalletType WalletType,
    string? ProviderLabel,
    bool IsOwnedByUser,
    bool IsActive,
    TaxCustodyScope TaxCustodyScope,
    DateTimeOffset CreatedAt,
    IReadOnlyList<WalletAddressResponse> Addresses);

public sealed record NewWalletAddress(
    Guid NetworkId,
    string Address,
    string? AddressLabel,
    bool IsOwnedByUser);

public sealed record CreateWalletCommand(
    Guid OwnerId,
    string Name,
    WalletType WalletType,
    string? ProviderLabel,
    bool IsOwnedByUser,
    TaxCustodyScope? TaxCustodyScope,
    IReadOnlyList<NewWalletAddress>? Addresses);

public sealed record UpdateWalletCommand(
    Guid Id,
    string Name,
    WalletType WalletType,
    string? ProviderLabel,
    bool IsOwnedByUser,
    bool IsActive,
    TaxCustodyScope TaxCustodyScope);

public sealed record GetWalletQuery(Guid Id);

public sealed record ListWalletsQuery(Guid OwnerId);

public sealed record AddWalletAddressCommand(
    Guid WalletId,
    Guid NetworkId,
    string Address,
    string? AddressLabel,
    bool IsOwnedByUser);

public sealed record UpdateWalletAddressCommand(
    Guid WalletId,
    Guid WalletAddressId,
    string? AddressLabel,
    bool IsOwnedByUser);
