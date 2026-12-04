using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Domain.Enums;
using InventarioDespacho.Portal.Html;
using InventarioDespacho.Portal.Localization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace InventarioDespacho.Portal.Pages;

/// <summary>
/// Portal de Catálogo (nuevo, sin login) — consulta de solo lectura de un
/// activo a partir de su AssetCode: qué es, de qué modelo, a quién está
/// asignado y desde cuándo, y sus fotos de estado. Pensado para abrirse
/// escaneando el QR de la etiqueta del activo (ver BarcodeGenerator y
/// AssetBarcodeWindow.xaml.cs en InventarioDespacho.WPF, que codifican la URL
/// de esta página en el QR en vez del AssetCode plano).
///
/// Mismo patrón que EstadoEndpoints: nada de Blazor, HTML armado a mano con
/// PortalLayout como shell común. Sin escritura de ningún tipo — a diferencia
/// de Solicitar/Estado, acá no hay ningún POST ni ninguna acción que modifique
/// datos, es consulta pura.
/// </summary>
public static class CatalogoEndpoints
{
    public static void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/catalogo", HandleGetLanding);
        app.MapGet("/catalogo/{assetCode}", HandleGetAsync);
        app.MapGet("/catalogo/foto/{photoId:int}", HandleGetPhotoAsync);
    }

    /// <summary>
    /// Página de bienvenida cuando se entra a "/catalogo" pelado (ej. alguien
    /// pegó la URL base compartida desde AssetCatalogViewModel, sin haber
    /// escaneado ningún QR puntual todavía) — un buscador manual por código,
    /// para el caso de tener el código a mano pero no la etiqueta física
    /// (ej. alguien te lo dictó por teléfono).
    /// </summary>
    private static async Task<IResult> HandleGetLanding(ISettingsService settingsService, CancellationToken cancellationToken)
    {
        var language = (await settingsService.GetPreferencesAsync(cancellationToken)).Language;
        string T(string key) => PortalStrings.Get(language, key);

        var html = $$"""
            <div class="gac-header">
                <h1>{{T("CatalogTitle")}}</h1>
                <p>{{T("CatalogSearchSubtitle")}}</p>
            </div>
            <div class="gac-card">
                <form method="get" action="/catalogo" onsubmit="window.location.href = '/catalogo/' + encodeURIComponent(document.getElementById('gac-asset-code').value.trim()); return false;">
                    <label for="gac-asset-code">{{T("CatalogCodeLabel")}}</label>
                    <input type="text" id="gac-asset-code" name="assetCode" placeholder="AST-000123" autofocus />
                    <button type="submit" class="gac-submit">{{T("CatalogSearchButton")}}</button>
                </form>
                <p class="gac-muted" style="margin-top:16px;">
                    {{T("CatalogSearchHint")}}
                </p>
            </div>
            """;

        return Results.Content(
            PortalLayout.Page($"Thesaurus GAC — {T("CatalogTitle")}", html, language, wide: true), "text/html; charset=utf-8");
    }

    private static async Task<IResult> HandleGetAsync(
        string assetCode, IAssetUnitService assetUnitService, ISettingsService settingsService, CancellationToken cancellationToken)
    {
        var language = (await settingsService.GetPreferencesAsync(cancellationToken)).Language;
        var result = await assetUnitService.GetCatalogEntryAsync(assetCode, cancellationToken);
        var html = result.IsSuccess ? RenderEntry(result.Value, language) : RenderNotFound(assetCode, language);
        var page = PortalLayout.Page($"Thesaurus GAC — {PortalStrings.Get(language, "CatalogTitle")}", html, language, wide: true);

        return Results.Content(page, "text/html; charset=utf-8");
    }

    /// <summary>
    /// Sirve el archivo de la foto directamente (no un JSON con la ruta): así
    /// el &lt;img src="..."&gt; de RenderEntry apunta acá mismo, sin necesitar
    /// una segunda vuelta. 404 simple (no una página de error completa) si la
    /// foto no existe — es lo que corresponde para una URL de imagen.
    /// </summary>
    private static async Task<IResult> HandleGetPhotoAsync(
        int photoId, IAssetUnitService assetUnitService, CancellationToken cancellationToken)
    {
        var result = await assetUnitService.GetCatalogPhotoFileAsync(photoId, cancellationToken);
        return result.IsSuccess
            ? Results.File(result.Value.Content, result.Value.ContentType)
            : Results.NotFound();
    }

    private static string RenderNotFound(string assetCode, string language)
    {
        string T(string key) => PortalStrings.Get(language, key);

        return $$"""
            <div class="gac-header">
                <h1>{{T("CatalogTitle")}}</h1>
                <p>{{T("CommonCodeLabel")}} {{PortalLayout.Html(assetCode)}}</p>
            </div>
            <div class="gac-card">
                <p>{{T("CatalogNotFound")}}</p>
                <p class="gac-muted">{{T("CatalogNotFoundHint")}}</p>
            </div>
            """;
    }

    private static string RenderEntry(AssetCatalogEntryDto entry, string language)
    {
        string T(string key) => PortalStrings.Get(language, key);

        var modelLine = BuildModelLine(entry.ProductBrand, entry.ProductModel);
        var modelHtml = modelLine is null
            ? string.Empty
            : $"""<p class="gac-muted">{PortalLayout.Html(modelLine)}</p>""";

        var assignedSinceHtml = entry.AssignedAt is null
            ? string.Empty
            : $"""<p class="gac-muted"><strong>{T("CatalogSinceLabel")}</strong> {entry.AssignedAt:d}</p>""";

        var assignmentHtml = entry.AssignedPersonName is null
            ? $"""<p class="gac-muted">{T("CatalogUnassigned")}</p>"""
            : $$"""
                <p><strong>{{T("CatalogAssignedToLabel")}}</strong> {{PortalLayout.Html(entry.AssignedPersonName)}}</p>
                {{assignedSinceHtml}}
                """;

        var notesHtml = string.IsNullOrWhiteSpace(entry.Notes)
            ? string.Empty
            : $"""<p><strong>{T("CatalogNotesLabel")}</strong> {PortalLayout.Html(entry.Notes)}</p>""";

        return $$"""
            <div class="gac-header">
                <h1>{{PortalLayout.Html(entry.ProductName)}}</h1>
                <p>{{T("CommonCodeLabel")}} {{PortalLayout.Html(entry.AssetCode)}}</p>
            </div>

            <div class="gac-card">
                <div style="text-align:center; margin-bottom:16px;">
                    <span class="gac-status-badge {{StatusCssClass(entry.Status)}}">{{StatusLabel(entry.Status, language)}}</span>
                </div>

                {{modelHtml}}
                {{assignmentHtml}}
                {{notesHtml}}
            </div>

            {{RenderPhotosSection(entry.Photos, language)}}
            {{RenderHistorySection(entry.AssignmentHistory, language)}}
            """;
    }

    private static string? BuildModelLine(string? brand, string? model)
    {
        if (string.IsNullOrWhiteSpace(brand) && string.IsNullOrWhiteSpace(model))
        {
            return null;
        }

        return string.Join(" — ", new[] { brand, model }.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    private static string RenderPhotosSection(IReadOnlyList<AssetCatalogPhotoDto> photos, string language)
    {
        if (photos.Count == 0)
        {
            return string.Empty;
        }

        var items = photos.Select(p =>
        {
            var caption = string.IsNullOrWhiteSpace(p.Notes)
                ? $"{p.TakenAt:d}"
                : $"{p.TakenAt:d} — {PortalLayout.Html(p.Notes)}";

            return $$"""
                <a href="/catalogo/foto/{{p.Id}}" target="_blank" rel="noopener">
                    <img src="/catalogo/foto/{{p.Id}}" alt="{{PortalStrings.Get(language, "CatalogPhotosTitle")}}" loading="lazy" />
                    <div class="gac-photo-caption">{{caption}}</div>
                </a>
                """;
        });

        return $$"""
            <div class="gac-card" style="margin-top:16px;">
                <div class="gac-section-title">{{PortalStrings.Get(language, "CatalogPhotosTitle")}}</div>
                <div class="gac-photo-grid">
                    {{string.Join("\n", items)}}
                </div>
            </div>
            """;
    }

    private static string RenderHistorySection(IReadOnlyList<AssetCatalogAssignmentDto> history, string language)
    {
        if (history.Count == 0)
        {
            return string.Empty;
        }

        var currentSuffix = PortalStrings.Get(language, "CatalogCurrentSuffix");

        var items = history.Select(h =>
        {
            var period = h.ReturnedAt is null
                ? $"{h.AssignedAt:d} {currentSuffix}"
                : $"{h.AssignedAt:d} — {h.ReturnedAt:d}";

            return $"""<li><strong>{PortalLayout.Html(h.PersonName)}</strong><br /><span class="gac-muted">{period}</span></li>""";
        });

        return $$"""
            <div class="gac-card" style="margin-top:16px;">
                <div class="gac-section-title">{{PortalStrings.Get(language, "CatalogHistoryTitle")}}</div>
                <ul class="gac-timeline">
                    {{string.Join("\n", items)}}
                </ul>
            </div>
            """;
    }

    private static string StatusLabel(AssetStatus status, string language) => status switch
    {
        AssetStatus.Disponible => PortalStrings.Get(language, "AssetStatusDisponible"),
        AssetStatus.EnUso => PortalStrings.Get(language, "AssetStatusEnUso"),
        AssetStatus.Danado => PortalStrings.Get(language, "AssetStatusDanado"),
        AssetStatus.EnReparacion => PortalStrings.Get(language, "AssetStatusEnReparacion"),
        AssetStatus.Perdido => PortalStrings.Get(language, "AssetStatusPerdido"),
        AssetStatus.Descartado => PortalStrings.Get(language, "AssetStatusDescartado"),
        _ => status.ToString()
    };

    private static string StatusCssClass(AssetStatus status) => status switch
    {
        AssetStatus.Disponible => "gac-status-disponible",
        AssetStatus.EnUso => "gac-status-enuso",
        AssetStatus.Danado => "gac-status-danado",
        AssetStatus.EnReparacion => "gac-status-enreparacion",
        AssetStatus.Perdido => "gac-status-perdido",
        AssetStatus.Descartado => "gac-status-descartado",
        _ => string.Empty
    };
}
