using CryptoTaxBR.Application.Features.Assets;
using CryptoTaxBR.Application.Features.Networks;
using CryptoTaxBR.Application.Features.Owners;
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

        return services;
    }
}