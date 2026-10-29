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
