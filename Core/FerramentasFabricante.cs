using System.Management;

namespace PowerTuning.Core;

/// <summary>O que importa do hardware para escolher a ferramenta de drivers de cada fabricante.</summary>
public record EquipamentoInfo(IReadOnlyList<string> PlacasVideo, string FabricanteCpu, IReadOnlyList<string> PlacasRede,
    string FabricanteSistema, string ModeloSistema, string FabricantePlacaMae, string ModeloPlacaMae);

/// <summary>Uma ferramenta OFICIAL de drivers de um fabricante, sugerida pelo hardware do PC.</summary>
public class FerramentaFabricante : Observavel
{
    public required string Nome { get; init; }
    public required string Motivo { get; init; }        // "Placa de vídeo NVIDIA GeForce RTX 3060"
    public required string Site { get; init; }          // página oficial (download ou suporte)
    public string? IdWinget { get; init; }               // null = o fabricante não publica no winget (só o site)
    public string Observacao { get; init; } = "";
    public string TextoSite { get; init; } = "Site oficial";   // "Pesquisar" quando o link é uma pesquisa (marca desconhecida)
    public string[] Executaveis { get; init; } = [];     // caminhos com %ProgramFiles%, para o botão Abrir
    public string[] NomesNaLista { get; init; } = [];    // como o programa aparece no "winget list" quando instalado por fora

    private bool _instalada;
    public bool Instalada
    {
        get => _instalada;
        set { if (Definir(ref _instalada, value)) { Avisar(nameof(PodeInstalar)); Avisar(nameof(PodeAbrir)); Avisar(nameof(SituacaoTexto)); } }
    }

    public bool PodeInstalar => IdWinget != null && !Instalada;
    public bool PodeAbrir => Instalada && ExecutavelEncontrado != null;
    public bool SoSite => IdWinget == null && !Instalada;
    public string SituacaoTexto => Instalada ? "Instalada" : IdWinget != null ? "Não instalada" : "Baixar pelo site";

    public string? ExecutavelEncontrado =>
        Executaveis.Select(Environment.ExpandEnvironmentVariables).FirstOrDefault(File.Exists);
}

/// <summary>
/// Escolhe as ferramentas de drivers dos fabricantes para este PC. O Windows Update costuma ter drivers
/// de vídeo e chipset mais antigos; para eles o certo é o programa oficial da marca. Só sugerimos
/// ferramentas dos próprios fabricantes (nada de "atualizadores" com banco de drivers de terceiros).
/// IDs do winget conferidos com "winget show" em 2026-12-05. O AMD Adrenalin não está no winget
/// (o "AMD Software: Cloud Edition" que aparece lá é para servidores, não para PCs): vai pelo site.
/// </summary>
public static class FerramentasFabricante
{
    public static async Task<List<FerramentaFabricante>> ListarAsync()
    {
        var info = await Task.Run(LerEquipamento);
        var lista = Sugerir(info);
        await DetectarInstaladasAsync(lista);
        Log.Info($"Drivers: ferramentas sugeridas: {(lista.Count == 0 ? "nenhuma" : string.Join(", ", lista.Select(f => f.Nome + (f.Instalada ? " (instalada)" : ""))))}.");
        return lista;
    }

    /// <summary>Instala pelo winget, mostrando o andamento. Devolve o código de saída (0 = deu certo).</summary>
    public static async Task<int> InstalarAsync(FerramentaFabricante f, Action<string> linha, CancellationToken cancelamento)
    {
        if (f.IdWinget == null) return -1;
        var codigo = await Winget.AcaoAoVivoAsync("install", f.IdWinget, linha, cancelamento);
        if (codigo == 0)
        {
            f.Instalada = true;
            Log.Info($"Drivers: {f.Nome} instalado pelo winget ({f.IdWinget}).");
            Atendimento.Registrar($"Pacotes: instalou {f.Nome} (atualizador de drivers do fabricante)");
        }
        return codigo;
    }

    /// <summary>Abre o programa instalado ou, sem ele, o site oficial.</summary>
    public static void Abrir(FerramentaFabricante f)
    {
        if (f.ExecutavelEncontrado is { } exe) Sistema.Abrir(exe);
        else Sistema.Abrir(f.Site);
    }

    // ---------- Escolha (sem acesso ao sistema: dá para testar com qualquer EquipamentoInfo) ----------

    internal static List<FerramentaFabricante> Sugerir(EquipamentoInfo e)
    {
        var lista = new List<FerramentaFabricante>();
        static bool Tem(string texto, params string[] partes) => partes.Any(p => texto.Contains(p, StringComparison.OrdinalIgnoreCase));

        // Placas "falsas" (acesso remoto, adaptador básico da Microsoft) não contam
        var placas = e.PlacasVideo.Where(p => !Tem(p, "Microsoft", "Remote", "Virtual", "Parsec", "Meta ", "Citrix")).ToList();

        // NVIDIA
        var nvidia = placas.Where(p => Tem(p, "NVIDIA")).ToList();
        if (nvidia.Count > 0)
            lista.Add(new FerramentaFabricante
            {
                Nome = "NVIDIA App",
                Motivo = $"Placa de vídeo {string.Join(" e ", nvidia)}",
                IdWinget = "XP8CLZL93F5Z4P",   // pela Microsoft Store (fonte msstore do winget)
                Site = "https://www.nvidia.com/pt-br/software/nvidia-app/",
                Executaveis = [@"%ProgramFiles%\NVIDIA Corporation\NVIDIA App\CEF\NVIDIA App.exe"],
                NomesNaLista = ["NVIDIA App"],
                Observacao = "Substitui o GeForce Experience. Atualiza o driver de vídeo com um clique.",
            });

        // AMD: placa Radeon e/ou processador AMD (chipset)
        var radeon = placas.Where(p => Tem(p, "AMD", "Radeon")).ToList();
        var cpuAmd = Tem(e.FabricanteCpu, "AMD");
        if (radeon.Count > 0 || cpuAmd)
        {
            var motivos = new List<string>();
            if (radeon.Count > 0) motivos.Add($"Placa de vídeo {string.Join(" e ", radeon)}");
            if (cpuAmd) motivos.Add("processador AMD (drivers de chipset)");
            lista.Add(new FerramentaFabricante
            {
                Nome = radeon.Count > 0 ? "AMD Software: Adrenalin Edition" : "Drivers de chipset AMD",
                Motivo = string.Join(" e ", motivos),
                Site = "https://www.amd.com/pt/support/download/drivers.html",
                Executaveis = [@"%ProgramFiles%\AMD\CNext\CNext\RadeonSoftware.exe"],
                NomesNaLista = radeon.Count > 0 ? ["AMD Software"] : ["AMD Chipset Software"],
                Observacao = "A AMD não publica no winget. No site, o \"Auto-Detect and Install\" escolhe o driver certo" +
                             (cpuAmd ? "; o de chipset fica na página da placa-mãe ou em \"Chipsets\"." : "."),
            });
        }

        // Intel: processador, vídeo integrado ou Wi-Fi/Bluetooth Intel (comum até em PCs AMD)
        var motivosIntel = new List<string>();
        if (Tem(e.FabricanteCpu, "Intel")) motivosIntel.Add("processador Intel");
        if (placas.FirstOrDefault(p => Tem(p, "Intel")) is { } videoIntel) motivosIntel.Add(videoIntel);
        if (e.PlacasRede.FirstOrDefault(p => Tem(p, "Intel")) is { } redeIntel) motivosIntel.Add(redeIntel);
        if (motivosIntel.Count > 0)
            lista.Add(new FerramentaFabricante
            {
                Nome = "Intel Driver & Support Assistant",
                Motivo = Maiuscula(string.Join(", ", motivosIntel)),
                IdWinget = "Intel.IntelDriverAndSupportAssistant",
                Site = "https://www.intel.com.br/content/www/br/pt/support/intel-driver-support-assistant.html",
                NomesNaLista = ["Driver & Support Assistant"],
                Observacao = "Abre no navegador e mostra os drivers Intel deste PC.",
            });

        // Marcas de PC/notebook com atualizador próprio (drivers e BIOS do jeito do fabricante)
        var sistema = e.FabricanteSistema;
        if (Tem(sistema, "Dell"))
            lista.Add(new FerramentaFabricante
            {
                Nome = "Dell Command | Update",
                Motivo = $"Computador Dell {e.ModeloSistema}".TrimEnd(),
                IdWinget = "Dell.CommandUpdate.Universal",
                Site = "https://www.dell.com/support/home/pt-br",
                Executaveis = [@"%ProgramFiles%\Dell\CommandUpdate\DellCommandUpdate.exe", @"%ProgramFiles(x86)%\Dell\CommandUpdate\DellCommandUpdate.exe"],
                NomesNaLista = ["Dell Command | Update", "Dell Command Update"],
            });
        else if (Tem(sistema, "Lenovo"))
            lista.Add(new FerramentaFabricante
            {
                Nome = "Lenovo System Update",
                Motivo = $"Computador Lenovo {e.ModeloSistema}".TrimEnd(),
                IdWinget = "Lenovo.SystemUpdate",
                Site = "https://pcsupport.lenovo.com/br/pt",
                Executaveis = [@"%ProgramFiles(x86)%\Lenovo\System Update\tvsu.exe"],
                NomesNaLista = ["Lenovo System Update"],
                Observacao = "Feito para ThinkPad/ThinkCentre. Nos IdeaPad e Legion a Lenovo usa o Lenovo Vantage (Microsoft Store).",
            });
        else if (Tem(sistema, "Hewlett") || sistema.Split(' ', '-', ',').Contains("HP", StringComparer.OrdinalIgnoreCase))
            lista.Add(new FerramentaFabricante
            {
                Nome = "HP Support Assistant",
                Motivo = $"Computador HP {e.ModeloSistema}".TrimEnd(),
                IdWinget = "HP.SupportAssistant",
                Site = "https://support.hp.com/br-pt/drivers",
                Executaveis = [@"%ProgramFiles(x86)%\HP\HP Support Framework\HPSF.exe"],
                NomesNaLista = ["HP Support Assistant"],
            });
        else if (SiteDaMarca(sistema) is { } siteNotebook)
            lista.Add(new FerramentaFabricante
            {
                Nome = $"Drivers no site da {siteNotebook.Marca}",
                Motivo = $"Computador {siteNotebook.Marca} {e.ModeloSistema}".TrimEnd(),
                Site = siteNotebook.Site,
                Observacao = "Procure pelo modelo (ou número de série) e baixe chipset, áudio, rede e BIOS.",
            });
        else if (SiteDaMarca(e.FabricantePlacaMae) is { } sitePlaca)
            lista.Add(new FerramentaFabricante
            {
                Nome = $"Drivers da placa-mãe no site da {sitePlaca.Marca}",
                Motivo = $"Placa-mãe {sitePlaca.Marca} {e.ModeloPlacaMae}".TrimEnd(),
                Site = sitePlaca.Site,
                Observacao = "Procure pelo modelo da placa e baixe chipset, áudio e rede. Atualize a BIOS só se precisar.",
            });
        else if ((MarcaReal(sistema, e.ModeloSistema) ?? MarcaReal(e.FabricantePlacaMae, e.ModeloPlacaMae)) is { } outra)
            // Marca que não conhecemos (ex.: MANCER): em vez de chutar o endereço, abrimos uma pesquisa pelo modelo
            lista.Add(new FerramentaFabricante
            {
                Nome = $"Procurar os drivers da {outra}",
                Motivo = $"Fabricante informado pelo PC: {outra}",
                TextoSite = "Pesquisar",
                Site = "https://www.bing.com/search?q=" + Uri.EscapeDataString($"{outra} drivers download site oficial"),
                Observacao = "Marca fora da lista do app: confira se o site aberto é mesmo o do fabricante antes de baixar.",
            });

        return lista;
    }

    // Textos que a BIOS põe quando o montador não preencheu o fabricante
    private static readonly string[] Genericos =
        ["System manufacturer", "System Product Name", "To Be Filled", "Default string", "O.E.M.", "OEM", "Not Applicable", "Unknown", "Base Board"];

    /// <summary>"MANCER MCR-A520M-DXV4", ou null quando o fabricante está vazio ou é um texto genérico da BIOS.</summary>
    private static string? MarcaReal(string fabricante, string modelo)
    {
        bool Generico(string s) => s.Trim().Length == 0 || Genericos.Any(g => s.Contains(g, StringComparison.OrdinalIgnoreCase));
        if (Generico(fabricante)) return null;
        return Generico(modelo) ? fabricante.Trim() : $"{fabricante.Trim()} {modelo.Trim()}";
    }

    private static (string Marca, string Site)? SiteDaMarca(string fabricante)
    {
        var f = fabricante.ToUpperInvariant();
        if (f.Contains("ASUS")) return ("ASUS", "https://www.asus.com/br/support/download-center/");
        if (f.Contains("MICRO-STAR") || f.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("MSI")) return ("MSI", "https://br.msi.com/support/download");
        if (f.Contains("GIGABYTE")) return ("Gigabyte", "https://www.gigabyte.com/br/Support");
        if (f.Contains("ASROCK")) return ("ASRock", "https://www.asrock.com/support/index.pt.asp");
        if (f.Contains("ACER")) return ("Acer", "https://www.acer.com/br-pt/support/drivers-and-manuals");
        return null;
    }

    private static string Maiuscula(string texto) => texto.Length == 0 ? texto : char.ToUpper(texto[0]) + texto[1..];

    // ---------- Leitura do sistema ----------

    private static EquipamentoInfo LerEquipamento()
    {
        List<string> Lista(string consulta, string campo)
        {
            try
            {
                using var busca = new ManagementObjectSearcher(consulta);
                return busca.Get().Cast<ManagementBaseObject>()
                            .Select(o => o[campo]?.ToString()?.Trim() ?? "").Where(s => s.Length > 0).Distinct().ToList();
            }
            catch (Exception ex)
            {
                Log.Erro($"Drivers ({consulta}): {ex.Message}");
                return [];
            }
        }
        string Um(string consulta, string campo) => Lista(consulta, campo).FirstOrDefault() ?? "";

        return new EquipamentoInfo(
            Lista("SELECT Name FROM Win32_VideoController", "Name"),
            Um("SELECT Manufacturer FROM Win32_Processor", "Manufacturer"),    // GenuineIntel / AuthenticAMD
            Lista("SELECT Name FROM Win32_NetworkAdapter WHERE PhysicalAdapter = TRUE", "Name"),
            Um("SELECT Manufacturer FROM Win32_ComputerSystem", "Manufacturer"),
            Um("SELECT Model FROM Win32_ComputerSystem", "Model"),
            Um("SELECT Manufacturer FROM Win32_BaseBoard", "Manufacturer"),
            Um("SELECT Product FROM Win32_BaseBoard", "Product"));
    }

    /// <summary>Instalada = o executável existe ou o winget list mostra o programa (pelo ID ou pelo nome).</summary>
    private static async Task DetectarInstaladasAsync(List<FerramentaFabricante> lista)
    {
        if (lista.Count == 0) return;
        List<PacoteWinget> instalados = [];
        try { instalados = await Winget.InstaladosAsync(); }
        catch (Exception ex) { Log.Erro($"Drivers: winget list: {ex.Message}"); }

        foreach (var f in lista)
            f.Instalada = f.ExecutavelEncontrado != null ||
                          instalados.Any(p => (f.IdWinget != null && p.Id.Equals(f.IdWinget, StringComparison.OrdinalIgnoreCase)) ||
                                              f.NomesNaLista.Any(n => p.Nome.Contains(n, StringComparison.OrdinalIgnoreCase)));
    }
}
