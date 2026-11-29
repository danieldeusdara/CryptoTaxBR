using CryptoTaxBR.Domain.Common;

namespace CryptoTaxBR.Domain.Networks;

public sealed class Network : Entity
{
    private Network()
    {
    }

    private Network(
        Guid id,
        string name,
        NetworkKey networkKey,
        NetworkFamily family,
        long? chainId,
        string? explorerBaseUrl,
        bool isActive)
        : base(id)
    {
        Name = name;
        NetworkKey = networkKey;
        Family = family;
        ChainId = chainId;
        ExplorerBaseUrl = explorerBaseUrl;
        IsActive = isActive;
    }

    public string Name { get; private set; } = null!;

    public NetworkKey NetworkKey { get; private set; } = null!;

    public NetworkFamily Family { get; private set; }

    public long? ChainId { get; private set; }

    public string? ExplorerBaseUrl { get; private set; }

    public bool IsActive { get; private set; }

    public static Network Create(
        Guid id,
        string name,
        NetworkKey networkKey,
        NetworkFamily family,
        long? chainId,
        string? explorerBaseUrl,
        bool isActive = true)
    {
        ArgumentNullException.ThrowIfNull(networkKey);
        ValidateFamily(family);

        return new Network(
            id,
            Guard.Required(name, "NetworkNameRequired", "Network name is required."),
            networkKey,
            family,
            ValidateChainId(chainId),
            ValidateExplorer(explorerBaseUrl),
            isActive);
    }

    public void Update(string name, long? chainId, string? explorerBaseUrl, bool isActive)
    {
        Name = Guard.Required(name, "NetworkNameRequired", "Network name is required.");
        ChainId = ValidateChainId(chainId);
        ExplorerBaseUrl = ValidateExplorer(explorerBaseUrl);
        IsActive = isActive;
    }

    private static void ValidateFamily(NetworkFamily family)
    {
        if (!Enum.IsDefined(family))
        {
            throw new DomainException("NetworkFamilyInvalid", "Network family is invalid.");
        }
    }

    private static long? ValidateChainId(long? chainId)
    {
        if (chainId is <= 0)
        {
            throw new DomainException("ChainIdInvalid", "Chain id must be a positive number.");
        }

        return chainId;
    }

    private static string? ValidateExplorer(string? explorerBaseUrl)
    {
        var url = Guard.Optional(explorerBaseUrl);
        if (url is null)
        {
            return null;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainException(
                "ExplorerUrlInvalid",
                "Explorer URL must be an absolute http or https URL.");
        }

        return url;
    }
}
