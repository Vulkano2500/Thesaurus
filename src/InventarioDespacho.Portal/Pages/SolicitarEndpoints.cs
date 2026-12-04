using System.Globalization;
using System.Text.Json;
using InventarioDespacho.Application.DTOs;
using InventarioDespacho.Application.Interfaces;
using InventarioDespacho.Portal.Html;
using InventarioDespacho.Portal.Localization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace InventarioDespacho.Portal.Pages;

/// <summary>
/// Reemplaza a Pages/Solicitar.razor (Blazor Server) — ver el comentario en
/// InventarioDespacho.Portal.csproj sobre por qué. Patrón clásico
/// post/redirect/get, salvo que un envío exitoso ya no redirige a un único
/// "/estado/{codigo}" (ver comentario de clase más abajo sobre por qué).
///
/// Selección múltiple con cantidad por ítem (pedido explícito del usuario):
/// SupplyRequest sigue siendo una entidad de UN SOLO ítem por fila (ver su
/// comentario en el Dominio) — cambiar eso es un rediseño de base de datos
/// que tocaría todo el flujo de aprobación ya construido y probado en
/// escritorio. En cambio, este formulario junta varios ítems (cada uno con su
/// propia cantidad) en la pantalla, y al enviar crea UNA SupplyRequest por
/// ítem —ver HandlePostAsync— en la misma tanda. El resultado para quien
/// complete el formulario es el mismo que pedían ("una sola solicitud para
/// todo lo que necesito, con cantidades distintas"), sin tocar el dominio.
///
/// El buscador de productos usaba antes un &lt;datalist&gt; nativo (una sola
/// selección posible). Para selección múltiple hace falta poder reaccionar al
/// click de cada sugerencia (agregarla a una lista) y no encierra eso, así
/// que se reemplaza acá por sugerencias armadas a mano (.gac-suggestions,
/// clase CSS que ya existía —residuo de la versión Blazor original, que tenía
/// exactamente este patrón— y estaba sin usar desde la migración a HTML
/// plano). El catálogo completo de productos activos se manda una sola vez
/// con la página (chico, un despacho) como JSON embebido; todo el filtro por
/// texto tipeado ocurre en el navegador, sin ida y vuelta al servidor.
/// </summary>
public static class SolicitarEndpoints
{
    public static void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/solicitar", HandleGetAsync);
        app.MapPost("/solicitar", HandlePostAsync);
        app.MapGet("/solicitar/estado-lote", HandleGetStatusBatchAsync);
    }

    private static async Task<IResult> HandleGetAsync(
        HttpContext context,
        IProductService productService,
        ISettingsService settingsService,
        IAntiforgery antiforgery,
        CancellationToken cancellationToken)
    {
        var language = (await settingsService.GetPreferencesAsync(cancellationToken)).Language;
        var products = await productService.SearchAsync(null, null, false, cancellationToken);
        var html = RenderForm(context, antiforgery, products, language, error: null, requestedByName: string.Empty);

        return Results.Content(
            PortalLayout.Page($"Thesaurus GAC — {PortalStrings.Get(language, "SolicitarTitle")}", html, language),
            "text/html; charset=utf-8");
    }

    private static async Task<IResult> HandlePostAsync(
        HttpContext context,
        ISupplyRequestService requestService,
        IProductService productService,
        ISettingsService settingsService,
        IAntiforgery antiforgery,
        CancellationToken cancellationToken)
    {
        var language = (await settingsService.GetPreferencesAsync(cancellationToken)).Language;
        string T(string key) => PortalStrings.Get(language, key);

        try
        {
            await antiforgery.ValidateRequestAsync(context);
        }
        catch (AntiforgeryValidationException)
        {
            // Token vencido/ausente (ej. la persona dejó la pestaña abierta muchas
            // horas) — no es un error del sistema, se le pide reintentar con un
            // formulario nuevo en vez de mostrarle un 400 críptico.
            return Results.Redirect("/solicitar");
        }

        var form = await context.Request.ReadFormAsync(cancellationToken);
        var requestedByName = form[nameof(SupplyRequestFormDto.RequestedByName)].ToString().Trim();
        var items = ParseItems(form);

        async Task<IResult> ReshowWithError(string error)
        {
            var products = await productService.SearchAsync(null, null, false, cancellationToken);
            var errorHtml = RenderForm(context, antiforgery, products, language, error, requestedByName);
            return Results.Content(
                PortalLayout.Page($"Thesaurus GAC — {T("SolicitarTitle")}", errorHtml, language), "text/html; charset=utf-8");
        }

        if (string.IsNullOrWhiteSpace(requestedByName))
        {
            return await ReshowWithError(T("SolicitarNameRequiredError"));
        }

        if (items.Count == 0)
        {
            return await ReshowWithError(T("SolicitarNoItemsError"));
        }

        if (items.Any(i => i.Quantity <= 0))
        {
            return await ReshowWithError(T("SolicitarInvalidQuantityError"));
        }

        // Mejor esfuerzo, no todo-o-nada: cada ítem es una llamada independiente
        // a CreateAsync (no hay una transacción compartida entre ellas — ver el
        // comentario de clase), así que si uno falla (ej. un producto se
        // desactivó justo mientras la persona completaba el formulario) los
        // demás igual se crean. La confirmación muestra claramente cuáles se
        // crearon (con su código de seguimiento) y cuáles no (con el motivo) —
        // nunca se pierde en silencio el trabajo ya hecho para el resto.
        var successes = new List<(string Label, decimal Quantity, string TrackingCode)>();
        var failures = new List<(string Label, string? Error)>();

        foreach (var item in items)
        {
            var dto = new SupplyRequestFormDto(requestedByName, item.ProductId, item.Description, item.Quantity);
            var result = await requestService.CreateAsync(dto, cancellationToken);

            if (result.IsSuccess)
            {
                successes.Add((item.Description, item.Quantity, result.Value.TrackingCode));
            }
            else
            {
                failures.Add((item.Description, result.Error));
            }
        }

        var confirmationHtml = RenderConfirmation(successes, failures, language);
        return Results.Content(
            PortalLayout.Page($"Thesaurus GAC — {T("SolicitarConfirmationTitle")}", confirmationHtml, language),
            "text/html; charset=utf-8");
    }

    /// <summary>
    /// Consulta en lote el estado de varios códigos de seguimiento a la vez —
    /// lo llama el JS de la página de confirmación (ver BuildStatusPollScript)
    /// cada pocos segundos, para actualizar el estado de cada ítem EN LA MISMA
    /// página, sin recargarla ni navegar a "/estado/{codigo}" (pedido
    /// explícito del usuario: "no se necesite abrir otra página").
    ///
    /// GET, sin token antiforgery (es de solo lectura, no cambia nada — mismo
    /// criterio que "/estado/{codigo}", que también es público y sin CSRF).
    /// "codes" viaja como query string separado por comas (ej.
    /// ?codes=SOL-0012,SOL-0013) en vez de N parámetros repetidos, simple de
    /// armar desde el JS con un Array.join(',').
    /// </summary>
    private static async Task<IResult> HandleGetStatusBatchAsync(
        string codes, ISupplyRequestService requestService, CancellationToken cancellationToken)
    {
        var trackingCodes = codes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        // Secuencial, no en paralelo: son pocos códigos (una persona típicamente
        // pide entre 1 y 5 ítems por vez) y todos comparten el mismo
        // DbContext con scope por request — lanzarlos en paralelo violaría esa
        // restricción de EF Core (un DbContext no admite operaciones
        // concurrentes sobre la misma instancia).
        var results = new List<object>();
        foreach (var code in trackingCodes)
        {
            var request = await requestService.GetByTrackingCodeAsync(code, cancellationToken);
            if (request is null)
            {
                continue; // Código inválido o ya no existe: se omite, no se corta el lote entero por uno solo.
            }

            results.Add(new
            {
                trackingCode = request.TrackingCode,
                status = request.Status.ToString(),
                reviewedAt = request.ReviewedAt,
                reviewNotes = request.ReviewNotes
            });
        }

        return Results.Json(results);
    }

    /// <summary>
    /// Lee las filas indexadas "items[0].productId"/"items[0].description"/
    /// "items[0].quantity", "items[1]...", etc. que arma el JS de RenderForm
    /// (ver BuildItemPickerScript, syncHiddenInputs) — para cada índice
    /// consecutivo empezando en 0, hasta el primero que no tenga "quantity"
    /// presente (ahí se corta: significa que no hay más filas).
    /// </summary>
    private static List<(int? ProductId, string Description, decimal Quantity)> ParseItems(IFormCollection form)
    {
        var items = new List<(int?, string, decimal)>();

        for (var i = 0; ; i++)
        {
            var quantityRaw = form[$"items[{i}].quantity"].ToString();
            if (string.IsNullOrEmpty(quantityRaw))
            {
                break;
            }

            var productIdRaw = form[$"items[{i}].productId"].ToString();
            var description = form[$"items[{i}].description"].ToString().Trim();

            int? productId = int.TryParse(productIdRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedId) && parsedId > 0
                ? parsedId
                : null;

            // Mismo motivo que en el formulario original de un solo ítem: el
            // <input type="number"> del navegador siempre manda "." como
            // separador decimal sin importar el idioma configurado.
            decimal.TryParse(quantityRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out var quantity);

            items.Add((productId, description, quantity));
        }

        return items;
    }

    private static string RenderForm(
        HttpContext context,
        IAntiforgery antiforgery,
        IReadOnlyList<ProductDto> products,
        string language,
        string? error,
        string requestedByName)
    {
        string T(string key) => PortalStrings.Get(language, key);
        var tokens = antiforgery.GetAndStoreTokens(context);

        var productsJson = JsonSerializer.Serialize(products.Select(p => new
        {
            id = p.Id,
            label = $"{p.Name} ({p.CategoryName})",
            unit = p.UnitAbbreviation
        }));

        var errorHtml = error is null ? string.Empty : $"""<div class="gac-error">{PortalLayout.Html(error)}</div>""";

        return $$"""
            <div class="gac-header">
                <h1>{{T("SolicitarTitle")}}</h1>
                <p>{{T("SolicitarSubtitle")}}</p>
            </div>

            <div class="gac-card">
                <form method="post" action="/solicitar" id="gac-form">
                    <input type="hidden" name="{{tokens.FormFieldName}}" value="{{tokens.RequestToken}}" />

                    <label for="requestedByName">{{T("SolicitarNameLabel")}}</label>
                    <input id="requestedByName" name="{{nameof(SupplyRequestFormDto.RequestedByName)}}" type="text"
                           value="{{PortalLayout.Html(requestedByName)}}" placeholder="{{T("SolicitarNamePlaceholder")}}" required />

                    <label for="gac-product-search">{{T("SolicitarItemsLabel")}}</label>
                    <p class="gac-muted" style="margin:-4px 0 8px;">{{T("SolicitarItemsHint")}}</p>
                    <input type="text" id="gac-product-search" autocomplete="off" placeholder="{{T("SolicitarSearchPlaceholder")}}" />
                    <div id="gac-suggestions" class="gac-suggestions" style="display:none;"></div>

                    <div id="gac-selected-items" style="margin-top:8px;"></div>
                    <p id="gac-selected-empty" class="gac-muted" style="margin-top:8px;">{{T("SolicitarSelectedItemsEmpty")}}</p>

                    <label for="gac-other-text" style="margin-top:20px;">{{T("SolicitarOtherLabel")}}</label>
                    <div class="gac-other-row">
                        <div>
                            <input type="text" id="gac-other-text" placeholder="{{T("SolicitarOtherPlaceholder")}}" />
                        </div>
                        <input type="number" id="gac-other-qty" min="0.01" step="0.01" value="1" />
                        <button type="button" id="gac-other-add" class="gac-secondary-btn">{{T("SolicitarOtherAddButton")}}</button>
                    </div>

                    <div id="gac-hidden-inputs"></div>

                    {{errorHtml}}

                    <button class="gac-submit" type="submit">{{T("SolicitarSubmitButton")}}</button>
                </form>
            </div>

            <script>
                const gacProducts = {{productsJson}};
                const gacRemoveLabel = {{JsonSerializer.Serialize(T("SolicitarRemoveItemLabel"))}};
                {{BuildItemPickerScript()}}
            </script>
            """;
    }

    /// <summary>
    /// Lógica del picker multi-ítem: filtra gacProducts mientras se tipea,
    /// arma un chip removible por ítem elegido (con su cantidad editable en el
    /// momento, no fija), junta también los ítems de texto libre ("otro"), y
    /// mantiene sincronizados los &lt;input type="hidden"&gt; indexados que
    /// ParseItems lee del lado del servidor — en cada alta/baja/cambio de
    /// cantidad, no solo al enviar (evita cualquier condición de carrera con
    /// el evento submit nativo del navegador).
    ///
    /// Sin interpolación de C# acá (string sin "$" — ver RenderForm, que
    /// inserta esto como UN solo valor ya armado): así el JS puede tener toda
    /// la densidad de llaves que necesite sin arriesgar la sintaxis del raw
    /// string interpolado de afuera.
    /// </summary>
    private static string BuildItemPickerScript() => """
        document.addEventListener('DOMContentLoaded', function () {
            var items = [];
            var searchInput = document.getElementById('gac-product-search');
            var suggestionsBox = document.getElementById('gac-suggestions');
            var selectedBox = document.getElementById('gac-selected-items');
            var emptyMsg = document.getElementById('gac-selected-empty');
            var hiddenBox = document.getElementById('gac-hidden-inputs');
            var otherText = document.getElementById('gac-other-text');
            var otherQty = document.getElementById('gac-other-qty');
            var otherAddBtn = document.getElementById('gac-other-add');

            function renderSuggestions(query) {
                suggestionsBox.innerHTML = '';
                if (!query) {
                    suggestionsBox.style.display = 'none';
                    return;
                }

                var q = query.toLowerCase();
                var matches = gacProducts.filter(function (p) {
                    return p.label.toLowerCase().indexOf(q) !== -1;
                }).slice(0, 8);

                if (matches.length === 0) {
                    suggestionsBox.style.display = 'none';
                    return;
                }

                matches.forEach(function (p) {
                    var btn = document.createElement('button');
                    btn.type = 'button';
                    btn.textContent = p.label;
                    btn.addEventListener('click', function () {
                        addItem(p.id, p.label, p.unit, 1);
                        searchInput.value = '';
                        suggestionsBox.style.display = 'none';
                    });
                    suggestionsBox.appendChild(btn);
                });

                suggestionsBox.style.display = 'block';
            }

            function addItem(productId, label, unit, quantity) {
                var existing = productId !== null
                    ? items.find(function (it) { return it.productId === productId; })
                    : null;

                if (existing) {
                    existing.quantity += quantity;
                } else {
                    items.push({ productId: productId, label: label, unit: unit, quantity: quantity });
                }

                renderAll();
            }

            function removeItem(index) {
                items.splice(index, 1);
                renderAll();
            }

            function renderAll() {
                selectedBox.innerHTML = '';
                emptyMsg.style.display = items.length === 0 ? 'block' : 'none';

                items.forEach(function (item, index) {
                    var chip = document.createElement('div');
                    chip.className = 'gac-chip';

                    var label = document.createElement('span');
                    label.textContent = item.label;
                    chip.appendChild(label);

                    var qtyInput = document.createElement('input');
                    qtyInput.type = 'number';
                    qtyInput.min = '0.01';
                    qtyInput.step = '0.01';
                    qtyInput.value = item.quantity;
                    qtyInput.addEventListener('input', function () {
                        item.quantity = parseFloat(qtyInput.value) || 0;
                        syncHiddenInputs();
                    });
                    chip.appendChild(qtyInput);

                    if (item.unit) {
                        var unitSpan = document.createElement('span');
                        unitSpan.className = 'gac-chip-unit';
                        unitSpan.textContent = item.unit;
                        chip.appendChild(unitSpan);
                    }

                    var removeBtn = document.createElement('button');
                    removeBtn.type = 'button';
                    removeBtn.textContent = '\u00d7';
                    removeBtn.setAttribute('aria-label', gacRemoveLabel);
                    removeBtn.addEventListener('click', function () { removeItem(index); });
                    chip.appendChild(removeBtn);

                    selectedBox.appendChild(chip);
                });

                syncHiddenInputs();
            }

            function syncHiddenInputs() {
                hiddenBox.innerHTML = '';
                items.forEach(function (item, index) {
                    hiddenBox.appendChild(makeHidden('items[' + index + '].productId', item.productId === null ? '' : item.productId));
                    hiddenBox.appendChild(makeHidden('items[' + index + '].description', item.label));
                    hiddenBox.appendChild(makeHidden('items[' + index + '].quantity', item.quantity));
                });
            }

            function makeHidden(name, value) {
                var input = document.createElement('input');
                input.type = 'hidden';
                input.name = name;
                input.value = value;
                return input;
            }

            searchInput.addEventListener('input', function () { renderSuggestions(searchInput.value); });
            searchInput.addEventListener('blur', function () {
                // Demora antes de esconder: si no, el click en una sugerencia
                // nunca llega a dispararse (el blur la esconde primero).
                setTimeout(function () { suggestionsBox.style.display = 'none'; }, 150);
            });

            otherAddBtn.addEventListener('click', function () {
                var text = otherText.value.trim();
                var qty = parseFloat(otherQty.value) || 0;
                if (!text || qty <= 0) {
                    return;
                }

                addItem(null, text, null, qty);
                otherText.value = '';
                otherQty.value = '1';
            });

            renderAll();
        });
        """;

    private static string RenderConfirmation(
        List<(string Label, decimal Quantity, string TrackingCode)> successes,
        List<(string Label, string? Error)> failures,
        string language)
    {
        string T(string key) => PortalStrings.Get(language, key);

        // Recién creada, toda solicitud arranca en Pendiente (ver
        // SupplyRequestService.CreateAsync) — se puede mostrar ese estado
        // inicial directo, sin una consulta extra a GetByTrackingCodeAsync
        // apenas terminó de crearse. El script de abajo (BuildStatusPollScript)
        // es el que la va actualizando sola a partir de acá, sin recargar la
        // página ni navegar a "/estado/{codigo}" — pedido explícito del
        // usuario, reemplaza el link "Ver estado" que había antes.
        var successItems = successes.Select(s => $$"""
            <li data-code="{{PortalLayout.Html(s.TrackingCode)}}">
                <strong>{{PortalLayout.Html(s.Label)}}</strong> — {{s.Quantity.ToString("0.############################")}}
                <div style="margin-top:8px;">
                    <span class="gac-status-badge gac-status-pendiente" data-badge>{{T("StatusPendiente")}}</span>
                </div>
                <p class="gac-muted" style="margin:8px 0 0;">{{T("CommonCodeLabel")}} {{PortalLayout.Html(s.TrackingCode)}}</p>
                <p class="gac-muted" data-reviewed-at style="display:none; margin:4px 0 0;"></p>
                <p data-review-notes style="display:none; margin:4px 0 0;"></p>
            </li>
            """);

        var failureItems = failures.Select(f =>
            $"""<li>{PortalLayout.Html(f.Label)}: {PortalLayout.Html(f.Error)}</li>""");

        var failureHtml = failures.Count == 0 ? string.Empty : $$"""
            <div class="gac-error" style="margin-top:16px;">
                <ul style="margin:0; padding-left:20px;">
                    {{string.Join("\n", failureItems)}}
                </ul>
            </div>
            """;

        var trackingCodesJson = JsonSerializer.Serialize(successes.Select(s => s.TrackingCode));
        var statusLabelsJson = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["Pendiente"] = T("StatusPendiente"),
            ["Aprobada"] = T("StatusAprobada"),
            ["Rechazada"] = T("StatusRechazada"),
            ["Entregada"] = T("StatusEntregada")
        });

        return $$"""
            <div class="gac-header">
                <h1>{{T("SolicitarConfirmationTitle")}}</h1>
            </div>
            <div class="gac-card">
                <p>{{T("SolicitarConfirmationIntro")}}</p>
                <ul class="gac-timeline">
                    {{string.Join("\n", successItems)}}
                </ul>
                {{failureHtml}}
                <p class="gac-muted" style="margin-top:16px;">{{T("SolicitarStatusAutoUpdateNote")}}</p>
                <p class="gac-muted" style="margin-top:4px;">{{T("SolicitarConfirmationHint")}}</p>
                <a class="gac-submit" href="/solicitar">{{T("SolicitarNewRequestLink")}}</a>
            </div>

            <script>
                const gacTrackingCodes = {{trackingCodesJson}};
                const gacStatusLabels = {{statusLabelsJson}};
                const gacReviewedAtLabel = {{JsonSerializer.Serialize(T("EstadoReviewedAtLabel"))}};
                const gacCommentLabel = {{JsonSerializer.Serialize(T("EstadoCommentLabel"))}};
                {{BuildStatusPollScript()}}
            </script>
            """;
    }

    /// <summary>
    /// Sondeo del estado de cada ítem, EN LA MISMA página de confirmación —
    /// sin &lt;meta refresh&gt; (recargaría toda la página, perdiendo el punto
    /// de mostrar todo "acá mismo") y sin navegar a "/estado/{codigo}". Se
    /// corta solo (clearInterval) una vez que todos los ítems del lote llegan
    /// a un estado final (cualquiera que no sea Pendiente) — no tiene sentido
    /// seguir consultando después de eso.
    ///
    /// Sin interpolación de C# acá (string sin "$") por el mismo motivo que
    /// BuildItemPickerScript: evita cualquier riesgo de sintaxis por la
    /// densidad de llaves propia del JS.
    /// </summary>
    private static string BuildStatusPollScript() => """
        document.addEventListener('DOMContentLoaded', function () {
            if (gacTrackingCodes.length === 0) {
                return;
            }

            function statusCssClass(status) {
                switch (status) {
                    case 'Pendiente': return 'gac-status-pendiente';
                    case 'Aprobada': return 'gac-status-aprobada';
                    case 'Rechazada': return 'gac-status-rechazada';
                    case 'Entregada': return 'gac-status-entregada';
                    default: return '';
                }
            }

            function applyStatus(data) {
                var item = document.querySelector('[data-code="' + data.trackingCode + '"]');
                if (!item) {
                    return;
                }

                var badge = item.querySelector('[data-badge]');
                badge.className = 'gac-status-badge ' + statusCssClass(data.status);
                badge.textContent = gacStatusLabels[data.status] || data.status;

                if (data.reviewedAt) {
                    var reviewedEl = item.querySelector('[data-reviewed-at]');
                    reviewedEl.textContent = gacReviewedAtLabel + ' ' + new Date(data.reviewedAt).toLocaleString();
                    reviewedEl.style.display = 'block';
                }

                if (data.reviewNotes) {
                    var notesEl = item.querySelector('[data-review-notes]');
                    notesEl.textContent = gacCommentLabel + ' ' + data.reviewNotes;
                    notesEl.style.display = 'block';
                }
            }

            var pollHandle = null;

            function poll() {
                var url = '/solicitar/estado-lote?codes=' + encodeURIComponent(gacTrackingCodes.join(','));
                fetch(url)
                    .then(function (response) { return response.json(); })
                    .then(function (list) {
                        list.forEach(applyStatus);

                        var allDone = list.length === gacTrackingCodes.length && list.every(function (r) {
                            return r.status !== 'Pendiente';
                        });

                        if (allDone && pollHandle !== null) {
                            clearInterval(pollHandle);
                            pollHandle = null;
                        }
                    })
                    .catch(function () {
                        // Sin conexión momentánea: no hace nada, el próximo intervalo lo reintenta solo.
                    });
            }

            pollHandle = setInterval(poll, 6000);
            poll();
        });
        """;
}
