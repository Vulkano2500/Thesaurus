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
/// "Panel remoto" — espejo de solo lectura de pantallas de escritorio, para
/// que alguien pueda observar el estado del negocio desde otro dispositivo
/// sin poder modificar nada (pedido explícito del usuario: una alternativa
/// más liviana que compartir la base de datos en red, para cuando solo hace
/// falta CONSULTAR, no operar).
///
/// Ya tiene el Dashboard (/panel/dashboard) y el Inventario (/panel/inventario)
/// — Comparação y Previsão/Relatórios se agregan en tandas siguientes, mismo
/// patrón. "/panel" redirige directo a "/panel/dashboard". Desde que hay más
/// de una pantalla, cada una muestra una barra de navegación simple entre
/// ellas (ver RenderNav) — antes, con una sola pantalla, esa barra hubiera
/// sido una lista de un solo link sin sentido.
///
/// Reutiliza IDashboardService/IStockQueryService tal cual (los mismos que ya
/// usan los ViewModels de escritorio) — cero lógica de negocio nueva, esto es
/// puramente presentación. Los gráficos son barras hechas con CSS puro (ver
/// PortalLayout: .gac-hbar-*/.gac-vbar-*), no una librería de gráficos: mismo
/// criterio de "cero dependencias externas" que ya rige el resto del portal.
/// </summary>
public static class PanelEndpoints
{
    public static void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/panel", () => Results.Redirect("/panel/dashboard"));
        app.MapGet("/panel/dashboard", HandleGetDashboardAsync);
        app.MapGet("/panel/inventario", HandleGetInventoryAsync);
        app.MapGet("/panel/comparacion", HandleGetComparisonAsync);
        app.MapGet("/panel/prevision", HandleGetPredictionAsync);
    }

    /// <summary>
    /// Barra de navegación compartida entre pantallas del panel — "activePage"
    /// es la ruta actual (ej. "dashboard"), usada solo para resaltar en qué
    /// pantalla está parado quien mira, mismo espíritu que el sidebar de
    /// escritorio (ver NavButton en MainWindow.xaml).
    /// </summary>
    private static string RenderNav(string activePage, string language)
    {
        string T(string key) => PortalStrings.Get(language, key);

        (string Page, string Href, string Label)[] items =
        [
            ("dashboard", "/panel/dashboard", T("PanelNavDashboard")),
            ("inventario", "/panel/inventario", T("PanelNavInventory")),
            ("comparacion", "/panel/comparacion", T("PanelNavComparison")),
            ("prevision", "/panel/prevision", T("PanelNavPrediction"))
        ];

        var links = items.Select(i =>
            $"""<a href="{i.Href}"{(i.Page == activePage ? """ class="is-active" """ : " ")}>{PortalLayout.Html(i.Label)}</a>""");

        return $"""<div class="gac-panel-nav">{string.Join("\n", links)}</div>""";
    }

    private static async Task<IResult> HandleGetDashboardAsync(
        IDashboardService dashboardService, ISettingsService settingsService, CancellationToken cancellationToken)
    {
        var language = (await settingsService.GetPreferencesAsync(cancellationToken)).Language;
        string T(string key) => PortalStrings.Get(language, key);

        var summary = await dashboardService.GetSummaryAsync(cancellationToken);
        var byCategory = await dashboardService.GetConsumptionByCategoryAsync(cancellationToken: cancellationToken);
        var daily = await dashboardService.GetDailyConsumptionAsync(cancellationToken: cancellationToken);
        var topProducts = await dashboardService.GetTopProductsAsync(cancellationToken: cancellationToken);
        var monthly = await dashboardService.GetMonthlyEvolutionAsync(cancellationToken: cancellationToken);

        var statCardsHtml = RenderStatCards(summary, language);
        var byCategoryHtml = RenderHorizontalBars(byCategory.Select(c => (c.CategoryName, (double)c.MovementCount)), language);
        var dailyHtml = RenderColumnChart(daily.Select(d => (d.Date.ToString("dd/MM"), (double)d.MovementCount)), language);
        var topProductsHtml = RenderHorizontalBars(topProducts.Select(p => (p.ProductName, (double)p.MovementCount)), language);
        var monthlyHtml = RenderColumnChart(monthly.Select(m => (m.MonthLabel, (double)m.MovementCount)), language);

        var html = $$"""
            {{RenderNav("dashboard", language)}}
            <div class="gac-header">
                <h1>{{T("PanelDashboardTitle")}}</h1>
                <p>{{T("PanelReadOnlyNote")}}</p>
            </div>

            <div class="gac-card">
                <div class="gac-stat-grid">
                    {{statCardsHtml}}
                </div>
            </div>

            <div class="gac-card" style="margin-top:16px;">
                <div class="gac-section-title">{{T("DashboardChartByCategory")}}</div>
                {{byCategoryHtml}}
            </div>

            <div class="gac-card" style="margin-top:16px;">
                <div class="gac-section-title">{{T("DashboardChartDaily")}}</div>
                {{dailyHtml}}
            </div>

            <div class="gac-card" style="margin-top:16px;">
                <div class="gac-section-title">{{T("DashboardChartTopProducts")}}</div>
                {{topProductsHtml}}
            </div>

            <div class="gac-card" style="margin-top:16px;">
                <div class="gac-section-title">{{T("DashboardChartMonthly")}}</div>
                {{monthlyHtml}}
            </div>
            """;

        // Recarga completa cada 30s (no hace falta el sondeo sin recargar que
        // usa Solicitar: acá no hay ningún formulario ni estado local que
        // se pudiera perder al recargar, así que la opción simple alcanza).
        var page = PortalLayout.Page($"Thesaurus GAC — {T("PanelDashboardTitle")}", html, language, wide: true)
            .Replace("</head>", """<meta http-equiv="refresh" content="30" /></head>""");

        return Results.Content(page, "text/html; charset=utf-8");
    }

    /// <summary>
    /// "?q=" (texto libre) y "?categoria=" (Id de categoría) son opcionales —
    /// GET con query string, no un POST: así el resultado de cada búsqueda
    /// tiene su propia URL (se puede compartir/recargar sin perder el filtro,
    /// y el refresco automático de cada 30s recarga la MISMA URL, conservando
    /// el filtro vigente sin trabajo extra de este lado).
    /// </summary>
    private static async Task<IResult> HandleGetInventoryAsync(
        string? q,
        int? categoria,
        IStockQueryService stockService,
        ICategoryService categoryService,
        ISettingsService settingsService,
        CancellationToken cancellationToken)
    {
        var language = (await settingsService.GetPreferencesAsync(cancellationToken)).Language;
        string T(string key) => PortalStrings.Get(language, key);

        var products = await stockService.GetOverviewAsync(q, categoria, cancellationToken);
        var categories = await categoryService.GetActiveAsync(cancellationToken);

        var categoryOptionsHtml = string.Join("\n", categories.Select(c => $"""
            <option value="{c.Id}"{(categoria == c.Id ? " selected" : "")}>{PortalLayout.Html(c.Name)}</option>
            """));

        var tableHtml = RenderInventoryTable(products, language);

        var html = $$"""
            {{RenderNav("inventario", language)}}
            <div class="gac-header">
                <h1>{{T("PanelInventoryTitle")}}</h1>
                <p>{{T("PanelReadOnlyNote")}}</p>
            </div>

            <div class="gac-card">
                <form method="get" action="/panel/inventario" style="display:flex; gap:10px; flex-wrap:wrap; align-items:flex-end;">
                    <div style="flex:1; min-width:180px;">
                        <label for="gac-q">{{T("CommonSearch")}}</label>
                        <input type="text" id="gac-q" name="q" value="{{PortalLayout.Html(q ?? "")}}" placeholder="{{T("PanelInventorySearchPlaceholder")}}" />
                    </div>
                    <div style="min-width:180px;">
                        <label for="gac-categoria">{{T("ProductsColumnCategory")}}</label>
                        <select id="gac-categoria" name="categoria">
                            <option value="">{{T("PanelInventoryCategoryAllOption")}}</option>
                            {{categoryOptionsHtml}}
                        </select>
                    </div>
                    <button type="submit" class="gac-submit" style="padding:10px 24px; width:auto;">{{T("CommonSearch")}}</button>
                </form>
            </div>

            <div class="gac-card" style="margin-top:16px; overflow-x:auto;">
                {{tableHtml}}
            </div>
            """;

        var page = PortalLayout.Page($"Thesaurus GAC — {T("PanelInventoryTitle")}", html, language, wide: true)
            .Replace("</head>", """<meta http-equiv="refresh" content="30" /></head>""");

        return Results.Content(page, "text/html; charset=utf-8");
    }

    private static string RenderInventoryTable(IReadOnlyList<ProductStockDto> products, string language)
    {
        string T(string key) => PortalStrings.Get(language, key);

        if (products.Count == 0)
        {
            return $"""<p class="gac-muted">{T("PanelInventoryEmptyResults")}</p>""";
        }

        var rows = products.Select(p =>
        {
            var presentation = p.PresentationSize is null || string.IsNullOrEmpty(p.PresentationUnitAbbreviation)
                ? string.Empty
                : $"{p.PresentationSize.Value:0.##} {p.PresentationUnitAbbreviation}";

            return $$"""
                <tr>
                    <td>{{PortalLayout.Html(p.Sku)}}</td>
                    <td>{{PortalLayout.Html(p.Name)}}</td>
                    <td>{{PortalLayout.Html(p.CategoryName)}}</td>
                    <td>{{p.CurrentStock:0.##}} {{PortalLayout.Html(p.UnitAbbreviation)}}</td>
                    <td>{{PortalLayout.Html(presentation)}}</td>
                    <td>{{p.MinStock:0.##}}</td>
                    <td><span class="gac-status-badge {{StockStatusCssClass(p.Status)}}">{{StockStatusLabel(p.Status, language)}}</span></td>
                </tr>
                """;
        });

        return $$"""
            <table class="gac-table">
                <thead>
                    <tr>
                        <th>{{T("ProductsColumnCode")}}</th>
                        <th>{{T("CommonName")}}</th>
                        <th>{{T("ProductsColumnCategory")}}</th>
                        <th>{{T("InventoryColumnStock")}}</th>
                        <th>{{T("ProductsColumnPresentation")}}</th>
                        <th>{{T("InventoryColumnMinimum")}}</th>
                        <th>{{T("InventoryColumnStatus")}}</th>
                    </tr>
                </thead>
                <tbody>
                    {{string.Join("\n", rows)}}
                </tbody>
            </table>
            """;
    }

    /// <summary>
    /// "?producto=" (Id) y "?periodo=" (nombre del enum ComparisonPeriod:
    /// "Day"/"Week"/"Month"/"Year", en inglés — igual criterio que
    /// AssetStatus/SupplyRequestStatus en otras páginas: son identificadores
    /// para la URL, no texto para mostrar, así que viajan sin traducir).
    /// Si faltan, se usa el primer producto Consumible (mismo criterio que
    /// ComparisonViewModel.EnsureLoadedAsync en escritorio) y "Day".
    /// </summary>
    private static async Task<IResult> HandleGetComparisonAsync(
        int? producto,
        string? periodo,
        IComparisonService comparisonService,
        IStockQueryService stockService,
        ISettingsService settingsService,
        CancellationToken cancellationToken)
    {
        var language = (await settingsService.GetPreferencesAsync(cancellationToken)).Language;
        string T(string key) => PortalStrings.Get(language, key);

        var allProducts = await stockService.GetOverviewAsync(null, null, cancellationToken);
        var products = allProducts.Where(p => p.ProductType == ProductType.Consumible).ToList();

        var period = Enum.TryParse<ComparisonPeriod>(periodo, out var parsedPeriod) ? parsedPeriod : ComparisonPeriod.Day;
        var selectedProductId = producto ?? products.FirstOrDefault()?.ProductId;

        var productOptionsHtml = string.Join("\n", products.Select(p => $"""
            <option value="{p.ProductId}"{(p.ProductId == selectedProductId ? " selected" : "")}>{PortalLayout.Html(p.Name)}</option>
            """));

        var periodOptionsHtml = string.Join("\n", new[]
        {
            (ComparisonPeriod.Day, T("ComparisonPeriodDay")),
            (ComparisonPeriod.Week, T("ComparisonPeriodWeek")),
            (ComparisonPeriod.Month, T("ComparisonPeriodMonth")),
            (ComparisonPeriod.Year, T("ComparisonPeriodYear"))
        }.Select(o => $"""
            <option value="{o.Item1}"{(o.Item1 == period ? " selected" : "")}>{PortalLayout.Html(o.Item2)}</option>
            """));

        string resultHtml;
        if (products.Count == 0)
        {
            resultHtml = $"""<p class="gac-muted">{T("PanelComparisonNoProductsNote")}</p>""";
        }
        else if (selectedProductId is null)
        {
            resultHtml = $"""<p class="gac-error">{T("ComparisonSelectProductError")}</p>""";
        }
        else
        {
            var result = await comparisonService.CompareAsync(selectedProductId.Value, period, cancellationToken);
            resultHtml = result.IsSuccess ? RenderComparisonResult(result.Value, language) : $"""<p class="gac-error">{PortalLayout.Html(result.Error)}</p>""";
        }

        var html = $$"""
            {{RenderNav("comparacion", language)}}
            <div class="gac-header">
                <h1>{{T("ComparisonTitle")}}</h1>
                <p>{{T("PanelReadOnlyNote")}}</p>
            </div>

            <div class="gac-card">
                <form method="get" action="/panel/comparacion" style="display:flex; gap:10px; flex-wrap:wrap; align-items:flex-end;">
                    <div style="flex:1; min-width:200px;">
                        <label for="gac-producto">{{T("CommonProduct")}}</label>
                        <select id="gac-producto" name="producto">
                            {{productOptionsHtml}}
                        </select>
                    </div>
                    <div style="min-width:200px;">
                        <label for="gac-periodo">{{T("CommonPeriodLabel")}}</label>
                        <select id="gac-periodo" name="periodo">
                            {{periodOptionsHtml}}
                        </select>
                    </div>
                    <button type="submit" class="gac-submit" style="padding:10px 24px; width:auto;">{{T("ComparisonButton")}}</button>
                </form>
            </div>

            <div class="gac-card" style="margin-top:16px;">
                {{resultHtml}}
            </div>
            """;

        var page = PortalLayout.Page($"Thesaurus GAC — {T("ComparisonTitle")}", html, language, wide: true)
            .Replace("</head>", """<meta http-equiv="refresh" content="30" /></head>""");

        return Results.Content(page, "text/html; charset=utf-8");
    }

    private static string RenderComparisonResult(PeriodComparisonDto result, string language)
    {
        string T(string key) => PortalStrings.Get(language, key);

        var percentageHtml = result.PercentageChange is null
            ? string.Empty
            : $$"""
                <p style="margin-top:8px;">
                    {{T("ComparisonVariationLabel")}}
                    <strong>{{result.PercentageChange.Value.ToString("+0.00;-0.00", System.Globalization.CultureInfo.InvariantCulture)}}%</strong>
                </p>
                """;

        return $$"""
            <div style="font-size:1.1rem; font-weight:600; margin-bottom:16px;">{{PortalLayout.Html(result.ProductName)}}</div>

            <div style="display:flex; gap:24px; flex-wrap:wrap; margin-bottom:16px;">
                <div>
                    <div class="gac-stat-label">{{T("ComparisonCurrentPeriodLabel")}}</div>
                    <div class="gac-stat-value">{{result.CurrentValue:0.##}} {{PortalLayout.Html(result.UnitAbbreviation)}}</div>
                    <div class="gac-muted" style="font-size:0.75rem;">{{result.CurrentFrom:dd/MM/yyyy}} – {{result.CurrentTo:dd/MM/yyyy}}</div>
                </div>
                <div>
                    <div class="gac-stat-label">{{T("ComparisonPreviousPeriodLabel")}}</div>
                    <div class="gac-stat-value">{{result.PreviousValue:0.##}} {{PortalLayout.Html(result.UnitAbbreviation)}}</div>
                    <div class="gac-muted" style="font-size:0.75rem;">{{result.PreviousFrom:dd/MM/yyyy}} – {{result.PreviousTo:dd/MM/yyyy}}</div>
                </div>
            </div>

            <hr style="border:none; border-top:1px solid #f3f4f6; margin:16px 0;" />

            <div style="font-size:1.2rem; font-weight:700;{{TrendInlineColor(result.Trend)}}">{{TrendLabel(result.Trend, language)}}</div>
            {{percentageHtml}}
            """;
    }

    /// <summary>
    /// Traduce, solo para mostrar, los 4 valores fijos que
    /// ComparisonService.CalculateVariation (capa de Aplicación) devuelve
    /// siempre en español — mismo criterio que ComparisonTrendConverter en el
    /// escritorio (ver ese archivo en InventarioDespacho.WPF/Converters), acá
    /// reimplementado sin depender de WPF.
    /// </summary>
    private static string TrendLabel(string trend, string language) => trend switch
    {
        "Aumento" => PortalStrings.Get(language, "ComparisonTrendIncrease"),
        "Disminución" => PortalStrings.Get(language, "ComparisonTrendDecrease"),
        "Sin variación" => PortalStrings.Get(language, "ComparisonTrendNoVariation"),
        "Sin historial suficiente para calcular variación" => PortalStrings.Get(language, "ComparisonTrendInsufficientHistory"),
        _ => trend
    };

    /// <summary>Mismo criterio de color que TrendStyle en ComparisonView.xaml: solo Aumento/Disminución tienen color propio, el resto queda en el color de texto normal.</summary>
    private static string TrendInlineColor(string trend) => trend switch
    {
        "Aumento" => " color:#b45309;",
        "Disminución" => " color:#047857;",
        _ => string.Empty
    };

    /// <summary>
    /// "?producto=" (Id) y "?dias=" (entero, período de análisis) — mismo
    /// criterio de query string que Comparación. Si "dias" falta o no es un
    /// entero positivo, se usa 30 (mismo default que
    /// IPredictionService.PredictAsync y PredictionViewModel en escritorio).
    /// </summary>
    private static async Task<IResult> HandleGetPredictionAsync(
        int? producto,
        int? dias,
        IPredictionService predictionService,
        IStockQueryService stockService,
        ISettingsService settingsService,
        CancellationToken cancellationToken)
    {
        var language = (await settingsService.GetPreferencesAsync(cancellationToken)).Language;
        string T(string key) => PortalStrings.Get(language, key);

        var allProducts = await stockService.GetOverviewAsync(null, null, cancellationToken);
        var products = allProducts.Where(p => p.ProductType == ProductType.Consumible).ToList();

        var periodDays = dias is > 0 ? dias.Value : 30;
        var selectedProductId = producto ?? products.FirstOrDefault()?.ProductId;

        var productOptionsHtml = string.Join("\n", products.Select(p => $"""
            <option value="{p.ProductId}"{(p.ProductId == selectedProductId ? " selected" : "")}>{PortalLayout.Html(p.Name)}</option>
            """));

        string resultHtml;
        if (products.Count == 0)
        {
            resultHtml = $"""<p class="gac-muted">{T("PanelPredictionNoProductsNote")}</p>""";
        }
        else if (selectedProductId is null)
        {
            resultHtml = $"""<p class="gac-error">{T("ComparisonSelectProductError")}</p>""";
        }
        else
        {
            var result = await predictionService.PredictAsync(selectedProductId.Value, periodDays, cancellationToken);
            resultHtml = result.IsSuccess ? RenderPredictionResult(result.Value, language) : $"""<p class="gac-error">{PortalLayout.Html(result.Error)}</p>""";
        }

        var html = $$"""
            {{RenderNav("prevision", language)}}
            <div class="gac-header">
                <h1>{{T("PredictionTitle")}}</h1>
                <p>{{T("PanelReadOnlyNote")}}</p>
            </div>

            <div class="gac-card">
                <form method="get" action="/panel/prevision" style="display:flex; gap:10px; flex-wrap:wrap; align-items:flex-end;">
                    <div style="flex:1; min-width:200px;">
                        <label for="gac-producto">{{T("CommonProduct")}}</label>
                        <select id="gac-producto" name="producto">
                            {{productOptionsHtml}}
                        </select>
                    </div>
                    <div style="min-width:140px;">
                        <label for="gac-dias">{{T("PredictionPeriodDaysLabel")}}</label>
                        <input type="number" id="gac-dias" name="dias" min="1" step="1" value="{{periodDays}}" />
                    </div>
                    <button type="submit" class="gac-submit" style="padding:10px 24px; width:auto;">{{T("PredictionCalculateButton")}}</button>
                </form>
            </div>

            <div class="gac-card" style="margin-top:16px;">
                {{resultHtml}}
            </div>
            """;

        var page = PortalLayout.Page($"Thesaurus GAC — {T("PredictionTitle")}", html, language, wide: true)
            .Replace("</head>", """<meta http-equiv="refresh" content="30" /></head>""");

        return Results.Content(page, "text/html; charset=utf-8");
    }

    private static string RenderPredictionResult(PredictionResultDto result, string language)
    {
        string T(string key) => PortalStrings.Get(language, key);

        // El producto existe pero no hay suficiente historial para calcular
        // nada — InsufficientDataMessage viene ya armado en español desde
        // PredictionService (Application), sin traducir: mismo criterio que
        // el escritorio (ver el comentario en PredictionView.xaml sobre esto
        // — es texto generado del lado del servidor, no una clave de UI).
        if (!result.HasSufficientData)
        {
            return $$"""
                <div style="font-weight:600; margin-bottom:8px;">{{PortalLayout.Html(result.ProductName)}}</div>
                <p class="gac-muted">{{T("PredictionAnalyzedOverPrefix")}}{{result.PeriodDays}}{{T("PredictionDaysSuffix")}}</p>
                <p class="gac-error" style="margin-top:8px;">{{PortalLayout.Html(result.InsufficientDataMessage)}}</p>
                """;
        }

        var trendHtml = result.Trend is null
            ? string.Empty
            : $$"""<p style="margin-top:8px;">{{T("PredictionTrendLabel")}}<strong>{{PredictionTrendLabelFor(result.Trend, language)}}</strong></p>""";

        var depletionDateHtml = result.EstimatedDepletionDate is null
            ? string.Empty
            : $"""<p class="gac-muted">{T("PredictionEstimatedDateLabel")}{result.EstimatedDepletionDate.Value:dd/MM/yyyy}</p>""";

        var depletionHtml = result.EstimatedDaysRemaining is null
            ? string.Empty
            : $$"""
                <p style="margin-top:8px;">
                    {{T("PredictionEstimatedDepletionPrefix")}}<strong>{{result.EstimatedDaysRemaining}}</strong>{{T("PredictionDaysPeriodSuffix")}}
                </p>
                {{depletionDateHtml}}
                """;

        return $$"""
            <div style="font-size:1.1rem; font-weight:600; margin-bottom:16px;">{{PortalLayout.Html(result.ProductName)}}</div>
            <p class="gac-muted">{{T("PredictionAnalyzedOverPrefix")}}{{result.PeriodDays}}{{T("PredictionDaysSuffix")}}</p>

            <div style="display:flex; gap:24px; flex-wrap:wrap; margin-top:12px;">
                <div>
                    <div class="gac-stat-label">{{T("PredictionAvailableStockLabel")}}</div>
                    <div class="gac-stat-value">{{result.CurrentStock:0.##}} {{PortalLayout.Html(result.UnitAbbreviation)}}</div>
                </div>
                <div>
                    <div class="gac-stat-label">{{T("PredictionAverageDailyConsumptionLabel")}}</div>
                    <div class="gac-stat-value">{{(result.AverageDailyConsumption ?? 0):0.##}} {{PortalLayout.Html(result.UnitAbbreviation)}}{{T("PredictionPerDaySuffix")}}</div>
                </div>
            </div>

            {{trendHtml}}
            {{depletionHtml}}
            """;
    }

    /// <summary>Traduce "Creciente"/"Decreciente"/"Estable" — los 3 valores fijos que PredictionService.EstimateTrend devuelve siempre en español.</summary>
    private static string PredictionTrendLabelFor(string trend, string language) => trend switch
    {
        "Creciente" => PortalStrings.Get(language, "PredictionTrendGrowing"),
        "Decreciente" => PortalStrings.Get(language, "PredictionTrendDecreasing"),
        "Estable" => PortalStrings.Get(language, "PredictionTrendStable"),
        _ => trend
    };

    private static string StockStatusLabel(StockStatus status, string language) => status switch
    {
        StockStatus.Normal => PortalStrings.Get(language, "StockStatusNormal"),
        StockStatus.Bajo => PortalStrings.Get(language, "StockStatusBajo"),
        StockStatus.Agotado => PortalStrings.Get(language, "StockStatusAgotado"),
        _ => status.ToString()
    };

    private static string StockStatusCssClass(StockStatus status) => status switch
    {
        StockStatus.Normal => "gac-status-aprobada", // Verde — reutiliza el token de color ya definido, no uno nuevo.
        StockStatus.Bajo => "gac-status-pendiente", // Ámbar.
        StockStatus.Agotado => "gac-status-rechazada", // Rojo.
        _ => string.Empty
    };

    private static string RenderStatCards(DashboardSummaryDto summary, string language)
    {
        string T(string key) => PortalStrings.Get(language, key);

        (string Label, string Value)[] cards =
        [
            (T("DashboardTotalProducts"), summary.TotalProducts.ToString()),
            (T("DashboardNormalStock"), summary.NormalStockCount.ToString()),
            (T("DashboardLowStock"), summary.LowStockCount.ToString()),
            (T("DashboardOutOfStock"), summary.OutOfStockCount.ToString()),
            (T("DashboardConsumptionToday"), summary.ConsumptionMovementsToday.ToString()),
            (T("DashboardConsumptionWeek"), summary.ConsumptionMovementsWeek.ToString()),
            (T("DashboardConsumptionMonth"), summary.ConsumptionMovementsMonth.ToString()),
            (T("DashboardSpendMonth"), summary.PurchaseSpendMonth.ToString("C"))
        ];

        var items = cards.Select(c => $$"""
            <div class="gac-stat-card">
                <div class="gac-stat-value">{{PortalLayout.Html(c.Value)}}</div>
                <div class="gac-stat-label">{{PortalLayout.Html(c.Label)}}</div>
            </div>
            """);

        return string.Join("\n", items);
    }

    /// <summary>Barras horizontales — pensadas para pocas filas con etiquetas largas (categorías, nombres de producto).</summary>
    private static string RenderHorizontalBars(IEnumerable<(string Label, double Value)> data, string language)
    {
        var rows = data.ToList();
        if (rows.Count == 0)
        {
            return $"""<p class="gac-muted">{PortalStrings.Get(language, "PanelNoDataNote")}</p>""";
        }

        var max = rows.Max(r => r.Value);
        if (max <= 0)
        {
            max = 1; // Evita división por cero si todos los valores son 0 — todas las barras quedan vacías, que es lo correcto visualmente.
        }

        var items = rows.Select(r =>
        {
            var percent = (int)Math.Round(r.Value / max * 100);
            return $$"""
                <div class="gac-hbar-row">
                    <div class="gac-hbar-label"><span>{{PortalLayout.Html(r.Label)}}</span><span>{{r.Value:0.#}}</span></div>
                    <div class="gac-hbar-track"><div class="gac-hbar-fill" style="width:{{percent}}%;"></div></div>
                </div>
                """;
        });

        return string.Join("\n", items);
    }

    /// <summary>Columnas verticales compactas — pensadas para series largas con etiquetas cortas (días, meses).</summary>
    private static string RenderColumnChart(IEnumerable<(string Label, double Value)> data, string language)
    {
        var points = data.ToList();
        if (points.Count == 0)
        {
            return $"""<p class="gac-muted">{PortalStrings.Get(language, "PanelNoDataNote")}</p>""";
        }

        var max = points.Max(p => p.Value);
        if (max <= 0)
        {
            max = 1;
        }

        var columns = points.Select(p =>
        {
            var percent = Math.Round(p.Value / max * 100, 1);
            return $$"""
                <div class="gac-vbar-col" title="{{PortalLayout.Html(p.Label)}}: {{p.Value:0.#}}">
                    <div class="gac-vbar-fill" style="height:{{percent.ToString(System.Globalization.CultureInfo.InvariantCulture)}}%;"></div>
                    <span class="gac-vbar-tick">{{PortalLayout.Html(p.Label)}}</span>
                </div>
                """;
        });

        return $"""<div class="gac-vbar-chart">{string.Join("\n", columns)}</div>""";
    }
}
