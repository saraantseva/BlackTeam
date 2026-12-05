using Microsoft.JSInterop;

namespace BlackTeam.UI.Services;

public sealed class BrowserSessionStorage(IJSRuntime js)
{
    private const string TokenKey = "blackteam.sessionToken";

    public async Task<string?> GetSessionTokenAsync()
    {
        try
        {
            return await js.InvokeAsync<string?>("sessionStorage.getItem", TokenKey);
        }
        catch
        {
            return null;
        }
    }

    public async Task SetSessionTokenAsync(string token)
    {
        try
        {
            await js.InvokeVoidAsync("sessionStorage.setItem", TokenKey, token);
        }
        catch
        {
            // Игнорируем в окружениях без JS
        }
    }

    public async Task ClearSessionTokenAsync()
    {
        try
        {
            await js.InvokeVoidAsync("sessionStorage.removeItem", TokenKey);
        }
        catch
        {
            // Игнорируем в окружениях без JS
        }
    }
}