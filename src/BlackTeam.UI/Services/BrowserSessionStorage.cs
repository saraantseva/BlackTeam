using Microsoft.JSInterop;

namespace BlackTeam.UI.Services;

public sealed class BrowserSessionStorage(IJSRuntime js)
{
    private const string PlayerIdKey = "blackteam.playerId";

    public async Task<Guid?> GetPlayerIdAsync()
    {
        try
        {
            var raw = await js.InvokeAsync<string?>("sessionStorage.getItem", PlayerIdKey);
            return Guid.TryParse(raw, out var id) ? id : null;
        }
        catch
        {
            return null;
        }
    }

    public async Task SetPlayerIdAsync(Guid playerId)
    {
        try
        {
            await js.InvokeVoidAsync("sessionStorage.setItem", PlayerIdKey, playerId.ToString());
        }
        catch
        {
            // Игнорируем в окружениях без JS
        }
    }

    public async Task ClearPlayerIdAsync()
    {
        try
        {
            await js.InvokeVoidAsync("sessionStorage.removeItem", PlayerIdKey);
        }
        catch
        {
            // Игнорируем в окружениях без JS
        }
    }
}
