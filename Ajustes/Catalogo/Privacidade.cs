using static PowerTuning.Core.Raiz;
using static PowerTuning.Ajustes.Acoes;

namespace PowerTuning.Ajustes.Catalogo;

/// <summary>
/// Domínio PRIVACIDADE: o que o Windows e os programas enviam, mostram ou guardam sobre o usuário.
///
/// Fonte: as políticas de grupo e chaves documentadas pela Microsoft (Policy CSP e modelos
/// ADMX do Windows, do Edge e do Office) e as políticas oficiais do Chrome e do Firefox.
/// Sempre que existe, usamos a POLÍTICA (pasta "Policies"), porque é o caminho suportado
/// pelo fabricante e o Windows não desfaz sozinho numa atualização.
///
/// Regra de "Desligar": apagar a política devolve o comportamento padrão do Windows.
/// Os valores que existiam antes ainda são restaurados pelo backup do MotorAjustes.
/// </summary>
public static class Privacidade
{
    private const string Politicas = @"SOFTWARE\Policies\Microsoft\Windows";
    private const string ColetaDeDados = @"SOFTWARE\Policies\Microsoft\Windows\DataCollection";
    private const string Busca = @"SOFTWARE\Policies\Microsoft\Windows\Windows Search";
    private const string Edge = @"SOFTWARE\Policies\Microsoft\Edge";
    private const string IAdoWindows = @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI";
    private const string Variaveis = @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment";

    // Tarefas agendadas que alimentam a telemetria (inventário de apps e programa de experiência)
    private static readonly string[] TarefasTelemetria =
    [
        @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser",
        @"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator",
        @"\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip",
    ];

    public static List<Ajuste> Todos() => [.. Windows(), .. Programas(), .. InteligenciaArtificial()];

    // =====================================================================
    //  Privacidade do Windows
    // =====================================================================
    private static List<Ajuste> Windows() =>
    [
        new Ajuste
        {
            Id = "PrivTelemetriaMinima",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "DataUsage20",
            Nome = "Telemetria do Windows no nível mínimo",
            Descricao = "Diz ao Windows para enviar só os dados de diagnóstico obrigatórios, sem logs extras, despejos de memória nem o nome do PC.",
            Aviso = "Em Configurações > Privacidade aparece \"gerenciado pela organização\". É o efeito normal de uma política.",
            Ligar =
            [
                Dword(HKLM, ColetaDeDados, "AllowTelemetry", 0),
                Dword(HKLM, ColetaDeDados, "LimitDiagnosticLogCollection", 1),
                Dword(HKLM, ColetaDeDados, "LimitDumpCollection", 1),
                Dword(HKLM, ColetaDeDados, "AllowDeviceNameInTelemetry", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\SQMClient\Windows", "CEIPEnable", 0),
                Dword(HKLM, Politicas + @"\AppCompat", "AITEnable", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, ColetaDeDados, "AllowTelemetry"),
                ApagarValor(HKLM, ColetaDeDados, "LimitDiagnosticLogCollection"),
                ApagarValor(HKLM, ColetaDeDados, "LimitDumpCollection"),
                ApagarValor(HKLM, ColetaDeDados, "AllowDeviceNameInTelemetry"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\SQMClient\Windows", "CEIPEnable"),
                ApagarValor(HKLM, Politicas + @"\AppCompat", "AITEnable"),
            ],
        },
        new Ajuste
        {
            Id = "PrivServicosTelemetria",
            Categoria = "Privacidade",
            Risco = Risco.Moderado,
            Icone = "DataUsage20",
            Nome = "Desligar o serviço e as tarefas de telemetria",
            Descricao = "Para o serviço \"Experiências do Usuário Conectado e Telemetria\" (DiagTrack), o registro de eventos dele e as tarefas que fazem inventário dos programas instalados.",
            Aviso = "O Windows pode reclamar no Programa Windows Insider e alguns relatórios de compatibilidade de atualização deixam de ser gerados.",
            Ligar =
            [
                Cmd("sc stop DiagTrack"),
                Servico("DiagTrack", Desativado),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\WMI\Autologger\Diagtrack-Listener", "Start", 0),
                .. TarefasTelemetria.Select(t => Cmd($"schtasks /Change /TN \"{t}\" /Disable")),
            ],
            Desligar =
            [
                Servico("DiagTrack", Automatico),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\WMI\Autologger\Diagtrack-Listener", "Start", 1),
                .. TarefasTelemetria.Select(t => Cmd($"schtasks /Change /TN \"{t}\" /Enable")),
                Cmd("sc start DiagTrack"),
                // Versões até a 0.3 criavam uma regra de firewall para a telemetria: removemos se existir
                PS("Remove-NetFirewallRule -DisplayName 'Power Tuning - Bloquear telemetria','Power Tunning - Bloquear telemetria' -ErrorAction SilentlyContinue"),
            ],
        },
        new Ajuste
        {
            Id = "PrivIdAnuncios",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "Megaphone20",
            Nome = "Desligar o ID de anúncios",
            Descricao = "Apps deixam de receber o identificador que o Windows usa para mostrar propaganda direcionada.",
            Ligar =
            [
                Dword(HKLM, Politicas + @"\AdvertisingInfo", "DisabledByGroupPolicy", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Politicas + @"\AdvertisingInfo", "DisabledByGroupPolicy"),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 1),
            ],
        },
        new Ajuste
        {
            Id = "PrivDicasPersonalizadas",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "Megaphone20",
            Nome = "Sem ofertas baseadas nos dados de diagnóstico",
            Descricao = "A Microsoft deixa de usar o diagnóstico deste PC para escolher dicas, anúncios e recomendações.",
            Ligar =
            [
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", "DisableTailoredExperiencesWithDiagnosticData", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", "DisableTailoredExperiencesWithDiagnosticData"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled"),
            ],
        },
        new Ajuste
        {
            Id = "PrivConteudoPromocional",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "Megaphone20",
            Nome = "Sem conteúdo promocional da Microsoft na nuvem",
            Descricao = "Bloqueia o conteúdo que o Windows baixa para promover serviços e avisos da conta Microsoft no Iniciar e nas Configurações.",
            Ligar =
            [
                Dword(HKLM, Politicas + @"\CloudContent", "DisableCloudOptimizedContent", 1),
                Dword(HKLM, Politicas + @"\CloudContent", "DisableConsumerAccountStateContent", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Politicas + @"\CloudContent", "DisableCloudOptimizedContent"),
                ApagarValor(HKLM, Politicas + @"\CloudContent", "DisableConsumerAccountStateContent"),
            ],
        },
        new Ajuste
        {
            Id = "PrivPedidosFeedback",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "PersonFeedback20",
            Nome = "Não pedir avaliação do Windows",
            Descricao = "Acaba com as janelinhas \"Como você avalia o Windows?\" e os pedidos de comentários.",
            Ligar =
            [
                Dword(HKLM, ColetaDeDados, "DoNotShowFeedbackNotifications", 1),
                Dword(HKCU, @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, ColetaDeDados, "DoNotShowFeedbackNotifications"),
                ApagarValor(HKCU, @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod"),
            ],
        },
        new Ajuste
        {
            Id = "PrivDigitacao",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "Keyboard20",
            Nome = "Não enviar o que é digitado e escrito à mão",
            Descricao = "Desliga a personalização de digitação e de escrita à mão, que envia amostras de texto à Microsoft para \"melhorar o reconhecimento\".",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\InputPersonalization", "AllowInputPersonalization", 0),
                Dword(HKLM, Politicas + @"\TabletPC", "PreventHandwritingDataSharing", 1),
                Dword(HKLM, Politicas + @"\HandwritingErrorReports", "PreventHandwritingErrorReports", 1),
                Dword(HKCU, @"Software\Microsoft\Input\TIPC", "Enabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\InputPersonalization", "AllowInputPersonalization"),
                ApagarValor(HKLM, Politicas + @"\TabletPC", "PreventHandwritingDataSharing"),
                ApagarValor(HKLM, Politicas + @"\HandwritingErrorReports", "PreventHandwritingErrorReports"),
                ApagarValor(HKCU, @"Software\Microsoft\Input\TIPC", "Enabled"),
            ],
        },
        new Ajuste
        {
            Id = "PrivFalaOnline",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "Mic20",
            Nome = "Desligar o reconhecimento de fala online",
            Descricao = "A voz deixa de ir para a nuvem da Microsoft. O ditado (Win + H) continua funcionando nos idiomas com modelo local.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 1),
            ],
        },
        new Ajuste
        {
            Id = "PrivAtivacaoVoz",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "Mic20",
            Nome = "Apps não ficam ouvindo palavra de ativação",
            Descricao = "Nenhum app pode ficar escutando o microfone esperando um comando de voz, nem com a tela bloqueada.",
            Ligar =
            [
                Dword(HKLM, Politicas + @"\AppPrivacy", "LetAppsActivateWithVoice", 2),
                Dword(HKLM, Politicas + @"\AppPrivacy", "LetAppsActivateWithVoiceAboveLock", 2),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Politicas + @"\AppPrivacy", "LetAppsActivateWithVoice"),
                ApagarValor(HKLM, Politicas + @"\AppPrivacy", "LetAppsActivateWithVoiceAboveLock"),
            ],
        },
        new Ajuste
        {
            Id = "PrivSincronizacao",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "Copy20",
            Nome = "Não sincronizar a área de transferência e mensagens",
            Descricao = "O que é copiado (Ctrl + C) e as mensagens de texto não vão para a nuvem para aparecer em outros aparelhos.",
            Ligar =
            [
                Dword(HKLM, Politicas + @"\System", "AllowCrossDeviceClipboard", 0),
                Dword(HKLM, Politicas + @"\Messaging", "AllowMessageSync", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Politicas + @"\System", "AllowCrossDeviceClipboard"),
                ApagarValor(HKLM, Politicas + @"\Messaging", "AllowMessageSync"),
            ],
        },
        new Ajuste
        {
            Id = "PrivEntreDispositivos",
            Categoria = "Privacidade",
            Risco = Risco.Moderado,
            Icone = "PhoneLaptop20",
            Nome = "Desligar experiências entre dispositivos",
            Descricao = "Desliga o \"continuar no PC\" e a descoberta de aparelhos próximos pela conta Microsoft.",
            Aviso = "O Compartilhamento por Proximidade e parte do Link para o Celular deixam de funcionar.",
            Ligar =
            [
                Dword(HKLM, Politicas + @"\System", "EnableCdp", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Politicas + @"\System", "EnableCdp"),
            ],
        },
        new Ajuste
        {
            Id = "PrivHistoricoAtividades",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "History20",
            Nome = "Não guardar o histórico de atividades",
            Descricao = "O Windows para de registrar os arquivos, sites e apps usados e de enviar esse histórico para a conta Microsoft.",
            Ligar =
            [
                Dword(HKLM, Politicas + @"\System", "EnableActivityFeed", 0),
                Dword(HKLM, Politicas + @"\System", "PublishUserActivities", 0),
                Dword(HKLM, Politicas + @"\System", "UploadUserActivities", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Politicas + @"\System", "EnableActivityFeed"),
                ApagarValor(HKLM, Politicas + @"\System", "PublishUserActivities"),
                ApagarValor(HKLM, Politicas + @"\System", "UploadUserActivities"),
            ],
        },
        new Ajuste
        {
            Id = "PrivRastrearApps",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "History20",
            Nome = "Não registrar os apps abertos",
            Descricao = "O Iniciar e a busca deixam de montar a lista de \"mais usados\" a partir dos programas que você abre.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackProgs", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackProgs", 1),
            ],
        },
        new Ajuste
        {
            Id = "PrivBuscaSemWeb",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "Search20",
            Nome = "Busca do Iniciar só no PC (sem Bing)",
            Descricao = "O que é digitado na busca do Windows não vai mais para o Bing. A busca fica mais rápida e só mostra arquivos, apps e configurações.",
            Ligar =
            [
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1),
                Dword(HKLM, Busca, "ConnectedSearchUseWeb", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions"),
                ApagarValor(HKLM, Busca, "ConnectedSearchUseWeb"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled"),
            ],
        },
        new Ajuste
        {
            Id = "PrivHistoricoBusca",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "Search20",
            Nome = "Busca sem histórico, sem nuvem e sem localização",
            Descricao = "A busca do Windows não guarda o que foi pesquisado, não procura no OneDrive/Outlook da conta e não usa a localização.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\SearchSettings", "IsDeviceSearchHistoryEnabled", 0),
                Dword(HKLM, Busca, "AllowCloudSearch", 0),
                Dword(HKLM, Busca, "AllowSearchToUseLocation", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\SearchSettings", "IsDeviceSearchHistoryEnabled"),
                ApagarValor(HKLM, Busca, "AllowCloudSearch"),
                ApagarValor(HKLM, Busca, "AllowSearchToUseLocation"),
            ],
        },
        new Ajuste
        {
            Id = "PrivDestaquesBusca",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "Search20",
            Nome = "Sem \"destaques\" na caixa de busca",
            Descricao = "Tira as imagens e curiosidades do dia que a busca baixa da internet (datas comemorativas, notícias).",
            Ligar =
            [
                Dword(HKLM, Busca, "EnableDynamicContentInSearchBox", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Busca, "EnableDynamicContentInSearchBox"),
            ],
        },
        new Ajuste
        {
            Id = "PrivLocalizacao",
            Categoria = "Privacidade",
            Risco = Risco.Moderado,
            Icone = "Location20",
            Nome = "Desligar a localização do Windows",
            Descricao = "Nenhum app nem o próprio Windows consegue saber onde o PC está.",
            Aviso = "Fuso horário automático, clima e mapas deixam de usar a posição. Em notebook que viaja, ajuste o fuso à mão.",
            Ligar =
            [
                Dword(HKLM, Politicas + @"\LocationAndSensors", "DisableLocation", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Politicas + @"\LocationAndSensors", "DisableLocation"),
            ],
        },
        new Ajuste
        {
            Id = "PrivEncontrarDispositivo",
            Categoria = "Privacidade",
            Risco = Risco.Moderado,
            Icone = "Location20",
            Nome = "Desligar o \"Encontrar meu dispositivo\"",
            Descricao = "O PC para de enviar a localização para a conta Microsoft.",
            Aviso = "Num notebook, não dá mais para localizar o aparelho se ele for perdido ou roubado.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\FindMyDevice", "AllowFindMyDevice", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\FindMyDevice", "AllowFindMyDevice"),
            ],
        },
        new Ajuste
        {
            Id = "PrivSitesIdiomas",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Icone = "LocalLanguage20",
            Nome = "Sites sem acesso à lista de idiomas",
            Descricao = "Os sites deixam de ler quais idiomas estão instalados no Windows, uma informação usada para montar a \"impressão digital\" que rastreia o usuário entre sites. É a opção da tela Privacidade > Geral.",
            Ligar = [Dword(HKCU, @"Control Panel\International\User Profile", "HttpAcceptLanguageOptOut", 1)],
            Desligar = [ApagarValor(HKCU, @"Control Panel\International\User Profile", "HttpAcceptLanguageOptOut")],
        },
    ];

    // =====================================================================
    //  Telemetria de programas (navegadores, drivers, ferramentas)
    // =====================================================================
    private static List<Ajuste> Programas() =>
    [
        new Ajuste
        {
            Id = "TelEdge",
            Categoria = "Telemetria de programas",
            Risco = Risco.Seguro,
            Icone = "Globe20",
            Nome = "Edge: sem telemetria e sem rodar escondido",
            Descricao = "Desliga o envio de diagnóstico e de navegação do Edge e impede que ele fique aberto em segundo plano depois de fechado.",
            Ligar =
            [
                Dword(HKLM, Edge, "DiagnosticData", 0),
                Dword(HKLM, Edge, "PersonalizationReportingEnabled", 0),
                Dword(HKLM, Edge, "UserFeedbackAllowed", 0),
                Dword(HKLM, Edge, "SpotlightExperiencesAndRecommendationsEnabled", 0),
                Dword(HKLM, Edge, "StartupBoostEnabled", 0),
                Dword(HKLM, Edge, "BackgroundModeEnabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Edge, "DiagnosticData"),
                ApagarValor(HKLM, Edge, "PersonalizationReportingEnabled"),
                ApagarValor(HKLM, Edge, "UserFeedbackAllowed"),
                ApagarValor(HKLM, Edge, "SpotlightExperiencesAndRecommendationsEnabled"),
                ApagarValor(HKLM, Edge, "StartupBoostEnabled"),
                ApagarValor(HKLM, Edge, "BackgroundModeEnabled"),
            ],
        },
        new Ajuste
        {
            Id = "TelChrome",
            Categoria = "Telemetria de programas",
            Risco = Risco.Seguro,
            Icone = "Globe20",
            Nome = "Chrome: sem estatísticas de uso",
            Descricao = "O Chrome deixa de enviar estatísticas de uso, relatórios de falha e pesquisas de opinião ao Google.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Google\Chrome", "MetricsReportingEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Google\Chrome", "UserFeedbackAllowed", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Google\Chrome", "ChromeCleanupReportingEnabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Google\Chrome", "MetricsReportingEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Google\Chrome", "UserFeedbackAllowed"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Google\Chrome", "ChromeCleanupReportingEnabled"),
            ],
        },
        new Ajuste
        {
            Id = "TelFirefox",
            Categoria = "Telemetria de programas",
            Risco = Risco.Seguro,
            Icone = "Globe20",
            Nome = "Firefox: sem telemetria e sem agente do navegador padrão",
            Descricao = "Desliga a telemetria do Firefox e a tarefa que fica conferindo qual é o navegador padrão do Windows.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Mozilla\Firefox", "DisableTelemetry", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Mozilla\Firefox", "DisableDefaultBrowserAgent", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Mozilla\Firefox", "DisableTelemetry"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Mozilla\Firefox", "DisableDefaultBrowserAgent"),
            ],
        },
        new Ajuste
        {
            Id = "TelOffice",
            Categoria = "Telemetria de programas",
            Risco = Risco.Seguro,
            Icone = "DocumentBulletList20",
            Nome = "Office: diagnóstico no mínimo e sem pesquisas",
            Descricao = "Word, Excel e cia. enviam só o diagnóstico obrigatório e param de pedir avaliações. Os recursos online do Office continuam funcionando.",
            Ligar =
            [
                Dword(HKCU, @"Software\Policies\Microsoft\office\common\clienttelemetry", "SendTelemetry", 3),
                Dword(HKCU, @"Software\Policies\Microsoft\office\16.0\common\feedback", "enabled", 0),
                Dword(HKCU, @"Software\Policies\Microsoft\office\16.0\common\feedback", "surveyenabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Policies\Microsoft\office\common\clienttelemetry", "SendTelemetry"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\office\16.0\common\feedback", "enabled"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\office\16.0\common\feedback", "surveyenabled"),
            ],
        },
        new Ajuste
        {
            Id = "TelNvidia",
            Categoria = "Telemetria de programas",
            Risco = Risco.Seguro,
            Icone = "DeveloperBoard20",
            Nome = "NVIDIA: desligar o serviço de telemetria",
            Descricao = "Desativa o NvTelemetryContainer, que existe nos drivers NVIDIA mais antigos. Nos drivers novos ele não existe e o ajuste não faz nada.",
            Ligar =
            [
                Servico("NvTelemetryContainer", Desativado),
            ],
            Desligar =
            [
                Servico("NvTelemetryContainer", Automatico),
            ],
        },
        new Ajuste
        {
            Id = "TelVisualStudio",
            Categoria = "Telemetria de programas",
            Risco = Risco.Seguro,
            Icone = "Code20",
            Nome = "Visual Studio: sem telemetria e sem janela de feedback",
            Descricao = "Para PCs com Visual Studio instalado: desliga o programa de experiência do usuário e as janelas de \"Enviar comentários\".",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\SQM", "OptIn", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\Feedback", "DisableFeedbackDialog", 1),
                Dword(HKCU, @"Software\Microsoft\VisualStudio\Telemetry", "TurnOffSwitch", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\SQM", "OptIn"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\Feedback", "DisableFeedbackDialog"),
                ApagarValor(HKCU, @"Software\Microsoft\VisualStudio\Telemetry", "TurnOffSwitch"),
            ],
        },
        new Ajuste
        {
            Id = "TelFerramentasDev",
            Categoria = "Telemetria de programas",
            Risco = Risco.Seguro,
            Icone = "Code20",
            Nome = "PowerShell 7 e .NET: sem telemetria",
            Descricao = "Cria as variáveis oficiais de \"opt-out\" do PowerShell 7 e do SDK do .NET, que senão enviam dados de uso a cada execução.",
            Aviso = "Vale para programas abertos depois de aplicar.",
            Ligar =
            [
                Texto(HKLM, Variaveis, "POWERSHELL_TELEMETRY_OPTOUT", "1"),
                Texto(HKLM, Variaveis, "DOTNET_CLI_TELEMETRY_OPTOUT", "1"),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Variaveis, "POWERSHELL_TELEMETRY_OPTOUT"),
                ApagarValor(HKLM, Variaveis, "DOTNET_CLI_TELEMETRY_OPTOUT"),
            ],
        },
    ];

    // =====================================================================
    //  IA e Copilot
    // =====================================================================
    private static List<Ajuste> InteligenciaArtificial() =>
    [
        new Ajuste
        {
            Id = "IACopilot",
            Categoria = "IA e Copilot",
            Risco = Risco.Moderado,
            Icone = "Sparkle20",
            Nome = "Desligar o Copilot do Windows",
            Descricao = "Desativa o Copilot pela política oficial e tira o botão dele da barra de tarefas.",
            Aviso = "O app do Copilot continua instalado. Para removê-lo de vez, use a tela Apps (debloat).",
            ReiniciaExplorer = true,
            Ligar =
            [
                Dword(HKLM, Politicas + @"\WindowsCopilot", "TurnOffWindowsCopilot", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Politicas + @"\WindowsCopilot", "TurnOffWindowsCopilot"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton"),
            ],
        },
        new Ajuste
        {
            Id = "IARecall",
            Categoria = "IA e Copilot",
            Risco = Risco.Seguro,
            Icone = "Camera20",
            Nome = "Desligar o Recall e o \"Clique para Fazer\"",
            Descricao = "Impede o Recall de tirar fotos da tela a cada poucos segundos e desliga o Clique para Fazer. Só existem nos PCs Copilot+; nos outros, o ajuste é inofensivo.",
            Ligar =
            [
                Dword(HKLM, IAdoWindows, "AllowRecallEnablement", 0),
                Dword(HKLM, IAdoWindows, "DisableAIDataAnalysis", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableClickToDo", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, IAdoWindows, "AllowRecallEnablement"),
                ApagarValor(HKLM, IAdoWindows, "DisableAIDataAnalysis"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableClickToDo"),
            ],
        },
        new Ajuste
        {
            Id = "IAAppsWindows",
            Categoria = "IA e Copilot",
            Risco = Risco.Moderado,
            Icone = "Sparkle20",
            Nome = "Sem IA no Bloco de Notas e no Paint",
            Descricao = "Tira os botões de reescrever texto do Bloco de Notas e o Cocriador, o preenchimento generativo e o criador de imagens do Paint.",
            Aviso = "Quem usa esses recursos perde o acesso a eles até desligar o ajuste.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\WindowsNotepad", "DisableAIFeatures", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableCocreator", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableGenerativeFill", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableImageCreator", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\WindowsNotepad", "DisableAIFeatures"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableCocreator"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableGenerativeFill"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableImageCreator"),
            ],
        },
        new Ajuste
        {
            Id = "IAEdge",
            Categoria = "IA e Copilot",
            Risco = Risco.Moderado,
            Icone = "Sparkle20",
            Nome = "Edge sem Copilot e sem barra lateral",
            Descricao = "Esconde a barra lateral do Edge (onde fica o Copilot) e o assistente de escrita com IA.",
            Ligar =
            [
                Dword(HKLM, Edge, "HubsSidebarEnabled", 0),
                Dword(HKLM, Edge, "ComposeEnabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Edge, "HubsSidebarEnabled"),
                ApagarValor(HKLM, Edge, "ComposeEnabled"),
            ],
        },
    ];
}
