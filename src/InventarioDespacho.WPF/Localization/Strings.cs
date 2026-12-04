using System.ComponentModel;

namespace InventarioDespacho.WPF.Localization;

/// <summary>
/// Textos traducibles de la interfaz. Alcance de esta fase (a propósito
/// acotado): el menú de navegación principal (MainWindow) y la ventana de
/// Configuración. El resto de las pantallas queda en español fijo por ahora —
/// se migra incrementalmente más adelante, para no tener que traducir 20
/// pantallas de una sola vez.
///
/// Diccionario simple en código en vez de archivos .resx: para el puñado de
/// textos que cubre esta fase, es más simple de mantener a mano y de revisar
/// en un diff, sin necesitar generar ensamblados satélite ni tooling extra.
///
/// Instance es un singleton (no un servicio inyectado por DI) porque los
/// bindings de XAML necesitan un objeto accesible de forma estática
/// (x:Static) — es la única excepción a la inyección de dependencias normal
/// del resto de la app, limitada a exponerle texto traducido a la UI.
/// </summary>
public class Strings : INotifyPropertyChanged
{
    public static Strings Instance { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    private static readonly Dictionary<string, Dictionary<string, string>> Translations = new()
    {
        ["es"] = new()
        {
            ["AppTitle"] = "Thesaurus GAC",
            ["NavDashboard"] = "Dashboard",
            ["NavComparison"] = "Comparación",
            ["NavPrediction"] = "Predicción",
            ["NavCalendar"] = "Calendario",
            ["NavReports"] = "Reportes",
            ["NavInventory"] = "Inventario",
            ["NavConsumption"] = "Registrar consumo",
            ["NavPersons"] = "Personas",
            ["NavPersonConsumption"] = "Consumo por persona",
            ["NavSuppliers"] = "Proveedores",
            ["NavPurchases"] = "Compras",
            ["NavProducts"] = "Productos",
            ["NavCategories"] = "Categorías",
            ["NavBackup"] = "Backups",
            ["NavSupplyRequests"] = "Solicitudes",
            ["NavAssetUnits"] = "Activos",
            ["NavAssetCatalog"] = "Catálogo",
            ["NavRemotePanel"] = "Panel remoto",
            ["NavSettings"] = "Configuración",

            ["SettingsTitle"] = "Configuración",
            ["SettingsLanguageLabel"] = "Idioma",
            ["SettingsLanguageDescription"] = "Elegí el idioma de la interfaz.",
            ["SettingsAppearanceLabel"] = "Apariencia",
            ["SettingsThemeLabel"] = "Tema",
            ["SettingsThemeLightOption"] = "Claro",
            ["SettingsThemeDarkOption"] = "Oscuro",
            ["SettingsSaveButton"] = "Guardar cambios",
            ["SettingsNoPendingChanges"] = "No hay cambios sin guardar.",
            ["SettingsPendingChanges"] = "Hay cambios sin guardar.",
            ["SettingsSavedMessage"] = "Preferencias guardadas.",
            ["SettingsLanguageRestartNotice"] =
                "El menú y esta pantalla ya cambiaron de idioma. El resto de las pantallas todavía está en español " +
                "(se traducen en una fase posterior) y va a terminar de reflejar el cambio recién al reiniciar la aplicación.",

            // Textos compartidos entre varias pantallas (botones/labels que se
            // repiten) — evita duplicar la misma traducción en cada pantalla.
            ["CommonRefresh"] = "Actualizar",
            ["CommonSave"] = "Guardar",
            ["CommonCancel"] = "Cancelar",
            ["CommonEdit"] = "Editar",
            ["CommonDeactivate"] = "Desactivar",
            ["CommonSearch"] = "Buscar",
            ["CommonName"] = "Nombre",
            ["CommonDescriptionColumn"] = "Descripción",
            ["CommonDescriptionOptionalLabel"] = "Descripción (opcional)",

            ["DashboardRefreshButton"] = "Actualizar",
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

            ["CategoriesAddButton"] = "Nueva categoría",
            ["CategoriesColumnParent"] = "Categoría padre",
            ["CategoryDialogParentLabel"] = "Categoría padre (opcional)",
            ["CategoryDialogTitleNew"] = "Nueva categoría",
            ["CategoryDialogTitleEdit"] = "Editar categoría",

            ["ProductsSearchTooltip"] = "Buscar por nombre, código o marca (sección 21)",
            ["ProductsIncludeInactive"] = "Incluir inactivos",
            ["ProductsAddButton"] = "Nuevo producto",
            ["ProductsToggleActiveButton"] = "Activar / desactivar",
            ["ProductsDeletePermanentlyButton"] = "Eliminar definitivamente",
            ["ProductsColumnCode"] = "Código",
            ["ProductsColumnCategory"] = "Categoría",
            ["ProductsColumnUnit"] = "Unidad",
            ["ProductsColumnType"] = "Tipo",
            ["ProductsColumnMin"] = "Mín.",
            ["ProductsColumnRecommended"] = "Recom.",
            ["ProductsColumnMax"] = "Máx.",
            ["ProductsColumnPrice"] = "Precio",
            ["ProductsColumnActive"] = "Activo",
            ["ProductDialogTitleNew"] = "Nuevo producto",
            ["ProductDialogTitleEdit"] = "Editar producto",
            ["ProductDialogSkuLabel"] = "Código / SKU",
            ["ProductDialogSkuHint"] = "Si el producto no trae un código propio (de fábrica/proveedor), dejá esto vacío: se genera uno automático.",
            ["ProductDialogCategoryLabel"] = "Categoría",
            ["ProductDialogUnitLabel"] = "Unidad de medida",
            ["ProductDialogTypeLabel"] = "Tipo de producto",
            ["ProductDialogConsumibleOption"] = "Consumible",
            ["ProductDialogReutilizableOption"] = "Reutilizable",
            ["ProductDialogTrackUnitsCheckbox"] = "Controlar unidades físicas individuales (ej. cada escoba por separado)",
            ["ProductDialogMinStockLabel"] = "Stock mínimo",
            ["ProductDialogRecommendedStockLabel"] = "Stock recomendado",
            ["ProductDialogMaxStockLabel"] = "Stock máximo",
            ["ProductDialogPriceLabel"] = "Precio actual",
            ["ProductDialogBrandLabel"] = "Marca (opcional)",
            ["ProductDialogModelLabel"] = "Modelo (opcional)",
            ["ProductDialogLocationLabel"] = "Ubicación física (opcional)",
            ["ProductDialogHasExpirationCheckbox"] = "Tiene fecha de vencimiento",
            ["ProductDialogInitialStockLabelConsumable"] = "Stock inicial (opcional, si ya tenés existencias)",
            ["ProductDialogInitialStockLabelUnits"] = "Cantidad de unidades a crear (se genera el código de cada una automáticamente)",
            ["ProductDialogInitialStockHintConsumable"] = "Se registra como un movimiento de Entrada al crear el producto.",
            ["ProductDialogInitialStockHintUnits"] = "Vas a poder editarlas (asignar, agregar fotos) en la pantalla \"Activos\".",
            ["ProductDialogInvalidInitialStockError"] = "El stock inicial debe ser un número válido, mayor o igual a cero.",
            ["ProductDialogInvalidInitialUnitsError"] = "La cantidad de unidades debe ser un número entero mayor o igual a cero.",
            ["ProductDialogInitialStockWarningTitle"] = "Producto creado, pero…",
            ["ProductDialogInitialStockWarningTemplate"] = "El producto se creó correctamente, pero no se pudo registrar el stock inicial: {0}\n\nPodés cargarlo manualmente después (Inventario > Nuevo movimiento, o Activos > Crear unidad).",
            ["ProductDialogInitialStockReason"] = "Stock inicial",
            ["ProductDialogInvalidStockPriceError"] = "Los campos de stock y precio deben ser números válidos.",
            ["ProductDialogSelectCategoryAndUnitError"] = "Debe seleccionar categoría y unidad de medida.",
            ["ProductDialogPresentationSizeLabel"] = "Presentación — tamaño (opcional)",
            ["ProductDialogPresentationUnitLabel"] = "Presentación — unidad",
            ["ProductDialogPresentationHint"] = "Ej: el café viene en paquetes de 250 g, el limpiador de pisos en botellas de 1 L. Es solo informativo — el stock se sigue contando en la unidad de medida de arriba.",
            ["ProductDialogInvalidPresentationSizeError"] = "El tamaño de la presentación debe ser un número mayor que cero.",
            ["ProductDialogPresentationSizeWithoutUnitError"] = "Si indicás el tamaño de la presentación, también elegí su unidad.",
            ["ProductsColumnPresentation"] = "Presentación",

            ["CommonQuantity"] = "Cantidad",
            ["CommonDate"] = "Fecha",
            ["CommonReasonOptionalLabel"] = "Motivo (opcional)",
            ["CommonObservationsOptionalLabel"] = "Observaciones (opcional)",
            ["CommonPersonLabel"] = "Persona",
            ["CommonPersonResponsibleOptionalLabel"] = "Persona responsable (opcional)",
            ["CommonRemove"] = "Quitar",
            ["CommonProduct"] = "Producto",

            ["InventoryTitle"] = "Inventario actual",
            ["InventoryColumnStock"] = "Stock actual",
            ["InventoryColumnMinimum"] = "Mínimo",
            ["InventoryColumnStatus"] = "Estado",
            ["InventoryNewMovementButton"] = "Nuevo movimiento",

            ["MovementDialogTitle"] = "Nuevo movimiento",
            ["MovementDialogTypeLabel"] = "Tipo de movimiento",
            ["MovementDialogCurrentStockPrefix"] = "Stock actual: ",
            ["MovementDialogRegisterButton"] = "Registrar",
            ["MovementDialogSelectProductAndTypeError"] = "Debe seleccionar un producto y un tipo de movimiento.",
            ["MovementDialogInvalidQuantityError"] = "La cantidad debe ser un número válido.",
            ["MovementTypeEntrada"] = "Entrada",
            ["MovementTypePerdida"] = "Pérdida",
            ["MovementTypeAjustePositivo"] = "Ajuste positivo",
            ["MovementTypeAjusteNegativo"] = "Ajuste negativo",
            ["MovementTypeDevolucion"] = "Devolución",
            ["MovementTypeDescarte"] = "Descarte",

            ["ConsumptionAddPersonButton"] = "+ Nueva",
            ["ConsumptionAddLineButton"] = "+ Agregar producto",
            ["ConsumptionAvailablePrefix"] = "Disponible: ",
            ["ConsumptionSelectPersonError"] = "Debe seleccionar una persona.",
            ["ConsumptionLineWithoutProductError"] = "Hay una fila con cantidad pero sin producto seleccionado.",
            ["ConsumptionInvalidQuantityErrorTemplate"] = "La cantidad de \"{0}\" no es un número válido.",
            ["ConsumptionAddAtLeastOneLineError"] = "Agregue al menos un producto con cantidad.",
            ["ConsumptionSuccessMessageTemplate"] = "Consumo registrado para {0}: {1} producto(s).",

            ["PersonsAddButton"] = "Nueva persona",
            ["PersonsToggleActiveButton"] = "Activar / desactivar",
            ["PersonsColumnLastName"] = "Apellido",
            ["PersonsColumnActiveFeminine"] = "Activa",
            ["PersonsAssignedAssetsTitle"] = "Equipos asignados",
            ["PersonsNoAssetsMessage"] = "Sin equipos asignados actualmente.",
            ["PersonsAssetsHintMessage"] = "Para asignar o devolver un equipo, andá a la pantalla \"Activos\".",
            ["PersonDialogTitleNew"] = "Nueva persona",
            ["PersonDialogTitleEdit"] = "Editar persona",

            ["PersonConsumptionTodayButton"] = "Hoy",
            ["PersonConsumptionThisWeekButton"] = "Esta semana",
            ["PersonConsumptionThisMonthButton"] = "Este mes",
            ["PersonConsumptionThisYearButton"] = "Este año",
            ["PersonConsumptionTotalMovementsLabel"] = "Total movimientos: ",
            ["PersonConsumptionDateRangeSeparator"] = "a",
            ["PersonConsumptionByProductTitle"] = "Consumo por producto (agrupado por categoría)",
            ["PersonConsumptionComparisonTitle"] = "Comparativa entre personas (movimientos de consumo en el período)",
            ["PersonConsumptionColumnTotalQuantity"] = "Cantidad total",
            ["PersonConsumptionColumnMovements"] = "Movimientos",

            ["CommonToggleActive"] = "Activar / desactivar",
            ["CommonSupplierLabel"] = "Proveedor",

            ["SuppliersAddButton"] = "Nuevo proveedor",
            ["SuppliersColumnCompany"] = "Empresa",
            ["SuppliersColumnPhone"] = "Teléfono",
            ["SupplierDialogCompanyLabel"] = "Empresa (opcional)",
            ["SupplierDialogPhoneLabel"] = "Teléfono (opcional)",
            ["SupplierDialogAddressLabel"] = "Dirección (opcional)",
            ["SupplierDialogTitleNew"] = "Nuevo proveedor",
            ["SupplierDialogTitleEdit"] = "Editar proveedor",

            ["PurchasesAddSupplierButton"] = "+ Nuevo",
            ["PurchasesInvoiceNumberLabel"] = "N.º de factura/pedido (opcional)",
            ["PurchasesUnitPriceLabel"] = "Precio unitario",
            ["PurchasesRegisterButton"] = "Registrar compra",
            ["PurchasesHistoryTitle"] = "Historial reciente",
            ["PurchasesColumnInvoice"] = "Factura/pedido",
            ["PurchasesSelectSupplierError"] = "Debe seleccionar un proveedor.",
            ["PurchasesIncompleteLineError"] = "Hay una fila incompleta sin producto seleccionado.",
            ["PurchasesInvalidUnitPriceErrorTemplate"] = "El precio unitario de \"{0}\" no es un número válido.",
            ["PurchasesAddAtLeastOneLineError"] = "Agregue al menos un producto con cantidad y precio.",
            ["PurchasesSuccessMessageTemplate"] = "Compra registrada: {0} producto(s), total {1:C}.",

            ["CommonPeriodLabel"] = "Período",

            ["ComparisonTitle"] = "Comparación de consumo",
            ["ComparisonButton"] = "Comparar",
            ["ComparisonSelectProductError"] = "Debe seleccionar un producto.",
            ["ComparisonCurrentPeriodLabel"] = "Período actual",
            ["ComparisonPreviousPeriodLabel"] = "Período anterior",
            ["ComparisonVariationLabel"] = "Variación: ",
            ["ComparisonPeriodDay"] = "Día vs. día anterior",
            ["ComparisonPeriodWeek"] = "Semana vs. semana anterior",
            ["ComparisonPeriodMonth"] = "Mes vs. mes anterior",
            ["ComparisonPeriodYear"] = "Año vs. año anterior",

            // Traducción de los valores fijos que devuelve ComparisonService
            // (ver el comentario de ComparisonTrendConverter): la lógica de
            // negocio ahí sigue devolviendo estos 4 strings en español tal
            // cual, esto solo los traduce para mostrarlos en pantalla.
            ["ComparisonTrendIncrease"] = "Aumento",
            ["ComparisonTrendDecrease"] = "Disminución",
            ["ComparisonTrendNoVariation"] = "Sin variación",
            ["ComparisonTrendInsufficientHistory"] = "Sin historial suficiente para calcular variación",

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

            ["CalendarTitle"] = "Calendario de consumo",
            ["CalendarWeekdayMon"] = "Lun",
            ["CalendarWeekdayTue"] = "Mar",
            ["CalendarWeekdayWed"] = "Mié",
            ["CalendarWeekdayThu"] = "Jue",
            ["CalendarWeekdayFri"] = "Vie",
            ["CalendarWeekdaySat"] = "Sáb",
            ["CalendarWeekdaySun"] = "Dom",
            ["CalendarMovementsSuffix"] = " mov.",
            ["CalendarDepletionWarning"] = "⚠ Agotamiento estimado",
            ["CalendarExpiringToday"] = "⏰ Vence hoy",
            ["CalendarMovementsCountSuffix"] = " movimientos de consumo",
            ["CalendarEstimatedDepletionTitle"] = "Agotamiento estimado",
            ["CalendarExpiringTitle"] = "Vencen este día",
            ["CalendarByCategoryTitle"] = "Por categoría",
            ["CalendarByProductTitle"] = "Por producto",

            ["ReportsTypeLabel"] = "Tipo de reporte",
            ["ReportsFromDateLabel"] = "Fecha inicial",
            ["ReportsToDateLabel"] = "Fecha final",
            ["ReportsGenerateButton"] = "Generar",
            ["ReportsCategoryHistoryOnlyLabel"] = "Categoría (solo Historial)",
            ["ReportsProductHistoryOnlyLabel"] = "Producto (solo Historial)",
            ["ReportsPersonHistoryOnlyLabel"] = "Persona (solo Historial)",
            ["ReportsMaxDaysLabel"] = "Días máx. (solo Próx. a agotarse)",
            ["ReportsTotalSpendLabel"] = "Gasto total del período: ",
            ["ReportsDateRangeError"] = "La fecha inicial no puede ser posterior a la fecha final.",
            ["ReportsInvalidThresholdError"] = "El umbral de días debe ser un número entero mayor que cero.",
            ["ReportOptionHistory"] = "Historial de movimientos",
            ["ReportOptionByCategory"] = "Consumo por categoría",
            ["ReportOptionByProduct"] = "Consumo por producto",
            ["ReportOptionTopProducts"] = "Productos más consumidos",
            ["ReportOptionEvolution"] = "Evolución del consumo",
            ["ReportOptionIncreases"] = "Productos con mayor aumento",
            ["ReportOptionDecreases"] = "Productos con mayor disminución",
            ["ReportOptionNearDepletion"] = "Productos próximos a agotarse",
            ["ReportOptionPurchases"] = "Compras",
            ["ReportOptionSpend"] = "Gastos por categoría",

            ["BackupAutoTitle"] = "Backup automático",
            ["BackupEnabledLabel"] = "Habilitado",
            ["BackupFrequencyLabel"] = "Frecuencia (días):",
            ["BackupSaveSettingsButton"] = "Guardar configuración",
            ["BackupLastBackupLabel"] = "Último backup: ",
            ["BackupIncludesPhotosNote"] = "Cada backup incluye la base de datos completa y las fotos de estado de los activos.",
            ["BackupNeverLabel"] = "(nunca)",
            ["BackupManualButton"] = "Backup manual",
            ["BackupRestoreButton"] = "Restaurar",
            ["BackupColumnFile"] = "Archivo",
            ["BackupColumnSize"] = "Tamaño",
            ["BackupCreateErrorTitle"] = "No se pudo crear el backup",
            ["BackupCreatedMessageTemplate"] = "Backup creado correctamente: {0}",
            ["BackupRestoreConfirmTemplate"] = "Esta acción reemplazará TODOS los datos actuales por el contenido de '{0}' (creado el {1}). ¿Desea continuar?",
            ["BackupRestoreTitle"] = "Restaurar backup",
            ["BackupRestoreSecondConfirm"] = "Se guardará automáticamente un backup del estado actual antes de restaurar, pero la restauración solo se completa al reiniciar la aplicación. ¿Confirma que desea restaurar este backup?",
            ["BackupRestoreConfirmTitle"] = "Confirmar restauración",
            ["BackupRestorePrepareErrorTitle"] = "No se pudo preparar la restauración",
            ["BackupRestoreReadyMessage"] = "El backup quedó preparado correctamente. Cierre y vuelva a abrir la aplicación para completar la restauración.",
            ["BackupRestartRequiredTitle"] = "Reinicio requerido",
            ["BackupRestorePendingStatus"] = "Restauración pendiente: reinicie la aplicación para completarla.",
            ["BackupSettingsErrorTitle"] = "No se pudo guardar la configuración",
            ["BackupSettingsSavedStatus"] = "Configuración de backup automático guardada.",

            ["SupplyRequestsShareLabel"] = "Compartí esta dirección con quien necesite pedir un suministro:",
            ["SupplyRequestsCopyButton"] = "Copiar",
            ["SupplyRequestsNetworkHint"] = "Solo funciona mientras esta aplicación está abierta, y solo para dispositivos conectados a la misma red WiFi/LAN. Si Windows pregunta por el Firewall la primera vez, hay que permitir el acceso en redes privadas.",
            ["SupplyRequestsPendingTitle"] = "Pendientes de revisión",
            ["SupplyRequestsColumnCode"] = "Código",
            ["SupplyRequestsColumnRequester"] = "Solicitante",
            ["SupplyRequestsColumnWhatNeeded"] = "Qué necesita",
            ["SupplyRequestsColumnLinkedProduct"] = "Producto vinculado",
            ["SupplyRequestsColumnRequested"] = "Pedido",
            ["SupplyRequestsReviewNotesLabel"] = "Comentario (opcional, se guarda al aprobar o rechazar):",
            ["SupplyRequestsApproveButton"] = "Aprobar",
            ["SupplyRequestsRejectButton"] = "Rechazar",
            ["SupplyRequestsHistoryTitle"] = "Historial reciente",
            ["SupplyRequestsColumnReviewed"] = "Revisado",
            ["SupplyRequestsApproveErrorTitle"] = "No se pudo aprobar la solicitud",
            ["SupplyRequestsApprovedStatus"] = "Solicitud aprobada.",
            ["SupplyRequestsRejectErrorTitle"] = "No se pudo rechazar la solicitud",
            ["SupplyRequestsRejectedStatus"] = "Solicitud rechazada.",
            ["SupplyRequestsCopiedStatus"] = "Dirección copiada al portapapeles.",
            ["SupplyRequestsCopyFailedStatus"] = "No se pudo copiar; probá de nuevo.",

            ["AssetUnitsProductLabel"] = "Producto:",
            ["AssetUnitsProductHint"] = "(solo productos Reutilizables con seguimiento por unidad activado)",
            ["AssetUnitsColumnPrint"] = "Imprimir",
            ["AssetUnitsColumnCode"] = "Código",
            ["AssetUnitsColumnAssignedTo"] = "Asignado a",
            ["AssetUnitsColumnPhotos"] = "Fotos",
            ["AssetUnitsNewUnitTitle"] = "Nueva unidad",
            ["AssetUnitsNewCodeTooltip"] = "Dejar vacío para generar el código automáticamente (AST-000123)",
            ["AssetUnitsCreateButton"] = "Crear unidad",
            ["AssetUnitsGenerateLabelsButton"] = "Generar etiqueta(s)",
            ["AssetUnitsDetailTitle"] = "Detalle de la unidad",
            ["AssetUnitsAssignmentTitle"] = "Asignación",
            ["AssetUnitsAssignButton"] = "Asignar",
            ["AssetUnitsReturnButton"] = "Devolver",
            ["AssetUnitsDeleteButton"] = "Eliminar unidad",
            ["AssetUnitsHistoryTitle"] = "Historial de asignación",
            ["AssetUnitsCurrentlyLabel"] = "actualmente",
            ["AssetUnitsPhotosTitle"] = "Fotos de estado",
            ["AssetUnitsAddPhotoButton"] = "Agregar foto",
            ["AssetUnitsRemovePhotoButton"] = "Eliminar",
            ["AssetUnitsCreateErrorTitle"] = "No se pudo crear la unidad",
            ["AssetUnitsCreatedStatusTemplate"] = "Unidad {0} creada.",
            ["AssetUnitsAssignErrorTitle"] = "No se pudo asignar la unidad",
            ["AssetUnitsAssignedStatus"] = "Unidad asignada.",
            ["AssetUnitsReturnErrorTitle"] = "No se pudo devolver la unidad",
            ["AssetUnitsReturnedStatus"] = "Unidad devuelta y marcada como disponible.",
            ["AssetUnitsPhotoAttachErrorTitle"] = "No se pudo adjuntar la foto",
            ["AssetUnitsPhotoAttachedStatus"] = "Foto adjuntada.",
            ["AssetUnitsRemovePhotoConfirmMessage"] = "¿Eliminar esta foto? Esta acción no se puede deshacer.",
            ["AssetUnitsRemovePhotoConfirmTitle"] = "Eliminar foto",
            ["AssetUnitsRemovePhotoErrorTitle"] = "No se pudo eliminar la foto",
            ["AssetUnitsPhotoRemovedStatus"] = "Foto eliminada.",
            ["AssetUnitsDeleteConfirmTemplate"] = "¿Eliminar la unidad \"{0}\" por completo? Se borran también sus fotos e historial de asignación. Esta acción no se puede deshacer.",
            ["AssetUnitsDeleteConfirmTitle"] = "Eliminar unidad",
            ["AssetUnitsDeleteErrorTitle"] = "No se pudo eliminar la unidad",
            ["AssetUnitsDeletedStatus"] = "Unidad eliminada.",
            ["AssetUnitsNothingToPrintMessage"] = "Seleccioná al menos una unidad para generar su etiqueta.",
            ["AssetUnitsNothingToPrintTitle"] = "Nada para imprimir",
            ["SupplyRequestsNoNetworkMessage"] = "No se detectó ninguna red local activa — conectá la PC a la red del despacho (WiFi o cable) para poder compartir el portal.",
            ["AssetUnitsSelectPhotoDialogTitle"] = "Seleccionar foto de estado",
            ["AssetUnitsImageFilterLabel"] = "Imágenes",

            ["AssetCatalogDescription"] =
                "Portal de consulta de activos: al escanear el código QR de la etiqueta de un activo, se abre " +
                "automáticamente su ficha completa (qué es, a quién está asignado, desde cuándo, y sus fotos de estado).",
            ["AssetCatalogShareLabel"] = "URL del catálogo para compartir",
            ["AssetCatalogHowToLabel"] =
                "Las etiquetas con código QR se generan e imprimen desde la pantalla de Activos. Esta URL de acá " +
                "arriba es la página de bienvenida del catálogo (con un buscador manual por código) — normalmente " +
                "no hace falta escribirla a mano, se llega escaneando el QR de cada activo.",

            ["RemotePanelDescription"] =
                "Panel de solo lectura: alguien puede abrir esta URL desde otro dispositivo (celular, otra PC) para " +
                "consultar el estado del negocio (Dashboard por ahora) sin poder modificar nada — se actualiza solo.",
            ["RemotePanelShareLabel"] = "URL del panel para compartir",
            ["RemotePanelHowToLabel"] =
                "El panel remoto muestra Dashboard, Inventario, Comparación de consumo y Predicción de agotamiento. " +
                "Se pueden agregar más pantallas de solo lectura más adelante, sin cambiar esta URL.",

            // Nombres de unidad de medida/presentación tal como están sembrados
            // en la base (ver la migración InitialCreate) — acá son identidad
            // (español = español), la traducción real está en el bloque pt-BR
            // de abajo. Ver Strings.GetUnitName.
            ["UnitName_Unidad"] = "Unidad",
            ["UnitName_Kilogramo"] = "Kilogramo",
            ["UnitName_Gramo"] = "Gramo",
            ["UnitName_Litro"] = "Litro",
            ["UnitName_Mililitro"] = "Mililitro",
            ["UnitName_Caja"] = "Caja",
            ["UnitName_Paquete"] = "Paquete",
            ["UnitName_Resma"] = "Resma",
            ["UnitName_Hoja"] = "Hoja",
            ["UnitName_Metro"] = "Metro",
        },
        ["pt-BR"] = new()
        {
            ["AppTitle"] = "Thesaurus GAC",
            ["NavDashboard"] = "Painel",
            ["NavComparison"] = "Comparação",
            ["NavPrediction"] = "Previsão",
            ["NavCalendar"] = "Calendário",
            ["NavReports"] = "Relatórios",
            ["NavInventory"] = "Inventário",
            ["NavConsumption"] = "Registrar consumo",
            ["NavPersons"] = "Pessoas",
            ["NavPersonConsumption"] = "Consumo por pessoa",
            ["NavSuppliers"] = "Fornecedores",
            ["NavPurchases"] = "Compras",
            ["NavProducts"] = "Produtos",
            ["NavCategories"] = "Categorias",
            ["NavBackup"] = "Backups",
            ["NavSupplyRequests"] = "Solicitações",
            ["NavAssetUnits"] = "Ativos",
            ["NavAssetCatalog"] = "Catálogo",
            ["NavRemotePanel"] = "Painel remoto",
            ["NavSettings"] = "Configurações",

            ["SettingsTitle"] = "Configurações",
            ["SettingsLanguageLabel"] = "Idioma",
            ["SettingsLanguageDescription"] = "Escolha o idioma da interface.",
            ["SettingsAppearanceLabel"] = "Aparência",
            ["SettingsThemeLabel"] = "Tema",
            ["SettingsThemeLightOption"] = "Claro",
            ["SettingsThemeDarkOption"] = "Escuro",
            ["SettingsSaveButton"] = "Salvar alterações",
            ["SettingsNoPendingChanges"] = "Não há alterações pendentes.",
            ["SettingsPendingChanges"] = "Há alterações pendentes.",
            ["SettingsSavedMessage"] = "Preferências salvas.",
            ["SettingsLanguageRestartNotice"] =
                "O menu e esta tela já mudaram de idioma. As demais telas ainda estão em espanhol " +
                "(serão traduzidas em uma fase posterior) e só vão refletir totalmente a mudança ao reiniciar o aplicativo.",

            ["CommonRefresh"] = "Atualizar",
            ["CommonSave"] = "Salvar",
            ["CommonCancel"] = "Cancelar",
            ["CommonEdit"] = "Editar",
            ["CommonDeactivate"] = "Desativar",
            ["CommonSearch"] = "Buscar",
            ["CommonName"] = "Nome",
            ["CommonDescriptionColumn"] = "Descrição",
            ["CommonDescriptionOptionalLabel"] = "Descrição (opcional)",

            ["DashboardRefreshButton"] = "Atualizar",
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

            ["CategoriesAddButton"] = "Nova categoria",
            ["CategoriesColumnParent"] = "Categoria pai",
            ["CategoryDialogParentLabel"] = "Categoria pai (opcional)",
            ["CategoryDialogTitleNew"] = "Nova categoria",
            ["CategoryDialogTitleEdit"] = "Editar categoria",

            ["ProductsSearchTooltip"] = "Buscar por nome, código ou marca (seção 21)",
            ["ProductsIncludeInactive"] = "Incluir inativos",
            ["ProductsAddButton"] = "Novo produto",
            ["ProductsToggleActiveButton"] = "Ativar / desativar",
            ["ProductsDeletePermanentlyButton"] = "Excluir definitivamente",
            ["ProductsColumnCode"] = "Código",
            ["ProductsColumnCategory"] = "Categoria",
            ["ProductsColumnUnit"] = "Unidade",
            ["ProductsColumnType"] = "Tipo",
            ["ProductsColumnMin"] = "Mín.",
            ["ProductsColumnRecommended"] = "Recom.",
            ["ProductsColumnMax"] = "Máx.",
            ["ProductsColumnPrice"] = "Preço",
            ["ProductsColumnActive"] = "Ativo",
            ["ProductDialogTitleNew"] = "Novo produto",
            ["ProductDialogTitleEdit"] = "Editar produto",
            ["ProductDialogSkuLabel"] = "Código / SKU",
            ["ProductDialogSkuHint"] = "Se o produto não tem um código próprio (de fábrica/fornecedor), deixe em branco: um será gerado automaticamente.",
            ["ProductDialogCategoryLabel"] = "Categoria",
            ["ProductDialogUnitLabel"] = "Unidade de medida",
            ["ProductDialogTypeLabel"] = "Tipo de produto",
            ["ProductDialogConsumibleOption"] = "Consumível",
            ["ProductDialogReutilizableOption"] = "Reutilizável",
            ["ProductDialogTrackUnitsCheckbox"] = "Controlar unidades físicas individuais (ex.: cada vassoura separadamente)",
            ["ProductDialogMinStockLabel"] = "Estoque mínimo",
            ["ProductDialogRecommendedStockLabel"] = "Estoque recomendado",
            ["ProductDialogMaxStockLabel"] = "Estoque máximo",
            ["ProductDialogPriceLabel"] = "Preço atual",
            ["ProductDialogBrandLabel"] = "Marca (opcional)",
            ["ProductDialogModelLabel"] = "Modelo (opcional)",
            ["ProductDialogLocationLabel"] = "Localização física (opcional)",
            ["ProductDialogHasExpirationCheckbox"] = "Tem data de validade",
            ["ProductDialogInitialStockLabelConsumable"] = "Estoque inicial (opcional, se já houver)",
            ["ProductDialogInitialStockLabelUnits"] = "Quantidade de unidades a criar (o código de cada uma é gerado automaticamente)",
            ["ProductDialogInitialStockHintConsumable"] = "É registrado como um movimento de Entrada ao criar o produto.",
            ["ProductDialogInitialStockHintUnits"] = "Você vai poder editá-las (atribuir, adicionar fotos) na tela \"Ativos\".",
            ["ProductDialogInvalidInitialStockError"] = "O estoque inicial deve ser um número válido, maior ou igual a zero.",
            ["ProductDialogInvalidInitialUnitsError"] = "A quantidade de unidades deve ser um número inteiro maior ou igual a zero.",
            ["ProductDialogInitialStockWarningTitle"] = "Produto criado, mas…",
            ["ProductDialogInitialStockWarningTemplate"] = "O produto foi criado com sucesso, mas não foi possível registrar o estoque inicial: {0}\n\nVocê pode cadastrá-lo manualmente depois (Estoque > Novo movimento, ou Ativos > Criar unidade).",
            ["ProductDialogInitialStockReason"] = "Estoque inicial",
            ["ProductDialogInvalidStockPriceError"] = "Os campos de estoque e preço devem ser números válidos.",
            ["ProductDialogSelectCategoryAndUnitError"] = "Deve selecionar categoria e unidade de medida.",
            ["ProductDialogPresentationSizeLabel"] = "Apresentação — tamanho (opcional)",
            ["ProductDialogPresentationUnitLabel"] = "Apresentação — unidade",
            ["ProductDialogPresentationHint"] = "Ex: o café vem em pacotes de 250 g, o limpador de pisos em frascos de 1 L. É apenas informativo — o estoque continua sendo contado na unidade de medida acima.",
            ["ProductDialogInvalidPresentationSizeError"] = "O tamanho da apresentação deve ser um número maior que zero.",
            ["ProductDialogPresentationSizeWithoutUnitError"] = "Se você indicar o tamanho da apresentação, também escolha sua unidade.",
            ["ProductsColumnPresentation"] = "Apresentação",

            ["CommonQuantity"] = "Quantidade",
            ["CommonDate"] = "Data",
            ["CommonReasonOptionalLabel"] = "Motivo (opcional)",
            ["CommonObservationsOptionalLabel"] = "Observações (opcional)",
            ["CommonPersonLabel"] = "Pessoa",
            ["CommonPersonResponsibleOptionalLabel"] = "Pessoa responsável (opcional)",
            ["CommonRemove"] = "Remover",
            ["CommonProduct"] = "Produto",

            ["InventoryTitle"] = "Estoque atual",
            ["InventoryColumnStock"] = "Estoque atual",
            ["InventoryColumnMinimum"] = "Mínimo",
            ["InventoryColumnStatus"] = "Status",
            ["InventoryNewMovementButton"] = "Novo movimento",

            ["MovementDialogTitle"] = "Novo movimento",
            ["MovementDialogTypeLabel"] = "Tipo de movimento",
            ["MovementDialogCurrentStockPrefix"] = "Estoque atual: ",
            ["MovementDialogRegisterButton"] = "Registrar",
            ["MovementDialogSelectProductAndTypeError"] = "Deve selecionar um produto e um tipo de movimento.",
            ["MovementDialogInvalidQuantityError"] = "A quantidade deve ser um número válido.",
            ["MovementTypeEntrada"] = "Entrada",
            ["MovementTypePerdida"] = "Perda",
            ["MovementTypeAjustePositivo"] = "Ajuste positivo",
            ["MovementTypeAjusteNegativo"] = "Ajuste negativo",
            ["MovementTypeDevolucion"] = "Devolução",
            ["MovementTypeDescarte"] = "Descarte",

            ["ConsumptionAddPersonButton"] = "+ Nova",
            ["ConsumptionAddLineButton"] = "+ Adicionar produto",
            ["ConsumptionAvailablePrefix"] = "Disponível: ",
            ["ConsumptionSelectPersonError"] = "Deve selecionar uma pessoa.",
            ["ConsumptionLineWithoutProductError"] = "Há uma linha com quantidade mas sem produto selecionado.",
            ["ConsumptionInvalidQuantityErrorTemplate"] = "A quantidade de \"{0}\" não é um número válido.",
            ["ConsumptionAddAtLeastOneLineError"] = "Adicione ao menos um produto com quantidade.",
            ["ConsumptionSuccessMessageTemplate"] = "Consumo registrado para {0}: {1} produto(s).",

            ["PersonsAddButton"] = "Nova pessoa",
            ["PersonsToggleActiveButton"] = "Ativar / desativar",
            ["PersonsColumnLastName"] = "Sobrenome",
            ["PersonsColumnActiveFeminine"] = "Ativa",
            ["PersonsAssignedAssetsTitle"] = "Equipamentos atribuídos",
            ["PersonsNoAssetsMessage"] = "Nenhum equipamento atribuído no momento.",
            ["PersonsAssetsHintMessage"] = "Para atribuir ou devolver um equipamento, acesse a tela \"Ativos\".",
            ["PersonDialogTitleNew"] = "Nova pessoa",
            ["PersonDialogTitleEdit"] = "Editar pessoa",

            ["PersonConsumptionTodayButton"] = "Hoje",
            ["PersonConsumptionThisWeekButton"] = "Esta semana",
            ["PersonConsumptionThisMonthButton"] = "Este mês",
            ["PersonConsumptionThisYearButton"] = "Este ano",
            ["PersonConsumptionTotalMovementsLabel"] = "Total de movimentações: ",
            ["PersonConsumptionDateRangeSeparator"] = "a",
            ["PersonConsumptionByProductTitle"] = "Consumo por produto (agrupado por categoria)",
            ["PersonConsumptionComparisonTitle"] = "Comparação entre pessoas (movimentações de consumo no período)",
            ["PersonConsumptionColumnTotalQuantity"] = "Quantidade total",
            ["PersonConsumptionColumnMovements"] = "Movimentações",

            ["CommonToggleActive"] = "Ativar / desativar",
            ["CommonSupplierLabel"] = "Fornecedor",

            ["SuppliersAddButton"] = "Novo fornecedor",
            ["SuppliersColumnCompany"] = "Empresa",
            ["SuppliersColumnPhone"] = "Telefone",
            ["SupplierDialogCompanyLabel"] = "Empresa (opcional)",
            ["SupplierDialogPhoneLabel"] = "Telefone (opcional)",
            ["SupplierDialogAddressLabel"] = "Endereço (opcional)",
            ["SupplierDialogTitleNew"] = "Novo fornecedor",
            ["SupplierDialogTitleEdit"] = "Editar fornecedor",

            ["PurchasesAddSupplierButton"] = "+ Novo",
            ["PurchasesInvoiceNumberLabel"] = "N.º de nota/pedido (opcional)",
            ["PurchasesUnitPriceLabel"] = "Preço unitário",
            ["PurchasesRegisterButton"] = "Registrar compra",
            ["PurchasesHistoryTitle"] = "Histórico recente",
            ["PurchasesColumnInvoice"] = "Nota/pedido",
            ["PurchasesSelectSupplierError"] = "Deve selecionar um fornecedor.",
            ["PurchasesIncompleteLineError"] = "Há uma linha incompleta sem produto selecionado.",
            ["PurchasesInvalidUnitPriceErrorTemplate"] = "O preço unitário de \"{0}\" não é um número válido.",
            ["PurchasesAddAtLeastOneLineError"] = "Adicione ao menos um produto com quantidade e preço.",
            ["PurchasesSuccessMessageTemplate"] = "Compra registrada: {0} produto(s), total {1:C}.",

            ["CommonPeriodLabel"] = "Período",

            ["ComparisonTitle"] = "Comparação de consumo",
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

            ["CalendarTitle"] = "Calendário de consumo",
            ["CalendarWeekdayMon"] = "Seg",
            ["CalendarWeekdayTue"] = "Ter",
            ["CalendarWeekdayWed"] = "Qua",
            ["CalendarWeekdayThu"] = "Qui",
            ["CalendarWeekdayFri"] = "Sex",
            ["CalendarWeekdaySat"] = "Sáb",
            ["CalendarWeekdaySun"] = "Dom",
            ["CalendarMovementsSuffix"] = " mov.",
            ["CalendarDepletionWarning"] = "⚠ Esgotamento estimado",
            ["CalendarExpiringToday"] = "⏰ Vence hoje",
            ["CalendarMovementsCountSuffix"] = " movimentações de consumo",
            ["CalendarEstimatedDepletionTitle"] = "Esgotamento estimado",
            ["CalendarExpiringTitle"] = "Vencem neste dia",
            ["CalendarByCategoryTitle"] = "Por categoria",
            ["CalendarByProductTitle"] = "Por produto",

            ["ReportsTypeLabel"] = "Tipo de relatório",
            ["ReportsFromDateLabel"] = "Data inicial",
            ["ReportsToDateLabel"] = "Data final",
            ["ReportsGenerateButton"] = "Gerar",
            ["ReportsCategoryHistoryOnlyLabel"] = "Categoria (somente Histórico)",
            ["ReportsProductHistoryOnlyLabel"] = "Produto (somente Histórico)",
            ["ReportsPersonHistoryOnlyLabel"] = "Pessoa (somente Histórico)",
            ["ReportsMaxDaysLabel"] = "Dias máx. (somente Próx. a esgotar)",
            ["ReportsTotalSpendLabel"] = "Gasto total do período: ",
            ["ReportsDateRangeError"] = "A data inicial não pode ser posterior à data final.",
            ["ReportsInvalidThresholdError"] = "O limite de dias deve ser um número inteiro maior que zero.",
            ["ReportOptionHistory"] = "Histórico de movimentações",
            ["ReportOptionByCategory"] = "Consumo por categoria",
            ["ReportOptionByProduct"] = "Consumo por produto",
            ["ReportOptionTopProducts"] = "Produtos mais consumidos",
            ["ReportOptionEvolution"] = "Evolução do consumo",
            ["ReportOptionIncreases"] = "Produtos com maior aumento",
            ["ReportOptionDecreases"] = "Produtos com maior diminuição",
            ["ReportOptionNearDepletion"] = "Produtos próximos de esgotar",
            ["ReportOptionPurchases"] = "Compras",
            ["ReportOptionSpend"] = "Gastos por categoria",

            ["BackupAutoTitle"] = "Backup automático",
            ["BackupEnabledLabel"] = "Habilitado",
            ["BackupFrequencyLabel"] = "Frequência (dias):",
            ["BackupSaveSettingsButton"] = "Salvar configuração",
            ["BackupLastBackupLabel"] = "Último backup: ",
            ["BackupIncludesPhotosNote"] = "Cada backup inclui o banco de dados completo e as fotos de estado dos ativos.",
            ["BackupNeverLabel"] = "(nunca)",
            ["BackupManualButton"] = "Backup manual",
            ["BackupRestoreButton"] = "Restaurar",
            ["BackupColumnFile"] = "Arquivo",
            ["BackupColumnSize"] = "Tamanho",
            ["BackupCreateErrorTitle"] = "Não foi possível criar o backup",
            ["BackupCreatedMessageTemplate"] = "Backup criado com sucesso: {0}",
            ["BackupRestoreConfirmTemplate"] = "Esta ação substituirá TODOS os dados atuais pelo conteúdo de '{0}' (criado em {1}). Deseja continuar?",
            ["BackupRestoreTitle"] = "Restaurar backup",
            ["BackupRestoreSecondConfirm"] = "Um backup do estado atual será salvo automaticamente antes de restaurar, mas a restauração só se completa ao reiniciar o aplicativo. Confirma que deseja restaurar este backup?",
            ["BackupRestoreConfirmTitle"] = "Confirmar restauração",
            ["BackupRestorePrepareErrorTitle"] = "Não foi possível preparar a restauração",
            ["BackupRestoreReadyMessage"] = "O backup foi preparado com sucesso. Feche e reabra o aplicativo para concluir a restauração.",
            ["BackupRestartRequiredTitle"] = "Reinicialização necessária",
            ["BackupRestorePendingStatus"] = "Restauração pendente: reinicie o aplicativo para concluí-la.",
            ["BackupSettingsErrorTitle"] = "Não foi possível salvar a configuração",
            ["BackupSettingsSavedStatus"] = "Configuração de backup automático salva.",

            ["SupplyRequestsShareLabel"] = "Compartilhe este endereço com quem precisar pedir um suprimento:",
            ["SupplyRequestsCopyButton"] = "Copiar",
            ["SupplyRequestsNetworkHint"] = "Só funciona enquanto este aplicativo está aberto, e apenas para dispositivos conectados à mesma rede WiFi/LAN. Se o Windows perguntar sobre o Firewall na primeira vez, é preciso permitir o acesso em redes privadas.",
            ["SupplyRequestsPendingTitle"] = "Pendentes de revisão",
            ["SupplyRequestsColumnCode"] = "Código",
            ["SupplyRequestsColumnRequester"] = "Solicitante",
            ["SupplyRequestsColumnWhatNeeded"] = "O que precisa",
            ["SupplyRequestsColumnLinkedProduct"] = "Produto vinculado",
            ["SupplyRequestsColumnRequested"] = "Pedido",
            ["SupplyRequestsReviewNotesLabel"] = "Comentário (opcional, salvo ao aprovar ou rejeitar):",
            ["SupplyRequestsApproveButton"] = "Aprovar",
            ["SupplyRequestsRejectButton"] = "Rejeitar",
            ["SupplyRequestsHistoryTitle"] = "Histórico recente",
            ["SupplyRequestsColumnReviewed"] = "Revisado",
            ["SupplyRequestsApproveErrorTitle"] = "Não foi possível aprovar a solicitação",
            ["SupplyRequestsApprovedStatus"] = "Solicitação aprovada.",
            ["SupplyRequestsRejectErrorTitle"] = "Não foi possível rejeitar a solicitação",
            ["SupplyRequestsRejectedStatus"] = "Solicitação rejeitada.",
            ["SupplyRequestsCopiedStatus"] = "Endereço copiado para a área de transferência.",
            ["SupplyRequestsCopyFailedStatus"] = "Não foi possível copiar; tente novamente.",

            ["AssetUnitsProductLabel"] = "Produto:",
            ["AssetUnitsProductHint"] = "(somente produtos Reutilizáveis com rastreamento por unidade ativado)",
            ["AssetUnitsColumnPrint"] = "Imprimir",
            ["AssetUnitsColumnCode"] = "Código",
            ["AssetUnitsColumnAssignedTo"] = "Atribuído a",
            ["AssetUnitsColumnPhotos"] = "Fotos",
            ["AssetUnitsNewUnitTitle"] = "Nova unidade",
            ["AssetUnitsNewCodeTooltip"] = "Deixe em branco para gerar o código automaticamente (AST-000123)",
            ["AssetUnitsCreateButton"] = "Criar unidade",
            ["AssetUnitsGenerateLabelsButton"] = "Gerar etiqueta(s)",
            ["AssetUnitsDetailTitle"] = "Detalhe da unidade",
            ["AssetUnitsAssignmentTitle"] = "Atribuição",
            ["AssetUnitsAssignButton"] = "Atribuir",
            ["AssetUnitsReturnButton"] = "Devolver",
            ["AssetUnitsDeleteButton"] = "Excluir unidade",
            ["AssetUnitsHistoryTitle"] = "Histórico de atribuição",
            ["AssetUnitsCurrentlyLabel"] = "atualmente",
            ["AssetUnitsPhotosTitle"] = "Fotos do estado",
            ["AssetUnitsAddPhotoButton"] = "Adicionar foto",
            ["AssetUnitsRemovePhotoButton"] = "Excluir",
            ["AssetUnitsCreateErrorTitle"] = "Não foi possível criar a unidade",
            ["AssetUnitsCreatedStatusTemplate"] = "Unidade {0} criada.",
            ["AssetUnitsAssignErrorTitle"] = "Não foi possível atribuir a unidade",
            ["AssetUnitsAssignedStatus"] = "Unidade atribuída.",
            ["AssetUnitsReturnErrorTitle"] = "Não foi possível devolver a unidade",
            ["AssetUnitsReturnedStatus"] = "Unidade devolvida e marcada como disponível.",
            ["AssetUnitsPhotoAttachErrorTitle"] = "Não foi possível anexar a foto",
            ["AssetUnitsPhotoAttachedStatus"] = "Foto anexada.",
            ["AssetUnitsRemovePhotoConfirmMessage"] = "Excluir esta foto? Esta ação não pode ser desfeita.",
            ["AssetUnitsRemovePhotoConfirmTitle"] = "Excluir foto",
            ["AssetUnitsRemovePhotoErrorTitle"] = "Não foi possível excluir a foto",
            ["AssetUnitsPhotoRemovedStatus"] = "Foto excluída.",
            ["AssetUnitsDeleteConfirmTemplate"] = "Excluir a unidade \"{0}\" por completo? Suas fotos e histórico de atribuição também serão apagados. Esta ação não pode ser desfeita.",
            ["AssetUnitsDeleteConfirmTitle"] = "Excluir unidade",
            ["AssetUnitsDeleteErrorTitle"] = "Não foi possível excluir a unidade",
            ["AssetUnitsDeletedStatus"] = "Unidade excluída.",
            ["AssetUnitsNothingToPrintMessage"] = "Selecione ao menos uma unidade para gerar sua etiqueta.",
            ["AssetUnitsNothingToPrintTitle"] = "Nada para imprimir",
            ["SupplyRequestsNoNetworkMessage"] = "Nenhuma rede local ativa detectada — conecte o PC à rede do escritório (WiFi ou cabo) para poder compartilhar o portal.",
            ["AssetUnitsSelectPhotoDialogTitle"] = "Selecionar foto do estado",
            ["AssetUnitsImageFilterLabel"] = "Imagens",

            ["AssetCatalogDescription"] =
                "Portal de consulta de ativos: ao escanear o código QR da etiqueta de um ativo, sua ficha completa " +
                "abre automaticamente (o que é, para quem está atribuído, desde quando, e suas fotos de estado).",
            ["AssetCatalogShareLabel"] = "URL do catálogo para compartilhar",
            ["AssetCatalogHowToLabel"] =
                "As etiquetas com código QR são geradas e impressas na tela de Ativos. Esta URL acima é a página " +
                "inicial do catálogo (com uma busca manual por código) — normalmente não é preciso digitá-la à mão, " +
                "chega-se escaneando o QR de cada ativo.",

            ["RemotePanelDescription"] =
                "Painel somente leitura: alguém pode abrir esta URL em outro dispositivo (celular, outro PC) para " +
                "consultar o estado do negócio (Dashboard por enquanto) sem poder alterar nada — se atualiza sozinho.",
            ["RemotePanelShareLabel"] = "URL do painel para compartilhar",
            ["RemotePanelHowToLabel"] =
                "O painel remoto mostra Dashboard, Inventário, Comparação de consumo e Previsão de esgotamento. " +
                "Mais telas somente leitura podem ser adicionadas mais adiante, sem mudar esta URL.",

            // Ver el comentario de estas mismas 10 claves en el bloque "es" —
            // acá sí es traducción real.
            ["UnitName_Unidad"] = "Unidade",
            ["UnitName_Kilogramo"] = "Quilograma",
            ["UnitName_Gramo"] = "Grama",
            ["UnitName_Litro"] = "Litro",
            ["UnitName_Mililitro"] = "Mililitro",
            ["UnitName_Caja"] = "Caixa",
            ["UnitName_Paquete"] = "Pacote",
            ["UnitName_Resma"] = "Resma",
            ["UnitName_Hoja"] = "Folha",
            ["UnitName_Metro"] = "Metro",
        },
    };

    private string _currentLanguage = "es";

    /// <summary>
    /// El código de idioma activo ("es" o "pt-BR") — a diferencia de las demás
    /// propiedades de esta clase, esto no es un texto traducido: lo necesita
    /// CalendarViewModel para elegir la cultura correcta al formatear el
    /// nombre del mes (DateTime.ToString con CultureInfo), algo que un simple
    /// diccionario de strings no puede resolver por sí solo.
    /// </summary>
    public string CurrentLanguage => _currentLanguage;

    private Strings()
    {
    }

    public void SetLanguage(string language)
    {
        _currentLanguage = Translations.ContainsKey(language) ? language : "es";

        // PropertyChangedEventArgs con string.Empty es la convención de WPF
        // para "refrescá TODAS las propiedades enlazadas de este objeto" — más
        // simple que disparar un evento individual por cada una de las ~25
        // propiedades de abajo cada vez que cambia el idioma.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }

    private string Get(string key) =>
        Translations.TryGetValue(_currentLanguage, out var dict) && dict.TryGetValue(key, out var value)
            ? value
            : key;

    /// <summary>
    /// Traduce, solo para mostrar, el nombre de una unidad de medida/
    /// presentación (ProductUnitDto.Name — "Kilogramo", "Litro", etc.). Estos
    /// datos NO están acá arriba como el resto de los textos: vienen
    /// sembrados en la base de datos por la migración inicial (ver
    /// ProductUnitConfiguration), así que esto traduce el VALOR concreto que
    /// llega desde ahí, no una clave fija de interfaz. Si el nombre no está
    /// en la tabla de abajo (unidad agregada a mano después de la siembra
    /// inicial), se devuelve tal cual — nunca se rompe el binding por una
    /// unidad sin traducción todavía.
    /// </summary>
    public string GetUnitName(string rawDatabaseName)
    {
        var key = "UnitName_" + rawDatabaseName;
        return Translations.TryGetValue(_currentLanguage, out var dict) && dict.TryGetValue(key, out var value)
            ? value
            : rawDatabaseName;
    }

    public string AppTitle => Get(nameof(AppTitle));
    public string NavDashboard => Get(nameof(NavDashboard));
    public string NavComparison => Get(nameof(NavComparison));
    public string NavPrediction => Get(nameof(NavPrediction));
    public string NavCalendar => Get(nameof(NavCalendar));
    public string NavReports => Get(nameof(NavReports));
    public string NavInventory => Get(nameof(NavInventory));
    public string NavConsumption => Get(nameof(NavConsumption));
    public string NavPersons => Get(nameof(NavPersons));
    public string NavPersonConsumption => Get(nameof(NavPersonConsumption));
    public string NavSuppliers => Get(nameof(NavSuppliers));
    public string NavPurchases => Get(nameof(NavPurchases));
    public string NavProducts => Get(nameof(NavProducts));
    public string NavCategories => Get(nameof(NavCategories));
    public string NavBackup => Get(nameof(NavBackup));
    public string NavSupplyRequests => Get(nameof(NavSupplyRequests));
    public string NavAssetUnits => Get(nameof(NavAssetUnits));
    public string NavAssetCatalog => Get(nameof(NavAssetCatalog));
    public string NavRemotePanel => Get(nameof(NavRemotePanel));
    public string NavSettings => Get(nameof(NavSettings));

    public string SettingsTitle => Get(nameof(SettingsTitle));
    public string SettingsLanguageLabel => Get(nameof(SettingsLanguageLabel));
    public string SettingsLanguageDescription => Get(nameof(SettingsLanguageDescription));
    public string SettingsAppearanceLabel => Get(nameof(SettingsAppearanceLabel));
    public string SettingsThemeLabel => Get(nameof(SettingsThemeLabel));
    public string SettingsThemeLightOption => Get(nameof(SettingsThemeLightOption));
    public string SettingsThemeDarkOption => Get(nameof(SettingsThemeDarkOption));
    public string SettingsSaveButton => Get(nameof(SettingsSaveButton));
    public string SettingsNoPendingChanges => Get(nameof(SettingsNoPendingChanges));
    public string SettingsPendingChanges => Get(nameof(SettingsPendingChanges));
    public string SettingsSavedMessage => Get(nameof(SettingsSavedMessage));
    public string SettingsLanguageRestartNotice => Get(nameof(SettingsLanguageRestartNotice));

    public string CommonRefresh => Get(nameof(CommonRefresh));
    public string CommonSave => Get(nameof(CommonSave));
    public string CommonCancel => Get(nameof(CommonCancel));
    public string CommonEdit => Get(nameof(CommonEdit));
    public string CommonDeactivate => Get(nameof(CommonDeactivate));
    public string CommonSearch => Get(nameof(CommonSearch));
    public string CommonName => Get(nameof(CommonName));
    public string CommonDescriptionColumn => Get(nameof(CommonDescriptionColumn));
    public string CommonDescriptionOptionalLabel => Get(nameof(CommonDescriptionOptionalLabel));

    public string DashboardRefreshButton => Get(nameof(DashboardRefreshButton));
    public string DashboardTotalProducts => Get(nameof(DashboardTotalProducts));
    public string DashboardNormalStock => Get(nameof(DashboardNormalStock));
    public string DashboardLowStock => Get(nameof(DashboardLowStock));
    public string DashboardOutOfStock => Get(nameof(DashboardOutOfStock));
    public string DashboardConsumptionToday => Get(nameof(DashboardConsumptionToday));
    public string DashboardConsumptionWeek => Get(nameof(DashboardConsumptionWeek));
    public string DashboardConsumptionMonth => Get(nameof(DashboardConsumptionMonth));
    public string DashboardSpendMonth => Get(nameof(DashboardSpendMonth));
    public string DashboardChartByCategory => Get(nameof(DashboardChartByCategory));
    public string DashboardChartDaily => Get(nameof(DashboardChartDaily));
    public string DashboardChartTopProducts => Get(nameof(DashboardChartTopProducts));
    public string DashboardChartMonthly => Get(nameof(DashboardChartMonthly));

    public string CategoriesAddButton => Get(nameof(CategoriesAddButton));
    public string CategoriesColumnParent => Get(nameof(CategoriesColumnParent));
    public string CategoryDialogParentLabel => Get(nameof(CategoryDialogParentLabel));
    public string CategoryDialogTitleNew => Get(nameof(CategoryDialogTitleNew));
    public string CategoryDialogTitleEdit => Get(nameof(CategoryDialogTitleEdit));

    public string ProductsSearchTooltip => Get(nameof(ProductsSearchTooltip));
    public string ProductsIncludeInactive => Get(nameof(ProductsIncludeInactive));
    public string ProductsAddButton => Get(nameof(ProductsAddButton));
    public string ProductsToggleActiveButton => Get(nameof(ProductsToggleActiveButton));
    public string ProductsDeletePermanentlyButton => Get(nameof(ProductsDeletePermanentlyButton));
    public string ProductsColumnCode => Get(nameof(ProductsColumnCode));
    public string ProductsColumnCategory => Get(nameof(ProductsColumnCategory));
    public string ProductsColumnUnit => Get(nameof(ProductsColumnUnit));
    public string ProductsColumnType => Get(nameof(ProductsColumnType));
    public string ProductsColumnMin => Get(nameof(ProductsColumnMin));
    public string ProductsColumnRecommended => Get(nameof(ProductsColumnRecommended));
    public string ProductsColumnMax => Get(nameof(ProductsColumnMax));
    public string ProductsColumnPrice => Get(nameof(ProductsColumnPrice));
    public string ProductsColumnActive => Get(nameof(ProductsColumnActive));
    public string ProductDialogTitleNew => Get(nameof(ProductDialogTitleNew));
    public string ProductDialogTitleEdit => Get(nameof(ProductDialogTitleEdit));
    public string ProductDialogSkuLabel => Get(nameof(ProductDialogSkuLabel));
    public string ProductDialogSkuHint => Get(nameof(ProductDialogSkuHint));
    public string ProductDialogCategoryLabel => Get(nameof(ProductDialogCategoryLabel));
    public string ProductDialogUnitLabel => Get(nameof(ProductDialogUnitLabel));
    public string ProductDialogTypeLabel => Get(nameof(ProductDialogTypeLabel));
    public string ProductDialogConsumibleOption => Get(nameof(ProductDialogConsumibleOption));
    public string ProductDialogReutilizableOption => Get(nameof(ProductDialogReutilizableOption));
    public string ProductDialogTrackUnitsCheckbox => Get(nameof(ProductDialogTrackUnitsCheckbox));
    public string ProductDialogMinStockLabel => Get(nameof(ProductDialogMinStockLabel));
    public string ProductDialogRecommendedStockLabel => Get(nameof(ProductDialogRecommendedStockLabel));
    public string ProductDialogMaxStockLabel => Get(nameof(ProductDialogMaxStockLabel));
    public string ProductDialogPriceLabel => Get(nameof(ProductDialogPriceLabel));
    public string ProductDialogBrandLabel => Get(nameof(ProductDialogBrandLabel));
    public string ProductDialogModelLabel => Get(nameof(ProductDialogModelLabel));
    public string ProductDialogLocationLabel => Get(nameof(ProductDialogLocationLabel));
    public string ProductDialogHasExpirationCheckbox => Get(nameof(ProductDialogHasExpirationCheckbox));
    public string ProductDialogInitialStockLabelConsumable => Get(nameof(ProductDialogInitialStockLabelConsumable));
    public string ProductDialogInitialStockLabelUnits => Get(nameof(ProductDialogInitialStockLabelUnits));
    public string ProductDialogInitialStockHintConsumable => Get(nameof(ProductDialogInitialStockHintConsumable));
    public string ProductDialogInitialStockHintUnits => Get(nameof(ProductDialogInitialStockHintUnits));
    public string ProductDialogInvalidInitialStockError => Get(nameof(ProductDialogInvalidInitialStockError));
    public string ProductDialogInvalidInitialUnitsError => Get(nameof(ProductDialogInvalidInitialUnitsError));
    public string ProductDialogInitialStockWarningTitle => Get(nameof(ProductDialogInitialStockWarningTitle));
    public string ProductDialogInitialStockWarningTemplate => Get(nameof(ProductDialogInitialStockWarningTemplate));
    public string ProductDialogInitialStockReason => Get(nameof(ProductDialogInitialStockReason));
    public string ProductDialogInvalidStockPriceError => Get(nameof(ProductDialogInvalidStockPriceError));
    public string ProductDialogSelectCategoryAndUnitError => Get(nameof(ProductDialogSelectCategoryAndUnitError));
    public string ProductDialogPresentationSizeLabel => Get(nameof(ProductDialogPresentationSizeLabel));
    public string ProductDialogPresentationUnitLabel => Get(nameof(ProductDialogPresentationUnitLabel));
    public string ProductDialogPresentationHint => Get(nameof(ProductDialogPresentationHint));
    public string ProductDialogInvalidPresentationSizeError => Get(nameof(ProductDialogInvalidPresentationSizeError));
    public string ProductDialogPresentationSizeWithoutUnitError => Get(nameof(ProductDialogPresentationSizeWithoutUnitError));
    public string ProductsColumnPresentation => Get(nameof(ProductsColumnPresentation));

    public string CommonQuantity => Get(nameof(CommonQuantity));
    public string CommonDate => Get(nameof(CommonDate));
    public string CommonReasonOptionalLabel => Get(nameof(CommonReasonOptionalLabel));
    public string CommonObservationsOptionalLabel => Get(nameof(CommonObservationsOptionalLabel));
    public string CommonPersonLabel => Get(nameof(CommonPersonLabel));
    public string CommonPersonResponsibleOptionalLabel => Get(nameof(CommonPersonResponsibleOptionalLabel));
    public string CommonRemove => Get(nameof(CommonRemove));
    public string CommonProduct => Get(nameof(CommonProduct));

    public string InventoryTitle => Get(nameof(InventoryTitle));
    public string InventoryColumnStock => Get(nameof(InventoryColumnStock));
    public string InventoryColumnMinimum => Get(nameof(InventoryColumnMinimum));
    public string InventoryColumnStatus => Get(nameof(InventoryColumnStatus));
    public string InventoryNewMovementButton => Get(nameof(InventoryNewMovementButton));

    public string MovementDialogTitle => Get(nameof(MovementDialogTitle));
    public string MovementDialogTypeLabel => Get(nameof(MovementDialogTypeLabel));
    public string MovementDialogCurrentStockPrefix => Get(nameof(MovementDialogCurrentStockPrefix));
    public string MovementDialogRegisterButton => Get(nameof(MovementDialogRegisterButton));
    public string MovementDialogSelectProductAndTypeError => Get(nameof(MovementDialogSelectProductAndTypeError));
    public string MovementDialogInvalidQuantityError => Get(nameof(MovementDialogInvalidQuantityError));
    public string MovementTypeEntrada => Get(nameof(MovementTypeEntrada));
    public string MovementTypePerdida => Get(nameof(MovementTypePerdida));
    public string MovementTypeAjustePositivo => Get(nameof(MovementTypeAjustePositivo));
    public string MovementTypeAjusteNegativo => Get(nameof(MovementTypeAjusteNegativo));
    public string MovementTypeDevolucion => Get(nameof(MovementTypeDevolucion));
    public string MovementTypeDescarte => Get(nameof(MovementTypeDescarte));

    public string ConsumptionAddPersonButton => Get(nameof(ConsumptionAddPersonButton));
    public string ConsumptionAddLineButton => Get(nameof(ConsumptionAddLineButton));
    public string ConsumptionAvailablePrefix => Get(nameof(ConsumptionAvailablePrefix));
    public string ConsumptionSelectPersonError => Get(nameof(ConsumptionSelectPersonError));
    public string ConsumptionLineWithoutProductError => Get(nameof(ConsumptionLineWithoutProductError));
    public string ConsumptionInvalidQuantityErrorTemplate => Get(nameof(ConsumptionInvalidQuantityErrorTemplate));
    public string ConsumptionAddAtLeastOneLineError => Get(nameof(ConsumptionAddAtLeastOneLineError));
    public string ConsumptionSuccessMessageTemplate => Get(nameof(ConsumptionSuccessMessageTemplate));

    public string PersonsAddButton => Get(nameof(PersonsAddButton));
    public string PersonsToggleActiveButton => Get(nameof(PersonsToggleActiveButton));
    public string PersonsColumnLastName => Get(nameof(PersonsColumnLastName));
    public string PersonsColumnActiveFeminine => Get(nameof(PersonsColumnActiveFeminine));
    public string PersonsAssignedAssetsTitle => Get(nameof(PersonsAssignedAssetsTitle));
    public string PersonsNoAssetsMessage => Get(nameof(PersonsNoAssetsMessage));
    public string PersonsAssetsHintMessage => Get(nameof(PersonsAssetsHintMessage));
    public string PersonDialogTitleNew => Get(nameof(PersonDialogTitleNew));
    public string PersonDialogTitleEdit => Get(nameof(PersonDialogTitleEdit));

    public string PersonConsumptionTodayButton => Get(nameof(PersonConsumptionTodayButton));
    public string PersonConsumptionThisWeekButton => Get(nameof(PersonConsumptionThisWeekButton));
    public string PersonConsumptionThisMonthButton => Get(nameof(PersonConsumptionThisMonthButton));
    public string PersonConsumptionThisYearButton => Get(nameof(PersonConsumptionThisYearButton));
    public string PersonConsumptionTotalMovementsLabel => Get(nameof(PersonConsumptionTotalMovementsLabel));
    public string PersonConsumptionDateRangeSeparator => Get(nameof(PersonConsumptionDateRangeSeparator));
    public string PersonConsumptionByProductTitle => Get(nameof(PersonConsumptionByProductTitle));
    public string PersonConsumptionComparisonTitle => Get(nameof(PersonConsumptionComparisonTitle));
    public string PersonConsumptionColumnTotalQuantity => Get(nameof(PersonConsumptionColumnTotalQuantity));
    public string PersonConsumptionColumnMovements => Get(nameof(PersonConsumptionColumnMovements));

    public string CommonToggleActive => Get(nameof(CommonToggleActive));
    public string CommonSupplierLabel => Get(nameof(CommonSupplierLabel));

    public string SuppliersAddButton => Get(nameof(SuppliersAddButton));
    public string SuppliersColumnCompany => Get(nameof(SuppliersColumnCompany));
    public string SuppliersColumnPhone => Get(nameof(SuppliersColumnPhone));
    public string SupplierDialogCompanyLabel => Get(nameof(SupplierDialogCompanyLabel));
    public string SupplierDialogPhoneLabel => Get(nameof(SupplierDialogPhoneLabel));
    public string SupplierDialogAddressLabel => Get(nameof(SupplierDialogAddressLabel));
    public string SupplierDialogTitleNew => Get(nameof(SupplierDialogTitleNew));
    public string SupplierDialogTitleEdit => Get(nameof(SupplierDialogTitleEdit));

    public string PurchasesAddSupplierButton => Get(nameof(PurchasesAddSupplierButton));
    public string PurchasesInvoiceNumberLabel => Get(nameof(PurchasesInvoiceNumberLabel));
    public string PurchasesUnitPriceLabel => Get(nameof(PurchasesUnitPriceLabel));
    public string PurchasesRegisterButton => Get(nameof(PurchasesRegisterButton));
    public string PurchasesHistoryTitle => Get(nameof(PurchasesHistoryTitle));
    public string PurchasesColumnInvoice => Get(nameof(PurchasesColumnInvoice));
    public string PurchasesSelectSupplierError => Get(nameof(PurchasesSelectSupplierError));
    public string PurchasesIncompleteLineError => Get(nameof(PurchasesIncompleteLineError));
    public string PurchasesInvalidUnitPriceErrorTemplate => Get(nameof(PurchasesInvalidUnitPriceErrorTemplate));
    public string PurchasesAddAtLeastOneLineError => Get(nameof(PurchasesAddAtLeastOneLineError));
    public string PurchasesSuccessMessageTemplate => Get(nameof(PurchasesSuccessMessageTemplate));

    public string CommonPeriodLabel => Get(nameof(CommonPeriodLabel));

    public string ComparisonTitle => Get(nameof(ComparisonTitle));
    public string ComparisonButton => Get(nameof(ComparisonButton));
    public string ComparisonSelectProductError => Get(nameof(ComparisonSelectProductError));
    public string ComparisonTrendIncrease => Get(nameof(ComparisonTrendIncrease));
    public string ComparisonTrendDecrease => Get(nameof(ComparisonTrendDecrease));
    public string ComparisonTrendNoVariation => Get(nameof(ComparisonTrendNoVariation));
    public string ComparisonTrendInsufficientHistory => Get(nameof(ComparisonTrendInsufficientHistory));
    public string ComparisonCurrentPeriodLabel => Get(nameof(ComparisonCurrentPeriodLabel));
    public string ComparisonPreviousPeriodLabel => Get(nameof(ComparisonPreviousPeriodLabel));
    public string ComparisonVariationLabel => Get(nameof(ComparisonVariationLabel));
    public string ComparisonPeriodDay => Get(nameof(ComparisonPeriodDay));
    public string ComparisonPeriodWeek => Get(nameof(ComparisonPeriodWeek));
    public string ComparisonPeriodMonth => Get(nameof(ComparisonPeriodMonth));
    public string ComparisonPeriodYear => Get(nameof(ComparisonPeriodYear));

    public string PredictionTitle => Get(nameof(PredictionTitle));
    public string PredictionPeriodDaysLabel => Get(nameof(PredictionPeriodDaysLabel));
    public string PredictionCalculateButton => Get(nameof(PredictionCalculateButton));
    public string PredictionInvalidPeriodError => Get(nameof(PredictionInvalidPeriodError));
    public string PredictionAnalyzedOverPrefix => Get(nameof(PredictionAnalyzedOverPrefix));
    public string PredictionDaysSuffix => Get(nameof(PredictionDaysSuffix));
    public string PredictionAvailableStockLabel => Get(nameof(PredictionAvailableStockLabel));
    public string PredictionAverageDailyConsumptionLabel => Get(nameof(PredictionAverageDailyConsumptionLabel));
    public string PredictionPerDaySuffix => Get(nameof(PredictionPerDaySuffix));
    public string PredictionTrendLabel => Get(nameof(PredictionTrendLabel));
    public string PredictionEstimatedDepletionPrefix => Get(nameof(PredictionEstimatedDepletionPrefix));
    public string PredictionDaysPeriodSuffix => Get(nameof(PredictionDaysPeriodSuffix));
    public string PredictionEstimatedDateLabel => Get(nameof(PredictionEstimatedDateLabel));

    public string CalendarTitle => Get(nameof(CalendarTitle));
    public string CalendarWeekdayMon => Get(nameof(CalendarWeekdayMon));
    public string CalendarWeekdayTue => Get(nameof(CalendarWeekdayTue));
    public string CalendarWeekdayWed => Get(nameof(CalendarWeekdayWed));
    public string CalendarWeekdayThu => Get(nameof(CalendarWeekdayThu));
    public string CalendarWeekdayFri => Get(nameof(CalendarWeekdayFri));
    public string CalendarWeekdaySat => Get(nameof(CalendarWeekdaySat));
    public string CalendarWeekdaySun => Get(nameof(CalendarWeekdaySun));
    public string CalendarMovementsSuffix => Get(nameof(CalendarMovementsSuffix));
    public string CalendarDepletionWarning => Get(nameof(CalendarDepletionWarning));
    public string CalendarExpiringToday => Get(nameof(CalendarExpiringToday));
    public string CalendarMovementsCountSuffix => Get(nameof(CalendarMovementsCountSuffix));
    public string CalendarEstimatedDepletionTitle => Get(nameof(CalendarEstimatedDepletionTitle));
    public string CalendarExpiringTitle => Get(nameof(CalendarExpiringTitle));
    public string CalendarByCategoryTitle => Get(nameof(CalendarByCategoryTitle));
    public string CalendarByProductTitle => Get(nameof(CalendarByProductTitle));

    public string ReportsTypeLabel => Get(nameof(ReportsTypeLabel));
    public string ReportsFromDateLabel => Get(nameof(ReportsFromDateLabel));
    public string ReportsToDateLabel => Get(nameof(ReportsToDateLabel));
    public string ReportsGenerateButton => Get(nameof(ReportsGenerateButton));
    public string ReportsCategoryHistoryOnlyLabel => Get(nameof(ReportsCategoryHistoryOnlyLabel));
    public string ReportsProductHistoryOnlyLabel => Get(nameof(ReportsProductHistoryOnlyLabel));
    public string ReportsPersonHistoryOnlyLabel => Get(nameof(ReportsPersonHistoryOnlyLabel));
    public string ReportsMaxDaysLabel => Get(nameof(ReportsMaxDaysLabel));
    public string ReportsTotalSpendLabel => Get(nameof(ReportsTotalSpendLabel));
    public string ReportsDateRangeError => Get(nameof(ReportsDateRangeError));
    public string ReportsInvalidThresholdError => Get(nameof(ReportsInvalidThresholdError));
    public string ReportOptionHistory => Get(nameof(ReportOptionHistory));
    public string ReportOptionByCategory => Get(nameof(ReportOptionByCategory));
    public string ReportOptionByProduct => Get(nameof(ReportOptionByProduct));
    public string ReportOptionTopProducts => Get(nameof(ReportOptionTopProducts));
    public string ReportOptionEvolution => Get(nameof(ReportOptionEvolution));
    public string ReportOptionIncreases => Get(nameof(ReportOptionIncreases));
    public string ReportOptionDecreases => Get(nameof(ReportOptionDecreases));
    public string ReportOptionNearDepletion => Get(nameof(ReportOptionNearDepletion));
    public string ReportOptionPurchases => Get(nameof(ReportOptionPurchases));
    public string ReportOptionSpend => Get(nameof(ReportOptionSpend));

    public string BackupAutoTitle => Get(nameof(BackupAutoTitle));
    public string BackupEnabledLabel => Get(nameof(BackupEnabledLabel));
    public string BackupFrequencyLabel => Get(nameof(BackupFrequencyLabel));
    public string BackupSaveSettingsButton => Get(nameof(BackupSaveSettingsButton));
    public string BackupLastBackupLabel => Get(nameof(BackupLastBackupLabel));
    public string BackupIncludesPhotosNote => Get(nameof(BackupIncludesPhotosNote));
    public string BackupNeverLabel => Get(nameof(BackupNeverLabel));
    public string BackupManualButton => Get(nameof(BackupManualButton));
    public string BackupRestoreButton => Get(nameof(BackupRestoreButton));
    public string BackupColumnFile => Get(nameof(BackupColumnFile));
    public string BackupColumnSize => Get(nameof(BackupColumnSize));
    public string BackupCreateErrorTitle => Get(nameof(BackupCreateErrorTitle));
    public string BackupCreatedMessageTemplate => Get(nameof(BackupCreatedMessageTemplate));
    public string BackupRestoreConfirmTemplate => Get(nameof(BackupRestoreConfirmTemplate));
    public string BackupRestoreTitle => Get(nameof(BackupRestoreTitle));
    public string BackupRestoreSecondConfirm => Get(nameof(BackupRestoreSecondConfirm));
    public string BackupRestoreConfirmTitle => Get(nameof(BackupRestoreConfirmTitle));
    public string BackupRestorePrepareErrorTitle => Get(nameof(BackupRestorePrepareErrorTitle));
    public string BackupRestoreReadyMessage => Get(nameof(BackupRestoreReadyMessage));
    public string BackupRestartRequiredTitle => Get(nameof(BackupRestartRequiredTitle));
    public string BackupRestorePendingStatus => Get(nameof(BackupRestorePendingStatus));
    public string BackupSettingsErrorTitle => Get(nameof(BackupSettingsErrorTitle));
    public string BackupSettingsSavedStatus => Get(nameof(BackupSettingsSavedStatus));

    public string SupplyRequestsShareLabel => Get(nameof(SupplyRequestsShareLabel));
    public string SupplyRequestsCopyButton => Get(nameof(SupplyRequestsCopyButton));
    public string SupplyRequestsNetworkHint => Get(nameof(SupplyRequestsNetworkHint));
    public string SupplyRequestsPendingTitle => Get(nameof(SupplyRequestsPendingTitle));
    public string SupplyRequestsColumnCode => Get(nameof(SupplyRequestsColumnCode));
    public string SupplyRequestsColumnRequester => Get(nameof(SupplyRequestsColumnRequester));
    public string SupplyRequestsColumnWhatNeeded => Get(nameof(SupplyRequestsColumnWhatNeeded));
    public string SupplyRequestsColumnLinkedProduct => Get(nameof(SupplyRequestsColumnLinkedProduct));
    public string SupplyRequestsColumnRequested => Get(nameof(SupplyRequestsColumnRequested));
    public string SupplyRequestsReviewNotesLabel => Get(nameof(SupplyRequestsReviewNotesLabel));
    public string SupplyRequestsApproveButton => Get(nameof(SupplyRequestsApproveButton));
    public string SupplyRequestsRejectButton => Get(nameof(SupplyRequestsRejectButton));
    public string SupplyRequestsHistoryTitle => Get(nameof(SupplyRequestsHistoryTitle));
    public string SupplyRequestsColumnReviewed => Get(nameof(SupplyRequestsColumnReviewed));
    public string SupplyRequestsApproveErrorTitle => Get(nameof(SupplyRequestsApproveErrorTitle));
    public string SupplyRequestsApprovedStatus => Get(nameof(SupplyRequestsApprovedStatus));
    public string SupplyRequestsRejectErrorTitle => Get(nameof(SupplyRequestsRejectErrorTitle));
    public string SupplyRequestsRejectedStatus => Get(nameof(SupplyRequestsRejectedStatus));
    public string SupplyRequestsCopiedStatus => Get(nameof(SupplyRequestsCopiedStatus));
    public string SupplyRequestsCopyFailedStatus => Get(nameof(SupplyRequestsCopyFailedStatus));

    public string AssetUnitsProductLabel => Get(nameof(AssetUnitsProductLabel));
    public string AssetUnitsProductHint => Get(nameof(AssetUnitsProductHint));
    public string AssetUnitsColumnPrint => Get(nameof(AssetUnitsColumnPrint));
    public string AssetUnitsColumnCode => Get(nameof(AssetUnitsColumnCode));
    public string AssetUnitsColumnAssignedTo => Get(nameof(AssetUnitsColumnAssignedTo));
    public string AssetUnitsColumnPhotos => Get(nameof(AssetUnitsColumnPhotos));
    public string AssetUnitsNewUnitTitle => Get(nameof(AssetUnitsNewUnitTitle));
    public string AssetUnitsNewCodeTooltip => Get(nameof(AssetUnitsNewCodeTooltip));
    public string AssetUnitsCreateButton => Get(nameof(AssetUnitsCreateButton));
    public string AssetUnitsGenerateLabelsButton => Get(nameof(AssetUnitsGenerateLabelsButton));
    public string AssetUnitsDetailTitle => Get(nameof(AssetUnitsDetailTitle));
    public string AssetUnitsAssignmentTitle => Get(nameof(AssetUnitsAssignmentTitle));
    public string AssetUnitsAssignButton => Get(nameof(AssetUnitsAssignButton));
    public string AssetUnitsReturnButton => Get(nameof(AssetUnitsReturnButton));
    public string AssetUnitsDeleteButton => Get(nameof(AssetUnitsDeleteButton));
    public string AssetUnitsHistoryTitle => Get(nameof(AssetUnitsHistoryTitle));
    public string AssetUnitsCurrentlyLabel => Get(nameof(AssetUnitsCurrentlyLabel));
    public string AssetUnitsPhotosTitle => Get(nameof(AssetUnitsPhotosTitle));
    public string AssetUnitsAddPhotoButton => Get(nameof(AssetUnitsAddPhotoButton));
    public string AssetUnitsRemovePhotoButton => Get(nameof(AssetUnitsRemovePhotoButton));
    public string AssetUnitsCreateErrorTitle => Get(nameof(AssetUnitsCreateErrorTitle));
    public string AssetUnitsCreatedStatusTemplate => Get(nameof(AssetUnitsCreatedStatusTemplate));
    public string AssetUnitsAssignErrorTitle => Get(nameof(AssetUnitsAssignErrorTitle));
    public string AssetUnitsAssignedStatus => Get(nameof(AssetUnitsAssignedStatus));
    public string AssetUnitsReturnErrorTitle => Get(nameof(AssetUnitsReturnErrorTitle));
    public string AssetUnitsReturnedStatus => Get(nameof(AssetUnitsReturnedStatus));
    public string AssetUnitsPhotoAttachErrorTitle => Get(nameof(AssetUnitsPhotoAttachErrorTitle));
    public string AssetUnitsPhotoAttachedStatus => Get(nameof(AssetUnitsPhotoAttachedStatus));
    public string AssetUnitsRemovePhotoConfirmMessage => Get(nameof(AssetUnitsRemovePhotoConfirmMessage));
    public string AssetUnitsRemovePhotoConfirmTitle => Get(nameof(AssetUnitsRemovePhotoConfirmTitle));
    public string AssetUnitsRemovePhotoErrorTitle => Get(nameof(AssetUnitsRemovePhotoErrorTitle));
    public string AssetUnitsPhotoRemovedStatus => Get(nameof(AssetUnitsPhotoRemovedStatus));
    public string AssetUnitsDeleteConfirmTemplate => Get(nameof(AssetUnitsDeleteConfirmTemplate));
    public string AssetUnitsDeleteConfirmTitle => Get(nameof(AssetUnitsDeleteConfirmTitle));
    public string AssetUnitsDeleteErrorTitle => Get(nameof(AssetUnitsDeleteErrorTitle));
    public string AssetUnitsDeletedStatus => Get(nameof(AssetUnitsDeletedStatus));
    public string AssetUnitsNothingToPrintMessage => Get(nameof(AssetUnitsNothingToPrintMessage));
    public string AssetUnitsNothingToPrintTitle => Get(nameof(AssetUnitsNothingToPrintTitle));
    public string SupplyRequestsNoNetworkMessage => Get(nameof(SupplyRequestsNoNetworkMessage));
    public string AssetUnitsSelectPhotoDialogTitle => Get(nameof(AssetUnitsSelectPhotoDialogTitle));
    public string AssetUnitsImageFilterLabel => Get(nameof(AssetUnitsImageFilterLabel));
    public string AssetCatalogDescription => Get(nameof(AssetCatalogDescription));
    public string AssetCatalogShareLabel => Get(nameof(AssetCatalogShareLabel));
    public string AssetCatalogHowToLabel => Get(nameof(AssetCatalogHowToLabel));
    public string RemotePanelDescription => Get(nameof(RemotePanelDescription));
    public string RemotePanelShareLabel => Get(nameof(RemotePanelShareLabel));
    public string RemotePanelHowToLabel => Get(nameof(RemotePanelHowToLabel));
}
