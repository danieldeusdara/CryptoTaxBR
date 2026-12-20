namespace CryptoTaxBR.Application.Features.Portfolio;

/// <summary>
/// Maps internal asset identity to CoinGecko coin ids for public spot quotes.
/// Unmapped assets are left without a market price (never guessed).
/// </summary>
public static class MarketPriceAssetMapping
{
    private static readonly Dictionary<string, string> SymbolToCoinGeckoId =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["BTC"] = "bitcoin",
            ["ETH"] = "ethereum",
            ["SOL"] = "solana",
            ["BNB"] = "binancecoin",
            ["XRP"] = "ripple",
            ["ADA"] = "cardano",
            ["DOGE"] = "dogecoin",
            ["AVAX"] = "avalanche-2",
            ["DOT"] = "polkadot",
            ["LINK"] = "chainlink",
            ["MATIC"] = "matic-network",
            ["POL"] = "polygon-ecosystem-token",
            ["LTC"] = "litecoin",
            ["BCH"] = "bitcoin-cash",
            ["ATOM"] = "cosmos",
            ["XLM"] = "stellar",
            ["UNI"] = "uniswap",
            ["AAVE"] = "aave",
            ["ARB"] = "arbitrum",
            ["OP"] = "optimism",
            ["NEAR"] = "near",
            ["APT"] = "aptos",
            ["SUI"] = "sui",
            ["TON"] = "the-open-network",
            ["TRX"] = "tron",
            ["SHIB"] = "shiba-inu",
            ["PEPE"] = "pepe",
            ["USDT"] = "tether",
            ["USDC"] = "usd-coin",
            ["DAI"] = "dai",
            ["WBTC"] = "wrapped-bitcoin",
            ["WETH"] = "weth",
            ["STETH"] = "staked-ether",
            ["CBETH"] = "coinbase-wrapped-staked-eth",
            ["RENDER"] = "render-token",
            ["INJ"] = "injective-protocol",
            ["FIL"] = "filecoin",
            ["ICP"] = "internet-computer",
            ["HBAR"] = "hedera-hashgraph",
            ["ETC"] = "ethereum-classic",
            ["ALGO"] = "algorand",
            ["VET"] = "vechain",
            ["XMR"] = "monero",
            ["EOS"] = "eos",
            ["XTZ"] = "tezos",
            ["RUNE"] = "thorchain",
            ["GRT"] = "the-graph",
            ["MKR"] = "maker",
            ["SNX"] = "havven",
            ["CRV"] = "curve-dao-token",
            ["LDO"] = "lido-dao",
            ["FTM"] = "fantom",
            ["MANA"] = "decentraland",
            ["SAND"] = "the-sandbox",
            ["AXS"] = "axie-infinity",
            ["ENJ"] = "enjincoin",
            ["CHZ"] = "chiliz",
            ["FLOW"] = "flow",
            ["IMX"] = "immutable-x",
            ["SEI"] = "sei-network",
            ["TIA"] = "celestia",
            ["JUP"] = "jupiter-exchange-solana",
            ["PYTH"] = "pyth-network",
            ["BONK"] = "bonk",
            ["WIF"] = "dogwifcoin",
        };

    private static readonly Dictionary<string, string> NativeIdentifierToCoinGeckoId =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["btc"] = "bitcoin",
            ["bitcoin"] = "bitcoin",
            ["eth"] = "ethereum",
            ["ethereum"] = "ethereum",
            ["sol"] = "solana",
            ["solana"] = "solana",
            ["bnb"] = "binancecoin",
            ["matic"] = "matic-network",
            ["pol"] = "polygon-ecosystem-token",
            ["avax"] = "avalanche-2",
            ["near"] = "near",
            ["arb"] = "arbitrum",
            ["op"] = "optimism",
            ["dot"] = "polkadot",
            ["atom"] = "cosmos",
            ["ada"] = "cardano",
            ["xrp"] = "ripple",
            ["doge"] = "dogecoin",
            ["ltc"] = "litecoin",
            ["bch"] = "bitcoin-cash",
            ["trx"] = "tron",
            ["xlm"] = "stellar",
            ["ton"] = "the-open-network",
            ["sui"] = "sui",
            ["apt"] = "aptos",
            ["fil"] = "filecoin",
            ["icp"] = "internet-computer",
            ["hbar"] = "hedera-hashgraph",
            ["etc"] = "ethereum-classic",
            ["algo"] = "algorand",
            ["xtz"] = "tezos",
            ["eos"] = "eos",
        };

    public static string? ResolveCoinGeckoId(string symbol, string canonicalKey)
    {
        if (string.IsNullOrWhiteSpace(symbol) || string.IsNullOrWhiteSpace(canonicalKey))
        {
            return null;
        }

        if (SymbolToCoinGeckoId.TryGetValue(symbol.Trim(), out var fromSymbol))
        {
            return fromSymbol;
        }

        if (canonicalKey.StartsWith("fiat:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (TryParseNativeIdentifier(canonicalKey, out var nativeId)
            && NativeIdentifierToCoinGeckoId.TryGetValue(nativeId, out var fromNative))
        {
            return fromNative;
        }

        return null;
    }

    private static bool TryParseNativeIdentifier(string canonicalKey, out string nativeIdentifier)
    {
        nativeIdentifier = string.Empty;
        if (!canonicalKey.StartsWith("native:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var segments = canonicalKey.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (segments.Length < 3)
        {
            return false;
        }

        nativeIdentifier = segments[^1];
        return nativeIdentifier.Length > 0;
    }
}