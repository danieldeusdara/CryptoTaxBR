using CryptoTaxBR.Application.Features.Owners;
using Microsoft.JSInterop;

namespace CryptoTaxBR.Web.Services;

public sealed class ActiveOwnerState(IJSRuntime js, ListOwnerProfilesHandler listOwners)
{
    public const string StorageKey = "cryptotaxbr.activeOwnerId";

    private bool _initialized;
    private readonly SemaphoreSlim _initGate = new(1, 1);

    public Guid? OwnerId { get; private set; }

    public string? DisplayName { get; private set; }

    public IReadOnlyList<OwnerProfileResponse> Owners { get; private set; } = [];

    public async Task EnsureInitializedAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        await _initGate.WaitAsync(cancellationToken);
        try
        {
            if (_initialized)
            {
                return;
            }

            IReadOnlyList<OwnerProfileResponse> owners;
            try
            {
                var listResult = await listOwners.HandleAsync(new ListOwnerProfilesQuery(), cancellationToken);
                owners = listResult.IsSuccess ? listResult.Value! : [];
            }
            catch
            {
                owners = [];
            }

            Owners = owners;

            OwnerProfileResponse? selected = null;
            var storedId = await TryReadStoredOwnerIdAsync();
            if (storedId is not null)
            {
                selected = Owners.FirstOrDefault(owner => owner.Id == storedId.Value);
            }

            selected ??= Owners.Count == 1 ? Owners[0] : null;

            if (selected is not null)
            {
                await ApplySelectionAsync(selected, persist: selected.Id != storedId);
            }
            else
            {
                OwnerId = null;
                DisplayName = null;
            }

            _initialized = true;
        }
        finally
        {
            _initGate.Release();
        }
    }

    public async Task SetActiveAsync(OwnerProfileResponse owner, CancellationToken cancellationToken = default)
    {
        await ApplySelectionAsync(owner, persist: true);
        _initialized = true;
        await RefreshOwnersAsync(cancellationToken);
    }

    public async Task RefreshOwnersAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<OwnerProfileResponse> owners;
        try
        {
            var listResult = await listOwners.HandleAsync(new ListOwnerProfilesQuery(), cancellationToken);
            owners = listResult.IsSuccess ? listResult.Value! : [];
        }
        catch
        {
            owners = [];
        }

        Owners = owners;

        if (OwnerId is not null)
        {
            var current = Owners.FirstOrDefault(owner => owner.Id == OwnerId);
            if (current is null)
            {
                OwnerId = null;
                DisplayName = null;
                await TryClearStoredOwnerIdAsync();
            }
            else
            {
                DisplayName = current.DisplayName;
            }
        }
        else if (Owners.Count == 1)
        {
            await SetActiveAsync(Owners[0], cancellationToken);
        }
    }

    public async Task ChangeActiveAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        var owner = Owners.FirstOrDefault(item => item.Id == ownerId)
            ?? throw new InvalidOperationException("Titular não encontrado.");

        await ApplySelectionAsync(owner, persist: true);
    }

    private async Task ApplySelectionAsync(OwnerProfileResponse owner, bool persist)
    {
        OwnerId = owner.Id;
        DisplayName = owner.DisplayName;
        if (persist)
        {
            await TryPersistOwnerIdAsync(owner.Id);
        }
    }

    private async Task<Guid?> TryReadStoredOwnerIdAsync()
    {
        try
        {
            var value = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            return Guid.TryParse(value, out var ownerId) ? ownerId : null;
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException)
        {
            return null;
        }
    }

    private async Task TryPersistOwnerIdAsync(Guid ownerId)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, ownerId.ToString());
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException)
        {
            // Prerender, test host ou circuito ainda não conectado.
        }
    }

    private async Task TryClearStoredOwnerIdAsync()
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.removeItem", StorageKey);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException)
        {
        }
    }
}