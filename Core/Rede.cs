using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace PowerTunning.Core;

public class AdaptadorInfo
{
    public string Nome { get; init; } = "";       // nome da conexão, ex.: "Ethernet", "Wi-Fi"
    public string Descricao { get; init; } = "";  // nome da placa, ex.: "Realtek PCIe GbE"
    public string Ipv4 { get; init; } = "";
    public string Gateway { get; init; } = "";
    public string Dns { get; init; } = "";
    public string Mac { get; init; } = "";
    public string Velocidade { get; init; } = "";

    public string Resumo =>
        $"IPv4: {Vazio(Ipv4)}{Environment.NewLine}" +
        $"Gateway: {Vazio(Gateway)}{Environment.NewLine}" +
        $"DNS: {Vazio(Dns)}{Environment.NewLine}" +
        $"MAC: {Mac}   Velocidade: {Velocidade}";

    private static string Vazio(string texto) => string.IsNullOrWhiteSpace(texto) ? "—" : texto;
}

/// <summary>
/// Informações de rede via classe NetworkInterface do .NET: é o mesmo dado
/// que o "ipconfig /all" mostra, só que já organizado em objetos.
/// </summary>
public static class Rede
{
    public static List<AdaptadorInfo> ListarAdaptadores()
    {
        return NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up
                        && n.NetworkInterfaceType != NetworkInterfaceType.Loopback
                        && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
            .Select(n =>
            {
                var ip = n.GetIPProperties();
                return new AdaptadorInfo
                {
                    Nome = n.Name,
                    Descricao = n.Description,
                    Ipv4 = string.Join(", ", ip.UnicastAddresses
                        .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                        .Select(a => $"{a.Address}/{a.PrefixLength}")),
                    Gateway = string.Join(", ", ip.GatewayAddresses
                        .Where(g => g.Address.AddressFamily == AddressFamily.InterNetwork)
                        .Select(g => g.Address.ToString())),
                    Dns = string.Join(", ", ip.DnsAddresses
                        .Where(d => d.AddressFamily == AddressFamily.InterNetwork)
                        .Select(d => d.ToString())),
                    Mac = string.Join("-", n.GetPhysicalAddress().GetAddressBytes().Select(b => b.ToString("X2"))),
                    Velocidade = n.Speed > 0 ? $"{n.Speed / 1_000_000} Mbps" : "—",
                };
            })
            .ToList();
    }

    /// <summary>IP do adaptador que tem gateway (normalmente o que dá acesso à internet).</summary>
    public static string IpPrincipal()
    {
        var principal = ListarAdaptadores().FirstOrDefault(a => !string.IsNullOrEmpty(a.Gateway));
        if (principal == null) return "Sem conexão";
        return $"{principal.Ipv4.Split(',')[0]} ({principal.Nome})";
    }
}
