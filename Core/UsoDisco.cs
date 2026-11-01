namespace PowerTuning.Core;

/// <summary>Uma pasta e quanto ela ocupa (somando tudo o que tem dentro).</summary>
public class PastaUso
{
    public string Caminho { get; init; } = "";
    public string Nome { get; init; } = "";
    public long Bytes { get; set; }
    public long Arquivos { get; set; }
    public PastaUso? Pai { get; init; }

    /// <summary>Subpastas, da maior para a menor. Pastas com menos de 1 MB não guardam o detalhe (economiza memória).</summary>
    public List<PastaUso> Filhas { get; set; } = [];

    /// <summary>Arquivos soltos nesta pasta (fora das subpastas).</summary>
    public long BytesArquivosSoltos { get; set; }

    public string Tamanho => Formato.Bytes(Bytes);
    public double Percentual => Pai is { Bytes: > 0 } p ? 100.0 * Bytes / p.Bytes : 100;
    public string PercentualTexto => $"{Percentual:0.#}%";
    public bool TemFilhas => Filhas.Count > 0;
}

public record ArquivoGrande(string Caminho, long Bytes)
{
    public string Nome => Path.GetFileName(Caminho);
    public string Pasta => Path.GetDirectoryName(Caminho) ?? "";
    public string Tamanho => Formato.Bytes(Bytes);
}

public record ResultadoUso(PastaUso Raiz, List<ArquivoGrande> Maiores, long PastasLidas, long PastasSemAcesso);

/// <summary>
/// "O que ocupa o disco": percorre uma unidade (ou pasta) e soma o tamanho de cada pasta.
/// Só leitura: não apaga nada. Não segue atalhos de pasta (junctions), para não contar a mesma coisa duas vezes.
/// </summary>
public static class UsoDisco
{
    private const long MinimoParaDetalhe = 1024 * 1024;   // 1 MB
    private const int QuantosMaiores = 20;

    // Inclui arquivos ocultos e de sistema (pagefile.sys, hiberfil.sys também ocupam espaço)
    private static readonly EnumerationOptions Opcoes = new()
    {
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
        RecurseSubdirectories = false,
    };

    public static Task<ResultadoUso> VarrerAsync(string raiz, IProgress<string>? progresso, CancellationToken cancelamento) => Task.Run(() =>
    {
        var maiores = new PriorityQueue<string, long>();   // fila que mantém só os 20 maiores (o menor sai primeiro)
        long lidas = 0, semAcesso = 0;
        var ultimoAviso = DateTime.Now;

        PastaUso Varrer(DirectoryInfo dir, PastaUso? pai)
        {
            cancelamento.ThrowIfCancellationRequested();
            var pasta = new PastaUso { Caminho = dir.FullName, Nome = pai == null ? dir.FullName : dir.Name, Pai = pai };
            lidas++;
            if (progresso != null && (DateTime.Now - ultimoAviso).TotalMilliseconds > 250)
            {
                ultimoAviso = DateTime.Now;
                progresso.Report($"{lidas:N0} pastas lidas... {dir.FullName}");
            }

            IEnumerable<FileSystemInfo> itens;
            try { itens = dir.EnumerateFileSystemInfos("*", Opcoes).ToList(); }
            catch { semAcesso++; return pasta; }

            foreach (var item in itens)
            {
                if (item is FileInfo arquivo)
                {
                    long tamanho;
                    try { tamanho = arquivo.Length; } catch { continue; }
                    pasta.BytesArquivosSoltos += tamanho;
                    pasta.Arquivos++;
                    maiores.Enqueue(arquivo.FullName, tamanho);
                    if (maiores.Count > QuantosMaiores) maiores.Dequeue();
                }
                else if (item is DirectoryInfo sub)
                {
                    var filha = Varrer(sub, pasta);
                    pasta.Arquivos += filha.Arquivos;
                    pasta.Bytes += filha.Bytes;
                    pasta.Filhas.Add(filha);
                }
            }
            pasta.Bytes += pasta.BytesArquivosSoltos;

            // Pasta pequena não precisa do detalhe das subpastas: libera memória
            if (pasta.Bytes < MinimoParaDetalhe) pasta.Filhas = [];
            else pasta.Filhas.Sort((a, b) => b.Bytes.CompareTo(a.Bytes));
            return pasta;
        }

        var resultado = Varrer(new DirectoryInfo(raiz), null);
        var lista = new List<ArquivoGrande>();
        while (maiores.TryDequeue(out var caminho, out var tamanho)) lista.Add(new ArquivoGrande(caminho, tamanho));
        lista.Reverse();   // a fila devolve do menor para o maior

        Log.Info($"Uso do disco em {raiz}: {Formato.Bytes(resultado.Bytes)} em {lidas:N0} pastas ({semAcesso} sem acesso).");
        return new ResultadoUso(resultado, lista, lidas, semAcesso);
    }, cancelamento);
}
