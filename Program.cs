using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Supabase;
using DomoticaSim;
using DomoticaSim.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// HttpClient para Blazor
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// Lee URL y KEY desde appsettings.json
var supabaseUrl = builder.Configuration["Supabase:Url"];
var supabaseKey = builder.Configuration["Supabase:AnonKey"];

// Permite sobreescribir con variables de entorno (útil en Render)
var envUrl = Environment.GetEnvironmentVariable("SUPABASE_URL");
var envKey = Environment.GetEnvironmentVariable("SUPABASE_ANON_KEY");
if (!string.IsNullOrWhiteSpace(envUrl)) supabaseUrl = envUrl;
if (!string.IsNullOrWhiteSpace(envKey)) supabaseKey = envKey;

// Cliente Supabase
builder.Services.AddSingleton(_ =>
    new Supabase.Client(supabaseUrl!, supabaseKey!, new SupabaseOptions
    {
        AutoConnectRealtime = true
    })
);

// Servicios
builder.Services.AddScoped<SupaService>();
builder.Services.AddScoped<LightService>();

var host = builder.Build();

// Restaura sesión si existe antes de dibujar la UI
using (var scope = host.Services.CreateScope())
{
    var supa = scope.ServiceProvider.GetRequiredService<SupaService>();
    await supa.InitializeAsync();
}

await host.RunAsync();
