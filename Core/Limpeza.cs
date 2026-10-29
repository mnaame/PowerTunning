using System.Runtime.InteropServices;

namespace PowerTunning.Core;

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
    /// <summary>A lista de pastas que o app sabe limpar. Para adicionar uma nova, copie um bloco.</summary>
    public static List<AlvoLimpeza> CriarAlvos() =>
    [
        new AlvoLimpeza
        {
            Nome = "Temporários do usuário",
            Descricao = "Pasta %TEMP%: sobras de instaladores, atualizações e programas.",
            Pastas = [Path.GetTempPath()],
        },
        new AlvoLimpeza
        {
            Nome = "Temporários do Windows e da Store",
            Descricao = @"C:\Windows\Temp e arquivos temporários da Microsoft Store e da Xbox Game Bar.",
            Pastas =
            [
                @"%windir%\Temp",
                @"%localappdata%\Packages\Microsoft.WindowsStore_8wekyb3d8bbwe\LocalCache",
                @"%localappdata%\Packages\Microsoft.WindowsStore_8wekyb3d8bbwe\TempState",
                @"%localappdata%\Packages\Microsoft.XboxGamingOverlay_8wekyb3d8bbwe\TempState",
                @"%localappdata%\Packages\Microsoft.GamingApp_8wekyb3d8bbwe\TempState",
            ],
        },
        new AlvoLimpeza
        {
            Nome = "Cache do Windows Update",
            Descricao = "Atualizações já instaladas e cache da Otimização de Entrega. O serviço é parado durante a limpeza.",
            Pastas = [@"%windir%\SoftwareDistribution\Download", @"%windir%\SoftwareDistribution\DeliveryOptimization"],
            Antes = ["net stop wuauserv /y", "net stop bits /y", "net stop dosvc /y"],
            Depois = ["net start bits", "net start wuauserv"],
        },
        new AlvoLimpeza
        {
            Nome = "Cache dos navegadores",
            Descricao = "Cache de páginas do Chrome, Edge e Firefox (não apaga senhas, histórico nem favoritos). Feche os navegadores antes.",
            Pastas =
            [
                @"%localappdata%\Google\Chrome\User Data\*\Cache",
                @"%localappdata%\Google\Chrome\User Data\*\Code Cache",
                @"%localappdata%\Microsoft\Edge\User Data\*\Cache",
                @"%localappdata%\Microsoft\Edge\User Data\*\Code Cache",
                @"%localappdata%\Mozilla\Firefox\Profiles\*\cache2",
                @"%localappdata%\Microsoft\Windows\INetCache",
            ],
        },
        new AlvoLimpeza
        {
            Nome = "Cache de shaders da placa de vídeo",
            Descricao = "Shaders compilados de jogos (DirectX, NVIDIA, AMD). São recriados; o primeiro jogo depois pode carregar mais devagar.",
            Pastas =
            [
                @"%localappdata%\D3DSCache",
                @"%localappdata%\NVIDIA\DXCache",
                @"%localappdata%\NVIDIA\GLCache",
                @"%localappdata%\AMD\DxCache",
                @"%localappdata%\AMD\DxcCache",
            ],
            Selecionado = false,
        },
        new AlvoLimpeza
        {
            Nome = "Relatórios de erro e despejos de memória",
            Descricao = "Relatórios WER, dumps de programas travados e relatórios do kernel.",
            Pastas =
            [
                @"%programdata%\Microsoft\Windows\WER\ReportArchive",
                @"%programdata%\Microsoft\Windows\WER\ReportQueue",
                @"%programdata%\Microsoft\Windows\WER\Temp",
                @"%localappdata%\CrashDumps",
                @"%windir%\LiveKernelReports",
            ],
        },
        new AlvoLimpeza
        {
            Nome = "Minidumps de tela azul",
            Descricao = @"C:\Windows\Minidump. Guarde se estiver investigando telas azuis: é o que se analisa no WinDbg/BlueScreenView.",
            Pastas = [@"%windir%\Minidump"],
            Selecionado = false,
        },
        new AlvoLimpeza
        {
            Nome = "Logs do Windows",
            Descricao = "Logs do CBS, DISM e da instalação do Windows (Panther). Úteis para diagnosticar falhas de atualização.",
            Pastas = [@"%windir%\Logs\CBS", @"%windir%\Logs\DISM", @"%windir%\Panther"],
            Selecionado = false,
        },
        new AlvoLimpeza
        {
            Nome = "Logs de fabricantes",
            Descricao = "Logs de Dell SupportAssist, HP, Lenovo Vantage, ASUS e Acer.",
            Pastas =
            [
                @"%ProgramData%\Dell\SupportAssist\logs", @"%ProgramData%\Dell\UpdateService\Log", @"%LocalAppData%\Dell\Logs",
                @"%ProgramData%\HP\Logs", @"%LocalAppData%\HP\Logs",
                @"%ProgramData%\Lenovo\ImController\Logs", @"%ProgramData%\Lenovo\SystemUpdate\Logs", @"%ProgramData%\Lenovo\Vantage\Logs", @"%LocalAppData%\Lenovo\Logs",
                @"%ProgramData%\ASUS\Logs", @"%LocalAppData%\ASUS\Logs",
                @"%ProgramData%\Acer\Logs",
            ],
        },
        new AlvoLimpeza
        {
            Nome = "Cache de miniaturas",
            Descricao = "Miniaturas de imagens do Explorer. São recriadas sozinhas; arquivos em uso são ignorados.",
            Pastas = [@"%localappdata%\Microsoft\Windows\Explorer"],
            Padrao = "thumbcache_*.db",
            Selecionado = false,
        },
        new AlvoLimpeza
        {
            Nome = "Lixeira",
            Descricao = "Esvazia a lixeira de todas as unidades. Não tem como desfazer.",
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

    public static long CalcularTamanho(AlvoLimpeza alvo)
    {
        if (alvo.EhLixeira) return TamanhoLixeira();

        long total = 0;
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
    }
}
