using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace PowerTuning.Core;

/// <summary>Velocidade sequencial medida numa unidade, em MB/s.</summary>
public record VelocidadeDisco(string Unidade, double LeituraMBs, double GravacaoMBs, long BytesTestados);

/// <summary>
/// Teste simples de velocidade do disco: grava um arquivo temporário e lê de volta, sem o cache
/// do Windows no caminho (senão a leitura mediria a memória RAM, não o disco). O arquivo é sempre apagado.
/// </summary>
public static class TesteDisco
{
    public const long TamanhoRapido = 256L * 1024 * 1024;   // fotografia do atendimento
    public const long TamanhoCompleto = 1024L * 1024 * 1024; // botão da tela Hardware
    private const int Bloco = 4 * 1024 * 1024;               // 4 MB por vez
    private const int Alinhamento = 4096;                     // leitura sem cache exige memória alinhada ao setor
    private const FileOptions SemCache = (FileOptions)0x20000000; // FILE_FLAG_NO_BUFFERING

    /// <summary>Unidades fixas (discos internos) que existem e estão prontas.</summary>
    public static List<string> Unidades() =>
        DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady).Select(d => d.Name).ToList();

    /// <summary>Mede uma unidade (ex.: "C:\"). Devolve null se faltar espaço (precisa do tamanho do teste + 2 GB livres).</summary>
    public static Task<VelocidadeDisco?> MedirAsync(string unidade, long tamanho, CancellationToken cancelamento = default) => Task.Run(() =>
    {
        var livre = new DriveInfo(unidade).AvailableFreeSpace;
        if (livre < tamanho + 2L * 1024 * 1024 * 1024)
        {
            Log.Info($"Teste de disco em {unidade}: pulado, só {Formato.Bytes(livre)} livres.");
            return (VelocidadeDisco?)null;
        }

        var arquivo = Path.Combine(unidade, $"powertuning-teste-{Guid.NewGuid():N}.tmp");
        // Um array "fixado" (pinned) não muda de lugar na memória; dele tiramos um pedaço alinhado a 4096 bytes
        var memoria = GC.AllocateUninitializedArray<byte>(Bloco + Alinhamento, pinned: true);
        var endereco = Marshal.UnsafeAddrOfPinnedArrayElement(memoria, 0).ToInt64();
        var inicio = (int)((Alinhamento - endereco % Alinhamento) % Alinhamento);
        var buffer = memoria.AsMemory(inicio, Bloco);
        RandomNumberGenerator.Fill(buffer.Span);   // dados aleatórios: SSD que comprime não "trapaceia" no teste

        try
        {
            var relogio = Stopwatch.StartNew();
            using (var gravar = File.OpenHandle(arquivo, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                       FileOptions.WriteThrough | SemCache, preallocationSize: tamanho))
            {
                for (long pos = 0; pos < tamanho; pos += Bloco)
                {
                    cancelamento.ThrowIfCancellationRequested();
                    RandomAccess.Write(gravar, buffer.Span, pos);
                }
            }
            var segundosGravar = relogio.Elapsed.TotalSeconds;

            relogio.Restart();
            using (var ler = File.OpenHandle(arquivo, FileMode.Open, FileAccess.Read, FileShare.None, SemCache))
            {
                for (long pos = 0; pos < tamanho; pos += Bloco)
                {
                    cancelamento.ThrowIfCancellationRequested();
                    RandomAccess.Read(ler, buffer.Span, pos);
                }
            }
            var segundosLer = relogio.Elapsed.TotalSeconds;

            var mb = tamanho / 1024.0 / 1024;
            var resultado = new VelocidadeDisco(unidade, Math.Round(mb / segundosLer), Math.Round(mb / segundosGravar), tamanho);
            Log.Info($"Teste de disco em {unidade} ({Formato.Bytes(tamanho)}): leitura {resultado.LeituraMBs} MB/s, gravação {resultado.GravacaoMBs} MB/s");
            return resultado;
        }
        finally
        {
            try { File.Delete(arquivo); } catch (Exception ex) { Log.Erro($"Teste de disco: não apagou {arquivo}: {ex.Message}"); }
        }
    }, cancelamento);

    /// <summary>Frase para o técnico mostrar ao cliente.</summary>
    public static string Explicar(VelocidadeDisco v, string tipo)
    {
        if (tipo == "HD" || v.LeituraMBs < 150)
            return $"Um SSD SATA lê cerca de 500 MB/s ({Math.Max(2, Math.Round(500 / Math.Max(v.LeituraMBs, 1)))}x mais) e um NVMe passa de 2.000 MB/s: é a troca que mais deixa o PC rápido.";
        if (v.LeituraMBs < 1000)
            return "Velocidade de SSD SATA: boa para o dia a dia.";
        return "Velocidade de SSD NVMe: excelente.";
    }
}
