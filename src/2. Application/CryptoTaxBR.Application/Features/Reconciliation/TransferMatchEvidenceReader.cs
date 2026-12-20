using System.Text.Json;

namespace CryptoTaxBR.Application.Features.Reconciliation;

internal static class TransferMatchEvidenceReader
{
    public static IReadOnlyList<string> ReadReasons(string? evidenceJson)
    {
        if (string.IsNullOrWhiteSpace(evidenceJson))
        {
            return ["Sem evidência estruturada registrada."];
        }

        try
        {
            using var document = JsonDocument.Parse(evidenceJson);
            if (document.RootElement.TryGetProperty("reasons", out var reasonsElement)
                && reasonsElement.ValueKind == JsonValueKind.Array)
            {
                var reasons = new List<string>();
                foreach (var item in reasonsElement.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        var text = item.GetString();
                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            reasons.Add(text);
                        }
                    }
                }

                if (reasons.Count > 0)
                {
                    return reasons;
                }
            }
        }
        catch (JsonException)
        {
            return ["Evidência em formato JSON inválido."];
        }

        return ["Evidência disponível sem resumo legível."];
    }
}