// ===========================================================================
//  ARQUIVO GERADO AUTOMATICAMENTE a partir das listas de ajustes do RyTuneX
//  (github.com/rayenghanmi/RyTuneX, licença AGPL-3.0), convertidas para o
//  formato do Power Tunning. Nomes e descrições foram escritos em português.
//
//  Pode editar à vontade (ex.: corrigir um valor). Para ajustes NOVOS seus,
//  prefira o arquivo MeusAjustes.cs, que fica separado e organizado.
// ===========================================================================
using static PowerTunning.Core.Raiz;
using static PowerTunning.Ajustes.Acoes;

namespace PowerTunning.Ajustes.Catalogo;

public static class CatalogoRyTuneX
{
    public static List<Ajuste> Todos() =>
    [
        new Ajuste
        {
            Id = "OptimizeNTFS",
            Categoria = "Desempenho",
            Risco = Risco.Seguro,
            Nome = @"Otimizar o NTFS",
            Descricao = @"Desliga o registro de último acesso e os nomes curtos 8.3, e reserva mais espaço para a MFT. Menos gravações no disco a cada arquivo aberto.",
            Aviso = @"Requer reiniciar o PC.",
            Ligar =
            [
                Cmd(@"fsutil behavior set disablelastaccess 1"),
                Cmd(@"fsutil behavior set disable8dot3 1"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\FileSystem", @"NtfsMftZoneReservation", 2),
            ],
            Desligar =
            [
                Cmd(@"fsutil behavior set disablelastaccess 0"),
                Cmd(@"fsutil behavior set disable8dot3 0"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\FileSystem", @"NtfsMftZoneReservation", 1),
            ],
        },
        new Ajuste
        {
            Id = "PrioritizeForegroundApplications",
            Categoria = "Desempenho",
            Risco = Risco.Seguro,
            Nome = @"Priorizar o programa em primeiro plano",
            Descricao = @"Dá fatias de CPU maiores e variáveis para a janela que você está usando (Win32PrioritySeparation = 42).",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\PriorityControl", @"Win32PrioritySeparation", 42),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\PriorityControl", @"Win32PrioritySeparation", 2),
            ],
        },
        new Ajuste
        {
            Id = "SystemProfile",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = @"Otimizar perfil multimídia do sistema",
            Descricao = @"Reserva menos CPU para tarefas de fundo, dá prioridade alta a jogos, ajusta prioridades de processos do sistema e bloqueia executáveis de telemetria (CompatTelRunner, DeviceCensus) via IFEO.",
            Aviso = @"Requer reiniciar o PC.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", @"SystemResponsiveness", 10),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", @"NoLazyMode", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", @"AlwaysOn", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", @"NetworkThrottlingIndex", 0xFFFFFFFF),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", @"GPU Priority", 8),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", @"Priority", 8),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", @"Scheduling Category", @"High"),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", @"SFIO Priority", @"High"),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Low Latency", @"GPU Priority", 8),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Low Latency", @"Priority", 8),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Low Latency", @"Scheduling Category", @"High"),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Low Latency", @"SFIO Priority", @"High"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", @"HwSchMode", 2),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\CompatTelRunner.exe", @"Debugger", @"%windir%\System32\taskkill.exe"),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\DeviceCensus.exe", @"Debugger", @"%windir%\System32\taskkill.exe"),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\AggregatorHost.exe", @"Debugger", @"%windir%\System32\taskkill.exe"),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\BingChatInstaller.exe", @"Debugger", @"%windir%\System32\taskkill.exe"),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\BGAUpsell.exe", @"Debugger", @"%windir%\System32\taskkill.exe"),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\BCILauncher.exe", @"Debugger", @"%windir%\System32\taskkill.exe"),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\FeatureLoader.exe", @"Debugger", @"%windir%\System32\taskkill.exe"),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\SearchIndexer.exe\PerfOptions", @"CpuPriorityClass", 5),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\ctfmon.exe\PerfOptions", @"CpuPriorityClass", 5),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\fontdrvhost.exe\PerfOptions", @"CpuPriorityClass", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\fontdrvhost.exe\PerfOptions", @"IoPriority", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\lsass.exe\PerfOptions", @"CpuPriorityClass", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\sihost.exe\PerfOptions", @"CpuPriorityClass", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\sihost.exe\PerfOptions", @"IoPriority", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", @"SystemResponsiveness", 20),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", @"NoLazyMode"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", @"AlwaysOn"),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", @"NetworkThrottlingIndex", 10),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", @"GPU Priority", 2),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", @"Priority", 2),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", @"Scheduling Category", @"Medium"),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Games", @"SFIO Priority", @"Normal"),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Low Latency", @"GPU Priority", 2),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Low Latency", @"Priority", 2),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Low Latency", @"Scheduling Category", @"Medium"),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile\Tasks\Low Latency", @"SFIO Priority", @"Normal"),
                ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", @"HwSchMode"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\CompatTelRunner.exe", @"Debugger"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\DeviceCensus.exe", @"Debugger"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\AggregatorHost.exe", @"Debugger"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\BingChatInstaller.exe", @"Debugger"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\BGAUpsell.exe", @"Debugger"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\BCILauncher.exe", @"Debugger"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\FeatureLoader.exe", @"Debugger"),
                ApagarChave(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\SearchIndexer.exe\PerfOptions"),
                ApagarChave(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\ctfmon.exe\PerfOptions"),
                ApagarChave(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\fontdrvhost.exe\PerfOptions"),
                ApagarChave(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\lsass.exe\PerfOptions"),
                ApagarChave(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\sihost.exe\PerfOptions"),
            ],
        },
        new Ajuste
        {
            Id = "BackgroundApps",
            Categoria = "Desempenho",
            Risco = Risco.Seguro,
            Nome = @"Bloquear apps em segundo plano",
            Descricao = @"Impede apps da Microsoft Store de rodarem escondidos e reduz rotinas de fundo do Office e do Explorer.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", @"GlobalUserDisabled", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", @"BackgroundAppGlobalToggle", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", @"LetAppsRunInBackground", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\ClickToRun\OverRide", @"DisableLogManagement", 1),
                Texto(HKLM, @"SOFTWARE\Microsoft\Office\ClickToRun\Configuration", @"TimerInterval", @"900000"),
                Dword(HKLM, @"Software\Microsoft\Windows\CurrentVersion\Policies\System", @"MSAOptional", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoPublishingWizard", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoWebServices", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoOnlinePrintsWizard", 1),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", @"GlobalUserDisabled", 0),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", @"BackgroundAppGlobalToggle"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", @"LetAppsRunInBackground"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\ClickToRun\OverRide", @"DisableLogManagement"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Office\ClickToRun\Configuration", @"TimerInterval"),
                ApagarValor(HKLM, @"Software\Microsoft\Windows\CurrentVersion\Policies\System", @"MSAOptional"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoPublishingWizard"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoWebServices"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoOnlinePrintsWizard"),
            ],
        },
        new Ajuste
        {
            Id = "PowerThrottling",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = @"Desativar limitação de energia (Power Throttling)",
            Descricao = @"Impede o Windows de reduzir a CPU de programas em segundo plano para economizar energia.",
            Aviso = @"Em notebook, consome mais bateria.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", @"PowerThrottlingOff", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\USB\AutomaticSurpriseRemoval", @"AttemptRecoveryFromUsbPowerDrain", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", @"PowerThrottlingOff"),
                ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control\USB\AutomaticSurpriseRemoval", @"AttemptRecoveryFromUsbPowerDrain"),
            ],
        },
        new Ajuste
        {
            Id = "GlobalTimerResolution",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = @"Permitir resolução global do temporizador",
            Descricao = @"Volta ao comportamento antigo do Windows em que um programa pode pedir timer de alta precisão para o sistema todo (menor latência em jogos).",
            Aviso = @"Requer reiniciar o PC.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", @"GlobalTimerResolutionRequests", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", @"GlobalTimerResolutionRequests"),
            ],
        },
        new Ajuste
        {
            Id = "HPET",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = @"Usar o timer de plataforma otimizado (HPET)",
            Descricao = @"Remove o uso forçado do HPET e ativa o 'platform tick' pelo bcdedit, buscando menor latência de timer.",
            Aviso = @"Requer reiniciar o PC. Altera o BCD (bcdedit).",
            Ligar =
            [
                Cmd(@"bcdedit /deletevalue useplatformclock"),
                Cmd(@"bcdedit /set useplatformtick yes"),
            ],
            Desligar =
            [
                Cmd(@"bcdedit /set useplatformclock true"),
                Cmd(@"bcdedit /deletevalue useplatformtick"),
            ],
        },
        new Ajuste
        {
            Id = "DynamicTick",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = @"Desativar o tique dinâmico",
            Descricao = @"Mantém o timer do sistema em ritmo constante, o que pode reduzir oscilações de latência.",
            Aviso = @"Requer reiniciar o PC. Em notebook, consome mais bateria.",
            Ligar =
            [
                Cmd(@"bcdedit /set disabledynamictick yes"),
            ],
            Desligar =
            [
                Cmd(@"bcdedit /deletevalue disabledynamictick"),
            ],
        },
        new Ajuste
        {
            Id = "SysMain",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = @"Desativar o SysMain (Superfetch)",
            Descricao = @"Para o serviço que pré-carrega na RAM os programas que você mais usa. Útil em SSD; em HDD pode deixar a abertura de programas mais lenta.",
            Ligar =
            [
                Servico("SysMain", Desativado),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", @"EnableSuperfetch", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", @"SfTracingState", 1),
            ],
            Desligar =
            [
                Servico("SysMain", Automatico),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", @"EnableSuperfetch", 1),
                ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", @"SfTracingState"),
            ],
        },
        new Ajuste
        {
            Id = "Prefetch",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = @"Desativar Prefetch e Superfetch",
            Descricao = @"Desliga o pré-carregamento de arquivos de inicialização de programas. Faz pouca diferença em SSD.",
            Aviso = @"Requer reiniciar o PC.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", @"EnablePrefetcher", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", @"EnableSuperfetch", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", @"EnablePrefetcher", 3),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters", @"EnableSuperfetch", 3),
            ],
        },
        new Ajuste
        {
            Id = "LargeSystemCache",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = @"Usar cache grande do sistema",
            Descricao = @"Reserva mais RAM para cache de arquivos. Ajuda servidores de arquivos; em PC comum pode tirar memória dos programas.",
            Aviso = @"Requer reiniciar o PC.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", @"LargeSystemCache", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", @"LargeSystemCache", 0),
            ],
        },
        new Ajuste
        {
            Id = "NDU",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = @"Desativar o monitor de uso de rede (NDU)",
            Descricao = @"Desliga o serviço que contabiliza dados por app, conhecido por vazar memória em alguns PCs.",
            Aviso = @"O Gerenciador de Tarefas deixa de mostrar uso de rede por app.",
            Ligar =
            [
                Servico("Ndu", Desativado),
            ],
            Desligar =
            [
                Servico("Ndu", Automatico),
            ],
        },
        new Ajuste
        {
            Id = "PageFileEncryption",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = @"Desativar criptografia do arquivo de paginação",
            Descricao = @"Para de criptografar o pagefile, economizando um pouco de CPU.",
            Aviso = @"Requer reiniciar o PC.",
            Ligar =
            [
                Cmd(@"fsutil behavior set encryptpagingfile 0"),
            ],
            Desligar =
            [
                Cmd(@"fsutil behavior set encryptpagingfile 1"),
            ],
        },
        new Ajuste
        {
            Id = "Hibernation",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = @"Desativar hibernação",
            Descricao = @"Desliga a hibernação e a inicialização rápida, liberando o arquivo hiberfil.sys (vários GB no disco C:).",
            Aviso = @"Notebooks deixam de hibernar com bateria fraca.",
            Ligar =
            [
                Cmd(@"powercfg -h off"),
                Dword(HKLM, @"System\CurrentControlSet\Control\Power", @"PlatformAoAcOverride", 0),
            ],
            Desligar =
            [
                Cmd(@"powercfg -h on"),
                ApagarValor(HKLM, @"System\CurrentControlSet\Control\Power", @"PlatformAoAcOverride"),
            ],
        },
        new Ajuste
        {
            Id = "GamingMode",
            Categoria = "Jogos",
            Risco = Risco.Seguro,
            Nome = @"Modo de Jogo + agendamento de GPU por hardware",
            Descricao = @"Liga o Modo de Jogo do Windows e o agendamento de GPU acelerado por hardware (HAGS).",
            Aviso = @"Requer reiniciar o PC.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", @"HwSchMode", 2),
                Dword(HKCU, @"Software\Microsoft\GameBar", @"AllowAutoGameMode", 1),
                Dword(HKCU, @"Software\Microsoft\GameBar", @"AutoGameModeEnabled", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", @"HwSchMode", 1),
                Dword(HKCU, @"Software\Microsoft\GameBar", @"AllowAutoGameMode", 0),
                Dword(HKCU, @"Software\Microsoft\GameBar", @"AutoGameModeEnabled", 0),
            ],
        },
        new Ajuste
        {
            Id = "FullscreenOptimizations",
            Categoria = "Jogos",
            Risco = Risco.Seguro,
            Nome = @"Manter otimizações de tela cheia",
            Descricao = @"Deixa o Windows aplicar as otimizações de tela cheia nos jogos (comportamento padrão). Desligue se algum jogo engasgar em tela cheia.",
            Ligar =
            [
                Dword(HKCU, @"System\GameConfigStore", @"GameDVR_DXGIHonorFSEWindowsCompatible", 0),
                Dword(HKCU, @"System\GameConfigStore", @"GameDVR_FSEBehavior", 0),
                Dword(HKCU, @"System\GameConfigStore", @"GameDVR_FSEBehaviorMode", 0),
                Dword(HKCU, @"System\GameConfigStore", @"GameDVR_HonorUserFSEBehaviorMode", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"System\GameConfigStore", @"GameDVR_DXGIHonorFSEWindowsCompatible", 1),
                Dword(HKCU, @"System\GameConfigStore", @"GameDVR_FSEBehavior", 2),
                Dword(HKCU, @"System\GameConfigStore", @"GameDVR_FSEBehaviorMode", 2),
                Dword(HKCU, @"System\GameConfigStore", @"GameDVR_HonorUserFSEBehaviorMode", 1),
            ],
        },
        new Ajuste
        {
            Id = "GameBar",
            Categoria = "Jogos",
            Risco = Risco.Seguro,
            Nome = @"Desativar a Xbox Game Bar e gravação",
            Descricao = @"Desliga a barra de jogos, a gravação em segundo plano (Game DVR) e captura de áudio/cursor.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\Dwm", @"OverlayTestMode", 5),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\GameDVr", @"AppCaptureEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\GameDVr", @"AudioCaptureEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\GameDVr", @"CursorCaptureEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\GameBar", @"UseNexusForGameBarEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\GameBar", @"ShowStartupPanel", 0),
                Dword(HKCU, @"System\GameConfigStore", @"GameDVR_Enabled", 0),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\GameDVr", @"AllowGameDVR", 0),
                Cmd(@"sc stop GameInputSvc"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\GameInputSvc", @"Start", 4),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\GameInput\GameInput Service Start"" /disable"),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\GameInput\GameInput Rediscovery"" /disable"),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\GameDVR\StartDVR"" /disable"),
                Dword(HKCU, @"Software\AMD\Cn", @"EnableMetricsService", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\GameDVr", @"AppCaptureEnabled", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\GameDVr", @"AudioCaptureEnabled", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\GameDVr", @"CursorCaptureEnabled", 1),
                Dword(HKCU, @"Software\Microsoft\GameBar", @"UseNexusForGameBarEnabled", 1),
                Dword(HKCU, @"Software\Microsoft\GameBar", @"ShowStartupPanel", 1),
                Dword(HKCU, @"System\GameConfigStore", @"GameDVR_Enabled", 1),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\GameDVr", @"AllowGameDVR", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\GameInputSvc", @"Start", 3),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\GameInput\GameInput Service Start"" /enable"),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\GameInput\GameInput Rediscovery"" /enable"),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\GameDVR\StartDVR"" /enable"),
                ApagarValor(HKCU, @"Software\AMD\Cn", @"EnableMetricsService"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\Dwm", @"OverlayTestMode"),
            ],
        },
        new Ajuste
        {
            Id = "MenuShowDelay",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Nome = @"Menus sem atraso",
            Descricao = @"Remove a espera de 400 ms para abrir submenus.",
            Aviso = @"Vale depois de sair e entrar na conta.",
            Ligar =
            [
                Texto(HKCU, @"Control Panel\Desktop", @"MenuShowDelay", @"0"),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Control Panel\Desktop", @"MenuShowDelay"),
            ],
        },
        new Ajuste
        {
            Id = "MouseHoverTime",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Nome = @"Dicas de foco instantâneas",
            Descricao = @"Zera o tempo que o mouse precisa ficar parado para mostrar dicas e pré-visualizações.",
            Aviso = @"Vale depois de sair e entrar na conta.",
            Ligar =
            [
                Texto(HKCU, @"Control Panel\Mouse", @"MouseHoverTime", @"0"),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Control Panel\Mouse", @"MouseHoverTime"),
            ],
        },
        new Ajuste
        {
            Id = "KeyboardLatency",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Nome = @"Teclado com repetição mais rápida",
            Descricao = @"Coloca o atraso de repetição de tecla no mínimo e a velocidade no máximo.",
            Aviso = @"Vale depois de sair e entrar na conta.",
            Ligar =
            [
                Texto(HKCU, @"Control Panel\Keyboard", @"KeyboardDelay", @"0"),
                Texto(HKCU, @"Control Panel\Keyboard", @"KeyboardSpeed", @"31"),
                Texto(HKU, @".DEFAULT\Control Panel\Keyboard", @"KeyboardDelay", @"0"),
                Texto(HKU, @".DEFAULT\Control Panel\Keyboard", @"KeyboardSpeed", @"31"),
            ],
            Desligar =
            [
                Texto(HKCU, @"Control Panel\Keyboard", @"KeyboardDelay", @"1"),
                Texto(HKCU, @"Control Panel\Keyboard", @"KeyboardSpeed", @"31"),
                Texto(HKU, @".DEFAULT\Control Panel\Keyboard", @"KeyboardDelay", @"1"),
                Texto(HKU, @".DEFAULT\Control Panel\Keyboard", @"KeyboardSpeed", @"31"),
            ],
        },
        new Ajuste
        {
            Id = "MouseAcceleration",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Nome = @"Desativar aceleração do mouse",
            Descricao = @"Movimento do cursor 1:1 com o mouse ('Aumentar a precisão do ponteiro' desligado).",
            Aviso = @"Vale depois de sair e entrar na conta.",
            Ligar =
            [
                Texto(HKCU, @"Control Panel\Mouse", @"MouseSpeed", @"0"),
                Texto(HKCU, @"Control Panel\Mouse", @"MouseThreshold1", @"0"),
                Texto(HKCU, @"Control Panel\Mouse", @"MouseThreshold2", @"0"),
            ],
            Desligar =
            [
                Texto(HKCU, @"Control Panel\Mouse", @"MouseSpeed", @"1"),
                Texto(HKCU, @"Control Panel\Mouse", @"MouseThreshold1", @"6"),
                Texto(HKCU, @"Control Panel\Mouse", @"MouseThreshold2", @"10"),
            ],
        },
        new Ajuste
        {
            Id = "AutoComplete",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Nome = @"Desativar autocompletar do Explorer",
            Descricao = @"Para de completar e sugerir caminhos ao digitar na barra de endereço e na caixa Executar.",
            Ligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoComplete", @"Append Completion"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoComplete", @"AutoSuggest"),
            ],
            Desligar =
            [
                Texto(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoComplete", @"Append Completion", @"yes"),
                Texto(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoComplete", @"AutoSuggest", @"yes"),
            ],
        },
        new Ajuste
        {
            Id = "WindowShake",
            Categoria = "Resposta e uso",
            Risco = Risco.Visual,
            Nome = @"Desativar 'sacudir para minimizar'",
            Descricao = @"Impede que sacudir uma janela minimize todas as outras.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"DisallowShaking", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"DisallowShaking"),
            ],
        },
        new Ajuste
        {
            Id = "TaskTimeouts",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Nome = @"Fechar programas travados mais rápido",
            Descricao = @"Encerra automaticamente programas que não respondem e reduz a espera ao desligar.",
            Aviso = @"Programas que demoram para salvar podem ser fechados antes de terminar.",
            Ligar =
            [
                Texto(HKCU, @"Control Panel\Desktop", @"AutoEndTasks", @"1"),
                Texto(HKCU, @"Control Panel\Desktop", @"HungAppTimeout", @"1000"),
                Texto(HKCU, @"Control Panel\Desktop", @"WaitToKillAppTimeout", @"2000"),
                Texto(HKCU, @"Control Panel\Desktop", @"LowLevelHooksTimeout", @"1000"),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Control Panel\Desktop", @"AutoEndTasks"),
                ApagarValor(HKCU, @"Control Panel\Desktop", @"HungAppTimeout"),
                ApagarValor(HKCU, @"Control Panel\Desktop", @"WaitToKillAppTimeout"),
                ApagarValor(HKCU, @"Control Panel\Desktop", @"LowLevelHooksTimeout"),
            ],
        },
        new Ajuste
        {
            Id = "ServiceTimeouts",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Nome = @"Desligar o PC mais rápido",
            Descricao = @"Reduz para 2 segundos a espera por serviços ao desligar o Windows.",
            Ligar =
            [
                Texto(HKLM, @"SYSTEM\CurrentControlSet\Control", @"WaitToKillServiceTimeout", @"2000"),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control", @"WaitToKillServiceTimeout"),
            ],
        },
        new Ajuste
        {
            Id = "LowDiskSpaceChecks",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Nome = @"Desativar aviso de pouco espaço em disco",
            Descricao = @"Para de mostrar o balão de 'espaço em disco insuficiente'.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoLowDiskSpaceChecks", 1),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoLowDiskSpaceChecks", 0),
            ],
        },
        new Ajuste
        {
            Id = "LinkResolve",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Nome = @"Não procurar atalhos quebrados",
            Descricao = @"Impede o Windows de vasculhar a rede e o disco tentando consertar atalhos cujo destino sumiu.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"LinkResolveIgnoreLinkInfo", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoResolveSearch", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoResolveTrack", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoInternetOpenWith", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"LinkResolveIgnoreLinkInfo"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoResolveSearch"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoResolveTrack"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"NoInternetOpenWith"),
            ],
        },
        new Ajuste
        {
            Id = "StickyKeys",
            Categoria = "Resposta e uso",
            Risco = Risco.Seguro,
            Nome = @"Desativar Teclas de Aderência",
            Descricao = @"Desliga os atalhos de acessibilidade (5x Shift, segurar Shift direito) que interrompem jogos e digitação.",
            Ligar =
            [
                Texto(HKCU, @"Control Panel\Accessibility\StickyKeys", @"Flags", @"506"),
                Texto(HKCU, @"Control Panel\Accessibility\Keyboard Response", @"Flags", @"122"),
                Texto(HKCU, @"Control Panel\Accessibility\ToggleKeys", @"Flags", @"58"),
                Texto(HKU, @".DEFAULT\Control Panel\Accessibility\StickyKeys", @"Flags", @"506"),
                Texto(HKU, @".DEFAULT\Control Panel\Accessibility\Keyboard Response", @"Flags", @"122"),
                Texto(HKU, @".DEFAULT\Control Panel\Accessibility\ToggleKeys", @"Flags", @"58"),
            ],
            Desligar =
            [
                Texto(HKCU, @"Control Panel\Accessibility\StickyKeys", @"Flags", @"510"),
                Texto(HKCU, @"Control Panel\Accessibility\Keyboard Response", @"Flags", @"126"),
                Texto(HKCU, @"Control Panel\Accessibility\ToggleKeys", @"Flags", @"62"),
                Texto(HKU, @".DEFAULT\Control Panel\Accessibility\StickyKeys", @"Flags", @"510"),
                Texto(HKU, @".DEFAULT\Control Panel\Accessibility\Keyboard Response", @"Flags", @"126"),
                Texto(HKU, @".DEFAULT\Control Panel\Accessibility\ToggleKeys", @"Flags", @"62"),
            ],
        },
        new Ajuste
        {
            Id = "CrashDump",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Tela azul gera minidump pequeno",
            Descricao = @"Configura o Windows para gravar apenas um minidump (alguns KB) quando der tela azul, em vez do despejo completo.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\CrashControl", @"CrashDumpEnabled", 3),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control\CrashControl", @"CrashDumpEnabled"),
            ],
        },
        new Ajuste
        {
            Id = "LegacyBootMenu",
            Categoria = "Sistema",
            Risco = Risco.Moderado,
            Nome = @"Menu de inicialização clássico (F8)",
            Descricao = @"Troca o menu azul de recuperação pelo menu de texto clássico, acessível com F8 antes do Windows carregar.",
            Aviso = @"Altera o BCD (bcdedit).",
            Ligar =
            [
                Cmd(@"bcdedit /set bootmenupolicy legacy"),
            ],
            Desligar =
            [
                Cmd(@"bcdedit /set bootmenupolicy standard"),
            ],
        },
        new Ajuste
        {
            Id = "SystemRestore",
            Categoria = "Sistema",
            Risco = Risco.Cuidado,
            Nome = @"Desativar a Restauração do Sistema",
            Descricao = @"Para de criar pontos de restauração automaticamente.",
            Aviso = @"Você perde a rede de segurança para desfazer instalações e drivers.",
            Ligar =
            [
                Cmd(@"sc stop VSS"),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore", @"DisableSR", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore", @"DisableConfig", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore", @"DisableSR"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore", @"DisableConfig"),
                Cmd(@"sc start VSS"),
            ],
        },
        new Ajuste
        {
            Id = "StoreUpdates",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Bloquear apps patrocinados e download automático da Store",
            Descricao = @"Impede a instalação silenciosa de apps sugeridos (jogos, redes sociais) e o download automático de atualizações da Microsoft Store.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SilentInstalledAppsEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", @"DisableSoftLanding", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"PreInstalledAppsEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsConsumerFeatures", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"OemPreInstalledAppsEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\WindowsStore", @"AutoDownload", 2),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"ContentDeliveryAllowed", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContentEnabled", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"FeatureManagementEnabled", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"RemediationRequired", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"PreInstalledAppsEverEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-280815Enabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-314563Enabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-202914Enabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-280810Enabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-280811Enabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SilentInstalledAppsEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", @"DisableSoftLanding"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"PreInstalledAppsEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsConsumerFeatures"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"OemPreInstalledAppsEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\WindowsStore", @"AutoDownload"),
                ApagarValor(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"ContentDeliveryAllowed"),
                ApagarValor(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContentEnabled"),
                ApagarValor(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"FeatureManagementEnabled"),
                ApagarValor(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"RemediationRequired"),
                ApagarValor(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"PreInstalledAppsEverEnabled"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-280815Enabled"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-314563Enabled"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-202914Enabled"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-280810Enabled"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-280811Enabled"),
            ],
        },
        new Ajuste
        {
            Id = "OneDrive",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Bloquear o OneDrive",
            Descricao = @"Ativa a política que impede o OneDrive de sincronizar arquivos.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\OneDrive", @"DisableFileSyncNGSC", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\OneDrive", @"DisableFileSyncNGSC"),
            ],
        },
        new Ajuste
        {
            Id = "Drivers",
            Categoria = "Sistema",
            Risco = Risco.Cuidado,
            Nome = @"Não instalar drivers pelo Windows Update",
            Descricao = @"Impede o Windows Update de trocar seus drivers sozinho.",
            Aviso = @"Você passa a ser responsável por atualizar drivers (útil quando o Windows instala versão errada).",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", @"ExcludeWUDriversInQualityUpdate", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", @"ExcludeWUDriversInQualityUpdate", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\Update\ExcludeWUDriversInQualityUpdate", @"value", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\Update", @"ExcludeWUDriversInQualityUpdate", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Update", @"ExcludeWUDriversInQualityUpdate", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Device Metadata", @"PreventDeviceMetadataFromNetwork", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching", @"SearchOrderConfig", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching", @"DontSearchWindowsUpdate", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", @"ExcludeWUDriversInQualityUpdate", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", @"ExcludeWUDriversInQualityUpdate", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\Update\ExcludeWUDriversInQualityUpdate", @"value", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\Update", @"ExcludeWUDriversInQualityUpdate", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Update", @"ExcludeWUDriversInQualityUpdate", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Device Metadata", @"PreventDeviceMetadataFromNetwork", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching", @"SearchOrderConfig", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching", @"DontSearchWindowsUpdate", 0),
            ],
        },
        new Ajuste
        {
            Id = "VerboseLogon",
            Categoria = "Sistema",
            Risco = Risco.Visual,
            Nome = @"Mensagens detalhadas ao ligar/desligar",
            Descricao = @"Mostra o que o Windows está fazendo ('Aplicando política de grupo...') nas telas de entrada e saída. Ótimo para diagnosticar lentidão.",
            Ligar =
            [
                Dword(HKLM, @"Software\Microsoft\Windows\CurrentVersion\Policies\System", @"VerboseStatus", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"Software\Microsoft\Windows\CurrentVersion\Policies\System", @"VerboseStatus", 0),
            ],
        },
        new Ajuste
        {
            Id = "CompatibilityAssistant",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Desativar o Assistente de Compatibilidade",
            Descricao = @"Para o serviço que monitora programas antigos e sugere modos de compatibilidade.",
            Ligar =
            [
                Cmd(@"sc stop PcaSvc"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\PcaSvc", @"Start", 4),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisableEngine", 1),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"AITEnable", 0),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisablePCA", 1),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisableUAR", 1),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisableInventory", 1),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"SbEnable", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\ScheduledDiagnostics", @"EnabledExecution", 0),
            ],
            Desligar =
            [
                Servico("PcaSvc", Automatico),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisableEngine"),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"AITEnable"),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisablePCA"),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisableUAR"),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisableInventory"),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"SbEnable"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\ScheduledDiagnostics", @"EnabledExecution"),
            ],
        },
        new Ajuste
        {
            Id = "InsiderService",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Desativar o programa Windows Insider",
            Descricao = @"Desliga o serviço Insider e esconde a página de builds de teste.",
            Ligar =
            [
                Cmd(@"sc stop wisvc"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\wisvc", @"Start", 4),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", @"AllowBuildPreview", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", @"EnableConfigFlighting", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", @"EnableExperimentation", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\WindowsSelfHost\UI\Visibility", @"HideInsiderPage", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\wisvc", @"Start", 3),
                Cmd(@"sc start wisvc"),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", @"AllowBuildPreview", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", @"EnableConfigFlighting", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", @"EnableExperimentation", 1),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\WindowsSelfHost\UI\Visibility", @"HideInsiderPage"),
            ],
        },
        new Ajuste
        {
            Id = "FaxService",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Desativar o serviço de Fax",
            Descricao = @"Desliga o serviço de fax do Windows.",
            Ligar =
            [
                Cmd(@"sc stop Fax"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\Fax", @"Start", 4),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\Fax", @"Start", 3),
            ],
        },
        new Ajuste
        {
            Id = "PrintService",
            Categoria = "Sistema",
            Risco = Risco.Cuidado,
            Nome = @"Desativar o spooler de impressão",
            Descricao = @"Desliga o serviço de impressão. Fecha a brecha 'PrintNightmare' em PCs que não imprimem.",
            Aviso = @"Nenhuma impressora vai funcionar, nem 'Imprimir em PDF'.",
            Ligar =
            [
                Servico("Spooler", Desativado),
            ],
            Desligar =
            [
                Servico("Spooler", Automatico),
            ],
        },
        new Ajuste
        {
            Id = "HomeGroup",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Desativar o Grupo Doméstico",
            Descricao = @"Desliga os serviços de Grupo Doméstico (recurso removido do Windows atual).",
            Ligar =
            [
                Cmd(@"sc stop HomeGroupListener"),
                Cmd(@"sc stop HomeGroupProvider"),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\HomeGroup", @"DisableHomeGroup", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\HomeGroupListener", @"Start", 4),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\HomeGroupProvider", @"Start", 4),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\HomeGroupListener", @"Start", 2),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\HomeGroupProvider", @"Start", 2),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\HomeGroup", @"DisableHomeGroup"),
                Cmd(@"sc start HomeGroupListener"),
                Cmd(@"sc start HomeGroupProvider"),
            ],
        },
        new Ajuste
        {
            Id = "Search",
            Categoria = "Sistema",
            Risco = Risco.Moderado,
            Nome = @"Desativar o serviço de indexação (Windows Search)",
            Descricao = @"Para o indexador de arquivos. Economiza disco e CPU, mas a busca do Iniciar e do Outlook fica lenta.",
            Ligar =
            [
                Cmd(@"sc stop WSearch"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\WSearch", @"Start", 4),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\WSearch", @"Start", 2),
                Cmd(@"sc start WSearch"),
            ],
        },
        new Ajuste
        {
            Id = "Biometrics",
            Categoria = "Sistema",
            Risco = Risco.Cuidado,
            Nome = @"Desativar biometria",
            Descricao = @"Desliga o serviço de biometria (impressão digital, reconhecimento facial).",
            Aviso = @"O Windows Hello por digital ou rosto para de funcionar.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Biometrics", @"Enabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Biometrics", @"Enabled"),
            ],
        },
        new Ajuste
        {
            Id = "WPBT",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Nome = @"Bloquear programas do firmware (WPBT)",
            Descricao = @"Impede que a BIOS/UEFI injete programas do fabricante no Windows a cada inicialização.",
            Aviso = @"Requer reiniciar o PC.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager", @"DisableWpbtExecution", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager", @"DisableWpbtExecution", 0),
            ],
        },
        new Ajuste
        {
            Id = "RemoteAssistance",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Nome = @"Desativar Assistência Remota",
            Descricao = @"Desliga o recurso que permite alguém se conectar para te ajudar via convite do Windows. Não afeta AnyDesk/TeamViewer.",
            Ligar =
            [
                Dword(HKLM, @"System\CurrentControlSet\Control\Remote Assistance", @"fAllowToGetHelp", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"System\CurrentControlSet\Control\Remote Assistance", @"fAllowToGetHelp"),
            ],
        },
        new Ajuste
        {
            Id = "RemoteRegistry",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Nome = @"Desativar Registro Remoto",
            Descricao = @"Impede que outros computadores da rede leiam ou alterem o registro deste PC.",
            Aviso = @"Algumas ferramentas de inventário corporativo usam esse serviço.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\RemoteRegistry", @"Start", 4),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\RemoteRegistry", @"Start", 3),
            ],
        },
        new Ajuste
        {
            Id = "SmartScreen",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Cuidado,
            Nome = @"Desativar o SmartScreen",
            Descricao = @"Desliga o filtro que avisa sobre programas e downloads desconhecidos.",
            Aviso = @"Reduz a proteção contra malware. Não recomendado.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Attachments", @"SaveZoneInformation", 1),
                Dword(HKLM, @"Software\Microsoft\Windows\CurrentVersion\Policies\Attachments", @"ScanWithAntiVirus", 1),
                Texto(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"ShellSmartScreenLevel", @"Warn"),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"EnableSmartScreen", 0),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer", @"SmartScreenEnabled", @"Off"),
                Dword(HKLM, @"SOFTWARE\Microsoft\Internet Explorer\PhishingFilter", @"EnabledV9", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\AppHost", @"PreventOverride", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance", @"Enabled", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Attachments", @"SaveZoneInformation", 2),
                Dword(HKLM, @"Software\Microsoft\Windows\CurrentVersion\Policies\Attachments", @"ScanWithAntiVirus", 2),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"EnableSmartScreen", 1),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer", @"SmartScreenEnabled", @"On"),
                Dword(HKLM, @"SOFTWARE\Microsoft\Internet Explorer\PhishingFilter", @"EnabledV9", 1),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\AppHost", @"PreventOverride"),
            ],
        },
        new Ajuste
        {
            Id = "VBS",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Cuidado,
            Nome = @"Desativar segurança baseada em virtualização (VBS)",
            Descricao = @"Desliga VBS, integridade de memória (HVCI) e Credential Guard. Pode ganhar desempenho em jogos.",
            Aviso = @"Requer reiniciar o PC. Reduz a proteção do kernel e quebra WSL2/Hyper-V/Sandbox.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", @"EnableVirtualizationBasedSecurity", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", @"Enabled", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\KernelShadowStacks", @"Enabled", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\CredentialGuard", @"Enabled", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Lsa", @"RunAsPPL", 0),
                Cmd(@"bcdedit /set hypervisorlaunchtype off"),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", @"EnableVirtualizationBasedSecurity", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", @"Enabled", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\KernelShadowStacks", @"Enabled", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\CredentialGuard", @"Enabled", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Lsa", @"RunAsPPL", 1),
                Cmd(@"bcdedit /set hypervisorlaunchtype on"),
            ],
        },
        new Ajuste
        {
            Id = "AutomaticRestartSignOn",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Nome = @"Não entrar sozinho após atualização",
            Descricao = @"Impede o Windows de usar sua senha para entrar automaticamente depois de reiniciar por atualização.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", @"DisableAutomaticRestartSignOn", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", @"DisableAutomaticRestartSignOn", 0),
            ],
        },
        new Ajuste
        {
            Id = "AdvertisingID",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar ID de publicidade",
            Descricao = @"Impede que apps usem um identificador seu para anúncios personalizados.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", @"Enabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AdvertisingInfo", @"DisabledByGroupPolicy", 1),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", @"Enabled", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AdvertisingInfo", @"DisabledByGroupPolicy", 0),
            ],
        },
        new Ajuste
        {
            Id = "BluetoothAdvertising",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar anúncios Bluetooth",
            Descricao = @"Impede que o PC anuncie sua presença para dispositivos próximos.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Bluetooth", @"AllowAdvertising", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Bluetooth", @"AllowAdvertising", 1),
            ],
        },
        new Ajuste
        {
            Id = "TailoredExperiences",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar experiências personalizadas",
            Descricao = @"Para o uso dos seus dados de diagnóstico para dicas, anúncios e recomendações.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"DisableTailoredExperiencesWithDiagnosticData", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Privacy", @"TailoredExperiencesWithDiagnosticDataEnabled", 0),
                Dword(HKU, @".DEFAULT\Software\Microsoft\Windows\CurrentVersion\Privacy", @"TailoredExperiencesWithDiagnosticDataEnabled", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"DisableTailoredExperiencesWithDiagnosticData", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Privacy", @"TailoredExperiencesWithDiagnosticDataEnabled", 1),
                Dword(HKU, @".DEFAULT\Software\Microsoft\Windows\CurrentVersion\Privacy", @"TailoredExperiencesWithDiagnosticDataEnabled", 1),
            ],
        },
        new Ajuste
        {
            Id = "CloudOptimizedContent",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar conteúdo otimizado pela nuvem",
            Descricao = @"Impede o Windows de baixar sugestões e conteúdo promocional da nuvem.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", @"DisableCloudOptimizedContent", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", @"DisableCloudOptimizedContent", 0),
            ],
        },
        new Ajuste
        {
            Id = "FeedbackNotifications",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar pedidos de feedback",
            Descricao = @"Para os pop-ups 'Como está sua experiência com o Windows?'.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", @"DoNotShowFeedbackNotifications", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", @"DoNotShowFeedbackNotifications", 0),
            ],
        },
        new Ajuste
        {
            Id = "DiagnosticsToast",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar aviso sobre dados de diagnóstico",
            Descricao = @"Não mostra mais a notificação sobre o nível de dados de diagnóstico.",
            Ligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Diagnostics\DiagTrack", @"ShowedToastAtLevel", 1),
                Dword(HKU, @".DEFAULT\SOFTWARE\Microsoft\Windows\CurrentVersion\Diagnostics\DiagTrack", @"ShowedToastAtLevel", 1),
            ],
            Desligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Diagnostics\DiagTrack", @"ShowedToastAtLevel", 0),
                Dword(HKU, @".DEFAULT\SOFTWARE\Microsoft\Windows\CurrentVersion\Diagnostics\DiagTrack", @"ShowedToastAtLevel", 0),
            ],
        },
        new Ajuste
        {
            Id = "HandwritingDataSharing",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Não compartilhar dados de escrita à mão",
            Descricao = @"Impede o envio de amostras de caligrafia para a Microsoft.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\TabletPc", @"PreventHandwritingDataSharing", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\TabletPc", @"PreventHandwritingDataSharing", 0),
            ],
        },
        new Ajuste
        {
            Id = "TextInputDataCollection",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Não coletar o que você digita",
            Descricao = @"Desativa a coleta de dados linguísticos do teclado e da escrita.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\TextInput", @"AllowLinguisticDataCollection", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\TextInput", @"AllowLinguisticDataCollection", 1),
            ],
        },
        new Ajuste
        {
            Id = "InputPersonalization",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar personalização de entrada",
            Descricao = @"Impede o Windows de aprender seus padrões de digitação e voz.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\InputPersonalization", @"AllowInputPersonalization", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\InputPersonalization", @"AllowInputPersonalization", 1),
            ],
        },
        new Ajuste
        {
            Id = "OnlineSpeechPrivacy",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar reconhecimento de fala online",
            Descricao = @"Recusa o envio da sua voz para os servidores da Microsoft.",
            Aviso = @"Ditado por voz (Win + H) pode parar de funcionar.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", @"HasAccepted", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", @"HasAccepted", 1),
            ],
        },
        new Ajuste
        {
            Id = "SafeSearchMode",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desligar o filtro SafeSearch na pesquisa",
            Descricao = @"Remove o filtro de conteúdo dos resultados web da pesquisa do Windows.",
            Ligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\SearchSettings", @"SafeSearchMode", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\SearchSettings", @"SafeSearchMode", 1),
            ],
        },
        new Ajuste
        {
            Id = "ClipboardSync",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Não sincronizar a área de transferência entre dispositivos",
            Descricao = @"Impede que o que você copia vá para outros PCs/celulares da mesma conta.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"AllowCrossDeviceClipboard", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"AllowCrossDeviceClipboard", 1),
            ],
        },
        new Ajuste
        {
            Id = "MessageSync",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Não sincronizar mensagens de texto",
            Descricao = @"Desativa o backup de SMS na nuvem.",
            Ligar =
            [
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\Messaging", @"AllowMessageSync", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\Messaging", @"AllowMessageSync", 1),
            ],
        },
        new Ajuste
        {
            Id = "SettingSync",
            Categoria = "Privacidade",
            Risco = Risco.Moderado,
            Nome = @"Não sincronizar configurações e senhas",
            Descricao = @"Impede que configurações de apps e credenciais sejam sincronizadas pela conta Microsoft.",
            Ligar =
            [
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\SettingSync", @"DisableCredentialsSettingSync", 2),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\SettingSync", @"DisableCredentialsSettingSyncUserOverride", 1),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\SettingSync", @"DisableApplicationSettingSync", 2),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\SettingSync", @"DisableApplicationSettingSyncUserOverride", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\SettingSync", @"DisableCredentialsSettingSync", 0),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\SettingSync", @"DisableCredentialsSettingSyncUserOverride", 0),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\SettingSync", @"DisableApplicationSettingSync", 0),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\SettingSync", @"DisableApplicationSettingSyncUserOverride", 0),
            ],
        },
        new Ajuste
        {
            Id = "VoiceActivation",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Apps não podem ser ativados por voz",
            Descricao = @"Impede apps de ouvirem palavras de ativação com o microfone.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", @"LetAppsActivateWithVoice", 2),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", @"LetAppsActivateWithVoice", 1),
            ],
        },
        new Ajuste
        {
            Id = "FindMyDevice",
            Categoria = "Privacidade",
            Risco = Risco.Moderado,
            Nome = @"Desativar 'Encontrar meu dispositivo'",
            Descricao = @"Para de enviar a localização do PC para a conta Microsoft.",
            Aviso = @"Você não consegue localizar o notebook se ele for perdido.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\FindMyDevice", @"AllowFindMyDevice", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Settings\FindMyDevice", @"LocationSyncEnabled", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\FindMyDevice", @"AllowFindMyDevice", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Settings\FindMyDevice", @"LocationSyncEnabled", 1),
            ],
        },
        new Ajuste
        {
            Id = "Cdp",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar experiências entre dispositivos (CDP)",
            Descricao = @"Desliga a plataforma de dispositivos conectados ('Continuar no PC', compartilhamento próximo).",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"EnableCdp", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"EnableCdp", 1),
            ],
        },
        new Ajuste
        {
            Id = "LocationFeatures",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar a localização",
            Descricao = @"Bloqueia o serviço de localização do Windows para todos os apps.",
            Aviso = @"Fuso horário automático e mapas param de usar sua posição.",
            Ligar =
            [
                Texto(HKCU, @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", @"Value", @"Deny"),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors", @"DisableLocation", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors", @"DisableWindowsLocationProvider", 1),
            ],
            Desligar =
            [
                Texto(HKCU, @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", @"Value", @"Allow"),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors", @"DisableLocation", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\LocationAndSensors", @"DisableWindowsLocationProvider", 0),
            ],
        },
        new Ajuste
        {
            Id = "WiFiSense",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar Wi-Fi Sense",
            Descricao = @"Impede conexão automática a hotspots sugeridos e compartilhamento de redes.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\WcmSvc\wifinetworkmanager\config", @"AutoConnectAllowedOEM", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\WiFi\AllowAutoConnectToWiFiSenseHotspots", @"value", 0),
                Dword(HKLM, @"Software\Microsoft\PolicyManager\default\WiFi\AllowWiFiHotSpotReporting", @"value", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\WcmSvc\wifinetworkmanager\config", @"AutoConnectAllowedOEM"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\WiFi\AllowAutoConnectToWiFiSenseHotspots", @"value"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\WiFi\AllowWiFiHotSpotReporting", @"value"),
            ],
        },
        new Ajuste
        {
            Id = "WebSearchResults",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Tirar o Bing da pesquisa do Iniciar",
            Descricao = @"A pesquisa do Iniciar passa a mostrar só arquivos e programas do PC.",
            Ligar =
            [
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\Explorer", @"DisableSearchBoxSuggestions", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"ConnectedSearchUseWeb", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", @"BingSearchEnabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\Explorer", @"DisableSearchBoxSuggestions"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"ConnectedSearchUseWeb"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", @"BingSearchEnabled"),
            ],
        },
        new Ajuste
        {
            Id = "AppLaunchTracking",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Não rastrear programas abertos",
            Descricao = @"Para de registrar quais apps você abre (lista 'Mais usados').",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"Start_TrackProgs", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"Start_TrackProgs", 1),
            ],
        },
        new Ajuste
        {
            Id = "TimelineHistory",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar histórico de atividades",
            Descricao = @"Impede o Windows de registrar e enviar à nuvem os programas e arquivos que você usa.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"EnableActivityFeed", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"PublishUserActivities", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"UploadUserActivities", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"EnableActivityFeed"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"PublishUserActivities"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"UploadUserActivities"),
            ],
        },
        new Ajuste
        {
            Id = "Cortana",
            Categoria = "Privacidade",
            Risco = Risco.Seguro,
            Nome = @"Desativar Cortana e pesquisa na web",
            Descricao = @"Bloqueia a Cortana, o histórico de pesquisa do dispositivo e resultados da web na busca.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\SearchSettings", @"IsDeviceSearchHistoryEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"AllowCortana", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"DisableWebSearch", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"ConnectedSearchUseWeb", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"ConnectedSearchUseWebOverMeteredConnections", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Search", @"HistoryViewEnabled", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Search", @"DeviceHistoryEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", @"AllowSearchToUseLocation", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", @"BingSearchEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", @"CortanaConsent", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"AllowCloudSearch", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"AllowCortanaAboveLock", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"AllowCortanaInAAD", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"AllowCortanaInAADPathOOBE", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"AllowSearchToUseLocation", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"ConnectedSearchPrivacy", 3),
                Dword(HKLM, @"SOFTWARE\Microsoft\Speech_OneCore\Preferences", @"VoiceActivationEnableAboveLockscreen", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"AllowCortana", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"DisableWebSearch", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"ConnectedSearchUseWeb", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"ConnectedSearchUseWebOverMeteredConnections", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Search", @"HistoryViewEnabled", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Search", @"DeviceHistoryEnabled", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", @"AllowSearchToUseLocation", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", @"BingSearchEnabled", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Search", @"CortanaConsent", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"AllowCloudSearch", 1),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"AllowCortanaAboveLock"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"AllowCortanaInAAD"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"AllowCortanaInAADPathOOBE"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"AllowSearchToUseLocation"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", @"ConnectedSearchPrivacy"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Speech_OneCore\Preferences", @"VoiceActivationEnableAboveLockscreen"),
            ],
        },
        new Ajuste
        {
            Id = "EdgeTelemetry",
            Categoria = "Telemetria de programas",
            Risco = Risco.Seguro,
            Nome = @"Desativar telemetria do Edge",
            Descricao = @"Desliga métricas, relatórios de personalização e feedback do Microsoft Edge.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"PersonalizationReportingEnabled", 0),
                Dword(HKCU, @"SOFTWARE\Policies\Microsoft\Edge", @"PersonalizationReportingEnabled", 0),
                Dword(HKCU, @"SOFTWARE\Policies\Microsoft\Edge", @"UserFeedbackAllowed", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"UserFeedbackAllowed", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"MetricsReportingEnabled", 0),
                Dword(HKCU, @"SOFTWARE\Policies\Microsoft\Edge", @"MetricsReportingEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\MicrosoftEdge\BooksLibrary", @"EnableExtendedBooksTelemetry", 0),
                Dword(HKCU, @"SOFTWARE\Policies\Microsoft\MicrosoftEdge\BooksLibrary", @"EnableExtendedBooksTelemetry", 0),
                Dword(HKCU, @"Software\Microsoft\Edge", @"SmartScreenEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\Edge", @"SmartScreenPuaEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"SpotlightExperiencesAndRecommendationsEnabled", 0),
                Dword(HKCU, @"SOFTWARE\Policies\Microsoft\Edge", @"SpotlightExperiencesAndRecommendationsEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"StartupBoostEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"BackgroundModeEnabled", 0),
                Texto(HKLM, @"SOFTWARE\Policies\Microsoft\Edge\WebView2", @"BrowserExecutableFolder", @"C:\Empty"),
                Cmd(@"sc stop edgeupdate"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\edgeupdate", @"Start", 4),
                Cmd(@"sc stop edgeupdatem"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\edgeupdatem", @"Start", 4),
                Cmd(@"schtasks /change /tn ""Microsoft\Edge\MicrosoftEdgeWebView2UpdateTaskMachineCore"" /disable"),
                Cmd(@"schtasks /change /tn ""Microsoft\Edge\MicrosoftEdgeWebView2UpdateTaskMachineUA"" /disable"),
                Cmd(@"schtasks /change /tn ""\MicrosoftEdgeUpdateTaskMachineCore{DBF79331-3F46-4CDE-AEF0-5EE92CCCB0CF}"" /disable"),
                Cmd(@"schtasks /change /tn ""\MicrosoftEdgeUpdateTaskMachineUA{EB1A105C-3FF8-4145-81D0-3199F26551F7}"" /disable"),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\AppxDeploymentClient\Pre-staged app cleanup"" /disable"),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\AppxDeploymentClient\UCPD velocity"" /disable"),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Edge", @"SmartScreenEnabled"),
                ApagarValor(HKCU, @"Software\Microsoft\Edge", @"SmartScreenPuaEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"MetricsReportingEnabled"),
                ApagarValor(HKCU, @"SOFTWARE\Policies\Microsoft\Edge", @"MetricsReportingEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\MicrosoftEdge\BooksLibrary", @"EnableExtendedBooksTelemetry"),
                ApagarValor(HKCU, @"SOFTWARE\Policies\Microsoft\MicrosoftEdge\BooksLibrary", @"EnableExtendedBooksTelemetry"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"PersonalizationReportingEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"UserFeedbackAllowed"),
                ApagarValor(HKCU, @"SOFTWARE\Policies\Microsoft\Edge", @"PersonalizationReportingEnabled"),
                ApagarValor(HKCU, @"SOFTWARE\Policies\Microsoft\Edge", @"UserFeedbackAllowed"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"SpotlightExperiencesAndRecommendationsEnabled"),
                ApagarValor(HKCU, @"SOFTWARE\Policies\Microsoft\Edge", @"SpotlightExperiencesAndRecommendationsEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"StartupBoostEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"BackgroundModeEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge\WebView2", @"BrowserExecutableFolder"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\edgeupdate", @"Start", 3),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\edgeupdatem", @"Start", 3),
                Cmd(@"schtasks /change /tn ""Microsoft\Edge\MicrosoftEdgeWebView2UpdateTaskMachineCore"" /enable"),
                Cmd(@"schtasks /change /tn ""Microsoft\Edge\MicrosoftEdgeWebView2UpdateTaskMachineUA"" /enable"),
                Cmd(@"schtasks /change /tn ""\MicrosoftEdgeUpdateTaskMachineCore{DBF79331-3F46-4CDE-AEF0-5EE92CCCB0CF}"" /enable"),
                Cmd(@"schtasks /change /tn ""\MicrosoftEdgeUpdateTaskMachineUA{EB1A105C-3FF8-4145-81D0-3199F26551F7}"" /enable"),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\AppxDeploymentClient\Pre-staged app cleanup"" /enable"),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\AppxDeploymentClient\UCPD velocity"" /enable"),
            ],
        },
        new Ajuste
        {
            Id = "EdgeDiscoverBar",
            Categoria = "Telemetria de programas",
            Risco = Risco.Visual,
            Nome = @"Desativar a barra lateral do Edge",
            Descricao = @"Remove a barra lateral/Copilot e widgets do Microsoft Edge.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"HubsSidebarEnabled", 0),
                Dword(HKCU, @"SOFTWARE\Policies\Microsoft\Edge", @"HubsSidebarEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"WebWidgetAllowed", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"StandaloneHubsSidebarEnabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"HubsSidebarEnabled"),
                ApagarValor(HKCU, @"SOFTWARE\Policies\Microsoft\Edge", @"HubsSidebarEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"WebWidgetAllowed"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", @"StandaloneHubsSidebarEnabled"),
            ],
        },
        new Ajuste
        {
            Id = "VisualStudioTelemetry",
            Categoria = "Telemetria de programas",
            Risco = Risco.Seguro,
            Nome = @"Desativar telemetria do Visual Studio",
            Descricao = @"Desliga coleta de dados e diálogos de feedback do Visual Studio.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\VisualStudio\Telemetry", @"TurnOffSwitch", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\Feedback", @"DisableFeedbackDialog", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\Feedback", @"DisableEmailInput", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\Feedback", @"DisableScreenshotCapture", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\SQM", @"OptIn", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\Setup", @"ConcurrentDownloads", 2),
                Dword(HKLM, @"SOFTWARE\Microsoft\VSCommon\14.0\SQM", @"OptIn", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\VSCommon\15.0\SQM", @"OptIn", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\VSCommon\16.0\SQM", @"OptIn", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\VSStandardCollectorService150", @"Start", 4),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\VisualStudio\Telemetry", @"TurnOffSwitch"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\Feedback", @"DisableFeedbackDialog"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\Feedback", @"DisableEmailInput"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\Feedback", @"DisableScreenshotCapture"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\SQM", @"OptIn"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\VisualStudio\Setup", @"ConcurrentDownloads"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\VSCommon\14.0\SQM", @"OptIn"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\VSCommon\15.0\SQM", @"OptIn"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\VSCommon\16.0\SQM", @"OptIn"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\VSStandardCollectorService150", @"Start", 3),
            ],
        },
        new Ajuste
        {
            Id = "NvidiaTelemetry",
            Categoria = "Telemetria de programas",
            Risco = Risco.Seguro,
            Nome = @"Desativar telemetria da NVIDIA",
            Descricao = @"Desliga o contêiner de telemetria e as tarefas agendadas de relatório da NVIDIA.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\NvTelemetryContainer", @"Start", 4),
                Cmd(@"schtasks.exe /change /tn NvTmRepOnLogon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8} /disable"),
                Cmd(@"schtasks.exe /change /tn NvTmRep_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8} /disable"),
                Cmd(@"schtasks.exe /change /tn NvTmMon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8} /disable"),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\NvTelemetryContainer", @"Start", 2),
                Cmd(@"schtasks.exe /change /tn NvTmRepOnLogon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8} /enable"),
                Cmd(@"schtasks.exe /change /tn NvTmRep_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8} /enable"),
                Cmd(@"schtasks.exe /change /tn NvTmMon_{B2FE1952-0186-46C3-BAEC-A80AA35AC5B8} /enable"),
            ],
        },
        new Ajuste
        {
            Id = "ChromeTelemetry",
            Categoria = "Telemetria de programas",
            Risco = Risco.Seguro,
            Nome = @"Desativar telemetria do Chrome",
            Descricao = @"Desliga relatórios de uso e o Chrome Cleanup via política.",
            Aviso = @"O Chrome passa a mostrar 'Gerenciado pela organização'.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Google\Chrome", @"MetricsReportingEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Google\Chrome", @"ChromeCleanupReportingEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Google\Chrome", @"ChromeCleanupEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Google\Chrome", @"UserFeedbackAllowed", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Google\Chrome", @"DeviceMetricsReportingEnabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Google\Chrome", @"MetricsReportingEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Google\Chrome", @"ChromeCleanupReportingEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Google\Chrome", @"ChromeCleanupEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Google\Chrome", @"UserFeedbackAllowed"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Google\Chrome", @"DeviceMetricsReportingEnabled"),
            ],
        },
        new Ajuste
        {
            Id = "FirefoxTelemetry",
            Categoria = "Telemetria de programas",
            Risco = Risco.Seguro,
            Nome = @"Desativar telemetria do Firefox",
            Descricao = @"Desliga a telemetria e o agente de navegador padrão do Firefox.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Mozilla\Firefox", @"DisableTelemetry", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Mozilla\Firefox", @"DisableDefaultBrowserAgent", 1),
                Cmd(@"schtasks.exe /change /disable /tn ""\Mozilla\Firefox Default Browser Agent 308046B0AF4A39CB"""),
                Cmd(@"schtasks.exe /change /disable /tn ""\Mozilla\Firefox Default Browser Agent D2CEEC440E2074BD"""),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Mozilla\Firefox", @"DisableTelemetry"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Mozilla\Firefox", @"DisableDefaultBrowserAgent"),
                Cmd(@"schtasks.exe /change /enable /tn ""\Mozilla\Firefox Default Browser Agent 308046B0AF4A39CB"""),
                Cmd(@"schtasks.exe /change /enable /tn ""\Mozilla\Firefox Default Browser Agent D2CEEC440E2074BD"""),
            ],
        },
        new Ajuste
        {
            Id = "RecommendedSectionStartMenu",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Ocultar a seção Recomendado do Iniciar",
            Descricao = @"Remove a lista de arquivos e apps recomendados do menu Iniciar do Windows 11.",
            Aviso = @"Usa a política de 'ambiente educacional' do Windows para esconder a seção.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Start", @"HideRecommendedSection", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Education", @"IsEducationEnvironment", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", @"HideRecommendedSection", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Start", @"HideRecommendedSection"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Education", @"IsEducationEnvironment"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", @"HideRecommendedSection"),
            ],
        },
        new Ajuste
        {
            Id = "WindowsTransparency",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Desativar transparência",
            Descricao = @"Remove o efeito de vidro da barra de tarefas e menus. Alivia um pouco a GPU integrada.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"EnableTransparency", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"EnableTransparency", 1),
            ],
        },
        new Ajuste
        {
            Id = "WindowsDarkMode",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Modo escuro do Windows",
            Descricao = @"Ativa o tema escuro para apps e para o sistema, mesmo sem o Windows ativado.",
            ReiniciaExplorer = true,
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"AppsUseLightTheme", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"SystemUsesLightTheme", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"AppsUseLightTheme", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"SystemUsesLightTheme", 1),
            ],
        },
        new Ajuste
        {
            Id = "ClassicContextMenu",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Menu de contexto clássico (Windows 11)",
            Descricao = @"Volta o menu do botão direito completo do Windows 10, sem precisar clicar em 'Mostrar mais opções'.",
            ReiniciaExplorer = true,
            Ligar =
            [
                Texto(HKCU, @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32", "", ""),
            ],
            Desligar =
            [
                ApagarChave(HKCU, @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}"),
            ],
        },
        new Ajuste
        {
            Id = "TaskbarToLeft",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Ícones da barra de tarefas à esquerda",
            Descricao = @"Alinha o botão Iniciar e os ícones à esquerda, como no Windows 10.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"TaskbarAl", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"TaskbarAl", 1),
            ],
        },
        new Ajuste
        {
            Id = "SnapAssist",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Desativar Snap Assist",
            Descricao = @"Desliga as sugestões de layout ao arrastar janelas para os cantos.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"EnableSnapAssistFlyout", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"EnableSnapBar", 0),
                Texto(HKCU, @"Control Panel\Desktop", @"DockMoving", @"0"),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"EnableSnapAssistFlyout", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"EnableSnapBar", 1),
                Texto(HKCU, @"Control Panel\Desktop", @"DockMoving", @"1"),
            ],
        },
        new Ajuste
        {
            Id = "Widgets",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Desativar Widgets",
            Descricao = @"Remove o painel de Widgets (notícias e clima) da barra de tarefas.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"TaskbarDa", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds", @"EnableFeeds", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Dsh", @"AllowNewsAndInterests", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"TaskbarDa"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds", @"EnableFeeds"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Dsh", @"AllowNewsAndInterests"),
            ],
        },
        new Ajuste
        {
            Id = "NewsAndInterests",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Desativar Notícias e Interesses",
            Descricao = @"Desliga o feed de notícias e clima da barra de tarefas.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Dsh", @"AllowNewsAndInterests", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds", @"EnableFeeds", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Dsh", @"AllowNewsAndInterests", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds", @"EnableFeeds", 1),
            ],
        },
        new Ajuste
        {
            Id = "Chat",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Remover o botão Chat (Teams)",
            Descricao = @"Tira o ícone de Chat do Teams da barra de tarefas do Windows 11.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"TaskbarMn", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"TaskbarMn"),
            ],
        },
        new Ajuste
        {
            Id = "FilesCompactMode",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Explorer em modo compacto",
            Descricao = @"Reduz o espaçamento entre itens nas pastas.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"UseCompactMode", 1),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"UseCompactMode", 0),
            ],
        },
        new Ajuste
        {
            Id = "EndTask",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"'Finalizar tarefa' na barra de tarefas",
            Descricao = @"Adiciona 'Finalizar tarefa' ao clicar com o botão direito num app da barra de tarefas (Windows 11).",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings", @"TaskbarEndTask", 1),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings", @"TaskbarEndTask", 0),
            ],
        },
        new Ajuste
        {
            Id = "Stickers",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Desativar adesivos na área de trabalho",
            Descricao = @"Remove o recurso de adesivos do papel de parede do Windows 11.",
            Ligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Stickers", @"EnableStickers"),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Stickers", @"EnableStickers", 1),
            ],
        },
        new Ajuste
        {
            Id = "SpotlightFeatures",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Desativar Windows Spotlight e dicas",
            Descricao = @"Desliga imagens e dicas rotativas da tela de bloqueio e sugestões da Microsoft.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"RotatingLockScreenOverlayEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"RotatingLockScreenEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"DisableWindowsSpotlightFeatures", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"ConfigureWindowsSpotlight", 2),
                Dword(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"ConfigureWindowsSpotlight", 2),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableThirdPartySuggestions", 1),
                Dword(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"DisableThirdPartySuggestions", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightWindowsWelcomeExperience", 1),
                Dword(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightWindowsWelcomeExperience", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightOnActionCenter", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightOnSettings", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightFeatures", 1),
                Dword(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightFeatures", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"IncludeEnterpriseSpotlight", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"RotatingLockScreenOverlayEnabled", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"RotatingLockScreenEnabled", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"DisableWindowsSpotlightFeatures", 0),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"ConfigureWindowsSpotlight"),
                ApagarValor(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"ConfigureWindowsSpotlight"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableThirdPartySuggestions"),
                ApagarValor(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"DisableThirdPartySuggestions"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightWindowsWelcomeExperience"),
                ApagarValor(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightWindowsWelcomeExperience"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightOnActionCenter"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightOnSettings"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightFeatures"),
                ApagarValor(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightFeatures"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"IncludeEnterpriseSpotlight"),
            ],
        },
        new Ajuste
        {
            Id = "QuickAccessHistory",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"Explorer sem histórico de recentes",
            Descricao = @"Não mostra arquivos recentes e pastas frequentes, abre em 'Este Computador' e mostra detalhes ao copiar.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\OperationStatusManager", @"EnthusiastMode", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"ShowSyncProviderNotifications", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer", @"ShowFrequent", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer", @"ShowRecent", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"LaunchTo", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"HideSCAMeetNow", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"HideSCAMeetNow", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\FileHistory", @"Disabled", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\File History", @"Disabled", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\LogonUI\TestHooks", @"DisablePreLaunch", 1),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\OperationStatusManager", @"EnthusiastMode", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"ShowSyncProviderNotifications", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer", @"ShowFrequent", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer", @"ShowRecent", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"LaunchTo", 2),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"ShowTaskViewButton"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\FileHistory", @"Disabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\File History", @"Disabled"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"HideSCAMeetNow"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"HideSCAMeetNow"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\LogonUI\TestHooks", @"DisablePreLaunch"),
            ],
        },
        new Ajuste
        {
            Id = "MyPeople",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Remover 'Pessoas' da barra de tarefas",
            Descricao = @"Remove o botão Pessoas (Windows 10).",
            Ligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced\People", @"PeopleBand", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced\People", @"PeopleBand", 1),
            ],
        },
        new Ajuste
        {
            Id = "FileExtensionsAndHiddenFiles",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"Mostrar extensões e arquivos ocultos",
            Descricao = @"Exibe .exe, .pdf etc. e pastas como AppData. Ajuda a identificar arquivos suspeitos (foto.jpg.exe).",
            Ligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"HideFileExt", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"Hidden", 1),
            ],
            Desligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"HideFileExt", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"Hidden", 2),
            ],
        },
        new Ajuste
        {
            Id = "WindowsInk",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"Desativar Windows Ink",
            Descricao = @"Desliga a área de trabalho de caneta e escrita por toque.",
            Aviso = @"Não use em notebooks com caneta.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\WindowsInkWorkspace", @"AllowWindowsInkWorkspace", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\WindowsInkWorkspace", @"AllowSuggestedAppsInWindowsInkWorkspace", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableInkingWithTouch", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\WindowsInkWorkspace", @"AllowWindowsInkWorkspace", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\WindowsInkWorkspace", @"AllowSuggestedAppsInWindowsInkWorkspace", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableInkingWithTouch", 1),
            ],
        },
        new Ajuste
        {
            Id = "SpellingAndTypingFeatures",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"Desativar correção e previsão de texto",
            Descricao = @"Desliga autocorreção, sublinhado de erros e previsão de texto do teclado do Windows.",
            Ligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableAutocorrection", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableSpellchecking", 0),
                Dword(HKCU, @"Software\Microsoft\Input\Settings", @"InsightsEnabled", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableDoubleTapSpace", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnablePredictionSpaceInsertion", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableTextPrediction", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableAutocorrection", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableSpellchecking", 1),
                Dword(HKCU, @"Software\Microsoft\Input\Settings", @"InsightsEnabled", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableDoubleTapSpace", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnablePredictionSpaceInsertion", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableTextPrediction", 1),
            ],
        },
        new Ajuste
        {
            Id = "CloudClipboard",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"Desativar histórico da área de transferência",
            Descricao = @"Desliga o Win + V e a sincronização da área de transferência.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"AllowClipboardHistory", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"AllowCrossDeviceClipboard", 0),
                Dword(HKCU, @"Software\Microsoft\Clipboard", @"EnableClipboardHistory", 0),
                Dword(HKLM, @"Software\Microsoft\Clipboard", @"EnableClipboardHistory", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"AllowClipboardHistory"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"AllowCrossDeviceClipboard"),
                ApagarValor(HKCU, @"Software\Microsoft\Clipboard", @"EnableClipboardHistory"),
                ApagarValor(HKLM, @"Software\Microsoft\Clipboard", @"EnableClipboardHistory"),
            ],
        },
        new Ajuste
        {
            Id = "SuggestedActions",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"Desativar ações sugeridas ao copiar",
            Descricao = @"Para os pop-ups que aparecem ao copiar telefones ou datas.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\SmartActionPlatform\SmartClipboard", @"Disabled", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\SmartActionPlatform\SmartClipboard", @"Disabled"),
            ],
        },
        new Ajuste
        {
            Id = "LockScreenNotifications",
            Categoria = "Notificações",
            Risco = Risco.Seguro,
            Nome = @"Sem notificações na tela de bloqueio",
            Descricao = @"Esconde notificações enquanto o PC está bloqueado.",
            Ligar =
            [
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CurrentVersion\PushNotifications", @"NoToastApplicationNotificationOnLockScreen", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CurrentVersion\PushNotifications", @"NoToastApplicationNotificationOnLockScreen"),
            ],
        },
        new Ajuste
        {
            Id = "ToastNotifications",
            Categoria = "Notificações",
            Risco = Risco.Moderado,
            Nome = @"Desativar todas as notificações pop-up",
            Descricao = @"Bloqueia os balões de notificação de todos os apps e do sistema.",
            Aviso = @"Você pode perder avisos importantes (antivírus, backup).",
            Ligar =
            [
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CurrentVersion\PushNotifications", @"NoToastApplicationNotification", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CurrentVersion\PushNotifications", @"NoToastApplicationNotification"),
            ],
        },
        new Ajuste
        {
            Id = "NotificationCenter",
            Categoria = "Notificações",
            Risco = Risco.Moderado,
            Nome = @"Desativar a Central de Notificações",
            Descricao = @"Remove a central de notificações/ações da barra de tarefas.",
            ReiniciaExplorer = true,
            Ligar =
            [
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\Explorer", @"DisableNotificationCenter", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\Explorer", @"DisableNotificationCenter"),
            ],
        },
        new Ajuste
        {
            Id = "CopyMoveContextMenu",
            Categoria = "Menu de contexto",
            Risco = Risco.Seguro,
            Nome = @"Adicionar 'Copiar para' e 'Mover para'",
            Descricao = @"Adiciona ao botão direito opções para copiar ou mover arquivos escolhendo a pasta de destino.",
            Ligar =
            [
                Texto(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Copy To", @"", @"{C2FBB630-2971-11D1-A18C-00C04FD75D13}"),
                Texto(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Move To", @"", @"{C2FBB631-2971-11D1-A18C-00C04FD75D13}"),
            ],
            Desligar =
            [
                ApagarChave(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Copy To"),
                ApagarChave(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Move To"),
            ],
        },
        new Ajuste
        {
            Id = "TakeOwnership",
            Categoria = "Menu de contexto",
            Risco = Risco.Moderado,
            Nome = @"Adicionar 'Tomar posse'",
            Descricao = @"Adiciona ao botão direito um comando que torna os Administradores donos do arquivo/pasta (takeown + icacls). Útil para pastas 'acesso negado'.",
            Aviso = @"Usar em pastas do sistema pode quebrar permissões do Windows.",
            Ligar =
            [
                Texto(HKCR, @"*\shell\runas", @"", @"Tomar posse"),
                Texto(HKCR, @"*\shell\runas", @"NoWorkingDirectory", @""),
                Texto(HKCR, @"*\shell\runas", @"HasLUAShield", @""),
                Texto(HKCR, @"*\shell\runas\command", @"", @"cmd.exe /c takeown /f ""%1"" && icacls ""%1"" /grant administrators:F"),
                Texto(HKCR, @"*\shell\runas\command", @"IsolatedCommand", @"cmd.exe /c takeown /f ""%1"" && icacls ""%1"" /grant administrators:F"),
                Texto(HKCR, @"Directory\shell\runas", @"", @"Tomar posse"),
                Texto(HKCR, @"Directory\shell\runas", @"NoWorkingDirectory", @""),
                Texto(HKCR, @"Directory\shell\runas", @"HasLUAShield", @""),
                Texto(HKCR, @"Directory\shell\runas\command", @"", @"cmd.exe /c takeown /f ""%1"" /r /d y && icacls ""%1"" /grant administrators:F /t"),
                Texto(HKCR, @"Directory\shell\runas\command", @"IsolatedCommand", @"cmd.exe /c takeown /f ""%1"" /r /d y && icacls ""%1"" /grant administrators:F /t"),
            ],
            Desligar =
            [
                ApagarChave(HKCR, @"*\shell\runas"),
                ApagarChave(HKCR, @"Directory\shell\runas"),
            ],
        },
        new Ajuste
        {
            Id = "OpenCmdHere",
            Categoria = "Menu de contexto",
            Risco = Risco.Seguro,
            Nome = @"Adicionar 'Abrir Prompt aqui'",
            Descricao = @"Adiciona ao clicar com o botão direito no fundo de uma pasta a opção de abrir o Prompt de Comando nela.",
            Ligar =
            [
                Texto(HKCR, @"Directory\Background\shell\OpenCmdHere", @"", @"Abrir Prompt aqui"),
                Texto(HKCR, @"Directory\Background\shell\OpenCmdHere", @"Icon", @"cmd.exe"),
                Texto(HKCR, @"Directory\Background\shell\OpenCmdHere\command", @"", @"cmd.exe /s /k pushd ""%V"""),
            ],
            Desligar =
            [
                ApagarChave(HKCR, @"Directory\Background\shell\OpenCmdHere"),
            ],
        },
        new Ajuste
        {
            Id = "CopyFilePath",
            Categoria = "Menu de contexto",
            Risco = Risco.Seguro,
            Nome = @"Adicionar 'Copiar caminho'",
            Descricao = @"Adiciona ao botão direito uma opção que copia o caminho completo do arquivo.",
            Ligar =
            [
                Texto(HKCR, @"*\shell\CopyFilePath", @"", @"Copiar caminho"),
                Texto(HKCR, @"*\shell\CopyFilePath", @"Icon", @"shell32.dll,134"),
                Texto(HKCR, @"*\shell\CopyFilePath\command", @"", @"cmd.exe /c echo ""%1"" | clip"),
            ],
            Desligar =
            [
                ApagarChave(HKCR, @"*\shell\CopyFilePath"),
            ],
        },
        new Ajuste
        {
            Id = "CastToDevice",
            Categoria = "Menu de contexto",
            Risco = Risco.Seguro,
            Nome = @"Remover 'Transmitir para dispositivo'",
            Descricao = @"Tira a opção de transmitir mídia do botão direito.",
            Ligar =
            [
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", @"{7AD84985-87B4-4a16-BE58-8B72A5B390F7}", @"Play to Menu"),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", @"{7AD84985-87B4-4a16-BE58-8B72A5B390F7}"),
            ],
        },
    ];
}
