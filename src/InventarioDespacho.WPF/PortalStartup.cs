using InventarioDespacho.Portal.Html;
using InventarioDespacho.Portal.Pages;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InventarioDespacho.WPF;

/// <summary>
/// Startup clásico de ASP.NET Core (<c>IWebHostBuilder.UseStartup&lt;T&gt;</c>)
/// para el portal de solicitudes de suministro (ver documento de
/// implementación del portal, Paso 2). Se usa el modelo clásico
/// Configure/ConfigureServices en vez de <c>WebApplicationBuilder</c> porque el
/// composition root de esta app ya es un <see cref="IHostBuilder"/> genérico
/// construido con <c>Host.CreateDefaultBuilder()</c> en <c>App.xaml.cs</c>, y
/// <c>ConfigureWebHostDefaults</c> es la forma soportada de agregarle un host
/// web SIN tener que reescribir todo el arranque existente como un
/// <c>WebApplicationBuilder</c>.
///
/// No registra Application/Infrastructure acá: eso ya lo hace
/// <c>ConfigureServices</c> del <see cref="IHostBuilder"/> compartido en
/// <c>App.xaml.cs</c>, antes de <c>ConfigureWebHostDefaults</c> — las páginas
/// de <c>InventarioDespacho.Portal</c> resuelven
/// <c>ISupplyRequestService</c>/<c>IProductService</c> del mismo contenedor de
/// DI que usa la ventana principal, sin ninguna configuración adicional.
///
/// ⚠️ El portal era antes Blazor Server (componentes .razor interactivos vía
/// SignalR). Se reescribió como formularios HTML comunes (ver
/// InventarioDespacho.Portal/Pages/) por un bug confirmado de .NET 10
/// (https://github.com/dotnet/aspnetcore/issues/64545) que, en esta
/// combinación específica (Blazor Server embebido dentro de un proceso WPF),
/// impedía que el navegador cargara blazor.web.js — se probaron varios
/// workarounds a nivel de .csproj/SDK sin éxito. Un &lt;form method="post"&gt;
/// común no depende de SignalR/blazor.web.js en absoluto.
/// </summary>
public class PortalStartup
{
    public void ConfigureServices(IServiceCollection services)
    {
        // Protección CSRF para los <form method="post"> — ver
        // SolicitarEndpoints (GetAndStoreTokens / ValidateRequestAsync).
        services.AddAntiforgery();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        app.UseRouting();

        app.UseAntiforgery();

        app.UseEndpoints(endpoints =>
        {
            SolicitarEndpoints.MapEndpoints(endpoints);
            EstadoEndpoints.MapEndpoints(endpoints);
            CatalogoEndpoints.MapEndpoints(endpoints);
            PanelEndpoints.MapEndpoints(endpoints);

            endpoints.MapGet("/", () => Results.Redirect("/solicitar"));

            endpoints.MapFallback(async (Application.Interfaces.ISettingsService settingsService, CancellationToken cancellationToken) =>
            {
                var language = (await settingsService.GetPreferencesAsync(cancellationToken)).Language;
                string T(string key) => Portal.Localization.PortalStrings.Get(language, key);

                var html = $$"""
                    <div class="gac-card">
                        <p>{{T("NotFoundPageMessagePrefix")}}<a class="gac-link" href="/solicitar">{{T("NotFoundPageMessageLink")}}</a>.</p>
                    </div>
                    """;

                return Results.Content(
                    PortalLayout.Page($"Thesaurus GAC — {T("NotFoundPageTitle")}", html, language), "text/html; charset=utf-8");
            });
        });
    }
}
