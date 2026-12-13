using System.Globalization;
using System.Numerics;
using System.Text.Json;
using CryptoTaxBR.Application.Abstractions.Blockchain;

namespace CryptoTaxBR.Infrastructure.Blockchain;

public sealed record EtherscanPage(
    IReadOnlyList<ExplorerRawTransaction> Transactions,
    string? ErrorMessage)
{
    public static EtherscanPage Empty() => new([], null);

    public static EtherscanPage Failed(string message) => new([], message);
}

/// <summary>
/// Reads Etherscan account responses. Native <c>value</c>, <c>gasUsed</c> and <c>gasPrice</c> are wei (18 decimals).
/// That scale is the API unit, not a substitute for a missing amount.
/// </summary>
public static class EtherscanResponseReader
{
    private static readonly EtherscanNativeAsset DefaultNative = new("eth", "ETH", "Ether");

    public static EtherscanPage Read(
        string json,
        ExplorerMovementKind kind,
        EtherscanNativeAsset? nativeAsset = null)
    {
        nativeAsset ??= DefaultNative;
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (!root.TryGetProperty("result", out var result))
        {
            return EtherscanPage.Failed("Resposta do Etherscan sem resultado.");
        }

        var message = root.TryGetProperty("message", out var messageElement)
            ? messageElement.GetString()
            : null;

        if (result.ValueKind == JsonValueKind.String)
        {
            var text = result.GetString();
            if (IsNoData(message) || IsNoData(text))
            {
                return EtherscanPage.Empty();
            }

            return EtherscanPage.Failed(
                string.IsNullOrWhiteSpace(text)
                    ? message ?? "Etherscan recusou a consulta."
                    : text);
        }

        if (result.ValueKind != JsonValueKind.Array)
        {
            return EtherscanPage.Failed("Resultado do Etherscan em formato inesperado.");
        }

        var transactions = new List<ExplorerRawTransaction>();
        foreach (var item in result.EnumerateArray())
        {
            transactions.Add(Map(item, kind, nativeAsset));
        }

        return new EtherscanPage(transactions, null);
    }

    private static ExplorerRawTransaction Map(
        JsonElement item,
        ExplorerMovementKind kind,
        EtherscanNativeAsset nativeAsset)
    {
        var hash = RequiredString(item, "hash").ToLowerInvariant();
        var blockNumber = RequiredInt64(item, "blockNumber");
        var occurredAt = RequiredTimestamp(item, "timeStamp");
        var from = RequiredString(item, "from").ToLowerInvariant();
        var to = OptionalString(item, "to");
        to = string.IsNullOrWhiteSpace(to) ? null : to.ToLowerInvariant();
        var rawJson = item.GetRawText();

        if (kind == ExplorerMovementKind.Native)
        {
            var fee = Multiply(OptionalString(item, "gasUsed"), OptionalString(item, "gasPrice"));
            return new ExplorerRawTransaction(
                hash,
                blockNumber,
                occurredAt,
                from,
                to,
                ExplorerMovementKind.Native,
                NativeAssetIdentifier: nativeAsset.Identifier,
                AssetSymbol: nativeAsset.Symbol,
                AssetName: nativeAsset.Name,
                OptionalString(item, "value"),
                ValueDecimals: 18,
                fee,
                fee is null ? null : 18,
                TokenContract: null,
                EventIndex: null,
                ReadNativeSuccess(item),
                rawJson);
        }

        return new ExplorerRawTransaction(
            hash,
            blockNumber,
            occurredAt,
            from,
            to,
            ExplorerMovementKind.Token,
            NativeAssetIdentifier: null,
            OptionalString(item, "tokenSymbol"),
            OptionalString(item, "tokenName"),
            OptionalString(item, "value"),
            ReadOptionalInt(item, "tokenDecimal"),
            FeeRaw: null,
            FeeDecimals: null,
            RequiredString(item, "contractAddress").ToLowerInvariant(),
            ReadOptionalInt(item, "logIndex"),
            Succeeded: true,
            rawJson);
    }

    private static bool? ReadNativeSuccess(JsonElement item)
    {
        var isError = OptionalString(item, "isError");
        return isError switch
        {
            "0" => true,
            "1" => false,
            _ => null,
        };
    }

    private static string? Multiply(string? left, string? right)
    {
        if (!TryInteger(left, out var leftValue) || !TryInteger(right, out var rightValue))
        {
            return null;
        }

        var product = leftValue * rightValue;
        return product.Sign < 0 ? null : product.ToString(CultureInfo.InvariantCulture);
    }

    private static bool TryInteger(string? raw, out BigInteger value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        return BigInteger.TryParse(raw.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    private static string RequiredString(JsonElement item, string name)
    {
        var value = OptionalString(item, name);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                $"Transação do Etherscan sem o campo {name}.");
        }

        return value.Trim();
    }

    private static long RequiredInt64(JsonElement item, string name)
    {
        var value = RequiredString(item, name);
        if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed < 0)
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                $"Transação do Etherscan com {name} inválido.");
        }

        return parsed;
    }

    private static DateTimeOffset RequiredTimestamp(JsonElement item, string name)
    {
        var seconds = RequiredInt64(item, name);
        try
        {
            return DateTimeOffset.FromUnixTimeSeconds(seconds);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new BlockchainExplorerException(
                "ExplorerResponseInvalid",
                "Transação do Etherscan com data inválida.");
        }
    }

    private static int? ReadOptionalInt(JsonElement item, string name)
    {
        var value = OptionalString(item, name);
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) && parsed >= 0
            ? parsed
            : null;
    }

    private static string? OptionalString(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var property))
        {
            return null;
        }

        return property.ValueKind switch
        {
            JsonValueKind.String => property.GetString(),
            JsonValueKind.Number => property.GetRawText(),
            _ => null,
        };
    }

    private static bool IsNoData(string? value) =>
        value is not null
        && (value.Contains("No transactions found", StringComparison.OrdinalIgnoreCase)
            || value.Contains("No token transfers found", StringComparison.OrdinalIgnoreCase)
            || value.Contains("No records found", StringComparison.OrdinalIgnoreCase));
}
