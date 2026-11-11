using System.Runtime.InteropServices;

namespace PowerTuning.Core;

/// <summary>Um item da tela de limpeza (ex.: "Temporários do usuário").</summary>
public class AlvoLimpeza : Observavel
{
    public string Nome { get; init; } = "";
    public string Descricao { get; init; } = "";

    /// <summary>
    /// Pastas a limpar. Aceita variáveis (%LocalAppData%) e "*" no lugar de uma pasta
    /// (ex.: ...\User Data\*\Cache = a pasta Cache de todos os perfis do Chrome).
    /// </summary>
    public string[] Pastas { get; init; } = [];

    /// <summary>"*" = todos os arquivos (com subpastas). Outro valor = só arquivos com esse padrão, sem subpastas.</summary>
    public string Padrao { get; init; } = "*";

    /// <summary>
    /// Arquivos exatos (com %variáveis%), para o que fica numa pasta protegida, como o
    /// C:\Windows\MEMORY.DMP. Só esses arquivos são apagados: a pasta em si nunca é varrida.
    /// </summary>
    public string[] Arquivos { get; init; } = [];
    public bool EhLixeira { get; init; }

    /// <summary>Comandos rodados antes/depois (ex.: parar o Windows Update para liberar o cache).</summary>
    public string[] Antes { get; init; } = [];
    public string[] Depois { get; init; } = [];

    private bool _selecionado = true;
    public bool Selecionado { get => _selecionado; set => Definir(ref _selecionado, value); }

    private string _tamanho = "—";
    public string Tamanho { get => _tamanho; set => Definir(ref _tamanho, value); }

    public long Bytes { get; set; }
}

public record ResultadoLimpeza(long BytesLiberados, int ArquivosRemovidos, int Falhas);

public static class Limpeza
{
    /// <summary>
    /// A lista de pastas que o app sabe limpar. Para adicionar uma nova, copie um bloco.
    /// Só entra o que o Windows ou o programa recria sozinho; nada de documentos, senhas ou histórico.
    /// Os itens que podem fazer falta num diagnóstico vêm desmarcados.
    /// </summary>
    public static List<AlvoLimpeza> CriarAlvos() =>
    [
        new AlvoLimpeza
        {
            Nome = "Arquivos temporários do usuário",
            Descricao = "A pasta %TEMP% da conta: restos de instaladores, descompactações e programas que não limparam o que usaram.",
            Pastas = [Path.GetTempPath()],
        },
        new AlvoLimpeza
        {
            Nome = "Arquivos temporários do Windows",
            Descricao = @"C:\Windows\Temp: restos de atualizações, instaladores de driver e serviços do sistema.",
            Pastas = [@"%windir%\Temp"],
        },
        new AlvoLimpeza
        {
            Nome = "Downloads do Windows Update",
            Descricao = "Pacotes de atualização já instalados e o cache da Otimização de Entrega. Os serviços de atualização são parados durante a limpeza e religados no fim.",
            Pastas =
            [
                @"%windir%\SoftwareDistribution\Download",
                @"%windir%\ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache",
            ],
            Antes = ["net stop wuauserv /y", "net stop bits /y", "net stop dosvc /y"],
            Depois = ["net start dosvc", "net start bits", "net start wuauserv"],
        },
        new AlvoLimpeza
        {
            Nome = "Cache dos navegadores",
            Descricao = "Páginas e scripts guardados pelo Chrome, Edge, Brave e Firefox. Senhas, histórico, favoritos e logins continuam. Feche os navegadores antes.",
            Pastas =
            [
                @"%localappdata%\Google\Chrome\User Data\*\Cache",
                @"%localappdata%\Google\Chrome\User Data\*\Code Cache",
                @"%localappdata%\Microsoft\Edge\User Data\*\Cache",
                @"%localappdata%\Microsoft\Edge\User Data\*\Code Cache",
                @"%localappdata%\BraveSoftware\Brave-Browser\User Data\*\Cache",
                @"%localappdata%\BraveSoftware\Brave-Browser\User Data\*\Code Cache",
                @"%localappdata%\Mozilla\Firefox\Profiles\*\cache2",
            ],
        },
        new AlvoLimpeza
        {
            Nome = "Cache de Discord, Spotify e Steam",
            Descricao = "Imagens e músicas guardadas por esses apps, que costumam passar de vários GB. Eles baixam de novo o que precisarem. Feche os apps antes.",
            Pastas =
            [
                @"%appdata%\discord\Cache",
                @"%appdata%\discord\Code Cache",
                @"%localappdata%\Spotify\Storage",
                @"%localappdata%\Steam\htmlcache",
            ],
            Selecionado = false,
        },
        new AlvoLimpeza
        {
            Nome = "Relatórios de erro e despejos de programas",
            Descricao = "Relatórios que o Windows monta quando um programa trava (WER) e os despejos de memória desses travamentos.",
            Pastas =
            [
                @"%programdata%\Microsoft\Windows\WER\ReportArchive",
                @"%programdata%\Microsoft\Windows\WER\ReportQueue",
                @"%localappdata%\CrashDumps",
                @"%windir%\LiveKernelReports",
            ],
        },
        new AlvoLimpeza
        {
            Nome = "Cache de shaders de jogos",
            Descricao = "Shaders já compilados pelo DirectX e pelos drivers NVIDIA e AMD. São recriados; o primeiro jogo depois da limpeza pode engasgar um pouco.",
            Pastas =
            [
                @"%localappdata%\D3DSCache",
                @"%localappdata%\NVIDIA\DXCache",
                @"%localappdata%\NVIDIA\GLCache",
                @"%localappdata%\AMD\DxCache",
            ],
            Selecionado = false,
        },
        new AlvoLimpeza
        {
            Nome = "Miniaturas do Explorer",
            Descricao = "As miniaturas de fotos e vídeos. Limpe quando elas aparecem erradas ou pretas; o Explorer recria ao abrir as pastas.",
            Pastas = [@"%localappdata%\Microsoft\Windows\Explorer"],
            Padrao = "thumbcache_*.db",
            Selecionado = false,
        },
        new AlvoLimpeza
        {
            Nome = "Minidumps de tela azul",
            Descricao = @"C:\Windows\Minidump. Mantenha se o PC está com tela azul: são esses arquivos que mostram qual driver causou o erro.",
            Pastas = [@"%windir%\Minidump"],
            Selecionado = false,
        },
        new AlvoLimpeza
        {
            Nome = "Despejo completo de tela azul (MEMORY.DMP)",
            Descricao = @"C:\Windows\MEMORY.DMP: cópia da memória gravada na última tela azul. Costuma ter vários GB. " +
                        "Mantenha se alguém ainda vai analisar o erro; os minidumps (acima) já bastam para descobrir o driver culpado.",
            Arquivos = [@"%windir%\MEMORY.DMP"],
            Selecionado = false,
        },
        new AlvoLimpeza
        {
            Nome = "Logs de atualização e instalação do Windows",
            Descricao = "Logs do CBS, do DISM e da instalação do Windows (Panther). Mantenha se o Windows Update está falhando.",
            Pastas = [@"%windir%\Logs\CBS", @"%windir%\Logs\DISM", @"%windir%\Panther"],
            Selecionado = false,
        },
        new AlvoLimpeza
        {
            Nome = "Lixeira",
            Descricao = "Esvazia a lixeira de todas as unidades. Confirme com o cliente: depois não tem como recuperar.",
            EhLixeira = true,
            Selecionado = false,
        },
    ];

    /// <summary>Troca %variáveis% pelo valor real e expande o "*" em todas as pastas que existirem.</summary>
    public static IEnumerable<string> ResolverPastas(AlvoLimpeza alvo)
    {
        foreach (var modelo in alvo.Pastas)
        {
            var caminho = Environment.ExpandEnvironmentVariables(modelo);
            if (!caminho.Contains('*'))
            {
                yield return caminho;
                continue;
            }

            // Ex.: "...\User Data\*\Cache" -> base = "...\User Data", resto = "Cache"
            var indice = caminho.IndexOf("\\*\\", StringComparison.Ordinal);
            if (indice < 0) continue;
            var baseDir = caminho[..indice];
            var resto = caminho[(indice + 3)..];
            if (!Directory.Exists(baseDir)) continue;

            foreach (var sub in Directory.EnumerateDirectories(baseDir))
                yield return Path.Combine(sub, resto);
        }
    }

    /// <summary>
    /// Programação defensiva: se uma variável de ambiente estiver errada (ex.: TEMP=C:\),
    /// o app poderia apagar o disco inteiro. Essa trava recusa pastas perigosas.
    /// </summary>
    public static bool PastaSegura(string pasta)
    {
        var caminho = Path.GetFullPath(pasta).TrimEnd('\\');
        var raiz = Path.GetPathRoot(caminho)?.TrimEnd('\\');

        string[] proibidas =
        [
            raiz ?? "",
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.System),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        ];

        return !proibidas.Any(p => !string.IsNullOrEmpty(p) &&
                                   string.Equals(p.TrimEnd('\\'), caminho, StringComparison.OrdinalIgnoreCase));
    }

    private static EnumerationOptions Opcoes(string padrao) => new()
    {
        RecurseSubdirectories = padrao == "*",
        IgnoreInaccessible = true,                      // pula pastas sem permissão em vez de dar erro
        AttributesToSkip = FileAttributes.ReparsePoint, // não segue atalhos de pasta (junctions)
    };

    /// <summary>Os arquivos exatos do alvo que existem agora (cada um conferido de novo antes de apagar).</summary>
    private static List<FileInfo> ArquivosExatos(AlvoLimpeza alvo) =>
        alvo.Arquivos.Select(a => new FileInfo(Environment.ExpandEnvironmentVariables(a)))
            .Where(f => f.Exists)
            .ToList();

    public static long CalcularTamanho(AlvoLimpeza alvo)
    {
        if (alvo.EhLixeira) return TamanhoLixeira();

        long total = ArquivosExatos(alvo).Sum(a => a.Length);
        foreach (var pasta in ResolverPastas(alvo))
        {
            if (!Directory.Exists(pasta)) continue;
            foreach (var arquivo in Directory.EnumerateFiles(pasta, alvo.Padrao, Opcoes(alvo.Padrao)))
            {
                try { total += new FileInfo(arquivo).Length; }
                catch { /* arquivo sumiu ou sem acesso: ignora */ }
            }
        }
        return total;
    }

    public static ResultadoLimpeza LimparPasta(string pasta, string padrao)
    {
        if (!Directory.Exists(pasta)) return new(0, 0, 0);
        if (!PastaSegura(pasta))
        {
            Log.Erro($"Limpeza recusada em pasta protegida: {pasta}");
            return new(0, 0, 0);
        }

        long liberado = 0;
        int removidos = 0, falhas = 0;

        // ToList() tira uma "foto" da lista antes de apagar, para não mexer nela durante o loop
        foreach (var arquivo in Directory.EnumerateFiles(pasta, padrao, Opcoes(padrao)).ToList())
        {
            try
            {
                var info = new FileInfo(arquivo);
                var tamanho = info.Length;
                if (info.IsReadOnly) info.IsReadOnly = false;
                info.Delete();
                liberado += tamanho;
                removidos++;
            }
            catch
            {
                falhas++; // normalmente: arquivo em uso por algum programa
            }
        }

        // Remove subpastas que ficaram vazias, das mais profundas para as mais rasas
        if (padrao == "*")
        {
            var subpastas = Directory.EnumerateDirectories(pasta, "*", Opcoes(padrao))
                                     .OrderByDescending(p => p.Length)
                                     .ToList();
            foreach (var subpasta in subpastas)
            {
                try { Directory.Delete(subpasta, recursive: false); }
                catch { /* não está vazia ou em uso */ }
            }
        }

        Log.Info($"Limpeza em {pasta}: {removidos} arquivos, {Formato.Bytes(liberado)}, {falhas} falhas");
        return new(liberado, removidos, falhas);
    }

    /// <summary>Limpa um alvo inteiro, rodando os comandos de antes/depois quando houver.</summary>
    public static async Task<ResultadoLimpeza> LimparAlvoAsync(AlvoLimpeza alvo)
    {
        foreach (var comando in alvo.Antes)
            await ComandoRunner.ExecutarAsync("cmd.exe", $"/d /c {comando}");

        long liberado = 0;
        int removidos = 0, falhas = 0;
        try
        {
            foreach (var arquivo in ArquivosExatos(alvo))
            {
                try
                {
                    var tamanho = arquivo.Length;
                    arquivo.Delete();
                    liberado += tamanho;
                    removidos++;
                    Log.Info($"Limpeza: apagado {arquivo.FullName} ({Formato.Bytes(tamanho)})");
                }
                catch (Exception ex)
                {
                    falhas++;
                    Log.Erro($"Limpeza de {arquivo.FullName}: {ex.Message}");
                }
            }

            foreach (var pasta in ResolverPastas(alvo).ToList())
            {
                var r = await Task.Run(() => LimparPasta(pasta, alvo.Padrao));
                liberado += r.BytesLiberados;
                removidos += r.ArquivosRemovidos;
                falhas += r.Falhas;
            }
        }
        finally
        {
            // "finally" garante que o Windows Update volta a rodar mesmo se algo der errado
            foreach (var comando in alvo.Depois)
                await ComandoRunner.ExecutarAsync("cmd.exe", $"/d /c {comando}");
        }
        Atendimento.Registrar($"Limpeza: {alvo.Nome} ({Formato.Bytes(liberado)} liberados)");
        return new(liberado, removidos, falhas);
    }

    // ---------- Lixeira (funções nativas da shell32.dll) ----------

    [StructLayout(LayoutKind.Sequential)]
    private struct SHQUERYRBINFO
    {
        public int cbSize;
        public long i64Size;
        public long i64NumItems;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHQueryRecycleBin(string? pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr hwnd, string? pszRootPath, uint dwFlags);

    private const uint SemConfirmacao = 0x1, SemProgresso = 0x2, SemSom = 0x4;

    public static long TamanhoLixeira()
    {
        var info = new SHQUERYRBINFO { cbSize = Marshal.SizeOf<SHQUERYRBINFO>() };
        return SHQueryRecycleBin(null, ref info) == 0 ? info.i64Size : 0;
    }

    public static void EsvaziarLixeira()
    {
        // null = todas as unidades. Se a lixeira já estiver vazia, o Windows retorna um
        // código de "erro" que podemos ignorar com segurança.
        SHEmptyRecycleBin(IntPtr.Zero, null, SemConfirmacao | SemProgresso | SemSom);
        Log.Info("Lixeira esvaziada");
        Atendimento.Registrar("Limpeza: lixeira esvaziada");
    }
}
