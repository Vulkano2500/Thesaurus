namespace InventarioDespacho.Portal.Localization;

/// <summary>
/// Traducciones del portal web (Solicitar/Estado/Catálogo) — es / pt-BR.
///
/// Por qué esto existe separado de InventarioDespacho.WPF.Localization.Strings:
/// el Portal es un proyecto de capa distinta (solo referencia Application, ver
/// InventarioDespacho.Portal.csproj) y no puede depender de WPF sin invertir
/// esa relación de dependencia — WPF referencia a Portal, nunca al revés. Así
/// que esto es un diccionario propio, más chico (solo lo que el portal
/// necesita, no las ~400 claves de toda la app de escritorio).
///
/// Vínculo "robusto y siempre sincronizado con el idioma de la interfaz"
/// (pedido explícito): cada página del portal resuelve el idioma llamando a
/// ISettingsService.GetPreferencesAsync() EN CADA REQUEST — la misma fuente
/// de verdad que ya usa SettingsViewModel en el escritorio (persistida en
/// AppSetting bajo la clave "UI.Language") — nunca cacheado en memoria al
/// arrancar el servidor. Si alguien cambia el idioma en Configuración y
/// recarga el portal en el celular sin reiniciar la app, ya lo ve traducido.
/// </summary>
public static class PortalStrings
{
    private static readonly Dictionary<string, Dictionary<string, string>> Translations = new()
    {
        ["es"] = new()
        {
            ["CommonCodeLabel"] = "Código",

            // Solicitar
            ["SolicitarTitle"] = "Solicitar un suministro",
            ["SolicitarSubtitle"] = "Despacho — pedido rápido, sin necesidad de cuenta",
            ["SolicitarNameLabel"] = "Tu nombre",
            ["SolicitarNamePlaceholder"] = "Ej: María Pérez",
            ["SolicitarItemsLabel"] = "¿Qué necesitás?",
            ["SolicitarItemsHint"] = "Elegí uno o más productos del catálogo y la cantidad de cada uno.",
            ["SolicitarSearchPlaceholder"] = "Buscar en el catálogo...",
            ["SolicitarAddButton"] = "Agregar",
            ["SolicitarQuantityLabel"] = "Cantidad",
            ["SolicitarRemoveItemLabel"] = "Quitar",
            ["SolicitarOtherLabel"] = "¿No está en el catálogo? Describilo",
            ["SolicitarOtherPlaceholder"] = "Ej: Pilas AA para el control del aire acondicionado",
            ["SolicitarOtherAddButton"] = "Agregar a la lista",
            ["SolicitarSelectedItemsEmpty"] = "Todavía no agregaste nada a la solicitud.",
            ["SolicitarSubmitButton"] = "Enviar solicitud",
            ["SolicitarNoItemsError"] = "Agregá al menos un producto o una descripción antes de enviar.",
            ["SolicitarInvalidQuantityError"] = "Revisá las cantidades — tienen que ser mayores a 0.",
            ["SolicitarNameRequiredError"] = "Ingresá tu nombre.",
            ["SolicitarConfirmationTitle"] = "Solicitud enviada",
            ["SolicitarConfirmationIntro"] = "Se crearon estas solicitudes:",
            ["SolicitarConfirmationHint"] = "Guardá estos códigos, o volvé a esta página para consultar el estado de cada uno.",
            ["SolicitarNewRequestLink"] = "Hacer otra solicitud",
            ["SolicitarStatusAutoUpdateNote"] = "El estado de cada ítem se actualiza solo, acá mismo — no hace falta recargar la página.",

            // Estado
            ["EstadoTitle"] = "Estado de tu solicitud",
            ["EstadoNotFound"] = "No encontramos ninguna solicitud con ese código.",
            ["EstadoNotFoundHintPrefix"] = "Revisá que esté bien escrito, o ",
            ["EstadoNotFoundHintLink"] = "hacé una solicitud nueva",
            ["EstadoQuantityLabel"] = "cantidad",
            ["EstadoReviewedAtLabel"] = "Revisado el:",
            ["EstadoCommentLabel"] = "Comentario:",
            ["EstadoAutoRefreshNote"] = "Esta página se actualiza sola cada pocos segundos — no hace falta que la recargues.",
            ["EstadoRequestedByLabel"] = "Solicitado por:",
            ["EstadoWhatNeededLabel"] = "Qué necesita:",
            ["EstadoRequestedAtLabel"] = "Pedido el:",
            ["StatusPendiente"] = "Pendiente",
            ["StatusAprobada"] = "Aprobada",
            ["StatusRechazada"] = "Rechazada",
            ["StatusEntregada"] = "Entregada",

            // Catálogo
            ["CatalogTitle"] = "Catálogo de activos",
            ["CatalogSearchSubtitle"] = "Consultá un activo por su código",
            ["CatalogCodeLabel"] = "Código del activo",
            ["CatalogSearchButton"] = "Consultar",
            ["CatalogSearchHint"] =
                "Lo más común es llegar acá escaneando el código QR de la etiqueta del activo — esta búsqueda " +
                "manual es para cuando tenés el código pero no la etiqueta a mano.",
            ["CatalogNotFound"] = "No encontramos ningún activo con ese código.",
            ["CatalogNotFoundHint"] = "Revisá que el código esté bien escrito, o que la etiqueta corresponda a este sistema.",
            ["CatalogAssignedToLabel"] = "Asignado a:",
            ["CatalogSinceLabel"] = "Desde:",
            ["CatalogUnassigned"] = "Sin asignar actualmente.",
            ["CatalogNotesLabel"] = "Notas:",
            ["CatalogPhotosTitle"] = "Fotos de estado",
            ["CatalogHistoryTitle"] = "Historial de asignación",
            ["CatalogCurrentSuffix"] = "(actual)",
            ["AssetStatusDisponible"] = "Disponible",
            ["AssetStatusEnUso"] = "En uso",
            ["AssetStatusDanado"] = "Dañado",
            ["AssetStatusEnReparacion"] = "En reparación",
            ["AssetStatusPerdido"] = "Perdido",
            ["AssetStatusDescartado"] = "Descartado",

            // Compartidos entre páginas (fallback 404, etc.)
            ["NotFoundPageTitle"] = "Página no encontrada",
            ["NotFoundPageMessagePrefix"] = "Esa página no existe. Volvé a ",
            ["NotFoundPageMessageLink"] = "solicitar un suministro",

            // Panel remoto de solo lectura (nueva sección: espeja pantallas de
            // escritorio para consulta desde otro dispositivo, sin poder
            // modificar nada). Reutiliza el mismo texto que ya usa
            // DashboardView.xaml en el escritorio (mismas claves, prefijo
            // "Dashboard" en vez de "Panel", por consistencia con ese archivo
            // — ver Strings.cs de WPF), para no duplicar redacción.
            ["PanelReadOnlyNote"] = "Panel de solo lectura — no se puede modificar nada desde acá. Se actualiza solo cada 30 segundos.",
            ["PanelDashboardTitle"] = "Dashboard",

            ["PanelNavDashboard"] = "Dashboard",
            ["PanelNavInventory"] = "Inventario",
            ["PanelInventoryTitle"] = "Inventario",
            ["PanelInventorySearchPlaceholder"] = "Buscar por nombre o código...",
            ["PanelInventoryCategoryAllOption"] = "(Todas las categorías)",
            ["ProductsColumnCode"] = "Código",
            ["CommonName"] = "Nombre",
            ["ProductsColumnCategory"] = "Categoría",
            ["InventoryColumnStock"] = "Stock actual",
            ["ProductsColumnPresentation"] = "Presentación",
            ["InventoryColumnMinimum"] = "Mínimo",
            ["InventoryColumnStatus"] = "Estado",
            ["CommonSearch"] = "Buscar",
            ["PanelInventoryEmptyResults"] = "No se encontraron productos con ese filtro.",
            ["StockStatusNormal"] = "Normal",
            ["StockStatusBajo"] = "Bajo",
            ["StockStatusAgotado"] = "Agotado",

            ["PanelNavComparison"] = "Comparación",
            ["ComparisonTitle"] = "Comparación de consumo",
            ["CommonProduct"] = "Producto",
            ["CommonPeriodLabel"] = "Período",
            ["ComparisonButton"] = "Comparar",
            ["ComparisonSelectProductError"] = "Debe seleccionar un producto.",
            ["ComparisonCurrentPeriodLabel"] = "Período actual",
            ["ComparisonPreviousPeriodLabel"] = "Período anterior",
            ["ComparisonVariationLabel"] = "Variación: ",
            ["ComparisonPeriodDay"] = "Día vs. día anterior",
            ["ComparisonPeriodWeek"] = "Semana vs. semana anterior",
            ["ComparisonPeriodMonth"] = "Mes vs. mes anterior",
            ["ComparisonPeriodYear"] = "Año vs. año anterior",
            ["ComparisonTrendIncrease"] = "Aumento",
            ["ComparisonTrendDecrease"] = "Disminución",
            ["ComparisonTrendNoVariation"] = "Sin variación",
            ["ComparisonTrendInsufficientHistory"] = "Sin historial suficiente para calcular variación",
            ["PanelComparisonNoProductsNote"] = "No hay productos consumibles para comparar.",

            ["PanelNavPrediction"] = "Previsión",
            ["PredictionTitle"] = "Predicción de agotamiento",
            ["PredictionPeriodDaysLabel"] = "Período de análisis (días)",
            ["PredictionCalculateButton"] = "Calcular",
            ["PredictionInvalidPeriodError"] = "El período de análisis debe ser un número entero de días, mayor que cero.",
            ["PredictionAnalyzedOverPrefix"] = "Analizado sobre los últimos ",
            ["PredictionDaysSuffix"] = " días",
            ["PredictionAvailableStockLabel"] = "Stock disponible",
            ["PredictionAverageDailyConsumptionLabel"] = "Consumo promedio diario",
            ["PredictionPerDaySuffix"] = "/día",
            ["PredictionTrendLabel"] = "Tendencia: ",
            ["PredictionEstimatedDepletionPrefix"] = "Se estima agotamiento en ",
            ["PredictionDaysPeriodSuffix"] = " días.",
            ["PredictionEstimatedDateLabel"] = "Fecha estimada: ",
            ["PredictionTrendGrowing"] = "Creciente",
            ["PredictionTrendDecreasing"] = "Decreciente",
            ["PredictionTrendStable"] = "Estable",
            ["PanelPredictionNoProductsNote"] = "No hay productos consumibles para predecir.",
            ["DashboardTotalProducts"] = "Productos totales",
            ["DashboardNormalStock"] = "Stock normal",
            ["DashboardLowStock"] = "Bajo stock mínimo",
            ["DashboardOutOfStock"] = "Agotados",
            ["DashboardConsumptionToday"] = "Consumo del día (movimientos)",
            ["DashboardConsumptionWeek"] = "Consumo de la semana (movimientos)",
            ["DashboardConsumptionMonth"] = "Consumo del mes (movimientos)",
            ["DashboardSpendMonth"] = "Gasto del mes",
            ["DashboardChartByCategory"] = "Consumo por categoría (últimos 30 días)",
            ["DashboardChartDaily"] = "Consumo diario (últimos 30 días)",
            ["DashboardChartTopProducts"] = "Productos más consumidos (últimos 30 días)",
            ["DashboardChartMonthly"] = "Evolución mensual (últimos 6 meses)",
            ["PanelNoDataNote"] = "Todavía no hay movimientos suficientes para mostrar este gráfico.",
        },
        ["pt-BR"] = new()
        {
            ["CommonCodeLabel"] = "Código",

            // Solicitar
            ["SolicitarTitle"] = "Solicitar um suprimento",
            ["SolicitarSubtitle"] = "Escritório — pedido rápido, sem necessidade de conta",
            ["SolicitarNameLabel"] = "Seu nome",
            ["SolicitarNamePlaceholder"] = "Ex: Maria Pérez",
            ["SolicitarItemsLabel"] = "Do que você precisa?",
            ["SolicitarItemsHint"] = "Escolha um ou mais produtos do catálogo e a quantidade de cada um.",
            ["SolicitarSearchPlaceholder"] = "Pesquisar no catálogo...",
            ["SolicitarAddButton"] = "Adicionar",
            ["SolicitarQuantityLabel"] = "Quantidade",
            ["SolicitarRemoveItemLabel"] = "Remover",
            ["SolicitarOtherLabel"] = "Não está no catálogo? Descreva",
            ["SolicitarOtherPlaceholder"] = "Ex: Pilhas AA para o controle do ar-condicionado",
            ["SolicitarOtherAddButton"] = "Adicionar à lista",
            ["SolicitarSelectedItemsEmpty"] = "Você ainda não adicionou nada à solicitação.",
            ["SolicitarSubmitButton"] = "Enviar solicitação",
            ["SolicitarNoItemsError"] = "Adicione pelo menos um produto ou uma descrição antes de enviar.",
            ["SolicitarInvalidQuantityError"] = "Revise as quantidades — precisam ser maiores que 0.",
            ["SolicitarNameRequiredError"] = "Digite seu nome.",
            ["SolicitarConfirmationTitle"] = "Solicitação enviada",
            ["SolicitarConfirmationIntro"] = "Estas solicitações foram criadas:",
            ["SolicitarConfirmationHint"] = "Guarde estes códigos, ou volte a esta página para consultar o status de cada um.",
            ["SolicitarNewRequestLink"] = "Fazer outra solicitação",
            ["SolicitarStatusAutoUpdateNote"] = "O status de cada item se atualiza sozinho, aqui mesmo — não precisa recarregar a página.",

            // Estado
            ["EstadoTitle"] = "Status da sua solicitação",
            ["EstadoNotFound"] = "Não encontramos nenhuma solicitação com esse código.",
            ["EstadoNotFoundHintPrefix"] = "Verifique se está escrito corretamente, ou ",
            ["EstadoNotFoundHintLink"] = "faça uma nova solicitação",
            ["EstadoQuantityLabel"] = "quantidade",
            ["EstadoReviewedAtLabel"] = "Revisado em:",
            ["EstadoCommentLabel"] = "Comentário:",
            ["EstadoAutoRefreshNote"] = "Esta página se atualiza sozinha a cada poucos segundos — não precisa recarregá-la.",
            ["EstadoRequestedByLabel"] = "Solicitado por:",
            ["EstadoWhatNeededLabel"] = "O que precisa:",
            ["EstadoRequestedAtLabel"] = "Pedido em:",
            ["StatusPendiente"] = "Pendente",
            ["StatusAprobada"] = "Aprovada",
            ["StatusRechazada"] = "Rejeitada",
            ["StatusEntregada"] = "Entregue",

            // Catálogo
            ["CatalogTitle"] = "Catálogo de ativos",
            ["CatalogSearchSubtitle"] = "Consulte um ativo pelo seu código",
            ["CatalogCodeLabel"] = "Código do ativo",
            ["CatalogSearchButton"] = "Consultar",
            ["CatalogSearchHint"] =
                "O mais comum é chegar aqui escaneando o código QR da etiqueta do ativo — esta busca manual é " +
                "para quando você tem o código mas não a etiqueta em mãos.",
            ["CatalogNotFound"] = "Não encontramos nenhum ativo com esse código.",
            ["CatalogNotFoundHint"] = "Verifique se o código está escrito corretamente, ou se a etiqueta corresponde a este sistema.",
            ["CatalogAssignedToLabel"] = "Atribuído a:",
            ["CatalogSinceLabel"] = "Desde:",
            ["CatalogUnassigned"] = "Não atribuído atualmente.",
            ["CatalogNotesLabel"] = "Notas:",
            ["CatalogPhotosTitle"] = "Fotos de estado",
            ["CatalogHistoryTitle"] = "Histórico de atribuição",
            ["CatalogCurrentSuffix"] = "(atual)",
            ["AssetStatusDisponible"] = "Disponível",
            ["AssetStatusEnUso"] = "Em uso",
            ["AssetStatusDanado"] = "Danificado",
            ["AssetStatusEnReparacion"] = "Em reparo",
            ["AssetStatusPerdido"] = "Perdido",
            ["AssetStatusDescartado"] = "Descartado",

            // Compartidos entre páginas (fallback 404, etc.)
            ["NotFoundPageTitle"] = "Página não encontrada",
            ["NotFoundPageMessagePrefix"] = "Essa página não existe. Volte a ",
            ["NotFoundPageMessageLink"] = "solicitar um suprimento",

            ["PanelReadOnlyNote"] = "Painel somente leitura — não é possível alterar nada por aqui. Se atualiza sozinho a cada 30 segundos.",
            ["PanelDashboardTitle"] = "Dashboard",

            ["PanelNavDashboard"] = "Dashboard",
            ["PanelNavInventory"] = "Inventário",
            ["PanelInventoryTitle"] = "Inventário",
            ["PanelInventorySearchPlaceholder"] = "Pesquisar por nome ou código...",
            ["PanelInventoryCategoryAllOption"] = "(Todas as categorias)",
            ["ProductsColumnCode"] = "Código",
            ["CommonName"] = "Nome",
            ["ProductsColumnCategory"] = "Categoria",
            ["InventoryColumnStock"] = "Estoque atual",
            ["ProductsColumnPresentation"] = "Apresentação",
            ["InventoryColumnMinimum"] = "Mínimo",
            ["InventoryColumnStatus"] = "Status",
            ["CommonSearch"] = "Buscar",
            ["PanelInventoryEmptyResults"] = "Nenhum produto encontrado com esse filtro.",
            ["StockStatusNormal"] = "Normal",
            ["StockStatusBajo"] = "Baixo",
            ["StockStatusAgotado"] = "Esgotado",

            ["PanelNavComparison"] = "Comparação",
            ["ComparisonTitle"] = "Comparação de consumo",
            ["CommonProduct"] = "Produto",
            ["CommonPeriodLabel"] = "Período",
            ["ComparisonButton"] = "Comparar",
            ["ComparisonSelectProductError"] = "Deve selecionar um produto.",
            ["ComparisonCurrentPeriodLabel"] = "Período atual",
            ["ComparisonPreviousPeriodLabel"] = "Período anterior",
            ["ComparisonVariationLabel"] = "Variação: ",
            ["ComparisonPeriodDay"] = "Dia vs. dia anterior",
            ["ComparisonPeriodWeek"] = "Semana vs. semana anterior",
            ["ComparisonPeriodMonth"] = "Mês vs. mês anterior",
            ["ComparisonPeriodYear"] = "Ano vs. ano anterior",
            ["ComparisonTrendIncrease"] = "Aumento",
            ["ComparisonTrendDecrease"] = "Diminuição",
            ["ComparisonTrendNoVariation"] = "Sem variação",
            ["ComparisonTrendInsufficientHistory"] = "Histórico insuficiente para calcular a variação",
            ["PanelComparisonNoProductsNote"] = "Não há produtos consumíveis para comparar.",

            ["PanelNavPrediction"] = "Previsão",
            ["PredictionTitle"] = "Previsão de esgotamento",
            ["PredictionPeriodDaysLabel"] = "Período de análise (dias)",
            ["PredictionCalculateButton"] = "Calcular",
            ["PredictionInvalidPeriodError"] = "O período de análise deve ser um número inteiro de dias, maior que zero.",
            ["PredictionAnalyzedOverPrefix"] = "Analisado nos últimos ",
            ["PredictionDaysSuffix"] = " dias",
            ["PredictionAvailableStockLabel"] = "Estoque disponível",
            ["PredictionAverageDailyConsumptionLabel"] = "Consumo médio diário",
            ["PredictionPerDaySuffix"] = "/dia",
            ["PredictionTrendLabel"] = "Tendência: ",
            ["PredictionEstimatedDepletionPrefix"] = "Estima-se esgotamento em ",
            ["PredictionDaysPeriodSuffix"] = " dias.",
            ["PredictionEstimatedDateLabel"] = "Data estimada: ",
            ["PredictionTrendGrowing"] = "Crescente",
            ["PredictionTrendDecreasing"] = "Decrescente",
            ["PredictionTrendStable"] = "Estável",
            ["PanelPredictionNoProductsNote"] = "Não há produtos consumíveis para prever.",
            ["DashboardTotalProducts"] = "Produtos totais",
            ["DashboardNormalStock"] = "Estoque normal",
            ["DashboardLowStock"] = "Abaixo do estoque mínimo",
            ["DashboardOutOfStock"] = "Esgotados",
            ["DashboardConsumptionToday"] = "Consumo do dia (movimentações)",
            ["DashboardConsumptionWeek"] = "Consumo da semana (movimentações)",
            ["DashboardConsumptionMonth"] = "Consumo do mês (movimentações)",
            ["DashboardSpendMonth"] = "Gasto do mês",
            ["DashboardChartByCategory"] = "Consumo por categoria (últimos 30 dias)",
            ["DashboardChartDaily"] = "Consumo diário (últimos 30 dias)",
            ["DashboardChartTopProducts"] = "Produtos mais consumidos (últimos 30 dias)",
            ["DashboardChartMonthly"] = "Evolução mensal (últimos 6 meses)",
            ["PanelNoDataNote"] = "Ainda não há movimentações suficientes para mostrar este gráfico.",
        },
    };

    /// <summary>
    /// Idioma por defecto cuando todavía no se guardó ninguna preferencia (ej.
    /// primera vez que se abre la app) — coincide con el default de
    /// ISettingsService.GetPreferencesAsync (que devuelve "es" en ese caso).
    /// </summary>
    public const string DefaultLanguage = "es";

    public static string Get(string language, string key)
    {
        if (Translations.TryGetValue(language, out var dict) && dict.TryGetValue(key, out var value))
        {
            return value;
        }

        // Idioma desconocido o clave faltante en ese idioma: cae al español
        // (nunca deja un hueco en blanco en la página), y si ni siquiera ahí
        // existe la clave, devuelve la clave misma — visible y fácil de
        // detectar en desarrollo, mejor que una NullReferenceException.
        return Translations[DefaultLanguage].GetValueOrDefault(key, key);
    }
}
