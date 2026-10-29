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
    public static List<Ajuste> Todos() =>
    [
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
