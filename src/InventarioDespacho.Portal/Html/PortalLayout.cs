using System.Net;

namespace InventarioDespacho.Portal.Html;

/// <summary>
/// Layout HTML compartido por todas las páginas del portal — reemplaza a
/// App.razor + el shell &lt;div class="gac-shell"&gt; que antes repetía cada
/// página .razor. Sin Blazor de por medio (ver el comentario en
/// InventarioDespacho.Portal.csproj sobre por qué), esto es simplemente un
/// método que arma el documento HTML completo alrededor del contenido de cada
/// página.
/// </summary>
public static class PortalLayout
{
    /// <summary>
    /// Envuelve <paramref name="bodyHtml"/> (ya el HTML final, generado por la
    /// página que llama) en el documento completo: head, CSS embebido, body.
    /// </summary>
    /// <param name="language">
    /// "es" o "pt-BR" — el mismo valor que devuelve ISettingsService, leído en
    /// cada página al momento de armar el HTML (ver PortalStrings). Solo se
    /// usa para el atributo lang del documento (accesibilidad/corrección
    /// idiomática del navegador); la traducción del contenido en sí la hace
    /// cada página llamando a PortalStrings.Get con este mismo valor.
    /// </param>
    /// <param name="wide">
    /// True para páginas que necesitan más ancho que el formulario angosto de
    /// Solicitações (ej. Catálogo, con galería de fotos) — ver .gac-shell-wide.
    /// </param>
    public static string Page(string title, string bodyHtml, string language = "es", bool wide = false) => $$"""
        <!DOCTYPE html>
        <html lang="{{language}}">
        <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1.0" />
            <title>{{Html(title)}}</title>
            <link rel="icon" type="image/png" href="data:image/png;base64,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" />
            <style>
                :root {
                    color-scheme: light;
                    --gac-primary: #1d4ed8;
                    --gac-primary-dark: #1e3a8a;
                    --gac-bg: #f3f4f6;
                    --gac-text: #1f2937;
                    --gac-danger: #b91c1c;
                    --gac-success: #047857;
                }

                * { box-sizing: border-box; }

                body {
                    margin: 0;
                    font-family: system-ui, -apple-system, "Segoe UI", Roboto, sans-serif;
                    background: var(--gac-bg);
                    color: var(--gac-text);
                }

                .gac-shell {
                    max-width: 480px;
                    margin: 0 auto;
                    padding: 24px 16px 48px;
                    min-height: 100vh;
                }

                /* Catálogo (ficha de un activo, con galería de fotos) necesita
                   más ancho que los formularios de Solicitações — se aplica
                   agregando esta clase junto a gac-shell, no reemplazándola,
                   para no afectar a ninguna otra página. */
                .gac-shell-wide { max-width: 720px; }

                .gac-header { text-align: center; margin-bottom: 24px; }
                .gac-header h1 { font-size: 1.35rem; margin: 0 0 4px; }
                .gac-header p { margin: 0; color: #6b7280; font-size: 0.9rem; }

                .gac-card {
                    background: white;
                    border-radius: 12px;
                    padding: 20px;
                    box-shadow: 0 1px 3px rgba(0, 0, 0, 0.08);
                }

                label { display: block; font-weight: 600; margin: 16px 0 6px; font-size: 0.9rem; }
                label:first-child { margin-top: 0; }

                input[type="text"], input[type="number"], textarea {
                    width: 100%;
                    padding: 10px 12px;
                    border: 1px solid #d1d5db;
                    border-radius: 8px;
                    font-size: 1rem;
                    font-family: inherit;
                }

                textarea { resize: vertical; min-height: 70px; }

                .gac-suggestions {
                    border: 1px solid #d1d5db;
                    border-top: none;
                    border-radius: 0 0 8px 8px;
                    max-height: 180px;
                    overflow-y: auto;
                }

                .gac-suggestions button {
                    display: block;
                    width: 100%;
                    text-align: left;
                    padding: 8px 12px;
                    background: white;
                    border: none;
                    border-bottom: 1px solid #f3f4f6;
                    cursor: pointer;
                    font-size: 0.9rem;
                }

                .gac-suggestions button:hover { background: #eff6ff; }

                .gac-chip {
                    display: inline-flex;
                    align-items: center;
                    gap: 8px;
                    background: #eff6ff;
                    color: var(--gac-primary-dark);
                    border-radius: 999px;
                    padding: 6px 12px;
                    font-size: 0.85rem;
                    margin-top: 6px;
                }

                .gac-chip button { background: none; border: none; color: inherit; cursor: pointer; font-weight: bold; }

                /* Input de cantidad DENTRO de un chip (Fase de selección
                   múltiple en Solicitar) — chico, para no romper la forma de
                   píldora del chip que lo contiene. */
                .gac-chip input[type="number"] {
                    width: 52px;
                    padding: 2px 4px;
                    border: 1px solid #bfdbfe;
                    border-radius: 4px;
                    font-size: 0.85rem;
                }

                .gac-chip-unit { opacity: 0.75; font-size: 0.8rem; }

                .gac-other-row { display: flex; gap: 8px; align-items: center; }
                .gac-other-row > div:first-child { flex: 1; }
                .gac-other-row input[type="number"] { width: 80px; }

                .gac-secondary-btn {
                    padding: 10px 16px;
                    border: 1px solid var(--gac-primary);
                    background: white;
                    color: var(--gac-primary);
                    border-radius: 8px;
                    cursor: pointer;
                    font-size: 0.9rem;
                    white-space: nowrap;
                }

                /*
                    Panel remoto de solo lectura — gráficos hechos solo con CSS
                    (sin librería de gráficos ni JS): coherente con el resto
                    del portal, que no depende de nada externo para funcionar
                    en la red local sin internet.
                */
                .gac-stat-grid {
                    display: grid;
                    grid-template-columns: repeat(auto-fill, minmax(140px, 1fr));
                    gap: 10px;
                    margin-top: 8px;
                }

                .gac-stat-card {
                    background: var(--gac-bg);
                    border-radius: 10px;
                    padding: 12px;
                }

                .gac-stat-value { font-size: 1.5rem; font-weight: 700; }
                .gac-stat-label { font-size: 0.8rem; color: #6b7280; margin-top: 2px; }

                /* Barras horizontales (pocas filas, etiquetas largas — ej.
                   consumo por categoría, productos más consumidos). */
                .gac-hbar-row { margin: 10px 0; }
                .gac-hbar-label { display: flex; justify-content: space-between; font-size: 0.85rem; margin-bottom: 3px; }
                .gac-hbar-track { background: #e5e7eb; border-radius: 999px; height: 10px; overflow: hidden; }
                .gac-hbar-fill { background: var(--gac-primary); height: 100%; border-radius: 999px; }

                /* Columnas verticales compactas (muchos puntos, etiquetas
                   cortas — ej. consumo diario de 30 días, evolución mensual). */
                .gac-vbar-chart {
                    display: flex;
                    align-items: flex-end;
                    gap: 3px;
                    height: 120px;
                    margin-top: 12px;
                    overflow-x: auto;
                    padding-bottom: 4px;
                }

                .gac-vbar-col { display: flex; flex-direction: column; align-items: center; min-width: 18px; flex: 1 0 auto; }
                .gac-vbar-fill { background: var(--gac-primary); width: 100%; border-radius: 3px 3px 0 0; min-height: 2px; }
                .gac-vbar-tick { font-size: 0.65rem; color: #9ca3af; margin-top: 4px; white-space: nowrap; transform: rotate(-45deg); transform-origin: top right; }

                /* Barra de navegación entre pantallas del panel remoto — hace
                   falta desde que hay más de una (antes solo estaba
                   Dashboard). ".is-active" marca en qué pantalla se está
                   parado, igual de espíritu al sidebar del escritorio. */
                .gac-panel-nav { display: flex; gap: 6px; flex-wrap: wrap; margin-bottom: 16px; }
                .gac-panel-nav a {
                    padding: 8px 14px;
                    border-radius: 8px;
                    text-decoration: none;
                    color: var(--gac-text);
                    background: white;
                    border: 1px solid #e5e7eb;
                    font-size: 0.85rem;
                }
                .gac-panel-nav a.is-active { background: var(--gac-primary); color: white; border-color: var(--gac-primary); }

                select {
                    width: 100%;
                    padding: 10px 12px;
                    border: 1px solid #d1d5db;
                    border-radius: 8px;
                    font-size: 0.95rem;
                    background: white;
                    color: var(--gac-text);
                }

                .gac-table { width: 100%; border-collapse: collapse; font-size: 0.9rem; }
                .gac-table th {
                    text-align: left;
                    padding: 8px 10px;
                    font-size: 0.75rem;
                    text-transform: uppercase;
                    color: #6b7280;
                    border-bottom: 2px solid #e5e7eb;
                    white-space: nowrap;
                }
                .gac-table td { padding: 8px 10px; border-bottom: 1px solid #f3f4f6; white-space: nowrap; }
                .gac-table tr:last-child td { border-bottom: none; }

                button.gac-submit, a.gac-submit {
                    display: block;
                    width: 100%;
                    margin-top: 20px;
                    padding: 12px;
                    border: none;
                    border-radius: 8px;
                    background: var(--gac-primary);
                    color: white;
                    font-size: 1rem;
                    font-weight: 600;
                    cursor: pointer;
                    text-align: center;
                    text-decoration: none;
                }

                button.gac-submit:disabled { opacity: 0.6; cursor: default; }

                .gac-error {
                    color: var(--gac-danger);
                    background: #fef2f2;
                    border: 1px solid #fecaca;
                    border-radius: 8px;
                    padding: 10px 12px;
                    margin-top: 16px;
                    font-size: 0.9rem;
                }

                .gac-success { text-align: center; }

                .gac-tracking-code {
                    font-size: 1.8rem;
                    font-weight: 700;
                    letter-spacing: 0.05em;
                    color: var(--gac-primary-dark);
                    margin: 12px 0;
                }

                .gac-status-badge { display: inline-block; padding: 6px 16px; border-radius: 999px; font-weight: 600; font-size: 0.95rem; }
                .gac-status-pendiente { background: #fef9c3; color: #854d0e; }
                .gac-status-aprobada { background: #dcfce7; color: var(--gac-success); }
                .gac-status-rechazada { background: #fee2e2; color: var(--gac-danger); }
                .gac-status-entregada { background: #e0e7ff; color: #3730a3; }

                /* Estados de AssetStatus (Catálogo) — enum distinto al de
                   SupplyRequestStatus de arriba, con su propio mapeo de color. */
                .gac-status-disponible { background: #dcfce7; color: var(--gac-success); }
                .gac-status-enuso { background: #e0e7ff; color: #3730a3; }
                .gac-status-danado { background: #fee2e2; color: var(--gac-danger); }
                .gac-status-enreparacion { background: #fef9c3; color: #854d0e; }
                .gac-status-perdido { background: #fee2e2; color: var(--gac-danger); }
                .gac-status-descartado { background: #f3f4f6; color: #6b7280; }

                .gac-photo-grid {
                    display: grid;
                    grid-template-columns: repeat(auto-fill, minmax(140px, 1fr));
                    gap: 10px;
                    margin-top: 8px;
                }

                .gac-photo-grid a { display: block; }

                .gac-photo-grid img {
                    width: 100%;
                    aspect-ratio: 1;
                    object-fit: cover;
                    border-radius: 8px;
                    border: 1px solid #e5e7eb;
                }

                .gac-photo-caption { font-size: 0.75rem; color: #6b7280; margin-top: 4px; }

                .gac-timeline { list-style: none; padding: 0; margin: 8px 0 0; }

                .gac-timeline li {
                    padding: 10px 0;
                    border-bottom: 1px solid #f3f4f6;
                    font-size: 0.9rem;
                }

                .gac-timeline li:last-child { border-bottom: none; }

                .gac-section-title { font-size: 1rem; font-weight: 600; margin: 24px 0 8px; }
                .gac-section-title:first-child { margin-top: 0; }

                .gac-muted { color: #6b7280; font-size: 0.85rem; }
                a.gac-link { color: var(--gac-primary); }
            </style>
        </head>
        <body>
            <div class="gac-shell{{(wide ? " gac-shell-wide" : "")}}">
                {{bodyHtml}}
            </div>
        </body>
        </html>
        """;

    /// <summary>
    /// Escapa texto para insertarlo seguro dentro de HTML (nombres, descripciones,
    /// comentarios escritos por el usuario) — reemplaza a la codificación
    /// automática que hacía Blazor con @variable. Usar SIEMPRE para cualquier
    /// valor que no sea un literal fijo escrito acá mismo.
    /// </summary>
    public static string Html(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
