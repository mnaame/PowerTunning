using System.Text;
using System.Text.Json.Serialization;

namespace PowerTuning.Core;

/// <summary>Um programa de um kit: o id do winget e um nome para mostrar.</summary>
public class ItemKit : Observavel
{
    public string Id { get; set; } = "";
    public string Nome { get; set; } = "";

    private bool _selecionado = true;
    [JsonIgnore] public bool Selecionado { get => _selecionado; set => Definir(ref _selecionado, value); }

    private string _situacao = "";
    /// <summary>"Instalado", "Já estava instalado", "Falhou (código X)"... durante e depois da instalação.</summary>
    [JsonIgnore] public string Situacao { get => _situacao; set => Definir(ref _situacao, value); }
}

/// <summary>Uma lista de programas para instalar de uma vez depois de formatar.</summary>
public class Kit
{
    public string Nome { get; set; } = "";
    public List<ItemKit> Programas { get; set; } = [];
    public override string ToString() => $"{Nome} ({Programas.Count})";
}

public record ResultadoKit(int Instalados, int JaTinha, int Falhas, bool Cancelado);

/// <summary>
/// Kit pós-formatação: listas prontas (e editáveis) de programas que o winget instala em sequência, sem janelas.
/// Os kits ficam em %LocalAppData%\PowerTuning\kits.json. Os ids foram conferidos com "winget show".
/// </summary>
public static class KitProgramas
{
    private static readonly string Arquivo = Path.Combine(Log.Pasta, "kits.json");

    public static List<Kit> Padrao() =>
    [
        new Kit
        {
            Nome = "Básico",
            Programas =
            [
                new() { Id = "Google.Chrome", Nome = "Google Chrome" },
                new() { Id = "Mozilla.Firefox.pt-BR", Nome = "Mozilla Firefox (português)" },
                new() { Id = "7zip.7zip", Nome = "7-Zip" },
                new() { Id = "VideoLAN.VLC", Nome = "VLC" },
                new() { Id = "Adobe.Acrobat.Reader.64-bit", Nome = "Adobe Acrobat Reader" },
                new() { Id = "AnyDesk.AnyDesk", Nome = "AnyDesk" },
                new() { Id = "9NKSQGP7F2NH", Nome = "WhatsApp (Microsoft Store)" },
                new() { Id = "Microsoft.VCRedist.2015+.x64", Nome = "Visual C++ 2015-2022 (x64)" },
                new() { Id = "Microsoft.DotNet.DesktopRuntime.8", Nome = ".NET Desktop Runtime 8" },
            ],
        },
        new Kit
        {
            Nome = "Escritório",
            Programas =
            [
                new() { Id = "TheDocumentFoundation.LibreOffice", Nome = "LibreOffice" },
                new() { Id = "Zoom.Zoom", Nome = "Zoom" },
                new() { Id = "Microsoft.Teams", Nome = "Microsoft Teams" },
                new() { Id = "PDFsam.PDFsam", Nome = "PDFsam (juntar/dividir PDF)" },
                new() { Id = "Notepad++.Notepad++", Nome = "Notepad++" },
                new() { Id = "TeamViewer.TeamViewer", Nome = "TeamViewer" },
            ],
        },
        new Kit
        {
            Nome = "Jogos",
            Programas =
            [
                new() { Id = "Valve.Steam", Nome = "Steam" },
                new() { Id = "Discord.Discord", Nome = "Discord" },
                new() { Id = "EpicGames.EpicGamesLauncher", Nome = "Epic Games Launcher" },
                new() { Id = "Ubisoft.Connect", Nome = "Ubisoft Connect" },
                new() { Id = "ElectronicArts.EADesktop", Nome = "EA app" },
                new() { Id = "Microsoft.DirectX", Nome = "DirectX (jogos antigos)" },
                new() { Id = "OBSProject.OBSStudio", Nome = "OBS Studio" },
                new() { Id = "Spotify.Spotify", Nome = "Spotify" },
            ],
        },
    ];

    public static List<Kit> Listar()
    {
        var kits = ArquivoJson.Ler<List<Kit>>(Arquivo);
        return kits.Count > 0 ? kits : Padrao();
    }

    public static void Salvar(List<Kit> kits) => ArquivoJson.Gravar(Arquivo, kits);

    public static List<Kit> RestaurarPadrao()
    {
        var kits = Padrao();
        Salvar(kits);
        Log.Info("Kits pós-formatação: restaurados os kits padrão.");
        return kits;
    }

    /// <summary>Junta o programa ao kit (se ainda não estiver) e salva. Devolve false se já estava.</summary>
    public static bool Adicionar(List<Kit> kits, Kit kit, string id, string nome)
    {
        if (kit.Programas.Any(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase))) return false;
        kit.Programas.Add(new ItemKit { Id = id, Nome = nome });
        Salvar(kits);
        Log.Info($"Kit {kit.Nome}: adicionou {id}");
        return true;
    }

    public static void Remover(List<Kit> kits, Kit kit, ItemKit item)
    {
        kit.Programas.Remove(item);
        Salvar(kits);
        Log.Info($"Kit {kit.Nome}: removeu {item.Id}");
    }

    private static string SemAspas(string id) => id.Replace("\"", "");

    /// <summary>O winget acha o programa como instalado? ("winget list --id" sai com 0 quando acha.)</summary>
    public static async Task<bool> JaInstaladoAsync(string id)
    {
        var r = await ComandoRunner.ExecutarAsync("winget.exe",
            $"list --id \"{SemAspas(id)}\" -e --accept-source-agreements --disable-interactivity", Encoding.UTF8);
        return r.Sucesso;
    }

    // Códigos do winget que querem dizer "já está instalado" (não é erro)
    private static readonly HashSet<int> CodigosJaInstalado = [unchecked((int)0x8A15002B), unchecked((int)0x8A150061)];

    /// <summary>
    /// Instala os programas um por um, sem janelas, pulando os que já estão instalados (não atualiza nada).
    /// "linha" recebe a saída do winget ao vivo; cada item tem a Situacao atualizada.
    /// </summary>
    public static async Task<ResultadoKit> InstalarAsync(IReadOnlyList<ItemKit> itens, Action<string> linha, CancellationToken cancelamento)
    {
        int instalados = 0, jaTinha = 0, falhas = 0;
        foreach (var item in itens)
        {
            if (cancelamento.IsCancellationRequested)
                return new ResultadoKit(instalados, jaTinha, falhas, true);

            item.Situacao = "Conferindo...";
            if (await JaInstaladoAsync(item.Id))
            {
                item.Situacao = "Já estava instalado";
                jaTinha++;
                linha($"= {item.Nome}: já estava instalado.");
                continue;
            }

            item.Situacao = "Instalando...";
            linha($"> winget install {item.Id}");
            int codigo;
            try
            {
                codigo = await Winget.AcaoAoVivoAsync("install", item.Id, linha, cancelamento, silencioso: true);
            }
            catch (OperationCanceledException)
            {
                item.Situacao = "Cancelado";
                return new ResultadoKit(instalados, jaTinha, falhas, true);
            }

            if (codigo == -1) { item.Situacao = "Cancelado"; return new ResultadoKit(instalados, jaTinha, falhas, true); }
            if (codigo == 0)
            {
                item.Situacao = "Instalado";
                instalados++;
                Atendimento.Registrar($"Kit pós-formatação: instalou {item.Nome}");
            }
            else if (CodigosJaInstalado.Contains(codigo))
            {
                item.Situacao = "Já estava instalado";
                jaTinha++;
            }
            else
            {
                item.Situacao = $"Falhou (código {codigo})";
                falhas++;
                Log.Erro($"Kit: {item.Id} terminou com código {codigo}");
            }
        }
        Log.Info($"Kit pós-formatação: {instalados} instalado(s), {jaTinha} já tinha, {falhas} falha(s).");
        return new ResultadoKit(instalados, jaTinha, falhas, false);
    }
}
