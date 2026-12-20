using CryptoTaxBR.Application.Features.Accounting;
using CryptoTaxBR.Application.Features.Assets;
using CryptoTaxBR.Application.Features.Blockchain;
using CryptoTaxBR.Application.Features.Dashboard;
using CryptoTaxBR.Application.Features.Imports;
using CryptoTaxBR.Application.Features.Networks;
using CryptoTaxBR.Application.Features.Owners;
using CryptoTaxBR.Application.Features.Portfolio;
using CryptoTaxBR.Application.Features.Reconciliation;
using CryptoTaxBR.Application.Features.Reporting;
using CryptoTaxBR.Application.Features.Transactions;
using CryptoTaxBR.Application.Features.Wallets;
using Microsoft.Extensions.DependencyInjection;

namespace CryptoTaxBR.Application.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<CreateNetworkHandler>();
        services.AddScoped<UpdateNetworkHandler>();
        services.AddScoped<GetNetworkHandler>();
        services.AddScoped<ListNetworksHandler>();

        services.AddScoped<CreateAssetHandler>();
        services.AddScoped<UpdateAssetHandler>();
        services.AddScoped<GetAssetHandler>();
        services.AddScoped<ListAssetsHandler>();

        services.AddScoped<CreateWalletHandler>();
        services.AddScoped<UpdateWalletHandler>();
        services.AddScoped<GetWalletHandler>();
        services.AddScoped<ListWalletsHandler>();
        services.AddScoped<AddWalletAddressHandler>();
        services.AddScoped<UpdateWalletAddressHandler>();

        services.AddScoped<CreateOwnerProfileHandler>();
        services.AddScoped<GetOwnerProfileHandler>();
        services.AddScoped<ListOwnerProfilesHandler>();

        services.AddScoped<ListMonthlyTaxSummariesHandler>();
        services.AddScoped<CalculateMonthlyTaxSummariesHandler>();
        services.AddScoped<RecalculateMonthlyTaxSummaryHandler>();
        services.AddScoped<GenerateGcapHandler>();
        services.AddScoped<GenerateDarfHandler>();
        services.AddScoped<GenerateDeCriptoHandler>();
        services.AddScoped<GenerateIrpfAssetPositionsHandler>();

        services.AddScoped<UploadCsvHandler>();
        services.AddScoped<GetImportPreviewHandler>();
        services.AddScoped<CommitImportHandler>();
        services.AddScoped<CommitImportAndNormalizeHandler>();

        services.AddScoped<SyncWalletTransactionsHandler>();

        services.AddScoped<ReconcileOwnTransfersHandler>();
        services.AddScoped<ListTransferMatchSuggestionsHandler>();
        services.AddScoped<AcceptTransferMatchHandler>();
        services.AddScoped<RejectTransferMatchHandler>();
        services.AddScoped<ListTransactionsHandler>();
        services.AddScoped<ListIncompleteDisposalValuationsHandler>();
        services.AddScoped<UpdateTransactionLegValueBrlHandler>();

        services.AddScoped<CalculateAccountingHandler>();
        services.AddScoped<GetLatestAccountingSummaryHandler>();

        services.AddScoped<GetDashboardHandler>();
        services.AddScoped<GetCurrentPortfolioHandler>();

        return services;
    }
}