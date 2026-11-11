using static PowerTuning.Core.Raiz;
using static PowerTuning.Ajustes.Acoes;

namespace PowerTuning.Ajustes.Catalogo;

/// <summary>
/// Domínio DESEMPENHO: velocidade do sistema, jogos, resposta ao uso e energia.
///
/// Critério para entrar aqui: ter efeito real e mensurável, e poder ser desfeito.
/// Mitos conhecidos (HPET, "dynamic tick", desligar o Prefetch, LargeSystemCache,
/// mexer em prioridade do lsass) ficaram de fora de propósito: no Windows 10/11 eles
/// não ajudam e às vezes atrapalham.
///
/// Quando um passo só pode ser feito por comando (powercfg, fsutil), gravamos também o
/// valor de registro que o comando altera. Assim o app consegue LER se o ajuste está
/// ligado, em vez de depender só do estado salvo.
/// </summary>
public static class Desempenho
{
    private const string Prioridade = @"SYSTEM\CurrentControlSet\Control\PriorityControl";
    private const string Jogos = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
    private const string TarefaJogos = Jogos + @"\Tasks\Games";
    private const string Memoria = @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters";
    private const string Energia = @"SYSTEM\CurrentControlSet\Control\Power";
    private const string PlanoAtivo = @"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes";
    private const string Desktop = @"Control Panel\Desktop";
    private const string Explorer = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer";

    // GUIDs dos planos de energia que vêm com o Windows
    private const string PlanoEquilibrado = "381b4222-f694-41f0-9685-ff5bb260df2e";
    private const string PlanoAltoDesempenho = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";

    // Configuração "Suspensão seletiva de USB" do plano de energia (subgrupo USB)
    private const string SuspensaoUsb = "2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226";

    // Plano do Power Tuning: GUID fixo e próprio, para o app sempre achar (e apagar) o plano dele
    private const string PlanoPowerTuning = "5a3f0c1e-7d2b-4e8a-9c61-0b7e2d4f9a10";
    // Modelo "Desempenho Máximo" (Ultimate Performance), escondido no Windows 10/11
    private const string PlanoDesempenhoMaximo = "e9a42b02-d5df-448d-aa00-03f14749eb61";

    /// <summary>
    /// O que o plano do Power Tuning configura, na tomada (AC) e na bateria (DC).
    /// Formato do powercfg: subgrupo, configuração, valor (os nomes curtos são documentados pela Microsoft).
    /// </summary>
    private static readonly string[] ConfiguracoesDoPlano =
    [
        "SUB_VIDEO VIDEOIDLE 0",              // desligar a tela: nunca
        "SUB_SLEEP STANDBYIDLE 0",            // suspender: nunca
        "SUB_SLEEP HIBERNATEIDLE 0",          // hibernar sozinho: nunca
        "SUB_DISK DISKIDLE 0",                // desligar o HD: nunca
        "SUB_PROCESSOR PROCTHROTTLEMIN 100",  // processador: estado mínimo 100%
        "SUB_PROCESSOR PROCTHROTTLEMAX 100",  // processador: estado máximo 100%
        "SUB_PROCESSOR SYSCOOLPOL 1",         // resfriamento ativo: ventilador antes de reduzir a frequência
        "SUB_PROCESSOR CPMINCORES 100",       // nenhum núcleo "estacionado"
        "SUB_PROCESSOR PERFBOOSTMODE 2",      // turbo agressivo
        "SUB_PROCESSOR PERFEPP 0",            // preferência de energia: desempenho
        "SUB_PCIEXPRESS ASPM 0",              // PCI Express (placa de vídeo, NVMe) sem economia
        SuspensaoUsb + " 0",                  // USB sem suspensão seletiva
        "19cbb8fa-5279-450e-9fac-8a3d5fedd0c1 12bbebe6-58d6-4636-95bb-3217ef867c1a 0", // Wi-Fi: desempenho máximo
    ];

    /// <summary>
    /// Cria (se preciso), configura e ativa o plano do Power Tuning. Antes, guarda o plano que estava
    /// ativo em plano-anterior.txt, para o "Desligar" voltar exatamente para ele.
    /// Uma configuração que o PC não tem (ex.: Wi-Fi num PC só com cabo) é pulada sem erro.
    /// </summary>
    private static string ScriptLigarPlano() =>
        $"$nosso = '{PlanoPowerTuning}'; $arq = Join-Path $env:LOCALAPPDATA 'PowerTuning\\plano-anterior.txt'; " +
        "$ativo = [regex]::Match((powercfg /getactivescheme | Out-String), '[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}').Value; " +
        "if ($ativo -and $ativo -ne $nosso) { New-Item -ItemType Directory -Force (Split-Path $arq) | Out-Null; Set-Content -Path $arq -Value $ativo }; " +
        "powercfg /query $nosso *> $null; " +
        "if ($LASTEXITCODE -ne 0) { " +
        $"  powercfg /duplicatescheme {PlanoDesempenhoMaximo} $nosso *> $null; " +
        $"  if ($LASTEXITCODE -ne 0) {{ powercfg /duplicatescheme {PlanoAltoDesempenho} $nosso *> $null }}; " +
        "  if ($LASTEXITCODE -ne 0) { throw 'Não foi possível criar o plano de energia.' } }; " +
        "powercfg /changename $nosso 'Power Tuning - Desempenho máximo' 'Criado pelo Power Tuning: tela e suspensão nunca desligam, processador sempre no máximo.'; " +
        "foreach ($c in @(" + string.Join(",", ConfiguracoesDoPlano.Select(c => $"'{c}'")) + ")) { " +
        "  $p = $c -split ' '; powercfg /setacvalueindex $nosso $p[0] $p[1] $p[2] *> $null; powercfg /setdcvalueindex $nosso $p[0] $p[1] $p[2] *> $null }; " +
        "powercfg /setactive $nosso; if ($LASTEXITCODE -ne 0) { throw 'Não foi possível ativar o plano de energia.' }";

    /// <summary>Volta para o plano que estava ativo antes (ou o Equilibrado) e apaga o plano do Power Tuning.</summary>
    private static string ScriptDesligarPlano() =>
        $"$nosso = '{PlanoPowerTuning}'; $arq = Join-Path $env:LOCALAPPDATA 'PowerTuning\\plano-anterior.txt'; $volta = '{PlanoEquilibrado}'; " +
        "if (Test-Path $arq) { $a = (Get-Content $arq -Raw).Trim(); powercfg /query $a *> $null; if ($LASTEXITCODE -eq 0) { $volta = $a } }; " +
        "powercfg /setactive $volta; powercfg /delete $nosso *> $null; Remove-Item $arq -ErrorAction SilentlyContinue; exit 0";

    public static List<Ajuste> Todos() => [.. Sistema(), .. ParaJogos(), .. RespostaAoUso(), .. DeEnergia()];

    // =====================================================================
    //  Desempenho do sistema
    // =====================================================================
    private static List<Ajuste> Sistema() =>
    [
        new Ajuste
        {
            Id = "DesPrioridadePrimeiroPlano",
            Categoria = "Desempenho",
            Risco = Risco.Seguro,
            Icone = "WindowArrowUp20",
            Nome = "Mais tempo de CPU para o programa em uso",
            Descricao = "O programa da janela ativa recebe fatias de processador mais curtas e 3 vezes mais frequentes que os de segundo plano. A sensação é de um PC mais \"esperto\" ao trocar de janela.",
            Ligar =
            [
                Dword(HKLM, Prioridade, "Win32PrioritySeparation", 0x26),
            ],
            Desligar =
            [
                Dword(HKLM, Prioridade, "Win32PrioritySeparation", 0x2),
            ],
        },
        new Ajuste
        {
            Id = "DesAppsSegundoPlano",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Icone = "Apps20",
            Nome = "Apps da Store não rodam em segundo plano",
            Descricao = "Apps da Microsoft Store (Clima, Notícias, Fotos...) só funcionam quando estão abertos. Economiza memória e bateria.",
            Aviso = "Apps como Email, Calendário e Link para o Celular deixam de avisar com eles fechados.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsRunInBackground", 2),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsRunInBackground"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled"),
            ],
        },
        new Ajuste
        {
            Id = "DesNtfsUltimoAcesso",
            Categoria = "Desempenho",
            Risco = Risco.Seguro,
            Icone = "HardDrive20",
            Nome = "NTFS não grava a data de último acesso",
            Descricao = "Cada arquivo aberto deixa de gerar uma gravação extra no disco só para anotar quando foi lido. Ajuda principalmente em HD.",
            Aviso = "Requer reiniciar o PC.",
            Ligar =
            [
                Cmd("fsutil behavior set disablelastaccess 1"),
                // 0x80000001 = "desligado, definido pelo usuário" (o mesmo valor que o fsutil grava)
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\FileSystem", "NtfsDisableLastAccessUpdate", 0x80000001),
            ],
            Desligar =
            [
                // 2 = "gerenciado pelo sistema", o padrão do Windows 10/11
                Cmd("fsutil behavior set disablelastaccess 2"),
            ],
        },
        new Ajuste
        {
            Id = "DesSysMain",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Icone = "HardDrive20",
            Nome = "Desligar o SysMain (Superfetch)",
            Descricao = "Para o serviço que pré-carrega programas na memória. Use em PC com HD mecânico que vive com o disco em 100%.",
            Aviso = "Em PC com SSD não há ganho, e os programas podem abrir um pouco mais devagar.",
            Ligar =
            [
                Cmd("sc stop SysMain"),
                Servico("SysMain", Desativado),
            ],
            Desligar =
            [
                Servico("SysMain", Automatico),
                Cmd("sc start SysMain"),
            ],
        },
        new Ajuste
        {
            Id = "DesAgruparServicos",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Icone = "TaskListLtr20",
            Nome = "Agrupar serviços em menos processos (svchost)",
            Descricao = "Com 4 GB ou mais de RAM, o Windows separa cada serviço num svchost.exe próprio. Aqui o limite passa a ser a RAM do PC, e os serviços voltam a dividir processos: 50 a 80 processos a menos.",
            Aviso = "Requer reiniciar o PC. Se um serviço travar, pode levar junto os outros do mesmo grupo.",
            Ligar =
            [
                // O limite é a RAM total em KB, arredondada para cima: abaixo dele, o Windows agrupa
                PS("$kb = [math]::Ceiling((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB) * 1MB; " +
                   "Set-ItemProperty -Path 'HKLM:\\SYSTEM\\CurrentControlSet\\Control' -Name SvcHostSplitThresholdInKB -Value ([uint32]$kb) -Type DWord"),
            ],
            Desligar =
            [
                // 3670016 KB (3,5 GB) é o valor que o Windows usa de fábrica
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control", "SvcHostSplitThresholdInKB", 3670016),
            ],
        },
    ];

    // =====================================================================
    //  Jogos
    // =====================================================================
    private static List<Ajuste> ParaJogos() =>
    [
        new Ajuste
        {
            Id = "JogModoJogo",
            Categoria = "Jogos",
            Risco = Risco.Seguro,
            Icone = "Games20",
            Nome = "Modo de Jogo ligado",
            Descricao = "Com um jogo aberto, o Windows adia atualizações e tarefas de fundo e dá prioridade ao jogo. Já vem ligado no Windows 11; aqui garantimos que ninguém desligou.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\GameBar", "AutoGameModeEnabled"),
            ],
        },
        new Ajuste
        {
            Id = "JogAgendamentoGpu",
            Categoria = "Jogos",
            Risco = Risco.Seguro,
            Icone = "DeveloperBoard20",
            Nome = "Agendamento de GPU acelerado por hardware",
            Descricao = "A própria placa de vídeo organiza a fila de trabalho dela, o que reduz a latência. Precisa de placa e driver compatíveis (GeForce 10 / Radeon 5000 em diante).",
            Aviso = "Requer reiniciar o PC. Com placa antiga, o Windows simplesmente ignora.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 1),
            ],
        },
        new Ajuste
        {
            Id = "JogJogosEmJanela",
            Categoria = "Jogos",
            Risco = Risco.Seguro,
            Icone = "Window20",
            Nome = "Otimizações para jogos em janela",
            Descricao = "Jogos DirectX 10/11 em janela ou tela cheia sem bordas passam a usar o modo de apresentação moderno: menos atraso e suporte a taxa de atualização variável.",
            Ligar =
            [
                Texto(HKCU, @"Software\Microsoft\DirectX\UserGpuPreferences", "DirectXUserGlobalSettings", "SwapEffectUpgradeEnable=1;"),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\DirectX\UserGpuPreferences", "DirectXUserGlobalSettings"),
            ],
        },
        new Ajuste
        {
            Id = "JogMultimidia",
            Categoria = "Jogos",
            Risco = Risco.Moderado,
            Icone = "Games20",
            Nome = "Prioridade de jogos no agendador multimídia",
            Descricao = "O serviço que organiza áudio e vídeo (MMCSS) reserva menos CPU para tarefas de fundo e marca os jogos como prioridade alta.",
            Aviso = "Em PC fraco, música ou chamada de voz rodando junto com o jogo pode picotar.",
            Ligar =
            [
                Dword(HKLM, Jogos, "SystemResponsiveness", 10),
                Dword(HKLM, TarefaJogos, "Priority", 6),
                Texto(HKLM, TarefaJogos, "Scheduling Category", "High"),
                Texto(HKLM, TarefaJogos, "SFIO Priority", "High"),
            ],
            Desligar =
            [
                Dword(HKLM, Jogos, "SystemResponsiveness", 20),
                Dword(HKLM, TarefaJogos, "Priority", 2),
                Texto(HKLM, TarefaJogos, "Scheduling Category", "Medium"),
                Texto(HKLM, TarefaJogos, "SFIO Priority", "Normal"),
            ],
        },
        new Ajuste
        {
            Id = "JogTimerGlobal",
            Categoria = "Jogos",
            Risco = Risco.Moderado,
            Icone = "Timer20",
            Nome = "Precisão de timer para todos os programas",
            Descricao = "No Windows 11, quando um jogo pede um timer mais preciso, só ele recebe. Aqui o pedido volta a valer para o sistema inteiro, o que estabiliza o tempo de quadro em alguns jogos.",
            Aviso = "Requer reiniciar o PC. Gasta um pouco mais de bateria em notebook.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests"),
            ],
        },
        new Ajuste
        {
            Id = "JogGravacaoFundo",
            Categoria = "Jogos",
            Risco = Risco.Seguro,
            Icone = "Record20",
            Nome = "Sem gravação de jogo em segundo plano",
            Descricao = "Desliga a captura do Xbox Game Bar, que pode ficar gravando os últimos minutos de jogo e consumir GPU e disco. A Game Bar continua abrindo (Win + G).",
            Aviso = "O atalho Win + Alt + R para gravar a tela deixa de funcionar.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0),
                Dword(HKCU, @"System\GameConfigStore", "GameDVR_Enabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled"),
                Dword(HKCU, @"System\GameConfigStore", "GameDVR_Enabled", 1),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR"),
            ],
        },
    ];

    // =====================================================================
    //  Resposta e uso
    // =====================================================================
    private static List<Ajuste> RespostaAoUso() =>
    [
        new Ajuste
        {
            Id = "RespMenus",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Icone = "Timer20",
            Nome = "Menus e dicas aparecem mais rápido",
            Descricao = "Diminui a espera antes de abrir um submenu (de 400 para 100 ms) e antes de mostrar a dica de um item (de 400 para 200 ms).",
            Ligar =
            [
                Texto(HKCU, Desktop, "MenuShowDelay", "100"),
                Texto(HKCU, @"Control Panel\Mouse", "MouseHoverTime", "200"),
            ],
            Desligar =
            [
                Texto(HKCU, Desktop, "MenuShowDelay", "400"),
                Texto(HKCU, @"Control Panel\Mouse", "MouseHoverTime", "400"),
            ],
        },
        new Ajuste
        {
            Id = "RespEncerrarTravados",
            Categoria = "Resposta e uso",
            Risco = Risco.Moderado,
            Icone = "Power20",
            Nome = "Desligar sem esperar programa travado",
            Descricao = "Ao desligar ou reiniciar, o Windows fecha sozinho programas que não respondem, em vez de mostrar a tela \"Este app está impedindo o desligamento\".",
            Aviso = "Um programa com arquivo não salvo é fechado sem perguntar.",
            Ligar =
            [
                Texto(HKCU, Desktop, "AutoEndTasks", "1"),
                Texto(HKCU, Desktop, "HungAppTimeout", "3000"),
                Texto(HKCU, Desktop, "WaitToKillAppTimeout", "5000"),
            ],
            Desligar =
            [
                ApagarValor(HKCU, Desktop, "AutoEndTasks"),
                ApagarValor(HKCU, Desktop, "HungAppTimeout"),
                ApagarValor(HKCU, Desktop, "WaitToKillAppTimeout"),
            ],
        },
        new Ajuste
        {
            Id = "RespAtalhos",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Icone = "Link20",
            Nome = "Atalho quebrado não procura o arquivo pela rede",
            Descricao = "Quando o destino de um atalho sumiu, o Windows avisa na hora em vez de travar o Explorer procurando o arquivo no disco e em pastas de rede.",
            Ligar =
            [
                Dword(HKCU, Explorer, "NoResolveSearch", 1),
                Dword(HKCU, Explorer, "NoResolveTrack", 1),
                Dword(HKCU, Explorer, "LinkResolveIgnoreLinkInfo", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, Explorer, "NoResolveSearch"),
                ApagarValor(HKCU, Explorer, "NoResolveTrack"),
                ApagarValor(HKCU, Explorer, "LinkResolveIgnoreLinkInfo"),
            ],
        },
        new Ajuste
        {
            Id = "RespTeclasAderentes",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Icone = "Keyboard20",
            Nome = "Sem aviso de Teclas de Aderência",
            Descricao = "Apertar Shift 5 vezes (ou segurar o Shift direito) deixa de abrir o aviso de Teclas de Aderência e de Filtragem, um clássico no meio de jogos. Os recursos continuam nas Configurações de Acessibilidade.",
            Ligar =
            [
                Texto(HKCU, @"Control Panel\Accessibility\StickyKeys", "Flags", "506"),
                Texto(HKCU, @"Control Panel\Accessibility\Keyboard Response", "Flags", "122"),
                Texto(HKCU, @"Control Panel\Accessibility\ToggleKeys", "Flags", "58"),
            ],
            Desligar =
            [
                Texto(HKCU, @"Control Panel\Accessibility\StickyKeys", "Flags", "510"),
                Texto(HKCU, @"Control Panel\Accessibility\Keyboard Response", "Flags", "126"),
                Texto(HKCU, @"Control Panel\Accessibility\ToggleKeys", "Flags", "62"),
            ],
        },
        new Ajuste
        {
            Id = "RespMouse",
            Categoria = "Resposta e uso",
            Risco = Risco.Visual,
            Icone = "CursorClick20",
            Nome = "Mouse sem aceleração",
            Descricao = "Desmarca \"Aprimorar a precisão do ponteiro\": o cursor anda sempre a mesma distância para o mesmo movimento da mão. Preferido em jogos de tiro.",
            Ligar =
            [
                Texto(HKCU, @"Control Panel\Mouse", "MouseSpeed", "0"),
                Texto(HKCU, @"Control Panel\Mouse", "MouseThreshold1", "0"),
                Texto(HKCU, @"Control Panel\Mouse", "MouseThreshold2", "0"),
            ],
            Desligar =
            [
                Texto(HKCU, @"Control Panel\Mouse", "MouseSpeed", "1"),
                Texto(HKCU, @"Control Panel\Mouse", "MouseThreshold1", "6"),
                Texto(HKCU, @"Control Panel\Mouse", "MouseThreshold2", "10"),
            ],
        },
        new Ajuste
        {
            Id = "RespTeclado",
            Categoria = "Resposta e uso",
            Risco = Risco.Visual,
            Icone = "Keyboard20",
            Nome = "Repetição de tecla mais rápida",
            Descricao = "Segurando uma tecla, a repetição começa logo (atraso mínimo) e na velocidade máxima. Bom para quem programa ou edita muito texto.",
            Ligar =
            [
                Texto(HKCU, @"Control Panel\Keyboard", "KeyboardDelay", "0"),
                Texto(HKCU, @"Control Panel\Keyboard", "KeyboardSpeed", "31"),
            ],
            Desligar =
            [
                Texto(HKCU, @"Control Panel\Keyboard", "KeyboardDelay", "1"),
                Texto(HKCU, @"Control Panel\Keyboard", "KeyboardSpeed", "31"),
            ],
        },
    ];

    // =====================================================================
    //  Energia
    // =====================================================================
    private static List<Ajuste> DeEnergia() =>
    [
        // Até a v0.6 este ajuste só trocava para o "Alto desempenho" do Windows. O Id continua o mesmo
        // (os backups são guardados pelo Id), e agora ele cria um plano próprio, já todo configurado.
        new Ajuste
        {
            Id = "EnePlanoAltoDesempenho",
            Categoria = "Energia",
            Risco = Risco.Moderado,
            Icone = "Flash20",
            Nome = "Plano de energia Power Tuning (desempenho máximo)",
            Descricao = "Cria e ativa o plano \"Power Tuning - Desempenho máximo\", baseado no Desempenho Máximo do Windows: " +
                        "processador sempre a 100%, sem núcleos estacionados e com turbo agressivo; tela, suspensão e HD nunca desligam; " +
                        "PCI Express, USB e Wi-Fi sem economia. O ganho é na resposta (menos travadinhas), não em FPS. " +
                        "Desligar volta para o plano que estava antes e apaga o do Power Tuning.",
            Aviso = "Esquenta mais e gasta mais energia. Tela e suspensão nunca desligam, nem na bateria: em notebook, desligue o ajuste quando terminar de usar.",
            Ligar =
            [
                PS(ScriptLigarPlano()),
                // Só para o app saber se o plano dele é o ativo. A chave é protegida (nem o admin grava):
                // quem grava é o powercfg acima, por isso aqui é só leitura
                Conferir(HKLM, PlanoAtivo, "ActivePowerScheme", PlanoPowerTuning),
            ],
            Desligar =
            [
                PS(ScriptDesligarPlano()),
            ],
        },
        new Ajuste
        {
            Id = "EneInicioRapido",
            Categoria = "Energia",
            Risco = Risco.Seguro,
            Icone = "Power20",
            Nome = "Desligar a inicialização rápida",
            Descricao = "Com ela ligada, \"Desligar\" na verdade hiberna o núcleo do Windows: drivers e atualizações pendentes não reiniciam de verdade e o \"tempo ligado\" nunca zera. Resolve muitos problemas estranhos de driver e de dual boot.",
            Aviso = "Ligar o PC pode levar alguns segundos a mais. \"Reiniciar\" não muda.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 1),
            ],
        },
        new Ajuste
        {
            Id = "EneHibernacao",
            Categoria = "Energia",
            Risco = Risco.Moderado,
            Icone = "HardDrive20",
            Nome = "Desligar a hibernação",
            Descricao = "Apaga o arquivo hiberfil.sys, que ocupa no C: de 40% a 75% da RAM (6 a 12 GB num PC com 16 GB).",
            Aviso = "Some a opção Hibernar e também a inicialização rápida. Em notebook que fica dias fechado, deixe ligada.",
            Ligar =
            [
                Cmd("powercfg /hibernate off"),
                Dword(HKLM, Energia, "HibernateEnabled", 0),
            ],
            Desligar =
            [
                Cmd("powercfg /hibernate on"),
            ],
        },
        new Ajuste
        {
            Id = "EneUsbSuspensao",
            Categoria = "Energia",
            Risco = Risco.Moderado,
            Icone = "UsbStick20",
            Nome = "Portas USB não entram em economia",
            Descricao = "Desliga a \"suspensão seletiva de USB\" no plano de energia atual. Resolve mouse, teclado, headset e adaptador Wi-Fi USB que desconectam ou demoram a responder.",
            Aviso = "Em notebook, gasta um pouco mais de bateria. Vale para o plano ativo no momento.",
            Ligar =
            [
                Cmd($"powercfg /setacvalueindex SCHEME_CURRENT {SuspensaoUsb} 0"),
                Cmd($"powercfg /setdcvalueindex SCHEME_CURRENT {SuspensaoUsb} 0"),
                Cmd("powercfg /setactive SCHEME_CURRENT"),
            ],
            Desligar =
            [
                Cmd($"powercfg /setacvalueindex SCHEME_CURRENT {SuspensaoUsb} 1"),
                Cmd($"powercfg /setdcvalueindex SCHEME_CURRENT {SuspensaoUsb} 1"),
                Cmd("powercfg /setactive SCHEME_CURRENT"),
            ],
        },
        new Ajuste
        {
            Id = "EneSemLimitacao",
            Categoria = "Energia",
            Risco = Risco.Moderado,
            Icone = "Gauge20",
            Nome = "Sem limitação de energia para programas de fundo",
            Descricao = "O Windows deixa de \"frear\" programas que ele considera de segundo plano (Power Throttling). Ajuda renderizações e compactações longas com a janela minimizada.",
            Aviso = "Em notebook, a bateria dura menos e o aparelho esquenta mais.",
            Ligar =
            [
                Dword(HKLM, Energia + @"\PowerThrottling", "PowerThrottlingOff", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Energia + @"\PowerThrottling", "PowerThrottlingOff"),
            ],
        },
        new Ajuste
        {
            Id = "EneSemRedeDormindo",
            Categoria = "Energia",
            Risco = Risco.Seguro,
            Icone = "BatterySaver20",
            Nome = "Notebook sem internet enquanto dorme (na bateria)",
            Descricao = "Com a tampa fechada e fora da tomada, o notebook para de usar a rede para sincronizar e-mails e atualizações. É a causa mais comum de \"fechei o notebook com bateria cheia e abri descarregado e quente\".",
            Aviso = "Só faz efeito em notebooks com \"Modern Standby\" (a maioria dos fabricados a partir de 2020). Na tomada nada muda.",
            // Política oficial "Permitir conectividade de rede durante o modo de espera conectado (na bateria)"
            Ligar = [Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9", "DCSettingIndex", 0)],
            Desligar = [ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Power\PowerSettings\f15576e8-98b7-4186-b944-eafa664402d9", "DCSettingIndex")],
        },
        new Ajuste
        {
            Id = "JogBotaoXboxSemGameBar",
            Categoria = "Jogos",
            Risco = Risco.Seguro,
            Icone = "XboxController20",
            Nome = "Botão Xbox do controle não abre a Game Bar",
            Descricao = "O botão central do controle deixa de abrir a Xbox Game Bar por cima do jogo. Útil para quem usa o botão no Steam (Big Picture) ou em emuladores. A Game Bar continua abrindo pelo Windows + G.",
            Ligar = [Dword(HKCU, @"Software\Microsoft\GameBar", "UseNexusForGameBarEnabled", 0)],
            Desligar = [Dword(HKCU, @"Software\Microsoft\GameBar", "UseNexusForGameBarEnabled", 1)],
        },
    ];
}
