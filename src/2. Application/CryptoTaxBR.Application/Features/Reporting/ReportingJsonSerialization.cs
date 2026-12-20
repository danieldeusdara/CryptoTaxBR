using System.Text.Json;
using System.Text.Json.Serialization;

namespace CryptoTaxBR.Application.Features.Reporting;

internal static class ReportingJsonSerialization
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    internal static string Serialize<T>(T payload) =>
        JsonSerializer.Serialize(payload, Options);
}