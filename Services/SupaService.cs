using Microsoft.JSInterop;

// Aliases para evitar la ambigüedad de Client/Session entre espacios de nombres
using SbClient = Supabase.Client;
using GoSession = Supabase.Gotrue.Session;

namespace DomoticaSim.Services;

public class SupaService
{
    private readonly SbClient _client;
    private readonly IJSRuntime _js;

    private const string KeyAccess  = "sb:access";
    private const string KeyRefresh = "sb:refresh";
    private const string KeyEmail   = "sb:email";

    public SupaService(SbClient client, IJSRuntime js)
    {
        _client = client;
        _js     = js;
    }

    /// <summary>
    /// Intenta restaurar/renovar la sesión desde localStorage al arrancar la app.
    /// Llama a esto en Program.cs después de construir el host: await Supa.InitializeAsync();
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            var access  = await _js.InvokeAsync<string?>("localStorage.getItem", KeyAccess);
            var refresh = await _js.InvokeAsync<string?>("localStorage.getItem", KeyRefresh);

            if (!string.IsNullOrWhiteSpace(access) && !string.IsNullOrWhiteSpace(refresh))
            {
                // En esta versión SetSession devuelve directamente una Session (no un objeto con .Session)
                GoSession? session = await _client.Auth.SetSession(access!, refresh!);

                // Si no se puede establecer/renovar sesión, limpiamos el storage
                if (session is null || string.IsNullOrEmpty(session.AccessToken))
                    await ClearLocalSession();
            }
        }
        catch
        {
            // Ignoramos errores transitorios (por ejemplo, tokens caducados)
            await ClearLocalSession();
        }
    }

    // ---------- Registro ----------
    public async Task<bool> SignUp(string email, string password)
    {
        // En 1.1.x normalmente esto devuelve una Session; pero usamos CurrentUser/CurrentSession para ser robustos
        var session = await _client.Auth.SignUp(email, password);

        var ok = _client.Auth.CurrentUser != null;
        var toSave = _client.Auth.CurrentSession ?? session;
        if (ok && toSave != null)
            await SaveLocalSession(toSave, email);

        return ok;
    }

    // ---------- Login ----------
    public async Task<bool> SignIn(string email, string password)
    {
        // Igual que arriba: normalmente devuelve Session; usamos Current* por seguridad
        var session = await _client.Auth.SignIn(email, password);

        var ok = _client.Auth.CurrentUser != null;
        var toSave = _client.Auth.CurrentSession ?? session;
        if (ok && toSave != null)
            await SaveLocalSession(toSave, email);

        return ok;
    }

    // ---------- Logout ----------
    public async Task SignOut()
    {
        await _client.Auth.SignOut();
        await ClearLocalSession();
    }

    // ---------- Info usuario actual ----------
    public string? CurrentEmail() => _client.Auth.CurrentUser?.Email;

    /// <summary>
    /// Devuelve el Id del usuario (uuid) convertido a Guid? para tu modelo.
    /// </summary>
    public Guid? CurrentUserId()
    {
        var idStr = _client.Auth.CurrentUser?.Id; // <- es string (uuid)
        return Guid.TryParse(idStr, out var gid) ? gid : (Guid?)null;
    }

    // ---------- Helpers de sesión local ----------
    private async Task SaveLocalSession(GoSession session, string email)
    {
        await _js.InvokeVoidAsync("localStorage.setItem", KeyAccess, session.AccessToken ?? "");
        if (!string.IsNullOrWhiteSpace(session.RefreshToken))
            await _js.InvokeVoidAsync("localStorage.setItem", KeyRefresh, session.RefreshToken!);

        await _js.InvokeVoidAsync("localStorage.setItem", KeyEmail, email);
    }

    private async Task ClearLocalSession()
    {
        await _js.InvokeVoidAsync("localStorage.removeItem", KeyAccess);
        await _js.InvokeVoidAsync("localStorage.removeItem", KeyRefresh);
        await _js.InvokeVoidAsync("localStorage.removeItem", KeyEmail);
    }
}
