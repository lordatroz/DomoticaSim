using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Supabase;
using DomoticaSim;
using DomoticaSim.Services;
using System.Net.Http;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// HttpClient para Blazor (base en el propio host de WASM)
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// === Supabase config ===
// Lee desde wwwroot/appsettings.json (WASM sirve este archivo al navegador)
var supabaseUrl = builder.Configuration["Supabase:Url"]
                  ?? throw new Exception("Missing Supabase:Url (asegúrate de tener wwwroot/appsettings.json)");
var supabaseKey = builder.Configuration["Supabase:AnonKey"] ?? ""; // anon pública

// Permite sobreescribir con variables de entorno en hosting (p.ej., Render)
var envUrl = Environment.GetEnvironmentVariable("SUPABASE_URL");
var envKey = Environment.GetEnvironmentVariable("SUPABASE_ANON_KEY");
if (!string.IsNullOrWhiteSpace(envUrl)) supabaseUrl = envUrl;
if (!string.IsNullOrWhiteSpace(envKey)) supabaseKey = envKey;

// Cliente Supabase (Auth con v1.1.1 te funciona bien)
builder.Services.AddSingleton(_ =>
    new Client(supabaseUrl, supabaseKey, new SupabaseOptions
    {
        AutoConnectRealtime = true
    })
);

// Servicios propios
builder.Services.AddScoped<SupaService>();
builder.Services.AddScoped<LightService>();

await builder.Build().RunAsync();
