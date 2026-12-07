using System.Windows;
using System.Windows.Controls;
using PowerTuning.Core;

namespace PowerTuning.Views;

/// <summary>
/// Tela Jogos: aba "Placa de vídeo por jogo" (a mesma escolha da tela Gráficos do Windows, para
/// vários jogos de uma vez) e aba "Sobreposições" (overlays instalados e onde desligar cada um).
/// A lógica fica em Core/GpuPorJogo e Core/Sobreposicoes; aqui só chamamos e mostramos.
/// </summary>
public partial class JogosView : UserControl
{
    private List<JogoGpu> _jogos = [];
    private bool _carregado;
    private bool _sobreposicoesCarregadas;

    public JogosView()
    {
        InitializeComponent();
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (_carregado) return;   // a tela fica em cache: só procura na primeira vez
        _carregado = true;
        await MostrarPlacasAsync();
        await ProcurarAsync();
    }

    private async void Aba_Checked(object sender, RoutedEventArgs e)
    {
        if (PainelGpu == null) return;   // o Checked do XAML dispara antes da tela existir
        var sobreposicoes = AbaSobreposicoes.IsChecked == true;
        PainelGpu.Visibility = sobreposicoes ? Visibility.Collapsed : Visibility.Visible;
        PainelSobreposicoes.Visibility = sobreposicoes ? Visibility.Visible : Visibility.Collapsed;

        if (sobreposicoes && !_sobreposicoesCarregadas)
        {
            _sobreposicoesCarregadas = true;
            try { ListaSobreposicoes.ItemsSource = await Task.Run(Sobreposicoes.Detectar); }
            catch (Exception ex) { Log.Erro($"Sobreposições: {ex}"); }
        }
    }

    // ---------- Placas de vídeo ----------

    private async Task MostrarPlacasAsync()
    {
        List<string> placas;
        try { placas = await Task.Run(GpuPorJogo.PlacasDeVideo); }
        catch (Exception ex)
        {
            Log.Erro($"Placas de vídeo: {ex.Message}");
            placas = [];
        }

        if (placas.Count >= 2)
        {
            TxtPlacasTitulo.Text = $"{placas.Count} placas de vídeo: {string.Join(" + ", placas)}";
            TxtPlacas.Text = "Em \"Alto desempenho\" o jogo abre na placa mais forte. Vale na próxima vez que o jogo abrir. " +
                             "Em notebook, a placa dedicada só rende tudo na tomada.";
            return;
        }

        // Com uma placa só (ou nenhuma lida), a escolha é gravada, mas não muda nada
        IconePlacas.Symbol = Wpf.Ui.Controls.SymbolRegular.Warning20;
        IconePlacas.Foreground = (System.Windows.Media.Brush)FindResource("AvisoBrush");
        TxtPlacasTitulo.Text = placas.Count == 1 ? $"Este PC tem uma placa de vídeo só: {placas[0]}" : "Não deu para ler as placas de vídeo";
        TxtPlacas.Text = "A escolha por jogo só faz diferença com duas placas, como o notebook com vídeo integrado (Intel/AMD) e " +
                         "placa dedicada (NVIDIA/AMD). Com uma placa só, todo jogo já usa ela.";
    }

    // ---------- Lista de jogos ----------

    private void Procurar_Click(object sender, RoutedEventArgs e) => _ = ProcurarAsync();

    private async Task ProcurarAsync()
    {
        PainelAcoes.IsEnabled = false;
        TxtStatus.Text = "Procurando jogos da Steam, Epic e GOG...";
        try
        {
            _jogos = await Task.Run(GpuPorJogo.Listar);
            Grade.ItemsSource = _jogos;
            TxtStatus.Text = _jogos.Count == 0
                ? "Nenhum jogo da Steam, Epic ou GOG achado. Use \"Adicionar jogo\" para escolher o .exe."
                : $"{_jogos.Count} jogo(s). Marque e escolha a placa.";
        }
        catch (Exception ex)
        {
            TxtStatus.Text = "Erro ao procurar os jogos (detalhes no log).";
            Log.Erro($"Procurar jogos: {ex}");
        }
        finally
        {
            PainelAcoes.IsEnabled = true;
        }
    }

    private void Adicionar_Click(object sender, RoutedEventArgs e)
    {
        var escolha = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Escolha o executável do jogo",
            Filter = "Programas (*.exe)|*.exe",
        };
        if (escolha.ShowDialog() != true) return;

        var existente = _jogos.FirstOrDefault(j => j.Executaveis.Contains(escolha.FileName, StringComparer.OrdinalIgnoreCase));
        if (existente != null)
        {
            existente.Marcado = true;
            Grade.ScrollIntoView(existente);
            TxtStatus.Text = $"\"{existente.Nome}\" já está na lista; ficou marcado.";
            return;
        }

        var jogo = GpuPorJogo.CriarAvulso(escolha.FileName, "Adicionado");
        jogo.Preferencia = GpuPorJogo.Ler(escolha.FileName);
        jogo.Marcado = true;
        _jogos = [jogo, .. _jogos];
        Grade.ItemsSource = _jogos;
        Grade.ScrollIntoView(jogo);
        TxtStatus.Text = $"\"{jogo.Nome}\" adicionado e marcado. Agora escolha a placa.";
    }

    private void Definir_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag } || !Enum.TryParse<PreferenciaGpu>(tag, out var preferencia)) return;

        var marcados = _jogos.Where(j => j.Marcado).ToList();
        if (marcados.Count == 0)
        {
            TxtStatus.Text = "Marque pelo menos um jogo na lista.";
            return;
        }

        var falhas = 0;
        foreach (var jogo in marcados)
        {
            try { GpuPorJogo.Definir(jogo, preferencia); }
            catch (Exception ex)
            {
                falhas++;
                Log.Erro($"Placa de vídeo de {jogo.Nome}: {ex.Message}");
            }
        }

        var texto = preferencia switch
        {
            PreferenciaGpu.AltoDesempenho => "placa de vídeo de alto desempenho",
            PreferenciaGpu.Economia => "placa de vídeo de economia de energia",
            _ => "placa de vídeo escolhida pelo Windows",
        };
        var nomes = string.Join(", ", marcados.Take(5).Select(j => j.Nome)) + (marcados.Count > 5 ? $" e mais {marcados.Count - 5}" : "");
        Atendimento.Registrar($"Jogos: {texto} para {marcados.Count} jogo(s) ({nomes})");

        foreach (var jogo in marcados) jogo.Marcado = false;
        TxtStatus.Text = falhas == 0
            ? $"Pronto: {marcados.Count} jogo(s). Vale na próxima vez que cada jogo abrir."
            : $"{marcados.Count - falhas} de {marcados.Count} gravados; {falhas} deram erro (detalhes no log).";
    }

    private void GraficosWindows_Click(object sender, RoutedEventArgs e) => Sistema.Abrir("ms-settings:display-advancedgraphics");

    // ---------- Sobreposições ----------

    private void LinkSobreposicao_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is Sobreposicao { Link: { } link }) Sistema.Abrir(link);
    }
}
