using System.Collections.Concurrent;
using System.Diagnostics;

namespace PowerTuning.Core;

/// <summary>Uma linha da tela Processos.</summary>
public class ProcessoItem
{
    public string Nome { get; init; } = "";
    public int Pid { get; init; }
    public long MemoriaBytes { get; init; }
    public string Memoria => Formato.Bytes(MemoriaBytes);
    public int Threads { get; init; }

    /// <summary>Uso de CPU no intervalo medido, de 0 a 100 (100 = todos os núcleos cheios).</summary>
    public double Cpu { get; init; }
    public string CpuTexto => Cpu < 0.05 ? "0" : Cpu < 10 ? $"{Cpu:0.0}%" : $"{Cpu:0}%";

    /// <summary>A descrição do programa ("Google Chrome", "Host de Serviço"...), tirada do próprio .exe.</summary>
    public string Descricao { get; init; } = "";
    public string Caminho { get; init; } = "";
}

/// <summary>
/// Lista os processos com memória, CPU e descrição.
///
/// Como medimos a CPU: cada processo informa quanto tempo de processador já usou desde que abriu
/// (TotalProcessorTime). Lemos esse total duas vezes, com um intervalo, e a diferença dividida pelo
/// tempo do intervalo (vezes o número de núcleos) é o uso naquele momento. É a mesma conta do
/// Gerenciador de Tarefas.
/// </summary>
public static class Processos
{
    // A descrição vem do arquivo do programa, que não muda: guardamos para não ler de novo a cada atualização
    private static readonly ConcurrentDictionary<string, string> Descricoes = new(StringComparer.OrdinalIgnoreCase);

    public static List<ProcessoItem> Listar(TimeSpan intervalo)
    {
        // 1ª leitura do tempo de CPU de cada processo
        var inicio = new Dictionary<int, TimeSpan>();
        foreach (var p in Process.GetProcesses())
            using (p)
                if (TempoCpu(p) is { } t) inicio[p.Id] = t;

        var relogio = Stopwatch.StartNew();
        Thread.Sleep(intervalo);
        var decorrido = relogio.Elapsed.TotalMilliseconds * Environment.ProcessorCount;

        // 2ª leitura, junto com o resto das informações
        var lista = new List<ProcessoItem>();
        foreach (var p in Process.GetProcesses())
        {
            using (p)
            {
                try
                {
                    var cpu = TempoCpu(p) is { } fim && inicio.TryGetValue(p.Id, out var ini)
                        ? Math.Clamp(100 * (fim - ini).TotalMilliseconds / decorrido, 0, 100)
                        : 0;
                    var caminho = Caminho(p);
                    lista.Add(new ProcessoItem
                    {
                        Nome = p.ProcessName,
                        Pid = p.Id,
                        MemoriaBytes = p.WorkingSet64,
                        Threads = p.Threads.Count,
                        Cpu = cpu,
                        Caminho = caminho,
                        Descricao = Descricao(p.ProcessName, caminho),
                    });
                }
                catch
                {
                    // o processo terminou enquanto líamos: ignora
                }
            }
        }
        return lista;
    }

    /// <summary>Processos do sistema (System, Idle) e protegidos não deixam ler o tempo de CPU: devolve null.</summary>
    private static TimeSpan? TempoCpu(Process p)
    {
        try { return p.TotalProcessorTime; }
        catch { return null; }
    }

    private static string Caminho(Process p)
    {
        try { return p.MainModule?.FileName ?? ""; }
        catch { return ""; } // processos protegidos (antivírus, sistema) não deixam ler
    }

    private static string Descricao(string nome, string caminho)
    {
        if (caminho.Length == 0) return nome is "System" or "Idle" or "Registry" or "Memory Compression" ? "Núcleo do Windows" : "";
        return Descricoes.GetOrAdd(caminho, c =>
        {
            try { return FileVersionInfo.GetVersionInfo(c).FileDescription?.Trim() ?? ""; }
            catch { return ""; }
        });
    }
}
