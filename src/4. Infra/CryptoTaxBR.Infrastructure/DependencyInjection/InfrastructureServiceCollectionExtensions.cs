using CryptoTaxBR.Application.Abstractions.Blockchain;
using CryptoTaxBR.Application.Abstractions.Imports;
using CryptoTaxBR.Application.Abstractions.MarketData;
using CryptoTaxBR.Application.Abstractions.Persistence;
using CryptoTaxBR.Infrastructure.MarketData;
using CryptoTaxBR.Infrastructure.Blockchain;
using CryptoTaxBR.Infrastructure.Importers;
using CryptoTaxBR.Infrastructure.Persistence;
using CryptoTaxBR.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CryptoTaxBR.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured.");

        services.AddMemoryCache();

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<INetworkRepository, NetworkRepository>();
        services.AddScoped<IAssetRepository, AssetRepository>();
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<IOwnerProfileRepository, OwnerProfileRepository>();
        services.AddScoped<IMonthlyTaxSummaryRepository, MonthlyTaxSummaryRepository>();
        services.AddScoped<IImportBatchRepository, ImportBatchRepository>();
        services.AddScoped<IRawSourceRecordRepository, RawSourceRecordRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<ITransferMatchRepository, TransferMatchRepository>();
        services.AddScoped<IAccountingRepository, AccountingRepository>();
        services.AddScoped<IExchangeCsvImporter, BinanceSpotTradeImporter>();
        services.AddScoped<IExchangeCsvImporterResolver, ExchangeCsvImporterResolver>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.Configure<CoinGeckoOptions>(configuration.GetSection(CoinGeckoOptions.SectionName));
        services.AddHttpClient<CoinGeckoMarketPriceProvider>((sp, client) =>
            {
                var baseUrl = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<CoinGeckoOptions>>().Value.BaseUrl;
                client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .RemoveAllLoggers();
        services.AddTransient<IMarketPriceProvider>(sp => sp.GetRequiredService<CoinGeckoMarketPriceProvider>());

        services.Configure<EtherscanOptions>(configuration.GetSection(EtherscanOptions.SectionName));
        services.AddHttpClient<EtherscanExplorerClient>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .RemoveAllLoggers();
        services.AddTransient<IBlockchainExplorerClient>(sp => sp.GetRequiredService<EtherscanExplorerClient>());

        services.Configure<PolygonscanOptions>(configuration.GetSection(PolygonscanOptions.SectionName));
        services.AddHttpClient<PolygonExplorerClient>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .RemoveAllLoggers();
        services.AddTransient<IBlockchainExplorerClient>(sp => sp.GetRequiredService<PolygonExplorerClient>());

        services.Configure<ArbitrumscanOptions>(configuration.GetSection(ArbitrumscanOptions.SectionName));
        services.AddHttpClient<ArbitrumExplorerClient>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .RemoveAllLoggers();
        services.AddTransient<IBlockchainExplorerClient>(sp => sp.GetRequiredService<ArbitrumExplorerClient>());

        services.Configure<AvalancheOptions>(configuration.GetSection(AvalancheOptions.SectionName));
        services.AddHttpClient<AvalancheExplorerClient>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .RemoveAllLoggers();
        services.AddTransient<IBlockchainExplorerClient>(sp => sp.GetRequiredService<AvalancheExplorerClient>());

        services.Configure<NearOptions>(configuration.GetSection(NearOptions.SectionName));
        services.AddHttpClient<NearExplorerClient>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .RemoveAllLoggers();
        services.AddTransient<IBlockchainExplorerClient>(sp => sp.GetRequiredService<NearExplorerClient>());

        services.Configure<HeliusOptions>(configuration.GetSection(HeliusOptions.SectionName));
        services.AddHttpClient<HeliusExplorerClient>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .RemoveAllLoggers();
        services.AddTransient<IBlockchainExplorerClient>(sp => sp.GetRequiredService<HeliusExplorerClient>());

        services.Configure<BlockstreamOptions>(configuration.GetSection(BlockstreamOptions.SectionName));
        services.AddHttpClient<BlockstreamExplorerClient>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .RemoveAllLoggers();
        services.AddTransient<IBlockchainExplorerClient>(sp => sp.GetRequiredService<BlockstreamExplorerClient>());

        return services;
    }
}