using System.Globalization;
using System.Management;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace PowerTuning.Core;

public enum TipoSobra { Pasta, Arquivo, ChaveRegistro, ValorRegistro, Servico, Tarefa, Atalho }

/// <summary>Alta = com certeza é do programa (já vem marcada). Média = provável; o técnico decide.</summary>
public enum Confianca { Alta, Media }

/// <summary>Algo que o programa deixou para trás depois de desinstalado.</summary>
public class Sobra : Observavel
{
    public TipoSobra Tipo { get; init; }
    public Confianca Confianca { get; init; }

    /// <summary>O que aparece na lista: caminho da pasta, "HKLM\SOFTWARE\...", nome do serviço etc.</summary>
    public string Caminho { get; init; } = "";
    public string Detalhe { get; init; } = "";
    public long Bytes { get; init; }

    // Dados para apagar depois (cada tipo usa os seus)
    public RegistryHive Hive { get; init; }
    public string Chave { get; init; } = "";       // subchave, sem a raiz
    public string NomeValor { get; init; } = "";   // ValorRegistro: nome do valor
    public string Nome { get; init; } = "";        // Serviço: nome curto; Tarefa: caminho completo da tarefa

    private bool _selecionado;
    public bool Selecionado { get => _selecionado; set => Definir(ref _selecionado, value); }

    /// <summary>
    /// Pasta do AppData com mais de 100 MB: costuma ser perfil, favoritos, senhas ou saves.
    /// Continua na lista, mas não vem marcada.
    /// </summary>
    public bool DadosGrandesDoUsuario { get; init; }

    public string Tamanho => Bytes > 0 ? Formato.Bytes(Bytes) : "";
    public string TipoTexto => Tipo switch
    {
        TipoSobra.Pasta => "Pasta",
        TipoSobra.Arquivo => "Arquivo",
        TipoSobra.ChaveRegistro => "Chave do registro",
        TipoSobra.ValorRegistro => "Inicialização",
        TipoSobra.Servico => "Serviço",
        TipoSobra.Tarefa => "Tarefa agendada",
        _ => "Atalho",
    };
    public string ConfiancaTexto => Confianca == Confianca.Alta ? "Alta" : "Média";
}

/// <summary>
/// O que sabemos do programa para achar as sobras. É capturado ANTES de desinstalar,
/// porque depois a chave "Uninstall" (de onde vêm a pasta e o editor) some.
/// </summary>
public record PistasPrograma(string Nome, string Editor, string LocalInstalacao, RegistryHive HiveUninstall, string ChaveUninstall)
{
    public static PistasPrograma De(ProgramaInstalado p) => new(p.Nome, p.Editor, p.LocalInstalacao, p.Hive, p.ChaveRegistro);

    /// <summary>Para programas já desinstalados: só temos o nome (tudo vira confiança Média).</summary>
    public static PistasPrograma SoNome(string nome) => new(nome.Trim(), "", "", RegistryHive.LocalMachine, "");
}

/// <summary>
/// Procura sobras de um programa desinstalado (pastas, registro, serviços, tarefas, inicialização, atalhos).
/// A ideia é a mesma de desinstaladores como o Revo, mas com regras próprias e conservadoras:
/// só olha os lugares onde programas costumam guardar coisas e só aceita nomes que batem inteiros.
/// </summary>
public static class Sobras
{
    // Nomes de pasta/chave que NUNCA são sugeridos, mesmo que batam com o nome do programa
    private static readonly HashSet<string> Proibidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "windows", "microsoft", "microsoftcorporation", "commonfiles", "windowsapps", "packages", "windowspowershell",
        "internetexplorer", "windowsdefender", "windowsnt", "classes", "policies", "wow6432node", "clients",
        "registeredapplications", "intel", "intelcorporation", "nvidia", "nvidiacorporation", "amd", "ati",
        "realtek", "temp", "programs", "startmenu", "powertuning", "powertunning", "igortune", "users", "public",
    };

    // Palavras que sozinhas não identificam um programa
    private static readonly HashSet<string> Genericos = new(StringComparer.OrdinalIgnoreCase)
    {
        "update", "updater", "tools", "tool", "common", "shared", "data", "temp", "cache", "logs", "log", "config",
        "settings", "plugins", "plugin", "bin", "lib", "app", "apps", "application", "program", "programs", "software",
        "setup", "installer", "install", "driver", "drivers", "service", "services", "client", "launcher", "helper",
        "demo", "files", "default", "user", "users", "local", "system", "support", "runtime", "player", "viewer",
        "editor", "manager", "utility", "utilities", "office", "studio", "suite", "free", "pro", "home", "online",
    };

    // Sufixos de empresa que saem do nome do editor: "Google LLC" -> "google"
    private static readonly string[] SufixosEmpresa =
        ["inc", "incorporated", "llc", "ltd", "ltda", "limited", "corp", "corporation", "co", "company", "gmbh", "ag",
         "sa", "srl", "bv", "plc", "pty", "software", "technologies", "technology", "tecnologia", "eireli", "me"];

    public static Task<List<Sobra>> ProcurarAsync(PistasPrograma pistas) => Task.Run(async () =>
    {
        var nomes = VariantesNome(pistas.Nome, pistas.Editor);
        var editores = VariantesEditor(pistas.Editor);
        var soNome = pistas.ChaveUninstall.Length == 0;   // busca manual: não temos certeza de nada
        if (nomes.Completos.Count == 0)
        {
            Log.Info($"Sobras: nome \"{pistas.Nome}\" curto ou genérico demais para procurar.");
            return new List<Sobra>();
        }

        // Os outros programas que continuam instalados: nada que pertença a eles pode ser sugerido
        var outros = Apps.ListarProgramas()
            .Where(p => !p.ChaveRegistro.Equals(pistas.ChaveUninstall, StringComparison.OrdinalIgnoreCase) || pistas.ChaveUninstall.Length == 0)
            .Where(p => !Compactar(p.Nome).Equals(Compactar(pistas.Nome), StringComparison.OrdinalIgnoreCase))
            .ToList();
        // A pasta do programa só vale como pista se não for de outro programa instalado.
        // Ex.: jogos da Steam registram o steam.exe como desinstalador, e a "pasta" deles vira a da Steam.
        if (pistas.LocalInstalacao.Length > 0 && outros.Any(o => o.LocalInstalacao.Length > 0 &&
                (Dentro(o.LocalInstalacao, pistas.LocalInstalacao) || Dentro(pistas.LocalInstalacao, o.LocalInstalacao))))
        {
            Log.Info($"Sobras: a pasta {pistas.LocalInstalacao} é de outro programa instalado; não será usada como pista.");
            pistas = pistas with { LocalInstalacao = "" };
        }
        var contexto = new Contexto(pistas, nomes, editores, outros, soNome);

        var achados = new List<Sobra>();
        Tentar("pastas", () => ProcurarPastas(contexto, achados));
        Tentar("registro", () => ProcurarRegistro(contexto, achados));
        Tentar("inicialização", () => ProcurarInicializacao(contexto, achados));
        Tentar("serviços", () => ProcurarServicos(contexto, achados));
        try { await ProcurarTarefasAsync(contexto, achados); } catch (Exception ex) { Log.Erro($"Sobras (tarefas): {ex.Message}"); }
        try { await ProcurarAtalhosAsync(contexto, achados); } catch (Exception ex) { Log.Erro($"Sobras (atalhos): {ex.Message}"); }

        var final = TirarRepetidos(achados);
        // Só vem marcado o que é Alta e não é um volume grande de dados do usuário (perfil de navegador, saves...)
        foreach (var s in final) s.Selecionado = s.Confianca == Confianca.Alta && !s.DadosGrandesDoUsuario;
        Log.Info($"Sobras de {pistas.Nome}: {final.Count} item(ns), {final.Count(s => s.Confianca == Confianca.Alta)} com confiança alta.");
        return final;
    });

    private static void Tentar(string etapa, Action acao)
    {
        try { acao(); }
        catch (Exception ex) { Log.Erro($"Sobras ({etapa}): {ex.Message}"); }
    }

    private sealed record Contexto(PistasPrograma Pistas, Variantes Nomes, HashSet<string> Editores,
        List<ProgramaInstalado> Outros, bool SoNome)
    {
        /// <summary>Alta só quando temos as pistas completas; na busca manual tudo é Média.</summary>
        public Confianca Nivel(bool alta) => alta && !SoNome ? Confianca.Alta : Confianca.Media;

        /// <summary>O mesmo editor tem outro programa instalado? Então a pasta/chave do editor fica.</summary>
        public bool EditorTemOutros => Editores.Count > 0 &&
            Outros.Any(o => VariantesEditor(o.Editor).Overlaps(Editores));

        /// <summary>A pasta pertence (ou contém) um programa que continua instalado?</summary>
        public bool PastaDeOutro(string pasta) => Outros.Any(o => o.LocalInstalacao.Length > 0 &&
            (Dentro(o.LocalInstalacao, pasta) || Dentro(pasta, o.LocalInstalacao)));
    }

    // ---------- Nomes ----------

    /// <param name="Completos">O nome inteiro normalizado (confiança maior).</param>
    /// <param name="Curtos">O nome sem o editor na frente: "Mozilla Firefox" -> "firefox" (confiança menor).</param>
    private sealed record Variantes(HashSet<string> Completos, HashSet<string> Curtos)
    {
        public bool Bate(string nome) => Completos.Contains(Compactar(nome)) || Curtos.Contains(Compactar(nome));
        public bool BateCompleto(string nome) => Completos.Contains(Compactar(nome));
    }

    /// <summary>
    /// "WinRAR 6.24 (64-bit)" -> "winrar". Tira acentos, versão, arquitetura e o que está entre parênteses.
    /// </summary>
    public static string Normalizar(string texto)
    {
        var s = SemAcento(texto).ToLowerInvariant();
        s = Regex.Replace(s, @"\(.*?\)|\[.*?\]", " ");
        s = Regex.Replace(s, @"\b(x64|x86|amd64|arm64|win64|win32|64-bit|32-bit|64 bits?|32 bits?)\b", " ");
        s = Regex.Replace(s, @"\bv?\d+(\.\d+)+\w*\b", " ");          // 1.2.3, v10.0
        s = Regex.Replace(s, @"\s+\d+\s*$", " ");                     // "Programa 2024"
        s = Regex.Replace(s, @"[\s_\-–]+", " ").Trim(' ', '.', ',', '-');
        return s;
    }

    /// <summary>Forma para comparar: sem espaços, pontos, hífens. "Team-Viewer" == "TeamViewer".</summary>
    public static string Compactar(string texto) => Regex.Replace(Normalizar(texto), @"[\s.\-_,']", "");

    private static string SemAcento(string texto)
    {
        var decomposto = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposto.Length);
        foreach (var c in decomposto)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    private static bool Valido(string compacto) =>
        compacto.Length >= 4 && !Genericos.Contains(compacto) && !Proibidos.Contains(compacto);

    /// <summary>Nomes compactados do editor: "Epic Games, Inc." -> epicgamesinc e epicgames.</summary>
    public static HashSet<string> VariantesEditor(string editor)
    {
        var lista = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(editor)) return lista;
        var palavras = Normalizar(editor).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Trim('.', ',')).ToList();
        while (palavras.Count > 1 && SufixosEmpresa.Contains(palavras[^1])) palavras.RemoveAt(palavras.Count - 1);
        var completo = Compactar(editor);
        var sem = string.Concat(palavras).Replace(".", "");
        foreach (var v in new[] { completo, sem })
            if (Valido(v)) lista.Add(v);
        return lista;
    }

    private static Variantes VariantesNome(string nome, string editor)
    {
        var completos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var curtos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var compacto = Compactar(nome);
        if (Valido(compacto)) completos.Add(compacto);

        // Tira o editor da frente: "Mozilla Firefox" -> "firefox". Exige 5+ letras.
        var palavras = Normalizar(nome).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var editores = VariantesEditor(editor);
        for (var i = 1; i < palavras.Length; i++)
        {
            var prefixo = string.Concat(palavras[..i]);
            if (!editores.Contains(prefixo)) continue;
            var resto = string.Concat(palavras[i..]);
            if (resto.Length >= 5 && Valido(resto)) curtos.Add(resto);
        }
        return new Variantes(completos, curtos);
    }

    // ---------- Pastas ----------

    private static string PastaWindows => Environment.GetFolderPath(Environment.SpecialFolder.Windows);

    /// <summary>"filho" está dentro de "pai" (ou é a própria pasta)?</summary>
    public static bool Dentro(string filho, string pai)
    {
        pai = pai.TrimEnd('\\');
        filho = filho.TrimEnd('\\');
        return filho.Equals(pai, StringComparison.OrdinalIgnoreCase) ||
               filho.StartsWith(pai + "\\", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Pasta que nunca pode ser apagada: do sistema, do Windows ou do próprio Power Tuning.</summary>
    public static bool PastaIntocavel(string pasta)
    {
        if (!Apps.PastaDeProgramaValida(pasta.TrimEnd('\\'))) return true;
        if (Dentro(pasta, PastaWindows)) return true;
        if (Dentro(Log.Pasta, pasta) || Dentro(AppContext.BaseDirectory, pasta)) return true;
        var nome = Compactar(Path.GetFileName(pasta.TrimEnd('\\')));
        return Proibidos.Contains(nome);
    }

    /// <summary>Perfis de usuário reais (pula Default, Public, All Users).</summary>
    private static IEnumerable<string> Perfis()
    {
        var raiz = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        if (raiz == null || !Directory.Exists(raiz)) yield break;
        string[] pular = ["Default", "Default User", "Public", "All Users", "defaultuser0"];
        foreach (var p in Directory.EnumerateDirectories(raiz))
        {
            if (pular.Contains(Path.GetFileName(p), StringComparer.OrdinalIgnoreCase)) continue;
            if (new DirectoryInfo(p).Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
            yield return p;
        }
    }

    private static List<string> RaizesDePastas()
    {
        var raizes = new List<string>
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\Start Menu\Programs"),
        };
        foreach (var perfil in Perfis())
        {
            raizes.Add(Path.Combine(perfil, @"AppData\Roaming"));
            raizes.Add(Path.Combine(perfil, @"AppData\Local"));
            raizes.Add(Path.Combine(perfil, @"AppData\LocalLow"));
            raizes.Add(Path.Combine(perfil, @"AppData\Roaming\Microsoft\Windows\Start Menu\Programs"));
        }
        return raizes.Where(r => r.Length > 0 && Directory.Exists(r)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static IEnumerable<string> Subpastas(string pasta)
    {
        try
        {
            return Directory.EnumerateDirectories(pasta)
                .Where(d => !new DirectoryInfo(d).Attributes.HasFlag(FileAttributes.ReparsePoint)).ToList();
        }
        catch { return []; }
    }

    private static void ProcurarPastas(Contexto c, List<Sobra> achados)
    {
        // 1) A pasta de instalação, se ficou para trás
        var local = c.Pistas.LocalInstalacao;
        if (local.Length > 0 && Directory.Exists(local) && !PastaIntocavel(local) && !c.PastaDeOutro(local))
            AdicionarPasta(achados, local, c.Nivel(true), "Pasta de instalação", podeSerDadosDoUsuario: false);

        // 2) Programa ou Editor\Programa nos lugares de costume
        foreach (var raiz in RaizesDePastas())
        {
            foreach (var pasta in Subpastas(raiz))
            {
                var nome = Path.GetFileName(pasta);
                if (c.Nomes.Bate(nome))
                {
                    if (PastaIntocavel(pasta) || c.PastaDeOutro(pasta)) continue;
                    AdicionarPasta(achados, pasta, c.Nivel(c.Nomes.BateCompleto(nome)), "Nome do programa");
                }
                else if (c.Editores.Contains(Compactar(nome)))
                {
                    ProcurarDentroDoEditor(c, achados, pasta);
                }
            }
        }
    }

    private static void ProcurarDentroDoEditor(Contexto c, List<Sobra> achados, string pastaEditor)
    {
        if (PastaIntocavel(pastaEditor)) return;
        var filhas = Subpastas(pastaEditor).ToList();
        var doPrograma = filhas.Where(f => c.Nomes.Bate(Path.GetFileName(f)) && !PastaIntocavel(f) && !c.PastaDeOutro(f)).ToList();
        foreach (var f in doPrograma)
            AdicionarPasta(achados, f, c.Nivel(true), "Pasta do editor + programa");

        // A pasta do editor só entra quando ficaria vazia e nenhum outro programa dele está instalado
        if (doPrograma.Count == 0 || c.EditorTemOutros || c.PastaDeOutro(pastaEditor)) return;
        var temArquivos = false;
        try { temArquivos = Directory.EnumerateFiles(pastaEditor).Any(); } catch { }
        if (!temArquivos && filhas.Count == doPrograma.Count)
            AdicionarPasta(achados, pastaEditor, Confianca.Media, "Pasta do editor (ficaria vazia)", calcularTamanho: false);
    }

    private static void AdicionarPasta(List<Sobra> achados, string pasta, Confianca confianca, string detalhe,
        bool calcularTamanho = true, bool podeSerDadosDoUsuario = true)
    {
        if (achados.Any(a => a.Tipo == TipoSobra.Pasta && a.Caminho.Equals(pasta, StringComparison.OrdinalIgnoreCase))) return;
        var bytes = calcularTamanho ? TamanhoPasta(pasta) : 0;
        // A pasta de instalação (mesmo em AppData\Local\Programs) é do programa, não dados do usuário
        var grande = podeSerDadosDoUsuario && bytes > LimiteDadosUsuario && pasta.Contains(@"\AppData\", StringComparison.OrdinalIgnoreCase);
        achados.Add(new Sobra
        {
            Tipo = TipoSobra.Pasta,
            Caminho = pasta,
            Confianca = confianca,
            Detalhe = grande ? detalhe + " · dados do usuário, confira antes" : detalhe,
            Bytes = bytes,
            DadosGrandesDoUsuario = grande,
        });
    }

    private const long LimiteDadosUsuario = 100L * 1024 * 1024;   // 100 MB

    /// <summary>Soma o tamanho dos arquivos, sem seguir junctions e com limite de 5 s por pasta.</summary>
    public static long TamanhoPasta(string pasta)
    {
        long total = 0;
        var limite = DateTime.Now.AddSeconds(5);
        var opcoes = new System.IO.EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
        };
        try
        {
            foreach (var arquivo in Directory.EnumerateFiles(pasta, "*", opcoes))
            {
                try { total += new FileInfo(arquivo).Length; } catch { }
                if (DateTime.Now > limite) break;
            }
        }
        catch { }
        return total;
    }

    // ---------- Registro ----------

    private static string NomeRaiz(RegistryHive hive) => hive switch
    {
        RegistryHive.LocalMachine => "HKLM",
        RegistryHive.CurrentUser => "HKCU",
        RegistryHive.Users => "HKU",
        _ => hive.ToString(),
    };

    /// <summary>As raízes "SOFTWARE" onde programas guardam configurações (inclui outros perfis já carregados).</summary>
    private static List<(RegistryHive Hive, string Caminho)> RaizesDeRegistro()
    {
        var lista = new List<(RegistryHive, string)>
        {
            (RegistryHive.LocalMachine, "SOFTWARE"),
            (RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node"),
            (RegistryHive.CurrentUser, "SOFTWARE"),
        };
        var eu = WindowsIdentity.GetCurrent().User?.Value ?? "";
        using var usuarios = RegistryKey.OpenBaseKey(RegistryHive.Users, RegistryView.Registry64);
        foreach (var sid in usuarios.GetSubKeyNames())
        {
            // Só contas de pessoas (S-1-5-21-...), sem a parte _Classes e sem a conta atual (já é o HKCU)
            if (!sid.StartsWith("S-1-5-21-") || sid.EndsWith("_Classes") || sid.Equals(eu, StringComparison.OrdinalIgnoreCase)) continue;
            lista.Add((RegistryHive.Users, $@"{sid}\SOFTWARE"));
        }
        return lista;
    }

    private static void ProcurarRegistro(Contexto c, List<Sobra> achados)
    {
        // 1) A própria chave Uninstall, se o desinstalador esqueceu
        if (c.Pistas.ChaveUninstall.Length > 0)
        {
            using var raiz = RegistryKey.OpenBaseKey(c.Pistas.HiveUninstall, RegistryView.Registry64);
            using var k = raiz.OpenSubKey(c.Pistas.ChaveUninstall);
            if (k != null) AdicionarChave(achados, c.Pistas.HiveUninstall, c.Pistas.ChaveUninstall, Confianca.Alta, "Entrada em Programas instalados");
        }

        // 2) SOFTWARE\Programa e SOFTWARE\Editor\Programa
        foreach (var (hive, caminho) in RaizesDeRegistro())
        {
            using var baseChave = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var software = baseChave.OpenSubKey(caminho);
            if (software == null) continue;

            foreach (var sub in software.GetSubKeyNames())
            {
                var compacto = Compactar(sub);
                if (Proibidos.Contains(compacto)) continue;

                if (c.Nomes.Bate(sub))
                {
                    AdicionarChave(achados, hive, $@"{caminho}\{sub}", c.Nivel(c.Nomes.BateCompleto(sub)), "Configurações do programa");
                }
                else if (c.Editores.Contains(compacto))
                {
                    using var editor = software.OpenSubKey(sub);
                    if (editor == null) continue;
                    var filhas = editor.GetSubKeyNames();
                    var doPrograma = filhas.Where(f => c.Nomes.Bate(f)).ToList();
                    foreach (var f in doPrograma)
                        AdicionarChave(achados, hive, $@"{caminho}\{sub}\{f}", c.Nivel(true), "Configurações do programa");

                    if (doPrograma.Count > 0 && doPrograma.Count == filhas.Length && editor.ValueCount == 0 && !c.EditorTemOutros)
                        AdicionarChave(achados, hive, $@"{caminho}\{sub}", Confianca.Media, "Chave do editor (ficaria vazia)");
                }
            }
        }
    }

    private static void AdicionarChave(List<Sobra> achados, RegistryHive hive, string chave, Confianca confianca, string detalhe)
    {
        var exibir = $@"{NomeRaiz(hive)}\{chave}";
        if (achados.Any(a => a.Tipo == TipoSobra.ChaveRegistro && a.Caminho.Equals(exibir, StringComparison.OrdinalIgnoreCase))) return;
        achados.Add(new Sobra { Tipo = TipoSobra.ChaveRegistro, Hive = hive, Chave = chave, Caminho = exibir, Confianca = confianca, Detalhe = detalhe });
    }

    // ---------- Inicialização (Run / RunOnce) ----------

    public static readonly (RegistryHive Hive, string Caminho)[] ChavesRun =
    [
        (RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run"),
        (RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce"),
        (RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run"),
        (RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\RunOnce"),
        (RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run"),
        (RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce"),
    ];

    private static void ProcurarInicializacao(Contexto c, List<Sobra> achados)
    {
        foreach (var (hive, caminho) in ChavesRun)
        {
            using var baseChave = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var k = baseChave.OpenSubKey(caminho);
            if (k == null) continue;
            foreach (var nome in k.GetValueNames())
            {
                if (k.GetValue(nome) is not string comando) continue;
                var exe = Environment.ExpandEnvironmentVariables(Apps.ExecutavelDoComando(comando));
                if (exe.Length == 0 || Dentro(exe, PastaWindows)) continue;

                var naPasta = c.Pistas.LocalInstalacao.Length > 0 && Dentro(exe, c.Pistas.LocalInstalacao);
                var quebrado = !File.Exists(exe) && (c.Nomes.Bate(nome) || c.Nomes.Bate(Path.GetFileNameWithoutExtension(exe)));
                if (!naPasta && !quebrado) continue;

                achados.Add(new Sobra
                {
                    Tipo = TipoSobra.ValorRegistro,
                    Hive = hive,
                    Chave = caminho,
                    NomeValor = nome,
                    Caminho = $@"{NomeRaiz(hive)}\{caminho} → {nome}",
                    Detalhe = comando,
                    Confianca = c.Nivel(naPasta),
                });
            }
        }
    }

    // ---------- Serviços ----------

    private static void ProcurarServicos(Contexto c, List<Sobra> achados)
    {
        using var busca = new ManagementObjectSearcher("SELECT Name, DisplayName, PathName FROM Win32_Service");
        foreach (var s in busca.Get().Cast<ManagementBaseObject>())
        {
            var nome = s["Name"]?.ToString() ?? "";
            var exibicao = s["DisplayName"]?.ToString() ?? nome;
            var exe = Environment.ExpandEnvironmentVariables(Apps.ExecutavelDoComando(s["PathName"]?.ToString() ?? ""));
            if (nome.Length == 0 || exe.Length == 0 || Dentro(exe, PastaWindows)) continue;

            var naPasta = c.Pistas.LocalInstalacao.Length > 0 && Dentro(exe, c.Pistas.LocalInstalacao);
            var quebrado = !File.Exists(exe) && (c.Nomes.BateCompleto(exibicao) || c.Nomes.BateCompleto(nome));
            if (!naPasta && !quebrado) continue;

            achados.Add(new Sobra
            {
                Tipo = TipoSobra.Servico,
                Nome = nome,
                // Alguns serviços já trazem o nome curto entre parênteses no nome de exibição
                Caminho = exibicao.Equals(nome, StringComparison.OrdinalIgnoreCase) || exibicao.Contains($"({nome})", StringComparison.OrdinalIgnoreCase)
                    ? exibicao : $"{exibicao} ({nome})",
                Detalhe = exe,
                Confianca = c.Nivel(naPasta),
            });
        }
    }

    // ---------- Tarefas agendadas ----------

    private static async Task ProcurarTarefasAsync(Contexto c, List<Sobra> achados)
    {
        // As tarefas do próprio Windows (\Microsoft\...) ficam de fora
        var r = await Sistema.PowerShellAsync(
            "$l = Get-ScheduledTask | Where-Object { $_.TaskPath -notlike '\\Microsoft\\*' } | ForEach-Object { " +
            "$t = $_; $e = ($t.Actions | Where-Object { $_.Execute } | Select-Object -First 1).Execute; " +
            "[pscustomobject]@{ Caminho = $t.TaskPath + $t.TaskName; Nome = $t.TaskName; Exe = [string]$e } }; " +
            "ConvertTo-Json -InputObject @($l) -Compress");
        if (!r.Sucesso || r.Saida.Trim().Length == 0) return;

        using var json = JsonDocument.Parse(r.Saida.Trim());
        foreach (var t in json.RootElement.EnumerateArray())
        {
            var caminho = t.GetProperty("Caminho").GetString() ?? "";
            var nome = t.GetProperty("Nome").GetString() ?? "";
            var exe = Environment.ExpandEnvironmentVariables((t.GetProperty("Exe").GetString() ?? "").Trim('"'));
            if (caminho.Length == 0) continue;

            var naPasta = exe.Length > 0 && c.Pistas.LocalInstalacao.Length > 0 && Dentro(exe, c.Pistas.LocalInstalacao);
            var quebrado = exe.Length > 0 && Path.IsPathRooted(exe) && !File.Exists(exe) && TemNome(c, nome);
            if (!naPasta && !quebrado) continue;

            achados.Add(new Sobra
            {
                Tipo = TipoSobra.Tarefa,
                Nome = caminho,
                Caminho = caminho,
                Detalhe = exe,
                Confianca = c.Nivel(naPasta),
            });
        }
    }

    /// <summary>O texto contém o nome do programa? ("GoogleUpdateTaskMachineUA" contém "googleupdate")</summary>
    private static bool TemNome(Contexto c, string texto)
    {
        var compacto = Compactar(texto);
        return c.Nomes.Completos.Concat(c.Nomes.Curtos).Any(n => compacto.Contains(n, StringComparison.OrdinalIgnoreCase));
    }

    // ---------- Atalhos ----------

    private static async Task ProcurarAtalhosAsync(Contexto c, List<Sobra> achados)
    {
        var pastas = new List<(string Pasta, bool Recursivo)>
        {
            (Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\Start Menu\Programs"), true),
            (Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), false),
        };
        foreach (var perfil in Perfis())
        {
            pastas.Add((Path.Combine(perfil, @"AppData\Roaming\Microsoft\Windows\Start Menu\Programs"), true));
            pastas.Add((Path.Combine(perfil, "Desktop"), false));
        }
        pastas = pastas.Where(p => Directory.Exists(p.Pasta)).ToList();
        if (pastas.Count == 0) return;

        // O alvo de um .lnk é lido pelo objeto WScript.Shell (COM), em lote, numa chamada só
        // Cada pasta vai como @{ p = 'caminho'; r = $true } (tabela não "achata" como uma lista dentro de lista)
        var lista = string.Join(",", pastas.Select(p => $"@{{ p = '{p.Pasta.Replace("'", "''")}'; r = {(p.Recursivo ? "$true" : "$false")} }}"));
        var r = await Sistema.PowerShellAsync(
            "$w = New-Object -ComObject WScript.Shell; $l = foreach ($p in @(" + lista + ")) { " +
            "Get-ChildItem -LiteralPath $p.p -Filter *.lnk -File -Recurse:$p.r -ErrorAction SilentlyContinue | ForEach-Object { " +
            "[pscustomobject]@{ Lnk = $_.FullName; Alvo = [string]$w.CreateShortcut($_.FullName).TargetPath } } }; " +
            "ConvertTo-Json -InputObject @($l) -Compress");
        if (!r.Sucesso || r.Saida.Trim().Length == 0) return;

        using var json = JsonDocument.Parse(r.Saida.Trim());
        foreach (var item in json.RootElement.EnumerateArray())
        {
            var lnk = item.GetProperty("Lnk").GetString() ?? "";
            var alvo = item.GetProperty("Alvo").GetString() ?? "";
            if (lnk.Length == 0 || alvo.Length == 0) continue;   // atalhos de app da Store / sem alvo de arquivo

            var naPasta = c.Pistas.LocalInstalacao.Length > 0 && Dentro(alvo, c.Pistas.LocalInstalacao);
            var quebrado = Path.IsPathRooted(alvo) && !File.Exists(alvo) && !Directory.Exists(alvo) &&
                           (c.Nomes.Bate(Path.GetFileNameWithoutExtension(lnk)) || TemNome(c, Path.GetFileNameWithoutExtension(lnk)));
            if (!naPasta && !quebrado) continue;

            achados.Add(new Sobra
            {
                Tipo = TipoSobra.Atalho,
                Caminho = lnk,
                Detalhe = alvo,
                Confianca = c.Nivel(naPasta),
            });
        }
    }

    // ---------- Arremate ----------

    /// <summary>
    /// Tira o que já está coberto por uma pasta/chave de confiança Alta (apagar a pasta já apaga o que tem dentro).
    /// Itens dentro de uma pasta/chave Média continuam na lista, porque o técnico pode desmarcar a de fora.
    /// </summary>
    private static List<Sobra> TirarRepetidos(List<Sobra> achados)
    {
        var pastasAltas = achados.Where(a => a.Tipo == TipoSobra.Pasta && a.Confianca == Confianca.Alta).Select(a => a.Caminho).ToList();
        var chavesAltas = achados.Where(a => a.Tipo == TipoSobra.ChaveRegistro && a.Confianca == Confianca.Alta).ToList();

        return achados.Where(a =>
        {
            if (a.Tipo is TipoSobra.Pasta or TipoSobra.Atalho or TipoSobra.Arquivo)
                return !pastasAltas.Any(p => !p.Equals(a.Caminho, StringComparison.OrdinalIgnoreCase) && Dentro(a.Caminho, p));
            if (a.Tipo == TipoSobra.ChaveRegistro)
                return !chavesAltas.Any(k => k != a && k.Hive == a.Hive && !k.Chave.Equals(a.Chave, StringComparison.OrdinalIgnoreCase) && Dentro(a.Chave, k.Chave));
            return true;
        })
        .OrderBy(a => a.Confianca).ThenBy(a => a.Tipo).ThenBy(a => a.Caminho)
        .ToList();
    }
}
