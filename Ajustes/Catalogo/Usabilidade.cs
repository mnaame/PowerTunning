using static PowerTuning.Core.Raiz;
using static PowerTuning.Ajustes.Acoes;

namespace PowerTuning.Ajustes.Catalogo;

/// <summary>
/// Domínio USABILIDADE: aparência, notificações, menu de contexto, recursos do sistema
/// e segurança/acesso remoto.
///
/// Critério de risco aqui:
///  - Visual: só muda aparência ou é gosto pessoal (não entra na nota).
///  - Seguro: melhora o uso sem tirar nada que o cliente precise.
///  - Moderado/Cuidado: desliga um recurso que alguém pode usar (impressão, OneDrive...).
/// Itens que só BAIXAM a segurança do PC (SmartScreen, Restauração do Sistema, SMBv2,
/// biometria) não entram: num PC de cliente, o técnico não deve deixar a máquina mais exposta.
/// </summary>
public static class Usabilidade
{
    private const string Avancado = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private const string Conteudo = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
    private const string Explorer = @"Software\Microsoft\Windows\CurrentVersion\Explorer";
    private const string PoliticasExplorer = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer";
    private const string Wer = @"SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting";
    private const string PoliticasBusca = @"SOFTWARE\Policies\Microsoft\Windows\Windows Search";
    private const string SensorArmazenamento = @"SOFTWARE\Policies\Microsoft\Windows\StorageSense";

    // Menu de contexto clássico do Windows 11: este CLSID vazio em HKCU "desliga" o menu novo
    private const string MenuNovo = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";

    // Ícone "Este Computador" na área de trabalho
    private const string IconesAreaDeTrabalho = Explorer + @"\HideDesktopIcons\NewStartPanel";
    private const string EsteComputador = "{20D04FE0-3AEA-1069-A2D8-08002B30309D}";

    // Dicas e sugestões que o Windows mostra no Iniciar, nas Configurações e na tela de bloqueio
    private static readonly string[] Sugestoes =
    [
        "SubscribedContent-338388Enabled", // sugestões no Iniciar
        "SubscribedContent-338389Enabled", // dicas e truques
        "SubscribedContent-353694Enabled", // conteúdo sugerido nas Configurações
        "SubscribedContent-353696Enabled",
        "SoftLandingEnabled",              // "dicas sobre o Windows" em notificação
        "SystemPaneSuggestionsEnabled",
        "RotatingLockScreenOverlayEnabled", // curiosidades na tela de bloqueio
    ];

    public static List<Ajuste> Todos() =>
        [.. Interface(), .. Notificacoes(), .. MenuDeContexto(), .. Sistema(), .. SegurancaEAcesso()];

    // =====================================================================
    //  Interface
    // =====================================================================
    private static List<Ajuste> Interface() =>
    [
        new Ajuste
        {
            Id = "IntExtensoes",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Icone = "DocumentText20",
            Nome = "Mostrar a extensão dos arquivos",
            Descricao = "Exibe \".pdf\", \".exe\", \".docx\" no nome. Além de ajudar no dia a dia, evita cair em golpe do tipo \"fatura.pdf.exe\".",
            Ligar = [Dword(HKCU, Avancado, "HideFileExt", 0)],
            Desligar = [Dword(HKCU, Avancado, "HideFileExt", 1)],
        },
        new Ajuste
        {
            Id = "IntOcultos",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "EyeOff20",
            Nome = "Mostrar arquivos e pastas ocultos",
            Descricao = "Exibe pastas como AppData e ProgramData. Os arquivos protegidos do sistema continuam escondidos.",
            Ligar = [Dword(HKCU, Avancado, "Hidden", 1)],
            Desligar = [Dword(HKCU, Avancado, "Hidden", 2)],
        },
        new Ajuste
        {
            Id = "IntSemRecentes",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Icone = "History20",
            Nome = "Explorer sem arquivos recentes e frequentes",
            Descricao = "O Acesso Rápido e o Início do Explorer deixam de listar o que foi aberto por último. Útil em PC compartilhado.",
            Ligar =
            [
                Dword(HKCU, Explorer, "ShowRecent", 0),
                Dword(HKCU, Explorer, "ShowFrequent", 0),
            ],
            Desligar =
            [
                Dword(HKCU, Explorer, "ShowRecent", 1),
                Dword(HKCU, Explorer, "ShowFrequent", 1),
            ],
        },
        new Ajuste
        {
            // Duas chaves para o mesmo efeito: a opção da pasta (vale em qualquer edição) e a política
            // "Desativar insights baseados em conta..." do gpedit, que a Microsoft documenta só para Pro ou superior
            Id = "IntSemArquivosNuvem",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Icone = "CloudOff20",
            Nome = "Explorer sem arquivos da conta Microsoft",
            Descricao = "O Início do Explorer deixa de buscar na nuvem os arquivos recentes e recomendados da conta Microsoft (Office.com, OneDrive). Os arquivos continuam na nuvem, só não aparecem ali.",
            Ligar =
            [
                Dword(HKCU, Explorer, "ShowCloudFilesInQuickAccess", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "DisableGraphRecentItems", 1),
            ],
            Desligar =
            [
                Dword(HKCU, Explorer, "ShowCloudFilesInQuickAccess", 1),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", "DisableGraphRecentItems"),
            ],
        },
        new Ajuste
        {
            Id = "IntAbrirEsteComputador",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "Desktop20",
            Nome = "Explorer abre em \"Este Computador\"",
            Descricao = "Ao abrir o Explorer (Win + E), aparecem os discos em vez do Início/Acesso Rápido.",
            Ligar = [Dword(HKCU, Avancado, "LaunchTo", 1)],
            Desligar = [Dword(HKCU, Avancado, "LaunchTo", 2)],
        },
        new Ajuste
        {
            Id = "IntIconeComputador",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "Desktop20",
            Nome = "Ícone \"Este Computador\" na área de trabalho",
            Descricao = "Coloca de volta o ícone do computador na área de trabalho, como muitos clientes estão acostumados.",
            ReiniciaExplorer = true,
            Ligar = [Dword(HKCU, IconesAreaDeTrabalho, EsteComputador, 0)],
            Desligar = [ApagarValor(HKCU, IconesAreaDeTrabalho, EsteComputador)],
        },
        new Ajuste
        {
            Id = "IntWidgets",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Icone = "Board20",
            Nome = "Sem Widgets e Notícias na barra de tarefas",
            Descricao = "Desliga o painel de Widgets do Windows 11 e o \"Notícias e Interesses\" do Windows 10: some o clima com notícias e o processo que fica carregando isso em segundo plano.",
            ReiniciaExplorer = true,
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds", "EnableFeeds", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds", "EnableFeeds"),
            ],
        },
        new Ajuste
        {
            Id = "IntFinalizarTarefa",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Icone = "DismissSquare20",
            Nome = "\"Finalizar tarefa\" no botão direito da barra de tarefas",
            Descricao = "Clicando com o botão direito num programa travado na barra de tarefas, aparece a opção de fechá-lo à força, sem abrir o Gerenciador de Tarefas. Só no Windows 11.",
            Ligar = [Dword(HKCU, Avancado + @"\TaskbarDeveloperSettings", "TaskbarEndTask", 1)],
            Desligar = [ApagarValor(HKCU, Avancado + @"\TaskbarDeveloperSettings", "TaskbarEndTask")],
        },
        new Ajuste
        {
            Id = "IntIniciarSemRecomendados",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "Grid20",
            Nome = "Iniciar sem recomendações nem arquivos recentes",
            Descricao = "A área \"Recomendado\" do Iniciar fica vazia: sem arquivos abertos recentemente e sem sugestões de apps.",
            Ligar =
            [
                Dword(HKCU, Avancado, "Start_TrackDocs", 0),
                Dword(HKCU, Avancado, "Start_IrisRecommendations", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, Avancado, "Start_TrackDocs"),
                ApagarValor(HKCU, Avancado, "Start_IrisRecommendations"),
            ],
        },
        new Ajuste
        {
            Id = "IntMenuClassico",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "TextBulletListSquare20",
            Nome = "Menu do botão direito clássico (Windows 11)",
            Descricao = "Volta o menu completo do Windows 10 ao clicar com o botão direito, sem precisar de \"Mostrar mais opções\".",
            ReiniciaExplorer = true,
            Ligar = [Texto(HKCU, MenuNovo + @"\InprocServer32", "", "")],
            Desligar = [ApagarChave(HKCU, MenuNovo)],
        },
        new Ajuste
        {
            Id = "IntBarraEsquerda",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "PanelLeft20",
            Nome = "Ícones da barra de tarefas à esquerda",
            Descricao = "O botão Iniciar e os ícones ficam no canto esquerdo, como no Windows 10.",
            Ligar = [Dword(HKCU, Avancado, "TaskbarAl", 0)],
            Desligar = [Dword(HKCU, Avancado, "TaskbarAl", 1)],
        },
        new Ajuste
        {
            Id = "IntModoEscuro",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "WeatherMoon20",
            Nome = "Modo escuro",
            Descricao = "Windows e apps compatíveis em tema escuro.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 1),
            ],
        },
        new Ajuste
        {
            Id = "IntSemTransparencia",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "Color20",
            Nome = "Sem transparência",
            Descricao = "Barra de tarefas, Iniciar e janelas ficam opacos. Em PC com vídeo integrado fraco, alivia um pouco a placa de vídeo.",
            Ligar = [Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0)],
            Desligar = [Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1)],
        },
        new Ajuste
        {
            Id = "IntSemAnimacoes",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "Flash20",
            Nome = "Sem animação ao minimizar e na barra de tarefas",
            Descricao = "Janelas minimizam e maximizam na hora, sem o efeito de \"voar\" até a barra. Dá sensação de PC mais rápido em máquina fraca.",
            Ligar =
            [
                Texto(HKCU, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0"),
                Dword(HKCU, Avancado, "TaskbarAnimations", 0),
            ],
            Desligar =
            [
                Texto(HKCU, @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "1"),
                Dword(HKCU, Avancado, "TaskbarAnimations", 1),
            ],
        },
        // O mesmo que "Ajustar para obter um melhor desempenho" em Opções de desempenho, mas mantendo
        // as duas caixas que fazem falta: fontes suavizadas (FontSmoothing) e miniaturas (IconsOnly),
        // que por isso NÃO aparecem aqui. Minimizar e barra de tarefas ficam no ajuste acima, para
        // os dois não gravarem os mesmos valores (o backup de um desfaria o outro).
        new Ajuste
        {
            Id = "IntEfeitosVisuais",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "DesignIdeas20",
            Nome = "Efeitos visuais no modo desempenho (mantendo fontes e miniaturas)",
            Descricao = "Desliga sombras, esmaecimentos, menus animados, o arrastar com conteúdo e a espiada da área de trabalho, como a opção " +
                        "\"Ajustar para obter um melhor desempenho\" do Windows, mas deixa as fontes suavizadas e as miniaturas das fotos. " +
                        "Faz diferença em PC sem placa de vídeo ou com pouca memória; em PC bom, quase não muda nada.",
            Aviso = "Parte dos efeitos só some depois de sair e entrar de novo na conta do Windows.",
            ReiniciaExplorer = true,
            Ligar =
            [
                Dword(HKCU, Explorer + @"\VisualEffects", "VisualFXSetting", 3),   // 3 = "Personalizar"
                // Máscara de bits do Windows: menus e listas animados, esmaecimento, sombra do cursor
                Binario(HKCU, @"Control Panel\Desktop", "UserPreferencesMask", "9012038010000000"),
                Texto(HKCU, @"Control Panel\Desktop", "DragFullWindows", "0"),
                Dword(HKCU, Avancado, "ListviewAlphaSelect", 0),
                Dword(HKCU, Avancado, "ListviewShadow", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\DWM", "EnableAeroPeek", 0),
            ],
            Desligar =
            [
                Dword(HKCU, Explorer + @"\VisualEffects", "VisualFXSetting", 0),   // 0 = "Deixar o Windows escolher"
                Binario(HKCU, @"Control Panel\Desktop", "UserPreferencesMask", "9E1E078012000000"),
                Texto(HKCU, @"Control Panel\Desktop", "DragFullWindows", "1"),
                Dword(HKCU, Avancado, "ListviewAlphaSelect", 1),
                Dword(HKCU, Avancado, "ListviewShadow", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\DWM", "EnableAeroPeek", 1),
            ],
        },
        new Ajuste
        {
            Id = "IntModoCompacto",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "TextDensity20",
            Nome = "Explorer em modo compacto",
            Descricao = "Diminui o espaço entre os itens do Explorer: cabem mais arquivos na tela, como no Windows 10.",
            Ligar = [Dword(HKCU, Avancado, "UseCompactMode", 1)],
            Desligar = [Dword(HKCU, Avancado, "UseCompactMode", 0)],
        },
        new Ajuste
        {
            Id = "IntSnap",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "Grid20",
            Nome = "Sem sugestões ao encaixar janelas",
            Descricao = "Ao encaixar uma janela num canto, o Windows não oferece mais as outras janelas para preencher o resto da tela.",
            Ligar = [Dword(HKCU, Avancado, "SnapAssist", 0)],
            Desligar = [Dword(HKCU, Avancado, "SnapAssist", 1)],
        },
        new Ajuste
        {
            Id = "IntBuscaIcone",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "Search20",
            Nome = "Busca da barra de tarefas só como ícone",
            Descricao = "Troca a caixa de pesquisa larga por uma lupa, liberando espaço para os programas abertos. A busca continua igual (clique na lupa ou tecla Windows e digite).",
            ReiniciaExplorer = true,
            // 0 = escondida, 1 = só ícone, 2 = caixa (padrão), 3 = ícone com o nome (Windows 11)
            Ligar = [Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", "SearchboxTaskbarMode", 1)],
            Desligar = [Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", "SearchboxTaskbarMode", 2)],
        },
        new Ajuste
        {
            Id = "IntSemVisaoTarefas",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "TaskListSquareLtr20",
            Nome = "Esconder o botão Visão de Tarefas",
            Descricao = "Tira da barra de tarefas o botão das áreas de trabalho virtuais, que quase ninguém usa. O atalho Windows + Tab continua funcionando.",
            ReiniciaExplorer = true,
            Ligar = [Dword(HKCU, Avancado, "ShowTaskViewButton", 0)],
            Desligar = [Dword(HKCU, Avancado, "ShowTaskViewButton", 1)],
        },
        new Ajuste
        {
            Id = "IntNumLock",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Icone = "Keyboard20",
            Nome = "Num Lock ligado ao iniciar",
            Descricao = "O teclado numérico já começa ligado, inclusive na tela de senha. Evita o \"digitei a senha certa e não entra\" de quem usa números na senha.",
            Aviso = "Com a inicialização rápida ligada, o Windows pode lembrar o estado do último desligamento. Em notebook antigo sem teclado numérico, o Num Lock transforma parte das letras em números.",
            // "2" = Num Lock ligado. HKU\.DEFAULT vale para a tela de senha; HKCU, para a conta.
            Ligar =
            [
                Texto(HKU, @".DEFAULT\Control Panel\Keyboard", "InitialKeyboardIndicators", "2"),
                Texto(HKCU, @"Control Panel\Keyboard", "InitialKeyboardIndicators", "2"),
            ],
            Desligar =
            [
                Texto(HKU, @".DEFAULT\Control Panel\Keyboard", "InitialKeyboardIndicators", "2147483648"),
                Texto(HKCU, @"Control Panel\Keyboard", "InitialKeyboardIndicators", "2147483648"),
            ],
        },
    ];

    // =====================================================================
    //  Notificações
    // =====================================================================
    private static List<Ajuste> Notificacoes() =>
    [
        new Ajuste
        {
            Id = "NotDicasWindows",
            Categoria = "Notificações",
            Risco = Risco.Seguro,
            Icone = "Lightbulb20",
            Nome = "Sem dicas, sugestões e propaganda do Windows",
            Descricao = "Desliga as dicas no Iniciar, as sugestões nas Configurações, as curiosidades na tela de bloqueio, os avisos do OneDrive no Explorer e a tela \"Vamos terminar de configurar seu dispositivo\".",
            Ligar =
            [
                .. Sugestoes.Select(s => Dword(HKCU, Conteudo, s, 0)),
                Dword(HKCU, Avancado, "ShowSyncProviderNotifications", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement", "ScoobeSystemSettingEnabled", 0),
            ],
            Desligar =
            [
                .. Sugestoes.Select(s => ApagarValor(HKCU, Conteudo, s)),
                ApagarValor(HKCU, Avancado, "ShowSyncProviderNotifications"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement", "ScoobeSystemSettingEnabled"),
            ],
        },
        new Ajuste
        {
            Id = "NotTelaBloqueio",
            Categoria = "Notificações",
            Risco = Risco.Seguro,
            Icone = "LockClosed20",
            Nome = "Sem notificações na tela de bloqueio",
            Descricao = "Mensagens e avisos não aparecem com o PC bloqueado, onde qualquer um que passe pode ler.",
            Ligar = [Dword(HKCU, @"Software\Policies\Microsoft\Windows\CurrentVersion\PushNotifications", "NoToastApplicationNotificationOnLockScreen", 1)],
            Desligar = [ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CurrentVersion\PushNotifications", "NoToastApplicationNotificationOnLockScreen")],
        },
        new Ajuste
        {
            Id = "NotTodas",
            Categoria = "Notificações",
            Risco = Risco.Moderado,
            Icone = "AlertOff20",
            Nome = "Desligar todas as notificações de apps",
            Descricao = "Nenhum app mostra balão de notificação. Para PC de uso único (caixa de loja, máquina de produção).",
            Aviso = "Avisos de Email, Teams, WhatsApp e lembretes de agenda também somem.",
            Ligar = [Dword(HKCU, @"Software\Policies\Microsoft\Windows\CurrentVersion\PushNotifications", "NoToastApplicationNotification", 1)],
            Desligar = [ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CurrentVersion\PushNotifications", "NoToastApplicationNotification")],
        },
    ];

    // =====================================================================
    //  Menu de contexto
    // =====================================================================
    private static List<Ajuste> MenuDeContexto() =>
    [
        new Ajuste
        {
            Id = "MenuCopiarMover",
            Categoria = "Menu de contexto",
            Risco = Risco.Visual,
            Icone = "FolderArrowRight20",
            Nome = "\"Copiar para pasta\" e \"Mover para pasta\"",
            Descricao = "Adiciona ao botão direito duas opções que abrem uma janela para escolher o destino. Usa um recurso que já existe dentro do Windows.",
            Ligar =
            [
                Texto(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Copiar para", "", "{C2FBB630-2971-11D1-A18C-00C04FD75D13}"),
                Texto(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Mover para", "", "{C2FBB631-2971-11D1-A18C-00C04FD75D13}"),
            ],
            Desligar =
            [
                ApagarChave(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Copiar para"),
                ApagarChave(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Mover para"),
                // Nomes usados pelas versões até a 0.3
                ApagarChave(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Copy To"),
                ApagarChave(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Move To"),
            ],
        },
        new Ajuste
        {
            Id = "MenuPromptAqui",
            Categoria = "Menu de contexto",
            Risco = Risco.Visual,
            Icone = "WindowConsole20",
            Nome = "\"Abrir Prompt de Comando aqui\"",
            Descricao = "Clicando com o botão direito no fundo de uma pasta, abre o CMD já naquela pasta. Mão na roda no atendimento.",
            Ligar =
            [
                Texto(HKCR, @"Directory\Background\shell\PowerTuningCmd", "", "Abrir Prompt de Comando aqui"),
                Texto(HKCR, @"Directory\Background\shell\PowerTuningCmd", "Icon", "cmd.exe"),
                Texto(HKCR, @"Directory\Background\shell\PowerTuningCmd\command", "", "cmd.exe /s /k pushd \"%V\""),
            ],
            Desligar =
            [
                ApagarChave(HKCR, @"Directory\Background\shell\PowerTuningCmd"),
                ApagarChave(HKCR, @"Directory\Background\shell\OpenCmdHere"), // nome das versões até a 0.3
            ],
        },
        new Ajuste
        {
            Id = "MenuSemTransmitir",
            Categoria = "Menu de contexto",
            Risco = Risco.Visual,
            Icone = "Tv20",
            Nome = "Tirar \"Transmitir para dispositivo\"",
            Descricao = "Remove do botão direito a opção de enviar mídia para TVs, que quase ninguém usa e deixa o menu lento enquanto procura aparelhos.",
            ReiniciaExplorer = true,
            Ligar = [Texto(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{7AD84985-87B4-4a16-BE58-8B72A5B390F7}", "")],
            Desligar = [ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{7AD84985-87B4-4a16-BE58-8B72A5B390F7}")],
        },
    ];

    // =====================================================================
    //  Sistema
    // =====================================================================
    private static List<Ajuste> Sistema() =>
    [
        new Ajuste
        {
            Id = "SisAppsSugeridos",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Icone = "AppsAddIn20",
            Nome = "Windows não instala apps sugeridos sozinho",
            Descricao = "Impede que joguinhos e apps patrocinados (Candy Crush, TikTok...) apareçam instalados do nada. As atualizações da Store continuam normais.",
            Ligar =
            [
                Dword(HKCU, Conteudo, "SilentInstalledAppsEnabled", 0),
                Dword(HKCU, Conteudo, "PreInstalledAppsEnabled", 0),
                Dword(HKCU, Conteudo, "OemPreInstalledAppsEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, Conteudo, "SilentInstalledAppsEnabled"),
                ApagarValor(HKCU, Conteudo, "PreInstalledAppsEnabled"),
                ApagarValor(HKCU, Conteudo, "OemPreInstalledAppsEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures"),
            ],
        },
        new Ajuste
        {
            Id = "SisMinidump",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Icone = "Bug20",
            Nome = "Tela azul gera só o minidump",
            Descricao = "Numa tela azul, o Windows grava um arquivo pequeno (centenas de KB) em vez de um despejo de vários GB. O minidump já basta para descobrir o driver culpado.",
            Ligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\CrashControl", "CrashDumpEnabled", 3)],
            Desligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\CrashControl", "CrashDumpEnabled", 7)],
        },
        new Ajuste
        {
            Id = "SisRelatorioErros",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Icone = "Bug20",
            Nome = "Desligar o Relatório de Erros do Windows",
            Descricao = "Quando um programa trava, o Windows não monta nem envia o relatório para a Microsoft. Fecha mais rápido e não ocupa disco com relatórios.",
            Ligar =
            [
                Dword(HKLM, Wer, "Disabled", 1),
                Dword(HKLM, Wer, "DontSendAdditionalData", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Wer, "Disabled"),
                ApagarValor(HKLM, Wer, "DontSendAdditionalData"),
                // Versões até a 0.3 criavam uma regra de firewall para o relatório de erros
                PS("Remove-NetFirewallRule -DisplayName 'Power Tuning - Bloquear relatorio de erros','Power Tunning - Bloquear relatorio de erros' -ErrorAction SilentlyContinue"),
            ],
        },
        new Ajuste
        {
            Id = "SisMensagensDetalhadas",
            Categoria = "Sistema",
            Risco = Risco.Visual,
            Icone = "TextBulletListSquare20",
            Nome = "Mensagens detalhadas ao ligar e desligar",
            Descricao = "Em vez de só \"Aguarde\", a tela mostra o que o Windows está fazendo (\"Aplicando configurações do usuário\"...). Ajuda a ver onde o PC trava.",
            Ligar = [Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "VerboseStatus", 1)],
            Desligar = [ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "VerboseStatus")],
        },
        new Ajuste
        {
            Id = "SisMenuF8",
            Categoria = "Sistema",
            Risco = Risco.Moderado,
            Icone = "Wrench20",
            Nome = "Menu de inicialização com F8",
            Descricao = "Volta o menu de texto do F8 durante o boot, com Modo de Segurança e \"Última configuração boa\". Ajuda muito quando o Windows não sobe.",
            Aviso = "O boot pode levar 1 ou 2 segundos a mais.",
            Ligar = [Cmd("bcdedit /set {current} bootmenupolicy legacy")],
            Desligar = [Cmd("bcdedit /set {current} bootmenupolicy standard")],
        },
        new Ajuste
        {
            Id = "SisInsider",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Icone = "Beaker20",
            Nome = "Desligar o programa Windows Insider",
            Descricao = "Impede o PC de entrar em versões de teste do Windows e para o serviço do Insider.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", "AllowBuildPreview", 0),
                Servico("wisvc", Desativado),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", "AllowBuildPreview"),
                Servico("wisvc", Manual),
            ],
        },
        new Ajuste
        {
            Id = "SisFax",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Icone = "Print20",
            Nome = "Desligar o serviço de Fax",
            Descricao = "Quase nenhum PC tem modem de fax hoje. Um serviço a menos para iniciar.",
            Ligar = [Servico("Fax", Desativado)],
            Desligar = [Servico("Fax", Manual)],
        },
        new Ajuste
        {
            Id = "SisAssistenteCompatibilidade",
            Categoria = "Sistema",
            Risco = Risco.Moderado,
            Icone = "AppsListDetail20",
            Nome = "Desligar o Assistente de Compatibilidade de Programas",
            Descricao = "Para o serviço que monitora instaladores e programas antigos para sugerir \"modo de compatibilidade\" e mostra avisos depois que eles fecham.",
            Aviso = "Programas muito antigos que dependiam dos ajustes automáticos podem não abrir.",
            Ligar =
            [
                Cmd("sc stop PcaSvc"),
                Servico("PcaSvc", Desativado),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AppCompat", "DisablePCA", 1),
            ],
            Desligar =
            [
                Servico("PcaSvc", Automatico),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AppCompat", "DisablePCA"),
            ],
        },
        // Indexação leve: o serviço WSearch CONTINUA ligado (a busca, o Outlook e outros
        // programas dependem dele); só limitamos QUANDO ele trabalha, por políticas
        // documentadas do Windows Search (search.admx). O "Respeitar o modo de energia"
        // do Windows 11 (RespectPowerModes) ficou de fora: a chave é protegida e só o
        // próprio Windows grava nela.
        new Ajuste
        {
            Id = "SisIndexacaoLeve",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Icone = "Search20",
            Nome = "Indexação da busca mais leve",
            Descricao = "A busca continua funcionando, mas o índice não é montado na bateria, pausa quando o PC está em uso e para quando o disco tem menos de 5 GB livres.",
            Ligar =
            [
                Dword(HKLM, PoliticasBusca, "PreventIndexOnBattery", 1),
                Dword(HKLM, PoliticasBusca, "DisableBackoff", 0),               // 0 = recua quando o usuário está mexendo no PC
                Dword(HKLM, PoliticasBusca, "PreventIndexingLowDiskSpaceMB", 5120),
            ],
            Desligar =
            [
                ApagarValor(HKLM, PoliticasBusca, "PreventIndexOnBattery"),
                ApagarValor(HKLM, PoliticasBusca, "DisableBackoff"),
                ApagarValor(HKLM, PoliticasBusca, "PreventIndexingLowDiskSpaceMB"),
            ],
        },
        // Desligar o serviço inteiro quebra a busca: fica como Cuidado para nunca entrar
        // num preset. Só faz sentido num PC com HD muito lento, ligado à mão.
        new Ajuste
        {
            Id = "SisIndexacao",
            Categoria = "Sistema",
            Risco = Risco.Cuidado,
            Icone = "Search20",
            Nome = "Desligar a indexação da busca",
            Descricao = "Para o serviço Windows Search inteiro. Só vale para PC com HD muito lento; prefira a \"Indexação da busca mais leve\".",
            Aviso = "Quebra a busca: o Iniciar e o Explorer ficam bem mais lentos para achar arquivos, o Outlook não busca dentro dos emails e outros programas que usam o índice param de achar coisas.",
            Ligar =
            [
                Cmd("sc stop WSearch"),
                Servico("WSearch", Desativado),
            ],
            Desligar =
            [
                Servico("WSearch", Automatico),
                Cmd("sc start WSearch"),
            ],
        },
        new Ajuste
        {
            Id = "SisOneDrive",
            Categoria = "Sistema",
            Risco = Risco.Moderado,
            Icone = "Cloud20",
            Nome = "Bloquear o OneDrive",
            Descricao = "O OneDrive para de sincronizar e de abrir com o Windows, e some do painel do Explorer.",
            Aviso = "Pergunte ao cliente antes: quem guarda arquivos no OneDrive deixa de ver as alterações.",
            Ligar = [Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC", 1)],
            Desligar = [ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC")],
        },
        new Ajuste
        {
            Id = "SisSemDriversWU",
            Categoria = "Sistema",
            Risco = Risco.Cuidado,
            Icone = "DeveloperBoard20",
            Nome = "Windows Update não troca drivers",
            Descricao = "O Windows Update deixa de instalar drivers. Use quando ele insiste em trocar um driver de vídeo ou de áudio que funciona por outro que dá problema.",
            Aviso = "Você passa a ser responsável por atualizar os drivers pelo site do fabricante.",
            Ligar = [Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 1)],
            Desligar = [ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate")],
        },
        new Ajuste
        {
            Id = "SisSemImpressao",
            Categoria = "Sistema",
            Risco = Risco.Cuidado,
            Icone = "Print20",
            Nome = "Desligar o spooler de impressão",
            Descricao = "Para PCs que nunca imprimem: tira um serviço que já teve falhas graves de segurança (PrintNightmare).",
            Aviso = "Nenhuma impressora funciona, nem \"Imprimir em PDF\".",
            Ligar =
            [
                Cmd("sc stop Spooler"),
                Servico("Spooler", Desativado),
            ],
            Desligar =
            [
                Servico("Spooler", Automatico),
                Cmd("sc start Spooler"),
            ],
        },
        new Ajuste
        {
            Id = "SisCaminhosLongos",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Icone = "FolderOpen20",
            Nome = "Aceitar caminhos de pasta longos",
            Descricao = "Tira o limite antigo de 260 caracteres no caminho dos arquivos. Resolve o \"nome de arquivo muito longo\" ao copiar ou descompactar pastas profundas (comum em backups, projetos e jogos).",
            Aviso = "Vale para os programas preparados para isso (Explorer, PowerShell, Python, Git...). Programas antigos continuam com o limite.",
            Ligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\FileSystem", "LongPathsEnabled", 1)],
            Desligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\FileSystem", "LongPathsEnabled", 0)],
        },
        new Ajuste
        {
            Id = "SisTelaAzulSemReiniciar",
            Categoria = "Sistema",
            Risco = Risco.Moderado,
            Icone = "ErrorCircle20",
            Nome = "Tela azul fica na tela (sem reiniciar sozinho)",
            Descricao = "Na tela azul, o PC espera em vez de reiniciar na hora. Dá tempo de fotografar o código do erro (o \"Stop code\"), que diz qual driver ou peça causou o problema.",
            Aviso = "O PC fica parado na tela azul até alguém desligar. Não use em PC que precisa voltar sozinho (servidor, caixa de loja).",
            Ligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\CrashControl", "AutoReboot", 0)],
            Desligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\CrashControl", "AutoReboot", 1)],
        },
        new Ajuste
        {
            Id = "SisPastasProcessoSeparado",
            Categoria = "Sistema",
            Risco = Risco.Moderado,
            Icone = "WindowMultiple20",
            Nome = "Janelas de pasta em processo separado",
            Descricao = "As janelas de pasta rodam separadas da barra de tarefas e da área de trabalho. Se uma pasta travar (pendrive com defeito, rede caída), a barra de tarefas não trava junto.",
            Aviso = "Usa um pouco mais de memória (de 20 a 50 MB). Vale para as janelas abertas depois de ligar.",
            Ligar = [Dword(HKCU, Avancado, "SeparateProcess", 1)],
            Desligar = [Dword(HKCU, Avancado, "SeparateProcess", 0)],
        },
        new Ajuste
        {
            Id = "SisSensorArmazenamento",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Icone = "Broom20",
            Nome = "Limpeza automática mensal dos temporários",
            Descricao = "Liga o Sensor de Armazenamento do Windows uma vez por mês, só para os arquivos temporários. Lixeira, Downloads e arquivos do OneDrive NUNCA são tocados.",
            // Políticas oficiais do Sensor de Armazenamento (Policy CSP "Storage"); 0 nos limites = "nunca apagar"
            Ligar =
            [
                Dword(HKLM, SensorArmazenamento, "AllowStorageSenseGlobal", 1),
                Dword(HKLM, SensorArmazenamento, "ConfigStorageSenseGlobalCadence", 30),
                Dword(HKLM, SensorArmazenamento, "AllowStorageSenseTemporaryFilesCleanup", 1),
                Dword(HKLM, SensorArmazenamento, "ConfigStorageSenseRecycleBinCleanupThreshold", 0),
                Dword(HKLM, SensorArmazenamento, "ConfigStorageSenseDownloadsCleanupThreshold", 0),
                Dword(HKLM, SensorArmazenamento, "ConfigStorageSenseCloudContentDehydrationThreshold", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, SensorArmazenamento, "AllowStorageSenseGlobal"),
                ApagarValor(HKLM, SensorArmazenamento, "ConfigStorageSenseGlobalCadence"),
                ApagarValor(HKLM, SensorArmazenamento, "AllowStorageSenseTemporaryFilesCleanup"),
                ApagarValor(HKLM, SensorArmazenamento, "ConfigStorageSenseRecycleBinCleanupThreshold"),
                ApagarValor(HKLM, SensorArmazenamento, "ConfigStorageSenseDownloadsCleanupThreshold"),
                ApagarValor(HKLM, SensorArmazenamento, "ConfigStorageSenseCloudContentDehydrationThreshold"),
            ],
        },
    ];

    // =====================================================================
    //  Segurança e acesso remoto
    // =====================================================================
    private static List<Ajuste> SegurancaEAcesso() =>
    [
        new Ajuste
        {
            Id = "SegAutoExecucao",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Icone = "UsbStick20",
            Nome = "Pendrive não executa nada sozinho",
            Descricao = "Desliga a Execução Automática (AutoRun) em todas as unidades: um pendrive infectado não consegue rodar programa ao ser conectado.",
            Ligar = [Dword(HKLM, PoliticasExplorer, "NoDriveTypeAutoRun", 0xFF)],
            Desligar = [ApagarValor(HKLM, PoliticasExplorer, "NoDriveTypeAutoRun")],
        },
        new Ajuste
        {
            Id = "SegSmb1",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Icone = "ShieldLock20",
            Nome = "Desligar o SMBv1 (compartilhamento antigo)",
            Descricao = "Desliga a versão 1 do compartilhamento de arquivos, porta de entrada do ransomware WannaCry. O compartilhamento normal (SMB 2/3) continua funcionando.",
            Aviso = "Requer reiniciar o PC. Impressoras e NAS muito antigos que só falam SMBv1 deixam de acessar pastas deste PC.",
            Ligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB1", 0)],
            Desligar = [ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB1")],
        },
        new Ajuste
        {
            Id = "SegAssistenciaRemota",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Icone = "PersonSupport20",
            Nome = "Desligar a Assistência Remota do Windows",
            Descricao = "Fecha o convite de Assistência Remota (msra), muito usado em golpe de \"suporte técnico\" por telefone. AnyDesk, RustDesk e TeamViewer não são afetados.",
            Ligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", 0)],
            Desligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", 1)],
        },
        new Ajuste
        {
            Id = "SegRegistroRemoto",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Icone = "ShieldLock20",
            Nome = "Desligar o Registro Remoto",
            Descricao = "Garante que ninguém na rede consiga ler ou alterar o registro deste PC à distância.",
            Ligar =
            [
                Cmd("sc stop RemoteRegistry"),
                Servico("RemoteRegistry", Desativado),
            ],
            Desligar = [Servico("RemoteRegistry", Manual)],
        },
        new Ajuste
        {
            Id = "SegLoginAposAtualizacao",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Icone = "LockClosed20",
            Nome = "Não entrar sozinho depois de atualizar",
            Descricao = "Depois de reiniciar por atualização, o Windows espera a senha em vez de entrar e abrir os programas sozinho.",
            Ligar = [Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "DisableAutomaticRestartSignOn", 1)],
            Desligar = [ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "DisableAutomaticRestartSignOn")],
        },
        new Ajuste
        {
            Id = "SegScriptsWindows",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Moderado,
            Icone = "CodeBlock20",
            Nome = "Bloquear scripts .vbs e .js do Windows Script Host",
            Descricao = "Arquivos .vbs/.js que chegam por email ou download deixam de rodar com clique duplo. É um caminho clássico de vírus.",
            Aviso = "Alguns programas antigos e scripts de logon de empresa usam VBScript e vão parar de funcionar.",
            Ligar = [Dword(HKLM, @"SOFTWARE\Microsoft\Windows Script Host\Settings", "Enabled", 0)],
            Desligar = [ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows Script Host\Settings", "Enabled")],
        },
        new Ajuste
        {
            Id = "SegWpbt",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Moderado,
            Icone = "DeveloperBoard20",
            Nome = "Bloquear programas instalados pela BIOS (WPBT)",
            Descricao = "Algumas placas-mãe instalam programas do fabricante pelo firmware a cada formatação (Armoury Crate, Lenovo Vantage...). Aqui o Windows ignora esses programas.",
            Aviso = "Utilitários do fabricante que vêm por esse caminho deixam de se instalar sozinhos.",
            Ligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager", "DisableWpbtExecution", 1)],
            Desligar = [ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager", "DisableWpbtExecution")],
        },
        new Ajuste
        {
            Id = "SegSemVbs",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Cuidado,
            Icone = "ShieldDismiss20",
            Nome = "Desligar a segurança baseada em virtualização (VBS)",
            Descricao = "Desliga o VBS e a Integridade de Memória. Em alguns jogos isso rende alguns quadros por segundo a mais.",
            Aviso = "Reduz a proteção contra drivers maliciosos. Requer reiniciar. Use só em PC dedicado a jogos e com o cliente ciente.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity"),
                ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled"),
                // Versões até a 0.3 também desligavam o hipervisor; "auto" é o padrão do Windows
                Cmd("bcdedit /set hypervisorlaunchtype auto"),
            ],
        },
        new Ajuste
        {
            Id = "SegBloqueioPua",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Icone = "ShieldCheckmark20",
            Nome = "Bloqueio de programas indesejados (PUA)",
            Descricao = "O Microsoft Defender passa a barrar adwares, barras de navegador, \"otimizadores\" falsos e instaladores que trazem \"brindes\". É a configuração \"Bloqueio de aplicativos potencialmente indesejados\" da Segurança do Windows.",
            Aviso = "Só funciona com o Defender como antivírus. Com outro antivírus, o Windows ignora este ajuste.",
            // Configuração comum do Defender (não é política): o cliente continua podendo mudar na Segurança do Windows.
            // O valor do registro é protegido pelo Windows: só lemos para saber o estado.
            Ligar =
            [
                PS("Set-MpPreference -PUAProtection Enabled"),
                Conferir(HKLM, @"SOFTWARE\Microsoft\Windows Defender", "PUAProtection", "1"),
            ],
            Desligar = [PS("Set-MpPreference -PUAProtection Disabled")],
        },
        new Ajuste
        {
            Id = "SegEdgePua",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Moderado,
            Icone = "ArrowDownload20",
            Nome = "Edge bloqueia downloads indesejados",
            Descricao = "O SmartScreen do Edge passa a bloquear downloads de programas de baixa reputação (adwares, instaladores com \"brindes\"), mesmo com outro antivírus no PC.",
            Aviso = "É uma política: o Edge passa a mostrar \"Seu navegador é gerenciado pela sua organização\". Explique ao cliente que é só esta proteção.",
            Ligar = [Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", "SmartScreenPuaEnabled", 1)],
            Desligar = [ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", "SmartScreenPuaEnabled")],
        },
    ];
}
