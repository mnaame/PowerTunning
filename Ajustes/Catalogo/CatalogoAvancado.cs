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
