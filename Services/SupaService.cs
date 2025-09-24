using Supabase;

namespace DomoticaSim.Services;

public class SupaService
{
    private readonly Client _client;

    public SupaService(Client client)
    {
        _client = client;
    }

    // Registro
    public async Task<bool> SignUp(string email, string password)
    {
        var res = await _client.Auth.SignUp(email, password);
        return res?.User != null;
    }

    // Login
    public async Task<bool> SignIn(string email, string password)
    {
        var res = await _client.Auth.SignIn(email, password);
        return res?.User != null;
    }

    // Logout
    public async Task SignOut() => await _client.Auth.SignOut();

    // Email del usuario actual
    public string? CurrentEmail() => _client.Auth.CurrentUser?.Email;

    // Id del usuario actual como Guid? (conversión segura desde string)
    public Guid? CurrentUserId()
    {
        var idStr = _client.Auth.CurrentUser?.Id; // Supabase v1.1.1 devuelve string
        if (string.IsNullOrWhiteSpace(idStr)) return null;
        return Guid.TryParse(idStr, out var gid) ? gid : null;
    }
}
