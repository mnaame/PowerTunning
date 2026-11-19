using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PowerTuning.Core;

namespace PowerTuning.Views;

/// <summary>Um cartão de leitura ("Temperatura da CPU: 54 °C").</summary>
public sealed class LeituraItem : Observavel
{
    private string _valor = "--", _detalhe = "";
    private Brush? _cor;

    public required Medida Medida { get; init; }
    public string Nome => Sensores.Nomes[(int)Medida];
    public string Valor { get => _valor; set => Definir(ref _valor, value); }
    public string Detalhe { get => _detalhe; set => Definir(ref _detalhe, value); }
    public Brush? Cor { get => _cor; set => Definir(ref _cor, value); }
}

/// <summary>
/// Tela Monitor. Enquanto ela está aberta, o monitor lê os sensores mesmo com a barra desligada
/// (MonitorBarra.Visualizar). As opções são as mesmas do menu da barra e gravam na hora.
/// </summary>
public partial class MonitorView : UserControl
{
    private readonly ObservableCollection<LeituraItem> _leituras = [];
    private readonly List<CheckBox> _caixas = [];
    private bool _carregando;

    public MonitorView()
    {
        InitializeComponent();
        foreach (var m in Enum.GetValues<Medida>())
        {
            _leituras.Add(new LeituraItem { Medida = m });
            var caixa = new CheckBox { Content = Sensores.Nomes[(int)m], Tag = m, Margin = new Thickness(0, 0, 0, 4) };
            caixa.Click += Medida_Click;
            _caixas.Add(caixa);
            PainelMedidas.Children.Add(caixa);
        }
        ListaLeituras.ItemsSource = _leituras;
    }

    private void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        MonitorBarra.Leu -= AtualizarLeituras;
        MonitorBarra.Leu += AtualizarLeituras;
        MonitorBarra.Visualizar(true);
        MostrarOpcoes();
        AtualizarLeituras();
    }

    private void Tela_Unloaded(object sender, RoutedEventArgs e)
    {
        MonitorBarra.Leu -= AtualizarLeituras;
        MonitorBarra.Visualizar(false);
    }

    /// <summary>Coloca as opções gravadas nos controles (sem disparar os eventos de "mudou").</summary>
    private void MostrarOpcoes()
    {
        _carregando = true;
        var c = MonitorBarra.Config;
        ChaveLigado.IsChecked = c.Ligado;
        foreach (var caixa in _caixas) caixa.IsChecked = (c.Mascara & (1u << (int)(Medida)caixa.Tag)) != 0;
        RadioBarra.IsChecked = c.Modo == ModoMonitor.Barra;
        RadioBandeja.IsChecked = c.Modo == ModoMonitor.Bandeja;
        ComboOnde.SelectedIndex = (int)c.MostrarEm;
        ComboIntervalo.SelectedIndex = c.IntervaloMs switch { 1000 => 0, 5000 => 2, _ => 1 };
        ChaveInicio.IsChecked = InicioAutomatico.Ligado;
        TxtSituacao.Text = c.Ligado
            ? "Ligado. Fechar a janela deixa o Power Tuning rodando só com a barra (para sair de vez: botão direito na barra > Sair)."
            : "Desligado. As leituras abaixo aparecem só enquanto esta tela está aberta.";
        _carregando = false;
    }

    private void AtualizarLeituras()
    {
        var s = MonitorBarra.Leituras;
        foreach (var item in _leituras)
        {
            var m = item.Medida;
            if (s == null || !s.Ligada(m) || !s.Ok(m))
            {
                item.Valor = "--";
                item.Detalhe = s != null && !s.Ligada(m) ? "Desligado nas opções" : Sensores.EhTemperatura(m) ? "Sem sensor" : "Lendo...";
                item.Cor = (Brush)FindResource("TextoSecBrush");
                continue;
            }
            var v = s.Valor(m);
            item.Valor = Sensores.EhTemperatura(m) ? $"{v:F0} °C" : $"{v:F0}%";
            item.Detalhe = m switch
            {
                Medida.Ram => $"{s.RamUsadaGB:F1} de {s.RamTotalGB:F1} GB",
                Medida.Vram => $"{s.VramUsadaGB:F1} de {s.VramTotalGB:F1} GB",
                Medida.GpuUso or Medida.GpuTemp => s.NomeGpu,
                Medida.CpuTemp => PawnIO.Estado == EstadoPawnIO.Ok ? "Sensor do processador (PawnIO)" : "Zona térmica do ACPI",
                Medida.SsdTemp => "Disco do Windows",
                _ => "Todos os núcleos",
            };
            double quente = m == Medida.SsdTemp ? 65 : 80, critica = m == Medida.SsdTemp ? 75 : 90;
            item.Cor = (Brush)FindResource(!Sensores.EhTemperatura(m) ? "TextoBrush"
                : v >= critica ? "PerigoBrush" : v >= quente ? "AvisoBrush" : "TextoBrush");
        }
        MostrarPawnIO();
    }

    private void MostrarPawnIO()
    {
        (TxtPawnIO.Text, BtnPawnIO.Visibility) = PawnIO.Estado switch
        {
            EstadoPawnIO.Ok => ("Ligado: a temperatura vem do próprio processador.", Visibility.Collapsed),
            EstadoPawnIO.NaoSuportado => ("Este processador não é Intel nem AMD: sem sensor.", Visibility.Collapsed),
            EstadoPawnIO.Falhou or EstadoPawnIO.SemModulo => ("O driver está instalado, mas não aceitou o módulo deste processador.", Visibility.Collapsed),
            _ => ("O Windows não deixa os programas lerem o sensor da CPU sozinhos. O PawnIO é um driver pequeno, assinado e de " +
                  "código aberto (o mesmo do LibreHardwareMonitor) que faz essa leitura.", Visibility.Visible),
        };
    }

    // ---------- opções ----------

    private void ChaveLigado_Mudou(object sender, RoutedEventArgs e)
    {
        if (_carregando) return;
        MonitorBarra.Config.Ligado = ChaveLigado.IsChecked == true;
        MonitorBarra.Aplicar();
        Log.Info($"Monitor: barra {(MonitorBarra.Config.Ligado ? "ligada" : "desligada")} pela tela Monitor.");
        MostrarOpcoes();
    }

    private void Medida_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox { Tag: Medida m }) return;
        MonitorBarra.AlternarMedida(m);
        MostrarOpcoes(); // a última medida não desliga: a caixa volta a ficar marcada
        AtualizarLeituras();
    }

    private void Modo_Mudou(object sender, RoutedEventArgs e)
    {
        if (_carregando) return;
        MonitorBarra.Config.Modo = RadioBandeja.IsChecked == true ? ModoMonitor.Bandeja : ModoMonitor.Barra;
        MonitorBarra.Aplicar();
    }

    private void ComboOnde_Mudou(object sender, SelectionChangedEventArgs e)
    {
        if (_carregando || ComboOnde.SelectedIndex < 0) return;
        MonitorBarra.Config.MostrarEm = (MostrarEm)ComboOnde.SelectedIndex;
        MonitorBarra.Aplicar();
    }

    private void ComboIntervalo_Mudou(object sender, SelectionChangedEventArgs e)
    {
        if (_carregando || ComboIntervalo.SelectedItem is not ComboBoxItem { Tag: string ms }) return;
        MonitorBarra.Config.IntervaloMs = int.Parse(ms);
        MonitorBarra.Aplicar();
    }

    private void Mover_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string passo }) MonitorBarra.Mover(int.Parse(passo));
    }

    private async void ChaveInicio_Mudou(object sender, RoutedEventArgs e)
    {
        if (_carregando) return;
        ChaveInicio.IsEnabled = false;
        try
        {
            if (ChaveInicio.IsChecked == true) await InicioAutomatico.LigarAsync();
            else await InicioAutomatico.DesligarAsync();
        }
        finally
        {
            ChaveInicio.IsEnabled = true;
            MostrarOpcoes();
        }
    }

    private async void BtnPawnIO_Click(object sender, RoutedEventArgs e)
    {
        BtnPawnIO.IsEnabled = false;
        try { await MonitorBarra.LigarTemperaturaCpuAsync(perguntar: false); }
        finally
        {
            BtnPawnIO.IsEnabled = true;
            AtualizarLeituras();
        }
    }
}
