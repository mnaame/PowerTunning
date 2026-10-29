using PowerTuning.Core;

namespace PowerTuning.Ajustes;

/// <summary>
/// Quando um ajuste é reescrito e ganha um Id novo, o backup dos valores originais (e o
/// estado salvo) continua gravado com o Id antigo. Sem esta conversão, o app perderia a
/// referência para desfazer o que já foi aplicado num PC.
///
/// Roda uma vez a cada abertura do app (App.OnStartup). É seguro repetir: depois da
/// primeira vez, os Ids antigos não existem mais nos arquivos e nada acontece.
/// </summary>
public static class MigracaoIds
{
    /// <summary>Id antigo → Id novo. Vários antigos podem apontar para o mesmo novo (ajustes que viraram um só).</summary>
    private static readonly Dictionary<string, string> Mapa = new()
    {
        // ----- Fase R1: Privacidade, Telemetria de programas, IA e Copilot -----
        ["AdvertisingID"] = "PrivIdAnuncios",
        ["TailoredExperiences"] = "PrivDicasPersonalizadas",
        ["CloudOptimizedContent"] = "PrivConteudoPromocional",
        ["FeedbackNotifications"] = "PrivPedidosFeedback",
        ["DiagnosticsToast"] = "PrivPedidosFeedback",
        ["HandwritingDataSharing"] = "PrivDigitacao",
        ["TextInputDataCollection"] = "PrivDigitacao",
        ["InputPersonalization"] = "PrivDigitacao",
        ["OnlineSpeechPrivacy"] = "PrivFalaOnline",
        ["ClipboardSync"] = "PrivSincronizacao",
        ["MessageSync"] = "PrivSincronizacao",
        ["Cdp"] = "PrivEntreDispositivos",
        ["VoiceActivation"] = "PrivAtivacaoVoz",
        ["FindMyDevice"] = "PrivEncontrarDispositivo",
        ["LocationFeatures"] = "PrivLocalizacao",
        ["WebSearchResults"] = "PrivBuscaSemWeb",
        ["Cortana"] = "PrivHistoricoBusca",
        ["AppLaunchTracking"] = "PrivRastrearApps",
        ["TimelineHistory"] = "PrivHistoricoAtividades",
        ["TelemetryServices"] = "PrivServicosTelemetria",
        ["EdgeTelemetry"] = "TelEdge",
        ["EdgeDiscoverBar"] = "IAEdge",
        ["ChromeTelemetry"] = "TelChrome",
        ["FirefoxTelemetry"] = "TelFirefox",
        ["NvidiaTelemetry"] = "TelNvidia",
        ["VisualStudioTelemetry"] = "TelVisualStudio",
        ["CoPilotAI"] = "IACopilot",
        ["WindowsRecall"] = "IARecall",
        ["WindowsAI"] = "IAAppsWindows",

        // ----- Fase R2: Desempenho, Jogos, Resposta e uso, Energia -----
        ["OptimizeNTFS"] = "DesNtfsUltimoAcesso",
        ["PrioritizeForegroundApplications"] = "DesPrioridadePrimeiroPlano",
        ["BackgroundApps"] = "DesAppsSegundoPlano",
        ["SysMain"] = "DesSysMain",
        ["ServiceHostSplitting"] = "DesAgruparServicos",
        ["SystemProfile"] = "JogMultimidia",
        ["GlobalTimerResolution"] = "JogTimerGlobal",
        ["GamingMode"] = "JogModoJogo",
        ["GameBar"] = "JogGravacaoFundo",
        ["MenuShowDelay"] = "RespMenus",
        ["MouseHoverTime"] = "RespMenus",
        ["TaskTimeouts"] = "RespEncerrarTravados",
        ["LinkResolve"] = "RespAtalhos",
        ["StickyKeys"] = "RespTeclasAderentes",
        ["MouseAcceleration"] = "RespMouse",
        ["KeyboardLatency"] = "RespTeclado",
        ["Hibernation"] = "EneHibernacao",
        ["UsbPowerSaving"] = "EneUsbSuspensao",
        ["PowerThrottling"] = "EneSemLimitacao",

        // ----- Fase R3: Interface, Notificações, Menu de contexto, Sistema, Segurança -----
        ["FileExtensionsAndHiddenFiles"] = "IntExtensoes",
        ["QuickAccessHistory"] = "IntSemRecentes",
        ["Widgets"] = "IntWidgets",
        ["NewsAndInterests"] = "IntWidgets",
        ["EndTask"] = "IntFinalizarTarefa",
        ["RecommendedSectionStartMenu"] = "IntIniciarSemRecomendados",
        ["ClassicContextMenu"] = "IntMenuClassico",
        ["TaskbarToLeft"] = "IntBarraEsquerda",
        ["WindowsDarkMode"] = "IntModoEscuro",
        ["WindowsTransparency"] = "IntSemTransparencia",
        ["FilesCompactMode"] = "IntModoCompacto",
        ["SnapAssist"] = "IntSnap",
        ["SpotlightFeatures"] = "NotDicasWindows",
        ["LockScreenNotifications"] = "NotTelaBloqueio",
        ["ToastNotifications"] = "NotTodas",
        ["CopyMoveContextMenu"] = "MenuCopiarMover",
        ["OpenCmdHere"] = "MenuPromptAqui",
        ["CastToDevice"] = "MenuSemTransmitir",
        ["StoreUpdates"] = "SisAppsSugeridos",
        ["CrashDump"] = "SisMinidump",
        ["ErrorReporting"] = "SisRelatorioErros",
        ["VerboseLogon"] = "SisMensagensDetalhadas",
        ["LegacyBootMenu"] = "SisMenuF8",
        ["InsiderService"] = "SisInsider",
        ["FaxService"] = "SisFax",
        ["CompatibilityAssistant"] = "SisAssistenteCompatibilidade",
        ["Search"] = "SisIndexacao",
        ["OneDrive"] = "SisOneDrive",
        ["Drivers"] = "SisSemDriversWU",
        ["PrintService"] = "SisSemImpressao",
        ["SMBv1"] = "SegSmb1",
        ["RemoteAssistance"] = "SegAssistenciaRemota",
        ["RemoteRegistry"] = "SegRegistroRemoto",
        ["AutomaticRestartSignOn"] = "SegLoginAposAtualizacao",
        ["WPBT"] = "SegWpbt",
        ["VBS"] = "SegSemVbs",

        // ----- Fase R4: Rede -----
        ["P2PDelivery"] = "RedeEntregaP2P",
        ["NetworkThrottling"] = "RedeLimiteMultimidia",
        ["IPv6"] = "RedePreferirIPv4",
        ["Nagle"] = "RedeNagle",
        ["NetBIOS"] = "RedeNetBios",
    };

    public static void Aplicar()
    {
        try
        {
            foreach (var (antigo, novo) in Mapa)
            {
                var moveuBackup = Backup.RenomearId(antigo, novo);
                var moveuEstado = EstadosSalvos.RenomearId(antigo, novo);
                if (moveuBackup || moveuEstado) Log.Info($"Migração de Id: {antigo} -> {novo}");
            }
        }
        catch (Exception ex)
        {
            Log.Erro($"Migração de Ids: {ex}");
        }
    }
}
