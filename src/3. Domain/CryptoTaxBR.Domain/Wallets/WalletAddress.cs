using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Networks;

namespace CryptoTaxBR.Domain.Wallets;

public sealed class WalletAddress : Entity
{
    private WalletAddress()
    {
    }

    private WalletAddress(
        Guid id,
        Guid walletId,
        Guid networkId,
        PublicAddress address,
        string? addressLabel,
        bool isOwnedByUser)
        : base(id)
    {
        WalletId = walletId;
        NetworkId = networkId;
        Address = address;
        AddressLabel = addressLabel;
        IsOwnedByUser = isOwnedByUser;
    }

    public Guid WalletId { get; private set; }

    public Guid NetworkId { get; private set; }

    public PublicAddress Address { get; private set; } = null!;

    public string? AddressLabel { get; private set; }

    public bool IsOwnedByUser { get; private set; }

    public DateTimeOffset? FirstSeenAt { get; private set; }

    public DateTimeOffset? LastSyncedAt { get; private set; }

    public string? SyncCursor { get; private set; }

    internal static WalletAddress Create(
        Guid id,
        Guid walletId,
        Network network,
        string address,
        string? addressLabel,
        bool isOwnedByUser)
    {
        ArgumentNullException.ThrowIfNull(network);

        return new WalletAddress(
            id,
            Guard.Required(walletId, "WalletIdRequired", "Wallet id is required."),
            network.Id,
            PublicAddress.Create(address, network.Family),
            Guard.Optional(addressLabel),
            isOwnedByUser);
    }

    public void UpdateDetails(string? addressLabel, bool isOwnedByUser)
    {
        AddressLabel = Guard.Optional(addressLabel);
        IsOwnedByUser = isOwnedByUser;
    }

    public void RecordSync(DateTimeOffset syncedAt, string? syncCursor)
    {
        var timestamp = Guard.Required(syncedAt, "TimestampRequired", "Sync timestamp is required.");
        if (LastSyncedAt is not null && timestamp < LastSyncedAt)
        {
            throw new DomainException("SyncOutOfOrder", "Sync timestamp cannot move backwards.");
        }

        FirstSeenAt ??= timestamp;
        LastSyncedAt = timestamp;
        SyncCursor = Guard.Optional(syncCursor);
    }
}
