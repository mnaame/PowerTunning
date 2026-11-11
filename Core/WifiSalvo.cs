using System.Xml.Linq;

namespace PowerTuning.Core;

/// <summary>Uma rede Wi-Fi salva no PC.</summary>
public class RedeWifi : Observavel
{
    public string Nome { get; init; } = "";
    public string Seguranca { get; init; } = "";

    /// <summary>Vazia em rede aberta ou empresarial (lá a senha é de cada usuário, não da rede).</summary>
    public string Senha { get; init; } = "";

    private bool _mostrar;
    /// <summary>A tela mostra a senha só quando o técnico pede (o cliente pode estar olhando).</summary>
    public bool Mostrar
    {
        get => _mostrar;
        set { if (Definir(ref _mostrar, value)) Avisar(nameof(SenhaVisivel)); }
    }

    public string SenhaVisivel => Senha.Length == 0 ? "(sem senha salva)" : Mostrar ? Senha : new string('•', 10);
}

/// <summary>
/// As redes Wi-Fi que o PC já conhece, com a senha. O "netsh wlan export profile key=clear"
/// grava um XML por rede, no mesmo formato em qualquer idioma do Windows (o texto do
/// "netsh wlan show profile" muda com o idioma, o XML não). Os XML vão para uma pasta
/// temporária e são apagados logo depois da leitura. As senhas NUNCA vão para o log.
/// </summary>
public static class WifiSalvo
{
    private static readonly XNamespace Ns = "http://www.microsoft.com/networking/WLAN/profile/v1";

    public static async Task<List<RedeWifi>> ListarAsync()
    {
        var pasta = Path.Combine(Path.GetTempPath(), $"PowerTuning-wifi-{Guid.NewGuid():N}");
        Directory.CreateDirectory(pasta);
        try
        {
            var r = await ComandoRunner.ExecutarAsync("netsh.exe", $"wlan export profile key=clear folder=\"{pasta}\"");
            var redes = Directory.GetFiles(pasta, "*.xml").Select(Ler).Where(w => w != null).Select(w => w!)
                .OrderBy(w => w.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();

            // Sem o serviço de Wi-Fi (PC só com cabo) o netsh falha: devolve a lista vazia
            Log.Info($"Wi-Fi salvo: {redes.Count} rede(s){(r.Sucesso ? "" : " (netsh sem serviço WLAN)")}");
            return redes;
        }
        finally
        {
            // Os XML têm as senhas em texto legível: não podem ficar no disco
            try { Directory.Delete(pasta, recursive: true); }
            catch (Exception ex) { Log.Erro($"Apagar a pasta temporária do Wi-Fi: {ex.Message}"); }
        }
    }

    /// <summary>Lê um XML de perfil. Público para os testes.</summary>
    public static RedeWifi? Ler(string arquivo)
    {
        try
        {
            var xml = XDocument.Load(arquivo);
            var raiz = xml.Root;
            if (raiz == null) return null;

            var nome = raiz.Element(Ns + "SSIDConfig")?.Element(Ns + "SSID")?.Element(Ns + "name")?.Value
                       ?? raiz.Element(Ns + "name")?.Value ?? "";
            var seguranca = raiz.Descendants(Ns + "authentication").FirstOrDefault()?.Value ?? "";
            var chave = raiz.Descendants(Ns + "sharedKey").FirstOrDefault();
            var senha = chave?.Element(Ns + "protected")?.Value == "false" ? chave.Element(Ns + "keyMaterial")?.Value ?? "" : "";

            return new RedeWifi { Nome = nome, Seguranca = NomeSeguranca(seguranca), Senha = senha };
        }
        catch (Exception ex)
        {
            Log.Erro($"Ler perfil Wi-Fi {Path.GetFileName(arquivo)}: {ex.Message}");
            return null;
        }
    }

    private static string NomeSeguranca(string codigo) => codigo switch
    {
        "open" => "Aberta (sem senha)",
        "WPA2PSK" => "WPA2",
        "WPA3SAE" => "WPA3",
        "WPAPSK" => "WPA (antiga)",
        "WPA2" or "WPA3ENT" or "WPA3ENT192" or "WPA" => "Empresarial (usuário e senha)",
        "shared" => "WEP (insegura)",
        _ => codigo,
    };
}
