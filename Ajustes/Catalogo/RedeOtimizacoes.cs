using static PowerTuning.Core.Raiz;
using static PowerTuning.Ajustes.Acoes;

namespace PowerTuning.Ajustes.Catalogo;

/// <summary>
/// Ajustes de REDE (aba Otimizações da tela Rede; contam no domínio Desempenho).
///
/// Rede é a área com mais mito em "otimizadores". Ficaram de fora de propósito:
///  - CTCP: o padrão do Windows 10/11 é o CUBIC, que é mais moderno; trocar é piorar.
///  - RSS e ECN: o Windows já liga o que a placa suporta; forçar só causa problema em roteador velho.
///  - Desligar IPv6 por completo: a Microsoft não suporta e quebra recursos. No lugar, "preferir IPv4".
/// </summary>
public static class RedeOtimizacoes
{
    private const string Interfaces = @"HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces";
    private const string InterfacesNetBios = @"HKLM:\SYSTEM\CurrentControlSet\Services\NetBT\Parameters\Interfaces";

    public static List<Ajuste> Todos() =>
    [
        new Ajuste
        {
            Id = "RedeEntregaP2P",
            Categoria = "Rede",
            Risco = Risco.Seguro,
            Icone = "ArrowUpload20",
            Nome = "Atualizações não usam sua internet para outros PCs",
            Descricao = "A Otimização de Entrega baixa atualizações só da Microsoft, sem enviar pedaços delas para outros computadores pela sua conexão.",
            Ligar = [Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", 0)],
            Desligar = [ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode")],
        },
        new Ajuste
        {
            Id = "RedeLimiteMultimidia",
            Categoria = "Rede",
            Risco = Risco.Seguro,
            Icone = "Gauge20",
            Nome = "Sem limite de rede enquanto toca áudio ou vídeo",
            Descricao = "Por padrão, com música ou vídeo tocando, o Windows limita os pacotes de rede para o som não picotar. Em PC atual isso só atrapalha downloads e jogos.",
            Aviso = "Requer reiniciar o PC.",
            Ligar = [Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", 0xFFFFFFFF)],
            Desligar = [Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", 10)],
        },
        new Ajuste
        {
            Id = "RedeEconomiaPlaca",
            Categoria = "Rede",
            Risco = Risco.Moderado,
            Icone = "PlugDisconnected20",
            Nome = "Placa de rede sem economia de energia",
            Descricao = "Impede o Windows de desligar a placa de rede (cabo e Wi-Fi) para economizar energia. Resolve a internet que \"cai\" sozinha ou demora a voltar depois da suspensão.",
            Aviso = "Em notebook, gasta um pouco mais de bateria. Vale para as placas instaladas agora.",
            Ligar = [PS("Get-NetAdapter -Physical | Disable-NetAdapterPowerManagement -NoRestart -ErrorAction SilentlyContinue")],
            Desligar = [PS("Get-NetAdapter -Physical | Enable-NetAdapterPowerManagement -NoRestart -ErrorAction SilentlyContinue")],
        },
        new Ajuste
        {
            Id = "RedePreferirIPv4",
            Categoria = "Rede",
            Risco = Risco.Moderado,
            Icone = "Globe20",
            Nome = "Preferir IPv4 em vez de IPv6",
            Descricao = "O IPv6 continua ligado, mas quando um site tem os dois endereços, o Windows usa o IPv4. É o jeito recomendado pela Microsoft de contornar provedor ou VPN com IPv6 instável.",
            Aviso = "Requer reiniciar o PC.",
            Ligar = [Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents", 0x20)],
            Desligar = [ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents")],
        },
        new Ajuste
        {
            Id = "RedeNagle",
            Categoria = "Rede",
            Risco = Risco.Moderado,
            Icone = "Games20",
            Nome = "Desligar o atraso de Nagle (programas antigos)",
            Descricao = "Pacotes pequenos de TCP saem na hora, sem esperar juntar outros. Só faz diferença em jogos e programas antigos: os atuais já pedem isso sozinhos.",
            Aviso = "Requer reiniciar o PC. Vale para as placas de rede instaladas agora.",
            Ligar =
            [
                PS($"Get-ChildItem '{Interfaces}' | ForEach-Object {{ " +
                   "New-ItemProperty -Path $_.PSPath -Name TcpAckFrequency -Value 1 -PropertyType DWord -Force | Out-Null; " +
                   "New-ItemProperty -Path $_.PSPath -Name TCPNoDelay -Value 1 -PropertyType DWord -Force | Out-Null }"),
            ],
            Desligar =
            [
                PS($"Get-ChildItem '{Interfaces}' | ForEach-Object {{ " +
                   "Remove-ItemProperty -Path $_.PSPath -Name TcpAckFrequency,TCPNoDelay -ErrorAction SilentlyContinue }"),
            ],
        },
        new Ajuste
        {
            Id = "RedeLlmnr",
            Categoria = "Rede",
            Risco = Risco.Moderado,
            Icone = "ShieldGlobe20",
            Nome = "Desligar o LLMNR",
            Descricao = "Desliga um protocolo antigo de descoberta de nomes que permite a alguém na mesma rede (Wi-Fi público, por exemplo) se passar por outro computador e capturar senhas.",
            Aviso = "Em rede sem servidor DNS local, acessar outro PC pelo nome pode demorar mais. Pelo IP continua igual.",
            Ligar = [Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows NT\DNSClient", "EnableMulticast", 0)],
            Desligar = [ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows NT\DNSClient", "EnableMulticast")],
        },
        new Ajuste
        {
            Id = "RedeNetBios",
            Categoria = "Rede",
            Risco = Risco.Cuidado,
            Icone = "ShieldGlobe20",
            Nome = "Desligar o NetBIOS sobre TCP/IP",
            Descricao = "Desliga o protocolo de nomes do tempo do Windows 95 em todas as placas. Diminui o que o PC expõe na rede local.",
            Aviso = "Impressoras, NAS e PCs antigos acessados pelo nome (\\\\SERVIDOR) podem sumir da rede. Pelo IP continuam funcionando.",
            Ligar =
            [
                // 2 = desligado; 0 = "usar a configuração do DHCP", o padrão
                PS($"Get-ChildItem '{InterfacesNetBios}' | ForEach-Object {{ Set-ItemProperty -Path $_.PSPath -Name NetbiosOptions -Value 2 -Type DWord }}"),
            ],
            Desligar =
            [
                PS($"Get-ChildItem '{InterfacesNetBios}' | ForEach-Object {{ Set-ItemProperty -Path $_.PSPath -Name NetbiosOptions -Value 0 -Type DWord }}"),
            ],
        },
    ];
}
