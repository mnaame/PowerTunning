using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace PowerTuning.Core;

/// <summary>Uma etapa do diagnóstico. Ok: true = passou, false = falhou, null = não deu para concluir.</summary>
public record EtapaRede(string Nome, bool? Ok, string Detalhe)
{
    public string Simbolo => Ok switch { true => "✓", false => "✗", null => "–" };
}

/// <summary>O resultado completo: as etapas e o veredito em português, pronto para o técnico.</summary>
public record ResultadoDiagnosticoRede(List<EtapaRede> Etapas, string Veredito, bool Funcionando);

/// <summary>
/// "Diagnosticar a conexão": testa a rede em camadas, do mais perto ao mais longe, e diz em que
/// ponto ela quebra. É o raciocínio do técnico, automatizado:
///   1. Placa de rede: o PC está conectado e recebeu um endereço?
///   2. Roteador: o PC alcança o roteador (gateway)?
///   3. Internet: o roteador sai para a internet? (ping num IP, sem depender de DNS)
///   4. DNS: os nomes de site viram endereço?
///   5. Navegação: uma página de teste da Microsoft abre e vem com o conteúdo certo?
///      (é a mesma página que o Windows usa para mostrar "Sem internet"; se vier outro conteúdo,
///      há um portal de login no caminho, como em Wi-Fi de hotel)
/// Tudo é só leitura: nada é alterado no PC.
/// </summary>
public static class DiagnosticoRede
{
    private const string PaginaTeste = "http://www.msftconnecttest.com/connecttest.txt";
    private const string ConteudoTeste = "Microsoft Connect Test";
    private static readonly string[] IpsInternet = ["1.1.1.1", "8.8.8.8"];

    public static async Task<ResultadoDiagnosticoRede> DiagnosticarAsync(Action<string>? linha = null)
    {
        var etapas = new List<EtapaRede>();
        void Anotar(EtapaRede e)
        {
            etapas.Add(e);
            linha?.Invoke($"{e.Simbolo} {e.Nome}: {e.Detalhe}");
        }

        // ---------- 1. Placa de rede ----------
        var placa = PlacaPrincipal();
        if (placa == null)
        {
            Anotar(new("Placa de rede", false, "nenhuma placa conectada com endereço IPv4"));
            return Fim(etapas, "O PC não está conectado a nenhuma rede: cabo solto ou Wi-Fi desligado/desconectado. Confira o ícone de rede na barra de tarefas e o modo avião.");
        }
        var (nome, ip, gateway) = placa.Value;
        if (ip.StartsWith("169.254."))
        {
            Anotar(new("Placa de rede", false, $"{nome} com endereço automático {ip} (não recebeu do roteador)"));
            return Fim(etapas, "A placa está conectada, mas o roteador não entregou um endereço (DHCP). Use \"Renovar IP\"; se não resolver, reinicie o roteador.");
        }
        Anotar(new("Placa de rede", true, $"{nome} · IP {ip}"));

        // ---------- 2. Roteador ----------
        if (gateway == null)
        {
            Anotar(new("Roteador", false, "a placa não tem gateway (roteador) configurado"));
            return Fim(etapas, "A placa tem IP mas nenhum roteador configurado: costuma ser IP fixo digitado errado. Use \"Renovar IP\" ou volte a placa para automático (ncpa.cpl).");
        }
        var pingRoteador = await PingarAsync(gateway, 4);
        var roteadorOk = pingRoteador.Respostas > 0;
        // Roteador que não responde não é prova de defeito (alguns ignoram ping): fica "–", não "✗"
        Anotar(new("Roteador", roteadorOk ? true : null, roteadorOk
            ? $"{gateway} respondeu {pingRoteador.Respostas} de 4 · média {pingRoteador.MediaMs} ms"
            : $"{gateway} não respondeu ao ping (alguns roteadores ignoram ping)"));

        // ---------- 3. Internet (sem DNS) ----------
        var melhorInternet = new ResultadoPing(0, 3, 0);
        foreach (var alvo in IpsInternet)
        {
            var r = await PingarAsync(alvo, 3);
            if (r.Respostas > melhorInternet.Respostas) melhorInternet = r;
            if (r.Respostas == 3) break;
        }
        var internetPorPing = melhorInternet.Respostas > 0;
        Anotar(new("Internet", internetPorPing ? true : null, internetPorPing
            ? $"respondeu {melhorInternet.Respostas} de 3 · média {melhorInternet.MediaMs} ms"
            : "1.1.1.1 e 8.8.8.8 não responderam ao ping"));

        // ---------- 4. DNS ----------
        var relogio = Stopwatch.StartNew();
        bool dnsOk;
        try
        {
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            var enderecos = await Dns.GetHostAddressesAsync("www.microsoft.com", limite.Token);
            dnsOk = enderecos.Length > 0;
            Anotar(new("DNS", dnsOk, dnsOk ? $"www.microsoft.com → {enderecos[0]} em {relogio.ElapsedMilliseconds} ms" : "nenhum endereço"));
        }
        catch (Exception ex)
        {
            dnsOk = false;
            Anotar(new("DNS", false, $"não respondeu ({Curto(ex)})"));
        }

        // ---------- 5. Navegação ----------
        bool? navegacaoOk;
        var portal = false;
        try
        {
            // HttpClient usa o proxy do Windows, como o navegador: se o proxy estiver quebrado, aparece aqui
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            relogio.Restart();
            var texto = await http.GetStringAsync(PaginaTeste);
            portal = !texto.Trim().StartsWith(ConteudoTeste, StringComparison.Ordinal);
            navegacaoOk = !portal;
            Anotar(new("Navegação", navegacaoOk, portal
                ? "a página de teste veio com outro conteúdo (portal de login no caminho)"
                : $"página de teste da Microsoft aberta em {relogio.ElapsedMilliseconds} ms"));
        }
        catch (Exception ex)
        {
            navegacaoOk = false;
            Anotar(new("Navegação", false, $"a página de teste não abriu ({Curto(ex)})"));
        }

        // ---------- Veredito: a primeira camada que falhou explica o problema ----------
        if (navegacaoOk == true)
        {
            var avisos = new List<string>();
            if (roteadorOk && pingRoteador.Perdas > 0)
                avisos.Add($"o roteador perdeu {pingRoteador.Perdas} de 4 pacotes (sinal de Wi-Fi fraco ou cabo ruim)");
            else if (roteadorOk && pingRoteador.MediaMs > 30)
                avisos.Add($"o roteador demora {pingRoteador.MediaMs} ms para responder (o normal é menos de 10 ms; sinal de Wi-Fi fraco ou rede congestionada)");
            if (internetPorPing && melhorInternet.MediaMs > 150)
                avisos.Add($"a internet está com {melhorInternet.MediaMs} ms de atraso (alto para jogos e chamadas de vídeo)");

            return Fim(etapas, avisos.Count == 0
                ? "Conexão funcionando em todas as etapas. Se o cliente reclama de lentidão, meça a velocidade num site de teste e compare com o plano contratado."
                : "A conexão funciona, mas " + string.Join("; e ", avisos) + ".", funcionando: true);
        }
        if (portal)
            return Fim(etapas, "Há um portal de login no caminho (Wi-Fi de hotel, empresa ou condomínio). Abra o navegador e entre com o usuário e a senha da rede.");
        if (!roteadorOk && !internetPorPing && !dnsOk)
            return Fim(etapas, "O PC não alcança o roteador. Confira o cabo ou a força do Wi-Fi e reinicie o roteador. Se outros aparelhos também estão sem internet, o problema é o roteador ou o provedor.");
        if (!internetPorPing && !dnsOk)
            return Fim(etapas, "O PC chega ao roteador, mas o roteador não sai para a internet. Reinicie o modem/roteador (30 segundos desligado); se continuar, o problema é do provedor.");
        if (!dnsOk)
            return Fim(etapas, "A internet funciona, mas o DNS não responde, por isso os sites não abrem. Troque o DNS do adaptador para Cloudflare ou Google (botões ao lado) e limpe o cache DNS.");
        return Fim(etapas, "A internet e o DNS funcionam, mas a navegação está bloqueada. Suspeite de proxy (veja o item \"Proxy do Windows\" em Segurança), do firewall do antivírus ou de um \"acelerador de internet\" instalado.");
    }

    private static ResultadoDiagnosticoRede Fim(List<EtapaRede> etapas, string veredito, bool funcionando = false)
    {
        Log.Info($"Diagnóstico de rede: {string.Join(" | ", etapas.Select(e => $"{e.Nome} {e.Simbolo}"))} → {veredito}");
        return new(etapas, veredito, funcionando);
    }

    /// <summary>
    /// A placa que leva à internet: ligada, com IPv4, e de preferência com gateway (é por ela que o
    /// tráfego sai). Fora: loopback, túneis e as placas virtuais de VM/VPN sem gateway.
    /// </summary>
    private static (string Nome, string Ip, string? Gateway)? PlacaPrincipal()
    {
        var candidatas = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                        n.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel))
            .Select(n =>
            {
                var props = n.GetIPProperties();
                var ip = props.UnicastAddresses.FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString();
                var gw = props.GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork &&
                                                                    !g.Address.Equals(IPAddress.Any))?.Address.ToString();
                return (Nome: n.Name, Ip: ip, Gateway: gw);
            })
            .Where(c => c.Ip != null)
            .OrderByDescending(c => c.Gateway != null)
            .ToList();

        if (candidatas.Count == 0) return null;
        var p = candidatas[0];
        return (p.Nome, p.Ip!, p.Gateway);
    }

    private record ResultadoPing(int Respostas, int Perdas, long MediaMs);

    private static async Task<ResultadoPing> PingarAsync(string alvo, int vezes)
    {
        var tempos = new List<long>();
        using var ping = new Ping();
        for (var i = 0; i < vezes; i++)
        {
            try
            {
                var r = await ping.SendPingAsync(alvo, 2000);
                if (r.Status == IPStatus.Success) tempos.Add(r.RoundtripTime);
            }
            catch (PingException) { /* sem rota: conta como perda */ }
        }
        return new(tempos.Count, vezes - tempos.Count, tempos.Count > 0 ? (long)tempos.Average() : 0);
    }

    private static string Curto(Exception ex) =>
        (ex.InnerException?.Message ?? ex.Message) is var m && m.Length > 90 ? m[..90] + "..." : ex.InnerException?.Message ?? ex.Message;
}
