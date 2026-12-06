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

/// <summary>Uma opção de aviso de bateria fraca ("Padrão (15%)", "Sem aviso", "20%"...).</summary>
public sealed record OpcaoAviso(string Rotulo, int Valor);

/// <summary>
/// Um aparelho na tela. As propriedades "Visivel", "Limite" e "NomePersonalizado" gravam direto nas opções
/// (binding de mão dupla: o controle muda a propriedade, e a propriedade muda o controle).
/// </summary>
public sealed class ItemBateria : Observavel
{
    public static readonly OpcaoAviso[] OpcoesAviso =
        [new($"Padrão ({Baterias.LimitePadrao}%)", -1), new("Sem aviso", 0), new("5%", 5), new("10%", 10), new("20%", 20),
         new("25%", 25), new("30%", 30), new("35%", 35), new("40%", 40)];

    private string _nome = "", _detalhe = "", _texto = "", _estimativa = "";
    private Brush? _cor;

    public required string Chave { get; init; }
    public required string Icone { get; init; }
    public OpcaoAviso[] Opcoes => OpcoesAviso;
    public string Nome { get => _nome; set => Definir(ref _nome, value); }
    public string Detalhe { get => _detalhe; set => Definir(ref _detalhe, value); }
    public string Texto { get => _texto; set => Definir(ref _texto, value); }
    public string Estimativa { get => _estimativa; set => Definir(ref _estimativa, value); }
    public Brush? Cor { get => _cor; set => Definir(ref _cor, value); }

    public bool Visivel
    {
        get => !MonitorBarra.Config.AparelhosOcultos.Contains(Chave);
        set { if (value != Visivel) MonitorBarra.AlternarOculto(Chave); Avisar(nameof(Visivel)); }
    }

    public int Limite
    {
        get => MonitorBarra.Config.LimiteAviso.TryGetValue(Chave, out var l) ? l : -1;
        set
        {
            if (value < 0) MonitorBarra.Config.LimiteAviso.Remove(Chave);
            else MonitorBarra.Config.LimiteAviso[Chave] = value;
            MonitorBarra.Config.Salvar();
            Avisar(nameof(Limite));
        }
    }

    public string NomePersonalizado
    {
        get => MonitorBarra.Config.NomesAparelhos.TryGetValue(Chave, out var n) ? n : "";
        set
        {
            var limpo = value.Trim();
            if (limpo.Length == 0) MonitorBarra.Config.NomesAparelhos.Remove(Chave);
            else MonitorBarra.Config.NomesAparelhos[Chave] = limpo.Length > 64 ? limpo[..64] : limpo;
            MonitorBarra.Aplicar(); // o nome aparece na dica da bandeja e no menu
            Avisar(nameof(NomePersonalizado));
        }
    }
}

/// <summary>
/// Tela Monitor. Enquanto ela está aberta, o monitor lê os sensores mesmo com a barra desligada
/// (MonitorBarra.Visualizar). As opções são as mesmas do menu da barra e gravam na hora.
/// </summary>
public partial class MonitorView : UserControl
{
    private readonly ObservableCollection<LeituraItem> _leituras = [];
    private readonly ObservableCollection<ItemBateria> _baterias = [];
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
        ListaBaterias.ItemsSource = _baterias;
    }

    private void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        MonitorBarra.Leu -= AtualizarLeituras;
        MonitorBarra.Leu += AtualizarLeituras;
        MonitorBarra.Recarregar(); // as opções podem ter mudado pelo menu da barra (monitor leve)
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
        ChaveBaterias.IsChecked = c.Baterias;
        PainelBaterias.Visibility = c.Baterias ? Visibility.Visible : Visibility.Collapsed;
        ComboIntervaloBaterias.SelectedIndex = c.IntervaloBateriasSeg switch { <= 30 => 0, <= 60 => 1, <= 120 => 2, _ => 3 };
        CaixaHistorico.IsChecked = c.HistoricoBaterias;
        TxtSituacao.Text = c.Ligado
            ? "Ligado. Pode fechar o Power Tuning: a barra continua, e volta sozinha toda vez que o Windows inicia."
            : "Desligado. As leituras abaixo aparecem só enquanto esta tela está aberta.";
        MostrarMonitorLeve();
        _carregando = false;
    }

    private DateTime _monitorLeveMostradoEm;

    /// <summary>Se o monitor leve está aberto e quanta memória usa (no máximo a cada 5 s: lista os processos).</summary>
    private void MostrarMonitorLeve(bool forcar = true)
    {
        if (!forcar && DateTime.Now - _monitorLeveMostradoEm < TimeSpan.FromSeconds(5)) return;
        _monitorLeveMostradoEm = DateTime.Now;
        TxtMonitorLeve.Text = MonitorLeve.Situacao();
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
        AtualizarBaterias();
        MostrarMonitorLeve(forcar: false);
    }

    /// <summary>Atualiza a lista de aparelhos sem recriar os cartões (para não tirar o foco de quem está digitando um nome).</summary>
    private void AtualizarBaterias()
    {
        var c = MonitorBarra.Config;
        var aparelhos = c.Baterias ? Baterias.Aparelhos : [];
        TxtBaterias.Text = !c.Baterias
            ? $"Usa o BatteryHub {MotorBatteryHub.Versao} (código aberto, mais de 100 marcas), baixado do GitHub oficial na primeira vez."
            : Baterias.UltimaLeitura is not { } quando ? "Procurando aparelhos..."
            : aparelhos.Count == 0 ? $"Nenhum aparelho com bateria encontrado (última procura às {quando:HH:mm:ss})."
            : $"{aparelhos.Count} aparelho(s). Última leitura às {quando:HH:mm:ss}. Aviso de bateria fraca: balão do Windows.";

        foreach (var velho in _baterias.Where(i => aparelhos.All(a => a.Chave != i.Chave)).ToList()) _baterias.Remove(velho);
        foreach (var a in aparelhos)
        {
            var item = _baterias.FirstOrDefault(i => i.Chave == a.Chave);
            if (item == null) _baterias.Add(item = new ItemBateria { Chave = a.Chave, Icone = a.Icone.ToString() });
            item.Nome = a.Nome;
            item.Texto = a.Texto;
            item.Detalhe = $"{a.Tipo} · {a.Leitura.Via} · {a.Situacao}";
            item.Cor = (Brush)FindResource(a.Fraca ? "PerigoBrush" : a.Leitura.Carregando ? "DestaqueClaroBrush" : a.Apagado ? "TextoSecBrush" : "TextoBrush");
            var resta = HistoricoBaterias.TempoRestante(a.Chave);
            item.Estimativa = resta is { } t ? $"Dura mais uns {(t.TotalHours >= 1 ? $"{t.TotalHours:F0} h" : $"{t.TotalMinutes:F0} min")} (estimativa pela descarga recente)" : "";
        }
        AtualizarHistorico(forcar: false);
    }

    // ---------- histórico ----------

    private DateTime _historicoDesenhadoEm;

    /// <summary>Liga o seletor de aparelhos do histórico à lista de aparelhos e redesenha (no máximo 1 vez por minuto sozinho).</summary>
    private void AtualizarHistorico(bool forcar)
    {
        if (ComboAparelhoHistorico.ItemsSource == null) ComboAparelhoHistorico.ItemsSource = _baterias;
        if (ComboAparelhoHistorico.SelectedItem == null && _baterias.Count > 0) ComboAparelhoHistorico.SelectedIndex = 0;
        CartaoHistorico.Visibility = _baterias.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (!forcar && DateTime.Now - _historicoDesenhadoEm < TimeSpan.FromMinutes(1)) return;
        _historicoDesenhadoEm = DateTime.Now;

        if (ComboAparelhoHistorico.SelectedItem is not ItemBateria item) return;
        var periodo = Radio30d.IsChecked == true ? TimeSpan.FromDays(30) : Radio7d.IsChecked == true ? TimeSpan.FromDays(7) : TimeSpan.FromHours(24);
        var pontos = HistoricoBaterias.Pontos(item.Chave, periodo);
        Grafico.Mostrar(pontos, periodo);
        if (pontos.Count == 0)
        {
            TxtResumoHistorico.Text = MonitorBarra.Config.HistoricoBaterias
                ? "Ainda sem pontos neste período. O histórico começa a ser gravado com o monitor ligado (no máximo uma leitura a cada 30 min)."
                : "O histórico está desligado.";
            return;
        }
        var ultimo = pontos[^1];
        TxtResumoHistorico.Text = $"Última: {ultimo.Porcentagem}% às {ultimo.Quando:dd/MM HH:mm} · menor {pontos.Min(p => p.Porcentagem)}% · " +
                                  $"maior {pontos.Max(p => p.Porcentagem)}% · variação {ultimo.Porcentagem - pontos[0].Porcentagem:+0;-0;0} pontos · " +
                                  $"{pontos.Count} leitura(s). Azul = carregando.";
    }

    private void Historico_Mudou(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) AtualizarHistorico(forcar: true);
    }

    private void ApagarHistorico_Click(object sender, RoutedEventArgs e)
    {
        if (ComboAparelhoHistorico.SelectedItem is not ItemBateria item) return;
        if (MessageBox.Show($"Apagar todo o histórico de bateria de \"{item.Nome}\"?", "Power Tuning",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        HistoricoBaterias.Limpar(item.Chave);
        AtualizarHistorico(forcar: true);
    }

    private async void ChaveBaterias_Mudou(object sender, RoutedEventArgs e)
    {
        if (_carregando) return;
        ChaveBaterias.IsEnabled = false;
        try
        {
            if (ChaveBaterias.IsChecked == true) await MonitorBarra.LigarBateriasAsync();
            else
            {
                MonitorBarra.Config.Baterias = false;
                MonitorBarra.Aplicar();
            }
        }
        finally
        {
            ChaveBaterias.IsEnabled = true;
            MostrarOpcoes();
            AtualizarBaterias();
        }
    }

    private void BtnAtualizarBaterias_Click(object sender, RoutedEventArgs e)
    {
        Baterias.LerAgora();
        TxtBaterias.Text = "Lendo as baterias...";
    }

    private void ComboIntervaloBaterias_Mudou(object sender, SelectionChangedEventArgs e)
    {
        if (_carregando || ComboIntervaloBaterias.SelectedItem is not ComboBoxItem { Tag: string seg }) return;
        MonitorBarra.Config.IntervaloBateriasSeg = int.Parse(seg);
        MonitorBarra.Config.Salvar();
        Baterias.LerAgora(); // o novo intervalo vale a partir desta leitura
    }

    private void CaixaHistorico_Click(object sender, RoutedEventArgs e)
    {
        MonitorBarra.Config.HistoricoBaterias = CaixaHistorico.IsChecked == true;
        MonitorBarra.Config.Salvar();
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

    /// <summary>
    /// Ligar = grava a opção e liga o monitor leve (arquivos em Arquivos de Programas, tarefa do logon, abre agora).
    /// Desligar = fecha o monitor e apaga a tarefa e os arquivos. Quem faz tudo é o Core (MonitorLeve).
    /// </summary>
    private async void ChaveLigado_Mudou(object sender, RoutedEventArgs e)
    {
        if (_carregando) return;
        var ligar = ChaveLigado.IsChecked == true;
        ChaveLigado.IsEnabled = false;
        TxtMonitorLeve.Text = ligar ? "Abrindo o monitor leve..." : "Fechando o monitor leve...";
        try
        {
            MonitorBarra.Config.Ligado = ligar;
            MonitorBarra.Aplicar(); // grava antes: o monitor leve lê "Ligado" quando abre
            if (!ligar) await MonitorLeve.DesligarAsync();
            else if (await MonitorLeve.LigarAsync() is { } erro)
            {
                MonitorBarra.Config.Ligado = false;
                MonitorBarra.Aplicar();
                MessageBox.Show($"Não foi possível ligar o monitor na barra de tarefas:\n\n{erro}", "Power Tuning",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            Log.Info($"Monitor: barra {(MonitorBarra.Config.Ligado ? "ligada" : "desligada")} pela tela Monitor.");
        }
        finally
        {
            ChaveLigado.IsEnabled = true;
            MostrarOpcoes();
        }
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

    private async void BtnPawnIO_Click(object sender, RoutedEventArgs e)
    {
        BtnPawnIO.IsEnabled = false;
        try
        {
            await MonitorBarra.LigarTemperaturaCpuAsync(perguntar: false);
            MonitorLeve.AvisarMudanca(); // o monitor leve liga o sensor da CPU recém-instalado
        }
        finally
        {
            BtnPawnIO.IsEnabled = true;
            AtualizarLeituras();
        }
    }
}
