using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PowerTunning.Core;

namespace PowerTunning.Views;

public partial class InicioView : UserControl
{
    // DispatcherTimer roda o código na thread da interface, então pode mexer na tela direto
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private bool _infoFixaCarregada;

    public InicioView()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => AtualizarDinamico();
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        AtualizarDinamico();
        _timer.Start();

        if (_infoFixaCarregada) return;
        _infoFixaCarregada = true;

        try
        {
            TxtWindows.Text = SistemaInfo.VersaoWindows();
            TxtBuild.Text = SistemaInfo.BuildWindows();
            TxtComputador.Text = Environment.MachineName;
            TxtCpu.Text = SistemaInfo.NomeProcessador();
            ListaDiscos.ItemsSource = SistemaInfo.Discos();

            // WMI e rede podem demorar: rodamos fora da thread da interface (Task.Run)
            // para a janela não "congelar". O await volta para a interface ao terminar.
            TxtGpu.Text = await Task.Run(() => SistemaInfo.PlacasDeVideo());
            TxtPlacaMae.Text = await Task.Run(() => SistemaInfo.PlacaMae());
            TxtBios.Text = await Task.Run(() => SistemaInfo.Bios());
            TxtIp.Text = await Task.Run(() => Rede.IpPrincipal());
        }
        catch (Exception ex)
        {
            Log.Erro($"Início: {ex}");
        }
    }

    private void Tela_Unloaded(object sender, RoutedEventArgs e) => _timer.Stop();

    private void AtualizarDinamico()
    {
        var cpu = SistemaInfo.UsoCpu();
        TxtCpuUso.Text = $"{Environment.ProcessorCount} threads · uso atual {cpu:0}%";
        BarraCpu.Value = cpu;

        var (total, emUso, percentual) = SistemaInfo.Memoria();
        TxtRam.Text = Formato.Bytes(total);
        TxtRamUso.Text = $"{Formato.Bytes(emUso)} em uso ({percentual}%)";
        BarraRam.Value = percentual;

        TxtLigado.Text = $"Usuário {Environment.UserName} · ligado há {SistemaInfo.TempoLigado()}";
    }
}
