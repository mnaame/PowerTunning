using static PowerTuning.Core.Raiz;
using static PowerTuning.Ajustes.Acoes;

namespace PowerTuning.Ajustes.Catalogo;

/// <summary>
/// Ajustes que no RyTuneX tinham lógica própria (laços, cálculos, scripts) e por isso
/// foram reescritos à mão aqui, no formato do Power Tuning. Também ficam aqui as
/// otimizações de rede, que no RyTuneX moravam dentro da tela de Rede.
/// </summary>
public static class CatalogoAvancado
{
    // Serviços de coleta de dados que a opção de telemetria desativa
    private static readonly string[] ServicosTelemetria =
    [
        "DiagTrack", "diagnosticshub.standardcollector.service", "dmwappushservice", "DcpSvc",
        "WdiServiceHost", "WdiSystemHost", "TrkWks", "MapsBroker", "whesvc",
        "WebThreatDefenseSvc", "webthreatdefusersvc", "AppInventory", "InventorySvc",
    ];

    private static readonly string[] TarefasTelemetria =
    [
        @"Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser",
        @"Microsoft\Windows\Application Experience\ProgramDataUpdater",
        @"Microsoft\Windows\Autochk\Proxy",
        @"Microsoft\Windows\Customer Experience Improvement Program\Consolidator",
        @"Microsoft\Windows\Customer Experience Improvement Program\UsbCeip",
        @"Microsoft\Windows\Customer Experience Improvement Program\BthSQM",
        @"Microsoft\Windows\DiskDiagnostic\Microsoft-Windows-DiskDiagnosticDataCollector",
        @"Microsoft\Windows\Feedback\Siuf\DmClient",
        @"Microsoft\Windows\Feedback\Siuf\DmClientOnScenarioDownload",
    ];

    // Política AppCompat: nome do valor -> valor ao desligar a telemetria
    private static readonly (string Nome, uint Valor)[] AppCompat =
    [
        ("DisableEngine", 1), ("SbEnable", 0), ("AITEnable", 0), ("DisableInventory", 1), ("DisablePCA", 1), ("DisableUAR", 1),
    ];

    private const string DataCollection = @"Software\Policies\Microsoft\Windows\DataCollection";
    private const string Wer = @"SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting";
    private const string ClasseVideo = @"HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

    // Script reutilizável: cria (ou remove) uma regra de firewall que bloqueia a saída de um serviço
    private static string BloquearServicoNoFirewall(string regra, string servico) =>
        $"if (-not (Get-NetFirewallRule -DisplayName '{regra}' -ErrorAction SilentlyContinue)) {{ " +
        $"New-NetFirewallRule -DisplayName '{regra}' -Direction Outbound -Action Block " +
        $"-Program \"$env:SystemRoot\\System32\\svchost.exe\" -Service '{servico}' -Profile Any | Out-Null }}";

    // Também remove a regra com o nome antigo do app ("Power Tunning"), criada pelas versões até a 0.2
    private static string RemoverRegraFirewall(string regra) =>
        $"Remove-NetFirewallRule -DisplayName '{regra}','{regra.Replace("Power Tuning", "Power Tunning")}' -ErrorAction SilentlyContinue";

    public static List<Ajuste> Todos() =>
    [
        // ===================== Privacidade =====================
        new Ajuste
        {
            Id = "TelemetryServices",
            Categoria = "Privacidade",
            Risco = Risco.Moderado,
            Nome = "Desativar serviços e tarefas de telemetria",
            Descricao = "Desliga os serviços de coleta de dados (DiagTrack e outros 12), as tarefas agendadas de diagnóstico, as políticas de telemetria e bloqueia o DiagTrack no firewall.",
            Aviso = "O Windows Update e a Microsoft Store continuam funcionando.",
            Ligar =
            [
                Cmd("sc stop DiagTrack"),
                Cmd("sc stop dmwappushservice"),
                .. ServicosTelemetria.Select(s => Servico(s, Desativado)),
                .. AppCompat.Select(a => Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AppCompat", a.Nome, a.Valor)),
                Dword(HKLM, DataCollection, "AllowTelemetry", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "AllowTelemetry", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\System\AllowTelemetry", "value", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\SQMClient\Windows", "CEIPEnable", 0),
                Dword(HKCU, @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Device Metadata", "PreventDeviceMetadataFromNetwork", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\MRT", "DontOfferThroughWUAU", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\WMI\AutoLogger\SQMLogger", "Start", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\WMI\Autologger\Diagtrack-Listener", "Start", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\WMI\Autologger\SetupPlatformTel", "Start", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\System", "AllowExperimentation", 0),
                Dword(HKLM, DataCollection, "AllowCommercialDataPipeline", 0),
                Dword(HKLM, DataCollection, "AllowDeviceNameInTelemetry", 0),
                Dword(HKLM, DataCollection, "MicrosoftEdgeDataOptIn", 0),
                Dword(HKLM, DataCollection, "DisableTelemetryOptInChangeNotification", 1),
                Dword(HKLM, DataCollection, "DisableTelemetryOptInSettingsUx", 1),
                Dword(HKLM, DataCollection, "LimitDiagnosticLogCollection", 1),
                Dword(HKLM, DataCollection, "LimitDumpCollection", 1),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\PreviewBuilds", "EnableConfigFlighting", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\AppV\CEIP", "CEIPEnable", 0),
                Dword(HKLM, @"Software\Policies\Microsoft\Internet Explorer\SQM", "DisableCustomerImprovementProgram", 1),
                .. TarefasTelemetria.Select(t => Cmd($"schtasks /Change /TN \"{t}\" /Disable")),
                PS(BloquearServicoNoFirewall("Power Tuning - Bloquear telemetria", "DiagTrack")),
            ],
            Desligar =
            [
                .. AppCompat.Select(a => ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\AppCompat", a.Nome)),
                ApagarValor(HKLM, DataCollection, "AllowTelemetry"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "AllowTelemetry"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\System\AllowTelemetry", "value"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\SQMClient\Windows", "CEIPEnable"),
                ApagarValor(HKCU, @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\MRT", "DontOfferThroughWUAU"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\WMI\AutoLogger\SQMLogger", "Start", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\WMI\Autologger\Diagtrack-Listener", "Start", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\WMI\Autologger\SetupPlatformTel", "Start", 1),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\System", "AllowExperimentation"),
                ApagarValor(HKLM, DataCollection, "AllowCommercialDataPipeline"),
                ApagarValor(HKLM, DataCollection, "AllowDeviceNameInTelemetry"),
                ApagarValor(HKLM, DataCollection, "MicrosoftEdgeDataOptIn"),
                ApagarValor(HKLM, DataCollection, "DisableTelemetryOptInChangeNotification"),
                ApagarValor(HKLM, DataCollection, "DisableTelemetryOptInSettingsUx"),
                ApagarValor(HKLM, DataCollection, "LimitDiagnosticLogCollection"),
                ApagarValor(HKLM, DataCollection, "LimitDumpCollection"),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\PreviewBuilds", "EnableConfigFlighting"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\AppV\CEIP", "CEIPEnable"),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Internet Explorer\SQM", "DisableCustomerImprovementProgram"),
                .. TarefasTelemetria.Select(t => Cmd($"schtasks /Change /TN \"{t}\" /Enable")),
                PS(RemoverRegraFirewall("Power Tuning - Bloquear telemetria")),
                // os serviços voltam ao tipo original automaticamente, pelo backup
            ],
        },

        // ===================== Sistema =====================
        new Ajuste
        {
            Id = "ErrorReporting",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = "Desativar o Relatório de Erros do Windows",
            Descricao = "Para o envio de relatórios de travamento para a Microsoft, desliga os serviços WER e bloqueia o WerSvc no firewall.",
            Ligar =
            [
                Dword(HKLM, Wer, "Disabled", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\PCHealth\ErrorReporting", "DoReport", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", 1),
                Dword(HKLM, Wer, "AutoApproveOSDumps", 0),
                Dword(HKLM, Wer, "LoggingDisabled", 1),
                Dword(HKLM, Wer, "DontSendAdditionalData", 1),
                Dword(HKLM, Wer, "DontShowUI", 1),
                Dword(HKLM, @"Software\Microsoft\Windows\Windows Error Reporting\Consent", "DefaultConsent", 0),
                Dword(HKLM, @"Software\Microsoft\Windows\Windows Error Reporting\Consent", "DefaultOverrideBehavior", 1),
                Cmd("sc stop WerSvc"),
                Cmd("sc stop wercplsupport"),
                Servico("WerSvc", Desativado),
                Servico("wercplsupport", Desativado),
                PS(BloquearServicoNoFirewall("Power Tuning - Bloquear relatorio de erros", "WerSvc")),
            ],
            Desligar =
            [
                ApagarValor(HKLM, Wer, "Disabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\PCHealth\ErrorReporting", "DoReport"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled"),
                ApagarValor(HKLM, Wer, "AutoApproveOSDumps"),
                ApagarValor(HKLM, Wer, "LoggingDisabled"),
                ApagarValor(HKLM, Wer, "DontSendAdditionalData"),
                ApagarValor(HKLM, Wer, "DontShowUI"),
                ApagarValor(HKLM, @"Software\Microsoft\Windows\Windows Error Reporting\Consent", "DefaultConsent"),
                ApagarValor(HKLM, @"Software\Microsoft\Windows\Windows Error Reporting\Consent", "DefaultOverrideBehavior"),
                Servico("WerSvc", Manual),
                Servico("wercplsupport", Manual),
                PS(RemoverRegraFirewall("Power Tuning - Bloquear relatorio de erros")),
            ],
        },

        // ===================== Desempenho =====================
        new Ajuste
        {
            Id = "ServiceHostSplitting",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = "Agrupar serviços em menos processos (svchost)",
            Descricao = "Faz o Windows agrupar serviços em menos processos svchost.exe, reduzindo de 30 a 50 processos e um pouco de RAM. O limite é calculado com a RAM instalada.",
            Aviso = "Requer reiniciar o PC. Se um serviço travar, ele pode derrubar os outros do mesmo grupo.",
            Ligar =
            [
                // O valor é a RAM total arredondada para cima, em KB: o Windows só "separa" serviços acima desse limite
                PS("$gb = [math]::Ceiling((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB); " +
                   "Set-ItemProperty -Path 'HKLM:\\SYSTEM\\CurrentControlSet\\Control' -Name SvcHostSplitThresholdInKB -Value ([uint32]($gb * 1MB)) -Type DWord"),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control", "SvcHostSplitThresholdInKB"),
            ],
        },
        new Ajuste
        {
            Id = "UsbPowerSaving",
            Categoria = "Desempenho",
            Risco = Risco.Moderado,
            Nome = "Desativar economia de energia do USB",
            Descricao = "Impede o Windows de suspender portas e hubs USB (suspensão seletiva). Evita mouse e teclado 'dormindo' e atrasos ao acordar.",
            Aviso = "Em notebook, aumenta um pouco o consumo de bateria.",
            Ligar =
            [
                PS("Get-CimInstance -Namespace root\\wmi -ClassName MSPower_DeviceEnable -ErrorAction SilentlyContinue | " +
                   "Where-Object { $_.InstanceName -match 'USB' } | ForEach-Object { Set-CimInstance -InputObject $_ -Property @{ Enable = $false } -ErrorAction SilentlyContinue }"),
                Cmd("powercfg /SETACVALUEINDEX SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0"),
                Cmd("powercfg /SETDCVALUEINDEX SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0"),
                Cmd("powercfg /S SCHEME_CURRENT"),
            ],
            Desligar =
            [
                PS("Get-CimInstance -Namespace root\\wmi -ClassName MSPower_DeviceEnable -ErrorAction SilentlyContinue | " +
                   "Where-Object { $_.InstanceName -match 'USB' } | ForEach-Object { Set-CimInstance -InputObject $_ -Property @{ Enable = $true } -ErrorAction SilentlyContinue }"),
                Cmd("powercfg /SETACVALUEINDEX SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 1"),
                Cmd("powercfg /SETDCVALUEINDEX SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 1"),
                Cmd("powercfg /S SCHEME_CURRENT"),
            ],
        },
        new Ajuste
        {
            Id = "GpuDriverTweaks",
            Categoria = "Jogos",
            Risco = Risco.Moderado,
            Nome = "Ajustes de energia no driver da placa de vídeo",
            Descricao = "Desliga economias de energia agressivas do driver (ULPS e power gating na AMD, P-states dinâmicos na NVIDIA, flips assíncronos na Intel) para reduzir engasgos.",
            Aviso = "Requer reiniciar o PC. A placa de vídeo consome mais energia parada. Atualizar o driver pode desfazer o ajuste.",
            Ligar =
            [
                PS($$"""
                    Get-ChildItem '{{ClasseVideo}}' -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match '^\d{4}$' } | ForEach-Object {
                        $p = $_.PSPath
                        $fabricante = (Get-ItemProperty $p -ErrorAction SilentlyContinue).ProviderName
                        function Dw($nome, $valor) { New-ItemProperty -Path $p -Name $nome -Value $valor -PropertyType DWord -Force | Out-Null }
                        if ($fabricante -match 'AMD|Advanced Micro|ATI') {
                            Dw 'EnableULPS' 0; Dw 'PP_GPUPowerDownEnabled' 0; Dw 'DisablePowerGating' 1
                            Dw 'DisableVCEPowerGating' 1; Dw 'EnableAspmL0s' 0; Dw 'EnableAspmL1' 0
                        }
                        elseif ($fabricante -match 'NVIDIA') { Dw 'DisableDynamicPstate' 1 }
                        elseif ($fabricante -match 'Intel') { Dw 'Display1_DisableAsyncFlips' 1; Dw 'AdaptiveVsyncEnable' 0 }
                    }
                    """),
            ],
            Desligar =
            [
                PS($$"""
                    $nomes = 'EnableULPS','PP_GPUPowerDownEnabled','DisablePowerGating','DisableVCEPowerGating','EnableAspmL0s','EnableAspmL1','DisableDynamicPstate','Display1_DisableAsyncFlips','AdaptiveVsyncEnable'
                    Get-ChildItem '{{ClasseVideo}}' -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match '^\d{4}$' } | ForEach-Object {
                        foreach ($n in $nomes) { Remove-ItemProperty -Path $_.PSPath -Name $n -ErrorAction SilentlyContinue }
                    }
                    """),
            ],
        },

        // ===================== Segurança e acesso remoto =====================
        new Ajuste
        {
            Id = "SMBv1",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Nome = "Desativar SMBv1 (servidor)",
            Descricao = "Desliga a versão 1 do compartilhamento de arquivos, a mesma explorada pelo ransomware WannaCry.",
            Aviso = "Requer reiniciar o PC. Impressoras, NAS e outros equipamentos muito antigos que só falam SMBv1 deixam de acessar pastas deste PC.",
            Ligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB1", 0)],
            Desligar = [ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB1")],
        },
        new Ajuste
        {
            Id = "SMBv2",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Cuidado,
            Nome = "Desativar SMBv2/3 (servidor)",
            Descricao = "Desliga o compartilhamento de arquivos moderno do Windows como servidor.",
            Aviso = "Requer reiniciar o PC. Nenhum outro computador consegue acessar pastas compartilhadas deste PC.",
            Ligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB2", 0)],
            Desligar = [ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB2")],
        },

        // ===================== IA e Copilot =====================
        new Ajuste
        {
            Id = "CoPilotAI",
            Categoria = "IA e Copilot",
            Risco = Risco.Moderado,
            Nome = "Desativar e remover o Copilot",
            Descricao = "Aplica as políticas que desligam o Copilot, esconde o botão, desativa o serviço de IA (WSAIFabricSvc) e remove os apps do Copilot.",
            Aviso = "Desligar reinstala o Copilot só se o pacote ainda estiver no sistema; senão, reinstale pela Microsoft Store.",
            ReiniciaExplorer = true,
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 0),
                Texto(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{64134153-2E11-492F-8181-314091BA79A3}", "Copilot"),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Appx\RemoveDefaultMicrosoftStorePackages", "Enabled", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Appx\RemoveDefaultMicrosoftStorePackages\Microsoft.Copilot_8wekyb3d8bbwe", "RemovedPackage", 1),
                Cmd("sc stop WSAIFabricSvc"),
                Servico("WSAIFabricSvc", Desativado),
                PS("""
                    foreach ($nome in 'Microsoft.Windows.Copilot','MicrosoftWindows.Client.Copilot','Microsoft.Windows.Ai.Copilot.Provider','Microsoft.Copilot') {
                        Get-AppxPackage -AllUsers -Name "*$nome*" | Remove-AppxPackage -AllUsers -ErrorAction SilentlyContinue
                        Get-AppxProvisionedPackage -Online | Where-Object { $_.DisplayName -like "*$nome*" } | Remove-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue | Out-Null
                    }
                    """),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot"),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 1),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{64134153-2E11-492F-8181-314091BA79A3}"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Appx\RemoveDefaultMicrosoftStorePackages\Microsoft.Copilot_8wekyb3d8bbwe", "RemovedPackage"),
                Servico("WSAIFabricSvc", Manual),
                PS("Get-AppxPackage -AllUsers *Copilot* | ForEach-Object { Add-AppxPackage -Register \"$($_.InstallLocation)\\AppxManifest.xml\" -DisableDevelopmentMode -ErrorAction SilentlyContinue }"),
            ],
        },
        new Ajuste
        {
            Id = "WindowsRecall",
            Categoria = "IA e Copilot",
            Risco = Risco.Seguro,
            Nome = "Desativar o Windows Recall",
            Descricao = "Impede o Recall de tirar 'fotos' da sua tela para buscas com IA, desativa as tarefas e o recurso opcional do Recall.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "TurnOffSavingSnapshots", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "AllowRecallEnablement", 0),
                PS(@"foreach ($t in 'InitialConfiguration','PolicyConfiguration') { Disable-ScheduledTask -TaskPath '\Microsoft\Windows\WindowsAI\Recall\' -TaskName $t -ErrorAction SilentlyContinue | Out-Null }"),
                Cmd("dism /Online /Disable-Feature /FeatureName:Recall /NoRestart /Quiet"),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "TurnOffSavingSnapshots"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "AllowRecallEnablement"),
                PS(@"foreach ($t in 'InitialConfiguration','PolicyConfiguration') { Enable-ScheduledTask -TaskPath '\Microsoft\Windows\WindowsAI\Recall\' -TaskName $t -ErrorAction SilentlyContinue | Out-Null }"),
            ],
        },
        new Ajuste
        {
            Id = "WindowsAI",
            Categoria = "IA e Copilot",
            Risco = Risco.Moderado,
            Nome = "Desativar recursos de IA do Windows",
            Descricao = "Desliga IA no Bloco de Notas (Reescrever), Paint (Cocriador, Criador de Imagens), Edge (Compose), efeitos do Windows Studio, Copilot nos jogos e serviços AiFabric/InputInsights.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\GameBar", "UseGamingCopilot", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Control Panel\Glass", "IsEyeContactEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Control Panel\Glass", "IsVoiceFocusEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\Speech_OneCore\Settings\VoiceActivation\AppLaunchAllowed", "AgentAllowed", 0),
                Dword(HKCU, @"Software\Microsoft\Notepad", "ShowRewriteButton", 0),
                Dword(HKLM, @"SOFTWARE\Policies\WindowsNotepad", "DisableAIFeatures", 1),
                Dword(HKCU, @"Software\Microsoft\OneDrive", "EnablePeopleProcessing", 0),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\Paint", "AllowCocreator", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableImageCreator", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Intelligence", "AllowWindowsIntelligence", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", "ComposeEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", "GenAILocalFoundationalModelSettings", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "EnableDynamicContentInSearchBox", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAgentConnectors", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataCollection", 1),
                Cmd("sc stop AiFabric"),
                Servico("AiFabric", Desativado),
                Cmd("sc stop InputInsights"),
                Servico("InputInsights", Desativado),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\Input\InputInsights"" /disable"),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\WindowsAI\AIHost"" /disable"),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\WindowsAI\AIFeedback"" /disable"),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\GameBar", "UseGamingCopilot"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Control Panel\Glass", "IsEyeContactEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Control Panel\Glass", "IsVoiceFocusEnabled"),
                Dword(HKCU, @"Software\Microsoft\Speech_OneCore\Settings\VoiceActivation\AppLaunchAllowed", "AgentAllowed", 1),
                ApagarValor(HKCU, @"Software\Microsoft\Notepad", "ShowRewriteButton"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\WindowsNotepad", "DisableAIFeatures"),
                Dword(HKCU, @"Software\Microsoft\OneDrive", "EnablePeopleProcessing", 1),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\Paint", "AllowCocreator"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableImageCreator"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Intelligence", "AllowWindowsIntelligence"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", "ComposeEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Edge", "GenAILocalFoundationalModelSettings"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "EnableDynamicContentInSearchBox"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAgentConnectors"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataCollection"),
                Servico("AiFabric", Manual),
                Servico("InputInsights", Manual),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\Input\InputInsights"" /enable"),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\WindowsAI\AIHost"" /enable"),
                Cmd(@"schtasks /change /tn ""\Microsoft\Windows\WindowsAI\AIFeedback"" /enable"),
            ],
        },

        // ===================== Rede =====================
        new Ajuste
        {
            Id = "NetworkThrottling",
            Categoria = "Rede",
            Risco = Risco.Seguro,
            Nome = "Remover limite de rede durante multimídia",
            Descricao = "O Windows limita pacotes de rede enquanto toca áudio/vídeo. Este ajuste tira esse limite (NetworkThrottlingIndex).",
            Aviso = "Requer reiniciar o PC.",
            Ligar = [Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", 0xFFFFFFFF)],
            Desligar = [Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", 10)],
        },
        new Ajuste
        {
            Id = "Nagle",
            Categoria = "Rede",
            Risco = Risco.Seguro,
            Nome = "Desativar o algoritmo de Nagle",
            Descricao = "Envia pacotes TCP pequenos na hora, sem esperar juntar vários. Reduz latência em jogos online e acessos remotos.",
            Aviso = "Requer reiniciar o PC. Aplicado em todas as placas de rede.",
            Ligar =
            [
                PS(@"Get-ChildItem 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces' | ForEach-Object {
                        New-ItemProperty -Path $_.PSPath -Name TcpAckFrequency -Value 1 -PropertyType DWord -Force | Out-Null
                        New-ItemProperty -Path $_.PSPath -Name TCPNoDelay -Value 1 -PropertyType DWord -Force | Out-Null }"),
            ],
            Desligar =
            [
                PS(@"Get-ChildItem 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces' | ForEach-Object {
                        Remove-ItemProperty -Path $_.PSPath -Name TcpAckFrequency,TCPNoDelay -ErrorAction SilentlyContinue }"),
            ],
        },
        new Ajuste
        {
            Id = "RSS",
            Categoria = "Rede",
            Risco = Risco.Seguro,
            Nome = "Ativar RSS (Receive Side Scaling)",
            Descricao = "Distribui o processamento de pacotes recebidos entre vários núcleos da CPU. Normalmente já vem ligado.",
            Aviso = "Ao desligar este interruptor, o RSS é DESATIVADO (útil só para diagnóstico).",
            Ligar = [Cmd("netsh int tcp set global rss=enabled")],
            Desligar = [Cmd("netsh int tcp set global rss=disabled")],
        },
        new Ajuste
        {
            Id = "ECN",
            Categoria = "Rede",
            Risco = Risco.Seguro,
            Nome = "Ativar ECN (notificação de congestionamento)",
            Descricao = "Permite que roteadores avisem sobre congestionamento sem descartar pacotes.",
            Aviso = "Alguns roteadores antigos lidam mal com ECN; se a internet piorar, desligue.",
            Ligar = [Cmd("netsh int tcp set global ecncapability=enabled")],
            Desligar = [Cmd("netsh int tcp set global ecncapability=disabled")],
        },
        new Ajuste
        {
            Id = "CTCP",
            Categoria = "Rede",
            Risco = Risco.Seguro,
            Nome = "Usar controle de congestionamento CTCP",
            Descricao = "Troca o algoritmo TCP padrão pelo Compound TCP, que aproveita melhor conexões rápidas com latência alta.",
            Ligar =
            [
                Cmd("netsh int tcp set supplemental template=internet congestionprovider=ctcp"),
                PS("Set-NetTCPSetting -SettingName Internet,InternetCustom -CongestionProvider CTCP -ErrorAction SilentlyContinue"),
            ],
            Desligar =
            [
                Cmd("netsh int tcp set supplemental template=internet congestionprovider=default"),
                PS("Set-NetTCPSetting -SettingName Internet,InternetCustom -CongestionProvider Default -ErrorAction SilentlyContinue"),
            ],
        },
        new Ajuste
        {
            Id = "IPv6",
            Categoria = "Rede",
            Risco = Risco.Cuidado,
            Nome = "Desativar IPv6",
            Descricao = "Desliga o protocolo IPv6 em todas as placas de rede.",
            Aviso = "Requer reiniciar o PC. A Microsoft não recomenda: alguns recursos (Grupo Doméstico, DirectAccess, alguns jogos) dependem do IPv6.",
            Ligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents", 0xFF)],
            Desligar = [ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents")],
        },
        new Ajuste
        {
            Id = "P2PDelivery",
            Categoria = "Rede",
            Risco = Risco.Seguro,
            Nome = "Desativar entrega de atualizações P2P",
            Descricao = "Impede o Windows de usar sua internet para enviar atualizações a outros PCs (Otimização de Entrega).",
            Ligar = [Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", 0)],
            Desligar = [ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode")],
        },
        new Ajuste
        {
            Id = "Hotspot20",
            Categoria = "Rede",
            Risco = Risco.Seguro,
            Nome = "Desativar Hotspot 2.0",
            Descricao = "Impede conexão automática a redes Wi-Fi públicas compatíveis com Hotspot 2.0 (Passpoint).",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\WlanSvc\AnqpCache", "OsuRegistrationStatus", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\WcmSvc\wifinetworkmanager\config", "AutoConnectAllowedOEM", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\WlanSvc\AnqpCache", "OsuRegistrationStatus"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\WcmSvc\wifinetworkmanager\config", "AutoConnectAllowedOEM"),
            ],
        },
        new Ajuste
        {
            Id = "NetBIOS",
            Categoria = "Rede",
            Risco = Risco.Cuidado,
            Nome = "Desativar NetBIOS sobre TCP/IP",
            Descricao = "Desliga o protocolo antigo de nomes da rede local em todas as placas, reduzindo a exposição na LAN.",
            Aviso = "Acesso a pastas e equipamentos antigos pelo nome (\\\\SERVIDOR) pode parar de funcionar; acesso por IP continua.",
            Ligar =
            [
                PS(@"Get-ChildItem 'HKLM:\SYSTEM\CurrentControlSet\Services\NetBT\Parameters\Interfaces' | ForEach-Object {
                        Set-ItemProperty -Path $_.PSPath -Name NetbiosOptions -Value 2 -Type DWord }"),
            ],
            Desligar =
            [
                PS(@"Get-ChildItem 'HKLM:\SYSTEM\CurrentControlSet\Services\NetBT\Parameters\Interfaces' | ForEach-Object {
                        Set-ItemProperty -Path $_.PSPath -Name NetbiosOptions -Value 0 -Type DWord }"),
            ],
        },
    ];
}
