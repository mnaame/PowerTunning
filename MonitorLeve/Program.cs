using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using PowerTuning.Core;
using static PowerTuning.Core.Nativo;

namespace PowerTuning.MonitorLeve;

/// <summary>
/// PowerTuningMonitor.exe: só a barra do monitor, sem a janela do Power Tuning.
/// Abre no logon (tarefa agendada "PowerTuning-Monitor"), lê as opções do monitor.json e fica rodando
/// até o usuário desligar. Não tem WPF: as janelas são nativas do Windows (as mesmas que o MonitorBarra
/// já criava), e este arquivo só faz o "laço de mensagens", que antes o WPF fazia por nós.
/// </summary>
internal static class Program
{
    [STAThread]
    private static int Main()
    {
        // Um monitor só: se já houver um aberto (logon + Power Tuning abrindo ao mesmo tempo), este fecha
        using var trava = new Mutex(true, SinaisMonitor.Instancia, out var primeiro);
        if (!primeiro) return 0;
        using var recarregar = new EventWaitHandle(false, EventResetMode.AutoReset, SinaisMonitor.Recarregar);
        using var sair = new EventWaitHandle(false, EventResetMode.AutoReset, SinaisMonitor.Sair);

        // "await" e respostas de outras threads voltam para esta thread (a das janelas), como no WPF
        var contexto = new ContextoMensagens();
        SynchronizationContext.SetSynchronizationContext(contexto);

        MonitorBarra.AbrirPowerTuning = AbrirPowerTuning;
        MonitorBarra.SairDoApp = () => PostQuitMessage(0);
        MonitorBarra.Iniciar();
        if (!MonitorBarra.Config.Ligado)
        {
            Log.Info("Monitor leve: a barra está desligada nas opções; fechando.");
            return 0;
        }
        // Modo de eficiência do Windows (EcoQoS): o monitor roda nos núcleos econômicos e em baixa frequência
        ModoEficiencia(true);
        Log.Info($"Monitor leve {typeof(Program).Assembly.GetName().Version} aberto.");

        // Escuta as campainhas do Power Tuning numa thread à parte e repassa para a thread das janelas
        var escuta = new Thread(() =>
        {
            var sinais = new WaitHandle[] { recarregar, sair };
            while (true)
            {
                if (WaitHandle.WaitAny(sinais) == 1)
                {
                    contexto.Post(_ => PostQuitMessage(0), null);
                    return;
                }
                contexto.Post(_ => MonitorBarra.Recarregar(), null);
            }
        }) { IsBackground = true, Name = "Sinais do Power Tuning" };
        escuta.Start();

        // O laço de mensagens: pega cada mensagem do Windows (clique, redesenho, "leitura pronta") e entrega
        // para a janela certa. Termina com PostQuitMessage (menu "Fechar", "Desligar" ou pedido do Power Tuning).
        while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
        {
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }

        MonitorBarra.Parar();
        Log.Info("Monitor leve fechado.");
        return 0;
    }

    /// <summary>
    /// "Abrir o Power Tuning" no menu da barra. Abre a cópia em Arquivos de Programas, que só administrador
    /// pode trocar: o monitor roda como administrador, e abrir um .exe de uma pasta em que qualquer programa
    /// grava daria administrador a quem trocasse o arquivo.
    /// </summary>
    private static void AbrirPowerTuning()
    {
        var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PowerTuning", "PowerTuning.exe");
        if (!File.Exists(exe))
        {
            MessageBox(IntPtr.Zero, "Abra o Power Tuning pelo atalho de sempre.", "Power Tuning", 0x40 | 0x40000);
            return;
        }
        try { Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) }); }
        catch (Exception ex) { Log.Erro($"Monitor leve: não abriu o Power Tuning: {ex.Message}"); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr Janela;
        public int Mensagem;
        public IntPtr WParam, LParam;
        public uint Tempo;
        public int X, Y;
        public uint Privado;
    }

    [DllImport("user32.dll")]
    private static extern int GetMessage(out MSG msg, IntPtr janela, uint de, uint ate);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref MSG msg);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage(ref MSG msg);

    [DllImport("user32.dll")]
    private static extern void PostQuitMessage(int codigo);
}

/// <summary>
/// "Contexto de sincronização": diz ao .NET para onde voltar depois de um await. No WPF isso já existe
/// (o Dispatcher). Aqui, cada pedido entra numa fila e uma janela invisível só de mensagens é avisada;
/// o laço de mensagens chama a janela, que executa a fila na thread certa.
/// Sem isto, o código depois de um await (instalar o PawnIO, ligar as baterias) mexeria nas janelas da
/// barra a partir de outra thread.
/// </summary>
internal sealed class ContextoMensagens : SynchronizationContext
{
    private const int WmExecutar = WM_APP + 50;
    private const string Classe = "PowerTuningMonitorContexto";

    private readonly ConcurrentQueue<(SendOrPostCallback Acao, object? Estado)> _fila = new();
    private readonly WndProc _proc; // guardado num campo: o coletor de lixo não pode apagar
    private readonly IntPtr _janela;
    private readonly int _thread = Environment.CurrentManagedThreadId;

    public ContextoMensagens()
    {
        _proc = Tratar;
        var instancia = GetModuleHandle(null);
        var classe = new WNDCLASSEX
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEX>(), lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_proc),
            hInstance = instancia, lpszClassName = Classe,
        };
        RegisterClassEx(ref classe);
        // HWND_MESSAGE (-3): janela "só de mensagens", que nunca aparece
        _janela = CreateWindowEx(0, Classe, "", 0, 0, 0, 0, 0, new IntPtr(-3), IntPtr.Zero, instancia, IntPtr.Zero);
    }

    public override void Post(SendOrPostCallback acao, object? estado)
    {
        _fila.Enqueue((acao, estado));
        PostMessage(_janela, WmExecutar, IntPtr.Zero, IntPtr.Zero);
    }

    public override void Send(SendOrPostCallback acao, object? estado)
    {
        if (Environment.CurrentManagedThreadId == _thread) { acao(estado); return; }
        using var feito = new ManualResetEventSlim();
        Exception? erro = null;
        Post(_ =>
        {
            try { acao(estado); }
            catch (Exception ex) { erro = ex; }
            finally { feito.Set(); }
        }, null);
        feito.Wait();
        if (erro != null) throw new InvalidOperationException("Erro na thread do monitor.", erro);
    }

    public override SynchronizationContext CreateCopy() => this;

    private IntPtr Tratar(IntPtr janela, int msg, IntPtr wp, IntPtr lp)
    {
        if (msg != WmExecutar) return DefWindowProc(janela, msg, wp, lp);
        while (_fila.TryDequeue(out var item))
        {
            try { item.Acao(item.Estado); }
            catch (Exception ex) { Log.Erro($"Monitor leve: {ex}"); }
        }
        return IntPtr.Zero;
    }
}
