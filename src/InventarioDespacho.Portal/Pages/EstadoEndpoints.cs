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
/// Reemplaza a Pages/Estado.razor (Blazor Server) — ver el comentario en
/// InventarioDespacho.Portal.csproj sobre por qué. La actualización en vivo
/// que antes daba ISupplyRequestNotifier/SignalR se reemplaza acá por un
/// refresco automático simple (&lt;meta http-equiv="refresh"&gt;) mientras la
/// solicitud sigue Pendiente — una vez que alguien la aprueba/rechaza/entrega
/// ya no hace falta seguir refrescando.
/// </summary>
public static class EstadoEndpoints
{
    public static void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/estado/{trackingCode}", HandleGetAsync);
    }

    private static async Task<IResult> HandleGetAsync(
        string trackingCode,
        ISupplyRequestService requestService,
        ISettingsService settingsService,
        CancellationToken cancellationToken)
    {
        var language = (await settingsService.GetPreferencesAsync(cancellationToken)).Language;
        var request = await requestService.GetByTrackingCodeAsync(trackingCode, cancellationToken);
        var autoRefresh = request is not null && request.Status == SupplyRequestStatus.Pendiente;

        var html = RenderStatus(trackingCode, request, language);
        var page = PortalLayout.Page($"Thesaurus GAC — {PortalStrings.Get(language, "EstadoTitle")}", html, language);

        // Se inserta el <meta refresh> acá (no en PortalLayout, que es genérico
        // para todas las páginas) para que solo esta página lo tenga, y solo
        // mientras corresponda.
        if (autoRefresh)
        {
            page = page.Replace("</head>", """<meta http-equiv="refresh" content="8" /></head>""");
        }

        return Results.Content(page, "text/html; charset=utf-8");
    }

    private static string RenderStatus(string trackingCode, SupplyRequestDto? request, string language)
    {
        string T(string key) => PortalStrings.Get(language, key);

        var header = $$"""
            <div class="gac-header">
                <h1>{{T("EstadoTitle")}}</h1>
                <p>{{T("CommonCodeLabel")}} {{PortalLayout.Html(trackingCode)}}</p>
            </div>
            """;

        if (request is null)
        {
            return $$"""
                {{header}}
                <div class="gac-card">
                    <p>{{T("EstadoNotFound")}}</p>
                    <p class="gac-muted">{{T("EstadoNotFoundHintPrefix")}}<a class="gac-link" href="/solicitar">{{T("EstadoNotFoundHintLink")}}</a>.</p>
                </div>
                """;
        }

        var quantityHtml = request.Quantity != 1
            ? $""" ({T("EstadoQuantityLabel")}: {request.Quantity.ToString("0.############################")}{(request.UnitAbbreviation is null ? "" : $" {PortalLayout.Html(request.UnitAbbreviation)}")})"""
            : string.Empty;

        var reviewedAtHtml = request.ReviewedAt is not null
            ? $"""<p class="gac-muted"><strong>{T("EstadoReviewedAtLabel")}</strong> {request.ReviewedAt.Value:g}</p>"""
            : string.Empty;

        var reviewNotesHtml = !string.IsNullOrWhiteSpace(request.ReviewNotes)
            ? $"""<p><strong>{T("EstadoCommentLabel")}</strong> {PortalLayout.Html(request.ReviewNotes)}</p>"""
            : string.Empty;

        var autoRefreshNote = request.Status == SupplyRequestStatus.Pendiente
            ? $"""<p class="gac-muted" style="margin-top:20px;">{T("EstadoAutoRefreshNote")}</p>"""
            : string.Empty;

        return $$"""
            {{header}}
            <div class="gac-card">
                <div style="text-align:center; margin-bottom:16px;">
                    <span class="gac-status-badge {{StatusCssClass(request.Status)}}">{{StatusLabel(request.Status, language)}}</span>
                </div>

                <p><strong>{{T("EstadoRequestedByLabel")}}</strong> {{PortalLayout.Html(request.RequestedByName)}}</p>
                <p><strong>{{T("EstadoWhatNeededLabel")}}</strong> {{PortalLayout.Html(request.Description)}}{{quantityHtml}}</p>
                <p class="gac-muted"><strong>{{T("EstadoRequestedAtLabel")}}</strong> {{request.RequestedAt:g}}</p>

                {{reviewedAtHtml}}
                {{reviewNotesHtml}}
                {{autoRefreshNote}}
            </div>
            """;
    }

    private static string StatusLabel(SupplyRequestStatus status, string language) => status switch
    {
        SupplyRequestStatus.Pendiente => PortalStrings.Get(language, "StatusPendiente"),
        SupplyRequestStatus.Aprobada => PortalStrings.Get(language, "StatusAprobada"),
        SupplyRequestStatus.Rechazada => PortalStrings.Get(language, "StatusRechazada"),
        SupplyRequestStatus.Entregada => PortalStrings.Get(language, "StatusEntregada"),
        _ => status.ToString()
    };

    private static string StatusCssClass(SupplyRequestStatus status) => status switch
    {
        SupplyRequestStatus.Pendiente => "gac-status-pendiente",
        SupplyRequestStatus.Aprobada => "gac-status-aprobada",
        SupplyRequestStatus.Rechazada => "gac-status-rechazada",
        SupplyRequestStatus.Entregada => "gac-status-entregada",
        _ => string.Empty
    };
}
