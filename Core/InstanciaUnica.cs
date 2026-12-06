using System.Diagnostics;

namespace PowerTuning.Core;

/// <summary>Quem está rodando agora: gravado em %LocalAppData%\PowerTuning\instancia.json.</summary>
public sealed class InfoInstancia
{
    public int Pid { get; set; }
    public string Versao { get; set; } = "";
    public DateTime Compilacao { get; set; }
}

/// <summary>Argumentos que a segunda cópia repassa para a primeira (pedido.json).</summary>
public sealed class PedidoAbrir
{
    public string[] Argumentos { get; set; } = [];
}

/// <summary>
/// Garante um Power Tuning só: abrir o atalho de novo só pede para a cópia que já está aberta mostrar a
/// janela (e passa os argumentos para ela). O monitor leve é outro programa e tem a trava dele (SinaisMonitor).
/// Se a cópia aberta for de outra versão (você gerou um .exe novo), ela é fechada e a nova assume.
///
/// Conceitos: Mutex com nome = "trava" que o Windows enxerga entre processos; EventWaitHandle com nome
/// = "campainha" que um processo toca e o outro escuta.
/// </summary>
public static class InstanciaUnica
{
    private const string NomeMutex = @"Local\PowerTuning.Instancia";
    private const string NomeAbrir = @"Local\PowerTuning.Abrir";
    private const string NomeSair = @"Local\PowerTuning.Sair";

    private static readonly string ArquivoInfo = Path.Combine(Log.Pasta, "instancia.json");
    private static readonly string ArquivoPedido = Path.Combine(Log.Pasta, "pedido.json");

    private static Mutex? _mutex;
    private static EventWaitHandle? _abrir, _sair;

    private static InfoInstancia Eu() => new()
    {
        Pid = Environment.ProcessId,
        Versao = typeof(InstanciaUnica).Assembly.GetName().Version?.ToString() ?? "",
        Compilacao = Environment.ProcessPath is { } p && File.Exists(p) ? File.GetLastWriteTimeUtc(p) : default,
    };

    /// <summary>True = esta é a única cópia (pode continuar). False = outra cópia já cuidou do pedido: feche esta.</summary>
    public static bool Garantir(string[] argumentos)
    {
        _abrir = new EventWaitHandle(false, EventResetMode.AutoReset, NomeAbrir);
        _sair = new EventWaitHandle(false, EventResetMode.AutoReset, NomeSair);
        _mutex = new Mutex(true, NomeMutex, out var primeira);
        if (primeira) { ArquivoJson.Gravar(ArquivoInfo, Eu()); return true; }

        var outra = ArquivoJson.Ler<InfoInstancia>(ArquivoInfo);
        var eu = Eu();
        if (outra.Versao != eu.Versao || outra.Compilacao != eu.Compilacao)
        {
            Log.Info($"Já havia um Power Tuning aberto de outra versão ({outra.Versao}); fechando ele para abrir {eu.Versao}.");
            _sair.Set();
            try { Process.GetProcessById(outra.Pid).WaitForExit(15000); } catch (ArgumentException) { /* já fechou */ }
            try
            {
                if (_mutex.WaitOne(5000)) { ArquivoJson.Gravar(ArquivoInfo, eu); return true; }
            }
            catch (AbandonedMutexException) { ArquivoJson.Gravar(ArquivoInfo, eu); return true; } // a outra fechou sem soltar: agora é nossa
            Log.Erro("A outra cópia do Power Tuning não fechou a tempo.");
            return false;
        }

        // Aberta pela tarefa antiga do logon (v0.10/0.11) com o app já rodando: não há nada a pedir
        if (!argumentos.Contains(MonitorLeve.ArgumentoAntigo))
        {
            ArquivoJson.Gravar(ArquivoPedido, new PedidoAbrir { Argumentos = argumentos });
            _abrir.Set();
        }
        return false;
    }

    /// <summary>A cópia principal fica escutando os pedidos (numa thread de fundo; os callbacks vêm dela).</summary>
    public static void Escutar(Action<string[]> abrir, Action sair)
    {
        if (_abrir == null || _sair == null) return;
        var thread = new Thread(() =>
        {
            var sinais = new WaitHandle[] { _abrir, _sair };
            while (true)
            {
                if (WaitHandle.WaitAny(sinais) == 1) { sair(); return; }
                var pedido = ArquivoJson.Ler<PedidoAbrir>(ArquivoPedido);
                try { File.Delete(ArquivoPedido); } catch (IOException) { }
                abrir(pedido.Argumentos);
            }
        }) { IsBackground = true, Name = "Instância única" };
        thread.Start();
    }
}
