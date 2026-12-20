using CryptoTaxBR.Domain.Reporting.Irpf;

namespace CryptoTaxBR.Application.Features.Reporting;

public sealed record GenerateIrpfAssetPositionsCommand(Guid OwnerId, int Year);

public sealed record IrpfAssetPositionLineResponse(
    Guid AssetId,
    Guid? WalletId,
    string AssetSymbol,
    int GoodCode,
    string GoodCodeLabel,
    string Discrimination,
    string CountryLocation,
    bool IsSelfCustodian,
    decimal Quantity,
    decimal AverageAcquisitionCostBrl,
    decimal TotalAcquisitionValueBrl);

public sealed record GenerateIrpfAssetPositionsResponse(
    int Year,
    DateOnly ReferenceDate,
    DateTimeOffset GeneratedAt,
    decimal TotalAcquisitionValueBrl,
    IReadOnlyList<IrpfAssetPositionLineResponse> Positions,
    IReadOnlyList<FiscalDocumentPreviewLine> Preview,
    IReadOnlyList<string> Warnings,
    FiscalDocumentFileExport JsonFile);