using System.IO;
using System.Runtime.InteropServices;

namespace IgorTune.Core;

/// <summary>Um item da tela de limpeza (ex.: "Temporários do usuário").</summary>
public class AlvoLimpeza : Observavel
{
    public string Nome { get; init; } = "";
    public string Descricao { get; init; } = "";
    public string[] Pastas { get; init; } = [];

    /// <summary>"*" = todos os arquivos (com subpastas). Outro valor = só arquivos com esse padrão, sem subpastas.</summary>
    public string Padrao { get; init; } = "*";
    public bool EhLixeira { get; init; }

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
    public static List<AlvoLimpeza> CriarAlvos()
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

        return
        [
            new AlvoLimpeza
            {
                Nome = "Temporários do usuário",
                Descricao = "Pasta %TEMP%: sobras de instaladores, atualizações e programas.",
                Pastas = [Path.GetTempPath()],
            },
            new AlvoLimpeza
            {
                Nome = "Temporários do Windows",
                Descricao = @"Pasta C:\Windows\Temp, usada por serviços e instaladores do sistema.",
                Pastas = [Path.Combine(windows, "Temp")],
            },
            new AlvoLimpeza
            {
                Nome = "Relatórios de erro do Windows",
                Descricao = "Relatórios de travamentos (WER) que já foram ou seriam enviados à Microsoft.",
                Pastas =
                [
                    Path.Combine(programData, @"Microsoft\Windows\WER\ReportArchive"),
                    Path.Combine(programData, @"Microsoft\Windows\WER\ReportQueue"),
                ],
            },
            new AlvoLimpeza
            {
                Nome = "Cache de miniaturas",
                Descricao = "Miniaturas de imagens do Explorer. São recriadas sozinhas; arquivos em uso são ignorados.",
                Pastas = [Path.Combine(localAppData, @"Microsoft\Windows\Explorer")],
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
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        ];

        return !proibidas.Any(p => !string.IsNullOrEmpty(p) &&
                                   string.Equals(p.TrimEnd('\\'), caminho, StringComparison.OrdinalIgnoreCase));
    }

    private static EnumerationOptions Opcoes(string padrao) => new()
    {
        RecurseSubdirectories = padrao == "*",
        IgnoreInaccessible = true,                  // pula pastas sem permissão em vez de dar erro
        AttributesToSkip = FileAttributes.ReparsePoint, // não segue atalhos de pasta (junctions)
    };

    public static long CalcularTamanho(string pasta, string padrao)
    {
        if (!Directory.Exists(pasta)) return 0;

        long total = 0;
        foreach (var arquivo in Directory.EnumerateFiles(pasta, padrao, Opcoes(padrao)))
        {
            try { total += new FileInfo(arquivo).Length; }
            catch { /* arquivo sumiu ou sem acesso: ignora */ }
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
