using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Supabase;
using DomoticaSim.Models;
using Microsoft.Extensions.Configuration;

namespace DomoticaSim.Services;

public class LightService
{
    private readonly Client _supabase;
    private readonly HttpClient _http;
    private readonly string _restBase;
    private readonly string _anonKey;

    public LightService(Client supabase, HttpClient http, IConfiguration cfg)
    {
        _supabase = supabase;
        _http = http;

        var url = cfg["Supabase:Url"] ?? throw new Exception("Missing Supabase:Url");
        _anonKey = cfg["Supabase:AnonKey"] ?? throw new Exception("Missing Supabase:AnonKey");
        _restBase = $"{url.TrimEnd('/')}/rest/v1";
    }

    private string GetBearer()
    {
        var token = _supabase.Auth.CurrentSession?.AccessToken;
        return string.IsNullOrWhiteSpace(token) ? _anonKey : token;
    }

    private void ApplyDefaultHeaders(HttpRequestMessage req)
    {
        var bearer = GetBearer();
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        req.Headers.Add("apikey", _anonKey);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    // ===== Luces =====
    public async Task<List<Light>> GetLights()
    {
        var req = new HttpRequestMessage(HttpMethod.Get, $"{_restBase}/lights?select=*&order=name.asc");
        ApplyDefaultHeaders(req);
        using var res = await _http.SendAsync(req);
        res.EnsureSuccessStatusCode();
        var data = await res.Content.ReadFromJsonAsync<List<Light>>();
        return data ?? new List<Light>();
    }

    public async Task<Light> CreateLight(string name, Guid owner)
    {
        var body = JsonSerializer.Serialize(new { name, owner, is_on = false });
        var req = new HttpRequestMessage(HttpMethod.Post, $"{_restBase}/lights")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        ApplyDefaultHeaders(req);
        req.Headers.Add("Prefer", "return=representation");
        using var res = await _http.SendAsync(req);
        res.EnsureSuccessStatusCode();
        var rows = await res.Content.ReadFromJsonAsync<List<Light>>();
        return rows!.First();
    }

    public async Task<Light> ToggleLight(Light light, Guid userId)
    {
        var newState = !light.IsOn;

        // Update lights
        var body = JsonSerializer.Serialize(new { is_on = newState });
        var req = new HttpRequestMessage(HttpMethod.Patch, $"{_restBase}/lights?id=eq.{light.Id}")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        ApplyDefaultHeaders(req);
        req.Headers.Add("Prefer", "return=representation");
        using var res = await _http.SendAsync(req);
        res.EnsureSuccessStatusCode();
        var updated = await res.Content.ReadFromJsonAsync<List<Light>>();
        var current = updated!.First();
        light.IsOn = current.IsOn;

        // Insert event
        var evtBody = JsonSerializer.Serialize(new
        {
            light_id = light.Id,
            user_id = userId,
            action = light.IsOn ? "ON" : "OFF"
        });
        var evtReq = new HttpRequestMessage(HttpMethod.Post, $"{_restBase}/light_events")
        {
            Content = new StringContent(evtBody, Encoding.UTF8, "application/json")
        };
        ApplyDefaultHeaders(evtReq);
        evtReq.Headers.Add("Prefer", "return=representation");
        using var evtRes = await _http.SendAsync(evtReq);
        evtRes.EnsureSuccessStatusCode();

        return light;
    }

    // ===== Historial de eventos (con correo y nombre de luz) =====
    public record LightEventView(
        long id,
        long light_id,
        string action,
        DateTime? created_at,
        Light? lights,
        Profile? profiles
    );

    public class Profile
    {
        public Guid id { get; set; }
        public string? email { get; set; }
    }

    public async Task<List<LightEventView>> GetLastEvents(int limit = 20)
    {
        var url = $"{_restBase}/light_events?select=*,profiles(email),lights(name)&order=created_at.desc&limit={limit}";
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        ApplyDefaultHeaders(req);
        using var res = await _http.SendAsync(req);
        res.EnsureSuccessStatusCode();

        var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var data = await res.Content.ReadFromJsonAsync<List<LightEventView>>(opts);
        return data ?? new List<LightEventView>();
    }
}
