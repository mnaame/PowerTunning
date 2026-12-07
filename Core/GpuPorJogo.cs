using System.Management;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace PowerTuning.Core;

/// <summary>
/// As três opções da tela "Configurações > Sistema > Tela > Gráficos" do Windows, com os mesmos
/// números que ele grava no registro.
/// </summary>
public enum PreferenciaGpu
{
    Windows = 0,        // "Deixar o Windows decidir"
    Economia = 1,       // placa integrada (gasta menos bateria)
    AltoDesempenho = 2, // placa dedicada
}

/// <summary>Um jogo achado no PC e a placa de vídeo escolhida para os executáveis dele.</summary>
public class JogoGpu : Observavel
{
    private bool _marcado;
    private PreferenciaGpu? _preferencia;

    public string Nome { get; init; } = "";
    public string Origem { get; init; } = "";      // Steam, Epic, GOG, "Adicionado" ou "Configurado"
    public string Pasta { get; init; } = "";
    public List<string> Executaveis { get; init; } = [];

    public bool Marcado { get => _marcado; set => Definir(ref _marcado, value); }

    /// <summary>Null = os executáveis do jogo estão com escolhas diferentes ("Misturado").</summary>
    public PreferenciaGpu? Preferencia
    {
        get => _preferencia;
        set { if (Definir(ref _preferencia, value)) Avisar(nameof(PreferenciaTexto)); }
    }

    public string PreferenciaTexto => Preferencia switch
    {
        PreferenciaGpu.AltoDesempenho => "Alto desempenho",
        PreferenciaGpu.Economia => "Economia de energia",
        PreferenciaGpu.Windows => "O Windows decide",
        _ => "Misturado",
    };

    public string ExecutaveisTexto => Executaveis.Count == 1 ? Path.GetFileName(Executaveis[0]) : $"{Executaveis.Count} executáveis";

    /// <summary>Para a dica (ToolTip): o caminho de cada executável, um por linha.</summary>
    public string ExecutaveisCompleto => string.Join("\n", Executaveis);
}

/// <summary>
/// Escolhe a placa de vídeo de cada jogo, igual à tela "Gráficos" do Windows: um valor por executável
/// em HKCU\Software\Microsoft\DirectX\UserGpuPreferences, com o texto "GpuPreference=2;".
///
/// Só faz diferença em PC com DUAS placas (o caso clássico é o notebook com Intel/AMD integrada e
/// NVIDIA/AMD dedicada, em que o jogo às vezes abre na integrada). Vale na próxima vez que o jogo abrir.
///
/// Os jogos são achados nas bibliotecas da Steam, da Epic e do GOG. A Steam não diz qual é o .exe
/// do jogo, então a escolha vai para todos os executáveis da pasta (menos instaladores, anticheat e
/// relatórios de erro): marcar o launcher também é inofensivo.
/// </summary>
public static class GpuPorJogo
{
    public const string Chave = @"Software\Microsoft\DirectX\UserGpuPreferences";

    // Valor da mesma chave que NÃO é de um programa: é do ajuste "Otimizações para jogos em janela"
    private const string ValorGlobal = "DirectXUserGlobalSettings";

    private const int MaximoExecutaveisPorJogo = 12;

    // Pedaços de nome de .exe que nunca são o jogo
    private static readonly string[] ExesIgnorados =
    [
        "unins", "setup", "install", "redist", "vcredist", "vc_redist", "dxsetup", "dotnet", "prereq",
        "crash", "bugreport", "errorreport", "easyanticheat", "battleye", "beservice", "eac_", "updater",
        "repair", "cleanup", "cefsharp", "quicksfv", "touchup",
    ];

    // Pastas de suporte que só têm instaladores e ferramentas
    private static readonly string[] PastasIgnoradas =
    [
        "_commonredist", "commonredist", "redist", "redistributables", "__installer", "installers", "directx",
        "easyanticheat", "battleye", "support", "prerequisites", "dotnet", "vcredist",
    ];

    // ---------- Placas de vídeo ----------

    /// <summary>
    /// Nomes das placas de vídeo de verdade (as que estão no barramento PCI). Ficam de fora o
    /// "Microsoft Basic Display", os adaptadores de acesso remoto e os monitores virtuais.
    /// </summary>
    public static List<string> PlacasDeVideo()
    {
        using var busca = new ManagementObjectSearcher("SELECT Name, PNPDeviceID FROM Win32_VideoController");
        return busca.Get().Cast<ManagementBaseObject>()
            .Where(p => (p["PNPDeviceID"]?.ToString() ?? "").StartsWith(@"PCI\", StringComparison.OrdinalIgnoreCase))
            .Select(p => p["Name"]?.ToString()?.Trim() ?? "")
            .Where(n => n.Length > 0)
            .ToList();
    }

    // ---------- Leitura e escrita da escolha ----------

    /// <summary>"GpuPreference=2;SwapEffectUpgradeEnable=1;" → AltoDesempenho. Sem o item = o Windows decide.</summary>
    internal static PreferenciaGpu LerPreferencia(string? dados)
    {
        var valor = Partes(dados).FirstOrDefault(p => p.Chave.Equals("GpuPreference", StringComparison.OrdinalIgnoreCase)).Valor;
        return valor switch
        {
            "1" => PreferenciaGpu.Economia,
            "2" => PreferenciaGpu.AltoDesempenho,
            _ => PreferenciaGpu.Windows,
        };
    }

    /// <summary>
    /// O texto novo do valor, mexendo SÓ no item GpuPreference: outros itens que o Windows tenha
    /// gravado no mesmo valor (como SwapEffectUpgradeEnable) continuam. Devolve null quando não
    /// sobra nada, e aí o valor é apagado.
    /// </summary>
    internal static string? ComPreferencia(string? dados, PreferenciaGpu preferencia)
    {
        var partes = Partes(dados).Where(p => !p.Chave.Equals("GpuPreference", StringComparison.OrdinalIgnoreCase)).ToList();
        if (preferencia != PreferenciaGpu.Windows)
            partes.Insert(0, ("GpuPreference", ((int)preferencia).ToString()));
        return partes.Count == 0 ? null : string.Concat(partes.Select(p => $"{p.Chave}={p.Valor};"));
    }

    private static IEnumerable<(string Chave, string Valor)> Partes(string? dados) =>
        (dados ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.Split('=', 2))
            .Where(p => p.Length == 2 && p[0].Trim().Length > 0)
            .Select(p => (p[0].Trim(), p[1].Trim()));

    public static PreferenciaGpu Ler(string executavel) =>
        LerPreferencia(Registro.Ler(Raiz.HKCU, Chave, executavel).Valor as string);

    /// <summary>Grava a escolha para todos os executáveis do jogo e atualiza o que a tela mostra.</summary>
    public static void Definir(JogoGpu jogo, PreferenciaGpu preferencia)
    {
        foreach (var exe in jogo.Executaveis)
        {
            var atual = Registro.Ler(Raiz.HKCU, Chave, exe).Valor as string;
            if (ComPreferencia(atual, preferencia) is { } novo)
                Registro.Escrever(Raiz.HKCU, Chave, exe, novo, RegistryValueKind.String);
            else if (atual != null)
                Registro.Apagar(Raiz.HKCU, Chave, exe);
        }
        jogo.Preferencia = PreferenciaDoJogo(jogo.Executaveis);
    }

    private static PreferenciaGpu? PreferenciaDoJogo(List<string> executaveis)
    {
        var escolhas = executaveis.Select(Ler).Distinct().ToList();
        return escolhas.Count == 1 ? escolhas[0] : null;
    }

    // ---------- Lista de jogos ----------

    /// <summary>
    /// Os jogos da Steam, da Epic e do GOG, mais os programas que já têm uma escolha no registro
    /// (feita aqui com "Adicionar jogo" ou na tela Gráficos do Windows). Varre pastas: chame em Task.Run.
    /// </summary>
    public static List<JogoGpu> Listar()
    {
        var jogos = new List<JogoGpu>();
        Tentar("Steam", () => jogos.AddRange(JogosSteam()));
        Tentar("Epic", () => jogos.AddRange(JogosEpic()));
        Tentar("GOG", () => jogos.AddRange(JogosGog()));

        // O mesmo jogo pode aparecer duas vezes (ex.: biblioteca da Steam listada em dobro)
        jogos = jogos.Where(j => j.Executaveis.Count > 0)
            .GroupBy(j => j.Pasta, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();

        var jaListados = new HashSet<string>(jogos.SelectMany(j => j.Executaveis), StringComparer.OrdinalIgnoreCase);
        Tentar("registro", () => jogos.AddRange(ConfiguradosNoRegistro()
            .Where(exe => !jaListados.Contains(exe))
            .Select(exe => CriarAvulso(exe, "Configurado"))));

        foreach (var jogo in jogos)
            jogo.Preferencia = PreferenciaDoJogo(jogo.Executaveis);

        return jogos.OrderBy(j => j.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>Um .exe escolhido à mão ("Adicionar jogo") ou que já estava no registro.</summary>
    public static JogoGpu CriarAvulso(string executavel, string origem) => new()
    {
        Nome = NomeDoExecutavel(executavel),
        Origem = origem,
        Pasta = Path.GetDirectoryName(executavel) ?? "",
        Executaveis = [executavel],
    };

    /// <summary>O nome do produto gravado no .exe ("Counter-Strike 2"); sem ele, o nome do arquivo.</summary>
    private static string NomeDoExecutavel(string executavel)
    {
        try
        {
            var info = System.Diagnostics.FileVersionInfo.GetVersionInfo(executavel);
            if (!string.IsNullOrWhiteSpace(info.ProductName)) return info.ProductName.Trim();
        }
        catch { /* arquivo apagado ou sem permissão: usa o nome do arquivo */ }
        return Path.GetFileNameWithoutExtension(executavel);
    }

    private static List<string> ConfiguradosNoRegistro()
    {
        using var raiz = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
        using var chave = raiz.OpenSubKey(Chave);
        if (chave == null) return [];
        // O próprio Windows grava valores "AppStatus=...;" aqui, até de jogos já desinstalados: só entram
        // os que têm uma escolha de placa de verdade e cujo .exe ainda existe
        return chave.GetValueNames()
            .Where(n => !n.Equals(ValorGlobal, StringComparison.OrdinalIgnoreCase))
            .Where(n => n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && Path.IsPathFullyQualified(n))
            .Where(n => LerPreferencia(chave.GetValue(n) as string) != PreferenciaGpu.Windows && File.Exists(n))
            .ToList();
    }

    // ----- Steam -----

    private static IEnumerable<JogoGpu> JogosSteam()
    {
        var steam = PastaSteam();
        if (steam == null) yield break;

        foreach (var biblioteca in BibliotecasSteam(steam))
        {
            var steamapps = Path.Combine(biblioteca, "steamapps");
            if (!Directory.Exists(steamapps)) continue;

            foreach (var manifesto in Directory.EnumerateFiles(steamapps, "appmanifest_*.acf"))
            {
                string texto;
                try { texto = File.ReadAllText(manifesto); }
                catch { continue; }

                var nome = CampoVdf(texto, "name");
                var pasta = CampoVdf(texto, "installdir");
                if (nome == null || pasta == null || !EhJogoSteam(CampoVdf(texto, "appid"), nome)) continue;

                var caminho = Path.Combine(steamapps, "common", pasta);
                if (Directory.Exists(caminho))
                    yield return new JogoGpu { Nome = nome, Origem = "Steam", Pasta = caminho, Executaveis = ExecutaveisDaPasta(caminho) };
            }
        }
    }

    /// <summary>Ferramentas da Steam que aparecem como "jogo" na biblioteca.</summary>
    internal static bool EhJogoSteam(string? appId, string nome) =>
        appId != "228980" // Steamworks Common Redistributables
        && !nome.Contains("Redistributable", StringComparison.OrdinalIgnoreCase)
        && !nome.StartsWith("Steamworks", StringComparison.OrdinalIgnoreCase)
        && !nome.StartsWith("Proton", StringComparison.OrdinalIgnoreCase)
        && !nome.StartsWith("Steam Linux Runtime", StringComparison.OrdinalIgnoreCase);

    private static string? PastaSteam()
    {
        var candidatos = new[]
        {
            Registro.Ler(Raiz.HKCU, @"Software\Valve\Steam", "SteamPath").Valor as string,
            Registro.Ler(Raiz.HKLM, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath").Valor as string,
        };
        return candidatos.Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => Path.GetFullPath(c!.Replace('/', '\\')))
            .FirstOrDefault(Directory.Exists);
    }

    private static List<string> BibliotecasSteam(string steam)
    {
        var bibliotecas = new List<string> { steam };
        var arquivo = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (File.Exists(arquivo))
            bibliotecas.AddRange(CaminhosVdf(File.ReadAllText(arquivo)));
        return bibliotecas.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// Os "path" do libraryfolders.vdf. O formato da Valve (VDF) é parecido com JSON, sem dois-pontos,
    /// e as barras vêm dobradas: "D:\\SteamLibrary".
    /// </summary>
    internal static List<string> CaminhosVdf(string texto) =>
        Regex.Matches(texto, "\"path\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase)
            .Select(m => m.Groups[1].Value.Replace(@"\\", @"\"))
            .ToList();

    /// <summary>O valor de um campo simples do VDF: "name"		"Counter-Strike 2".</summary>
    internal static string? CampoVdf(string texto, string campo)
    {
        var m = Regex.Match(texto, $"\"{Regex.Escape(campo)}\"\\s+\"([^\"]*)\"", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.Replace(@"\\", @"\") : null;
    }

    // ----- Epic -----

    /// <summary>Cada jogo da Epic tem um manifesto .item (JSON) com a pasta e o executável principal.</summary>
    private static IEnumerable<JogoGpu> JogosEpic()
    {
        var pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                                 @"Epic\EpicGamesLauncher\Data\Manifests");
        if (!Directory.Exists(pasta)) yield break;

        foreach (var arquivo in Directory.EnumerateFiles(pasta, "*.item"))
        {
            JogoGpu? jogo = null;
            try
            {
                using var json = JsonDocument.Parse(File.ReadAllText(arquivo));
                var r = json.RootElement;
                var nome = Texto(r, "DisplayName");
                var local = Texto(r, "InstallLocation");
                // Itens que não são jogo (o próprio Unreal Engine, plugins) têm bIsApplication = false
                var ehAplicativo = !r.TryGetProperty("bIsApplication", out var app) || app.ValueKind != JsonValueKind.False;
                if (nome != null && local != null && ehAplicativo && Directory.Exists(local))
                {
                    var exes = ExecutaveisDaPasta(local);
                    if (Texto(r, "LaunchExecutable") is { } principal && File.Exists(Path.Combine(local, principal)))
                    {
                        var caminho = Path.GetFullPath(Path.Combine(local, principal));
                        exes.RemoveAll(e => e.Equals(caminho, StringComparison.OrdinalIgnoreCase));
                        exes.Insert(0, caminho);
                    }
                    jogo = new JogoGpu { Nome = nome, Origem = "Epic", Pasta = local, Executaveis = exes };
                }
            }
            catch (Exception ex)
            {
                Log.Erro($"Manifesto da Epic {Path.GetFileName(arquivo)}: {ex.Message}");
            }
            if (jogo != null) yield return jogo;
        }
    }

    private static string? Texto(JsonElement r, string campo) =>
        r.TryGetProperty(campo, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s : null;

    // ----- GOG -----

    private static IEnumerable<JogoGpu> JogosGog()
    {
        using var raiz = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var chave = raiz.OpenSubKey(@"SOFTWARE\WOW6432Node\GOG.com\Games");
        if (chave == null) yield break;

        foreach (var id in chave.GetSubKeyNames())
        {
            using var jogo = chave.OpenSubKey(id);
            var nome = jogo?.GetValue("gameName") as string;
            var pasta = jogo?.GetValue("path") as string;
            if (string.IsNullOrWhiteSpace(nome) || string.IsNullOrWhiteSpace(pasta) || !Directory.Exists(pasta)) continue;
            yield return new JogoGpu { Nome = nome, Origem = "GOG", Pasta = pasta, Executaveis = ExecutaveisDaPasta(pasta) };
        }
    }

    // ----- Executáveis de uma pasta -----

    /// <summary>
    /// Os .exe da pasta do jogo (até 4 níveis, para pegar o "Binaries\Win64" dos jogos da Unreal),
    /// sem instaladores e ferramentas. Os maiores primeiro: o jogo quase sempre é o maior.
    /// </summary>
    internal static List<string> ExecutaveisDaPasta(string pasta)
    {
        // System.IO, por extenso: o System.Management também tem uma classe EnumerationOptions
        var opcoes = new System.IO.EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 4, IgnoreInaccessible = true };
        try
        {
            return Directory.EnumerateFiles(pasta, "*.exe", opcoes)
                .Where(e => ExecutavelDeJogo(Path.GetRelativePath(pasta, e)))
                .Select(e => new FileInfo(e))
                .OrderByDescending(f => f.Length)
                .Take(MaximoExecutaveisPorJogo)
                .Select(f => f.FullName)
                .ToList();
        }
        catch (Exception ex)
        {
            Log.Erro($"Executáveis de {pasta}: {ex.Message}");
            return [];
        }
    }

    /// <summary>Decide pelo caminho relativo à pasta do jogo: "_CommonRedist\vcredist_x64.exe" fica de fora.</summary>
    internal static bool ExecutavelDeJogo(string caminhoRelativo)
    {
        var partes = caminhoRelativo.Split('\\', '/');
        var arquivo = partes[^1].ToLowerInvariant();
        if (ExesIgnorados.Any(arquivo.Contains)) return false;
        return !partes[..^1].Any(p => PastasIgnoradas.Contains(p.ToLowerInvariant()));
    }

    private static void Tentar(string fonte, Action acao)
    {
        try { acao(); }
        catch (Exception ex) { Log.Erro($"Jogos ({fonte}): {ex.Message}"); }
    }
}
