using CryptoTaxBR.Domain.Common;
using CryptoTaxBR.Domain.Networks;
using CryptoTaxBR.Domain.Tax;

namespace CryptoTaxBR.Domain.Wallets;

public sealed class Wallet : Entity
{
    private readonly List<WalletAddress> _addresses = [];

    private Wallet()
    {
    }

    private Wallet(
        Guid id,
        Guid ownerId,
        string name,
        WalletType walletType,
        string? providerLabel,
        bool isOwnedByUser,
        bool isActive,
        TaxCustodyScope taxCustodyScope,
        DateTimeOffset createdAt)
        : base(id)
    {
        OwnerId = ownerId;
        Name = name;
        WalletType = walletType;
        ProviderLabel = providerLabel;
        IsOwnedByUser = isOwnedByUser;
        IsActive = isActive;
        TaxCustodyScope = taxCustodyScope;
        CreatedAt = createdAt;
    }

    public Guid OwnerId { get; private set; }

    public string Name { get; private set; } = null!;

    public WalletType WalletType { get; private set; }

    public string? ProviderLabel { get; private set; }

    public bool IsOwnedByUser { get; private set; }

    public bool IsActive { get; private set; }

    public TaxCustodyScope TaxCustodyScope { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<WalletAddress> Addresses => _addresses;

    public static Wallet Create(
        Guid id,
        Guid ownerId,
        string name,
        WalletType walletType,
        string? providerLabel,
        bool isOwnedByUser,
        DateTimeOffset createdAt,
        bool isActive = true,
        TaxCustodyScope? taxCustodyScope = null)
    {
        ValidateWalletType(walletType);
        var scope = taxCustodyScope ?? WalletTaxCustodyDefaults.RecommendedScopeForNewWallet(walletType);
        ValidateTaxCustodyScope(scope);

        return new Wallet(
            id,
            Guard.Required(ownerId, "OwnerIdRequired", "Owner id is required."),
            Guard.Required(name, "WalletNameRequired", "Wallet name is required."),
            walletType,
            Guard.Optional(providerLabel),
            isOwnedByUser,
            isActive,
            scope,
            Guard.Required(createdAt, "TimestampRequired", "Timestamp is required."));
    }

    public void Update(
        string name,
        WalletType walletType,
        string? providerLabel,
        bool isOwnedByUser,
        bool isActive,
        TaxCustodyScope taxCustodyScope)
    {
        ValidateWalletType(walletType);
        ValidateTaxCustodyScope(taxCustodyScope);
        Name = Guard.Required(name, "WalletNameRequired", "Wallet name is required.");
        WalletType = walletType;
        ProviderLabel = Guard.Optional(providerLabel);
        IsOwnedByUser = isOwnedByUser;
        IsActive = isActive;
        TaxCustodyScope = taxCustodyScope;
    }

    /// <summary>
    /// Carteiras sincronizadas com explorer público devem ser tratadas como autocustódia (Nacional).
    /// </summary>
    public void ApplyDefaultTaxCustodyScopeForBlockchainSync()
    {
        if (TaxCustodyScope is TaxCustodyScope.Unspecified)
        {
            TaxCustodyScope = TaxCustodyScope.Blockchain;
        }
    }

    public WalletAddress AddAddress(
        Guid addressId,
        Network network,
        string address,
        string? addressLabel,
        bool isOwnedByUser)
    {
        ArgumentNullException.ThrowIfNull(network);
        var publicAddress = PublicAddress.Create(address, network.Family);
        if (_addresses.Any(existing => existing.NetworkId == network.Id && existing.Address == publicAddress))
        {
            throw new DomainException(
                "AddressAlreadyRegistered",
                "This address is already registered on the network for this wallet.");
        }

        var walletAddress = WalletAddress.Create(
            addressId,
            Id,
            network,
            address,
            addressLabel,
            isOwnedByUser);
        _addresses.Add(walletAddress);
        return walletAddress;
    }

    private static void ValidateWalletType(WalletType walletType)
    {
        if (!Enum.IsDefined(walletType))
        {
            throw new DomainException("WalletTypeInvalid", "Wallet type is invalid.");
        }
    }

    private static void ValidateTaxCustodyScope(TaxCustodyScope taxCustodyScope)
    {
        if (!Enum.IsDefined(taxCustodyScope))
        {
            throw new DomainException("TaxCustodyScopeInvalid", "Tax custody scope is invalid.");
        }
    }
}
