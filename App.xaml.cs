using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using PowerTuning.Core;
using Wpf.Ui.Appearance;

namespace PowerTuning;

public partial class App : Application
{
    /// <summary>Fabricante/modelo da VM, ou null em PC físico. A tela Configurações mostra isso.</summary>
    public static string? MaquinaVirtualDetectada { get; private set; }

    /// <summary>
    /// True quando o app foi aberto pela tarefa agendada depois de "Reiniciar e medir o boot".
    /// A tela Atendimento usa isso para medir e finalizar sozinha (e volta para false).
    /// </summary>
    public static bool ContinuarAtendimento { get; set; }

    /// <summary>
    /// Roda uma vez, antes de a janela abrir. Aqui ficam as preparações que precisam
    /// acontecer antes de qualquer coisa ser desenhada na tela.
    /// </summary>
    protected override void OnStartup(StartupEventArgs e)
    {
        // Um Power Tuning só: se já houver um aberto (talvez só com a barra), ele mostra a janela e este fecha
        if (!InstanciaUnica.Garantir(e.Args))
        {
            Shutdown();
            return;
        }
        // Quem fecha o app é a própria janela (Closed), e a tarefa antiga do logon fecha sem abrir janela nenhuma
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        Log.MigrarPastaAntiga();
        Ajustes.MigracaoIds.Aplicar(); // backups de ajustes que mudaram de Id no catálogo novo
        Atendimento.Carregar();        // retoma o atendimento que estava aberto, se houver

        // Aberto pela tarefa agendada da volta do reinício: a tarefa é de uso único, então sai já
        if (e.Args.Contains(Atendimento.ArgumentoContinuar))
        {
            ContinuarAtendimento = true;
            _ = Atendimento.RemoverTarefaDeVoltaAsync(); // "_ =" = roda em segundo plano, sem esperar
            Log.Info("App aberto pela tarefa de volta do atendimento");
        }

        // Em máquina virtual, desenhar pelo processador (sem aceleração da placa de vídeo).
        // Precisa ser feito antes da primeira janela existir.
        MaquinaVirtualDetectada = MaquinaVirtual.Detectar();
        if (MaquinaVirtualDetectada != null)
        {
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
            Log.Info($"Máquina virtual detectada: {MaquinaVirtualDetectada}. Aceleração de hardware desligada.");
        }

        AplicarCorDeDestaque();
        base.OnStartup(e);

        // Monitor da barra de tarefas: quem desenha a barra é o monitor leve (outro programa, PowerTuningMonitor.exe).
        // Aqui só se carregam as opções (a tela Monitor lê os sensores enquanto está aberta).
        MonitorBarra.Iniciar();
        InstanciaUnica.Escutar(
            argumentos => Dispatcher.BeginInvoke(() => PedidoDeOutraCopia(argumentos)),
            () => Dispatcher.BeginInvoke(Shutdown));

        // Aberto pela tarefa do logon da v0.10/0.11 (que abria o Power Tuning inteiro sem janela):
        // troca a tarefa pela do monitor leve, abre o monitor e fecha
        if (e.Args.Contains(MonitorLeve.ArgumentoAntigo))
        {
            Log.Info("App aberto pela tarefa antiga do monitor: migrando para o monitor leve.");
            // Fecha no fim, a não ser que o usuário tenha aberto o Power Tuning pelo atalho nesse meio-tempo
            Task.Run(MonitorLeve.ConferirAsync).ContinueWith(_ => Dispatcher.BeginInvoke(() =>
            {
                if (MainWindow == null) Shutdown();
            }));
            return;
        }
        // Monitor leve de acordo com as opções (versão nova, tarefa do logon), sem travar a abertura
        _ = Task.Run(MonitorLeve.ConferirAsync);
        AbrirJanela();
    }

    /// <summary>Mostra a janela principal: cria uma nova se ela foi fechada, ou traz a aberta para a frente.</summary>
    public void AbrirJanela()
    {
        if (MainWindow is PowerTuning.MainWindow aberta && aberta.IsLoaded)
        {
            if (aberta.WindowState == WindowState.Minimized) aberta.WindowState = WindowState.Normal;
            aberta.Activate();
            aberta.Topmost = true;   // truque para vir para a frente mesmo quando outro app está em foco
            aberta.Topmost = false;
            return;
        }
        var janela = new PowerTuning.MainWindow();
        MainWindow = janela;
        // Fechar a janela fecha o Power Tuning de vez (desde a v0.12 a barra é do monitor leve, que continua)
        janela.Closed += (_, _) => Shutdown();
        janela.Show();
        janela.Activate();
    }

    /// <summary>Outra cópia do app foi aberta (atalho, ou a tarefa da volta do atendimento): mostra a janela.</summary>
    private void PedidoDeOutraCopia(string[] argumentos)
    {
        if (argumentos.Contains(Atendimento.ArgumentoContinuar))
        {
            ContinuarAtendimento = true;
            _ = Atendimento.RemoverTarefaDeVoltaAsync();
            Log.Info("Pedido de outra cópia: continuar o atendimento");
            if (MainWindow is PowerTuning.MainWindow aberta && aberta.IsLoaded) PowerTuning.MainWindow.IrPara(typeof(Views.AtendimentoView));
        }
        AbrirJanela();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        MonitorBarra.Parar();
        base.OnExit(e);
    }

    /// <summary>
    /// Troca a cor de destaque do WPF-UI (que por padrão copia a do Windows) pelo nosso azul.
    /// Os 4 tons: cor base, tom de interruptores e do menu, tom dos botões, tom ao clicar e de links.
    /// </summary>
    private void AplicarCorDeDestaque()
    {
        var azul = (Color)Resources["DestaqueCor"];
        var azulClaro = (Color)Resources["DestaqueClaroCor"];
        ApplicationAccentColorManager.Apply(azul, azul, azul, azulClaro);
    }

    /// <summary>
    /// "Rede de segurança": qualquer erro não tratado na interface cai aqui,
    /// vai para o log e mostra uma mensagem, em vez de fechar o app sem explicação.
    /// </summary>
    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Erro($"Erro não tratado: {e.Exception}");
        MessageBox.Show(
            $"Ocorreu um erro inesperado:\n\n{e.Exception.Message}\n\nDetalhes em:\n{Log.Pasta}\\log.txt",
            "Power Tuning", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
