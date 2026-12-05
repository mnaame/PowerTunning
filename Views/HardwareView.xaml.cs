using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class HardwareView : UserControl
{
    private bool _carregado;
    private List<Diagnostico> _itens = [];
    private List<Diagnostico> _velocidades = [];   // resultados do teste de disco (somem ao "Verificar de novo")

    public HardwareView()
    {
        InitializeComponent();
    }

    private void Mostrar() => ListaItens.ItemsSource = _velocidades.Concat(_itens).ToList();

    private async void TestarDiscos_Click(object sender, RoutedEventArgs e)
    {
        BtnTestarDiscos.IsEnabled = false;
        BtnVerificar.IsEnabled = false;
        _velocidades = [];
        try
        {
            foreach (var unidade in TesteDisco.Unidades())
            {
                TxtStatus.Text = $"Testando a velocidade de {unidade} (grava e lê 1 GB)...";
                var v = await TesteDisco.MedirAsync(unidade, TesteDisco.TamanhoCompleto);
                _velocidades.Add(v == null
                    ? new("Velocidade", $"Disco {unidade.TrimEnd('\\')}: não testado", Situacao.Info, "Pouco espaço livre (o teste precisa de 3 GB livres).")
                    : new("Velocidade", $"Disco {unidade.TrimEnd('\\')}: leitura {v.LeituraMBs:N0} MB/s · gravação {v.GravacaoMBs:N0} MB/s", Situacao.Info,
                        TesteDisco.Explicar(v, unidade.StartsWith(Path.GetPathRoot(Environment.SystemDirectory)!, StringComparison.OrdinalIgnoreCase)
                            ? SistemaInfo.TipoDiscoDoWindows() : "")));
                Mostrar();
            }
            TxtStatus.Text = "Teste de velocidade concluído.";
            Log.Info("Hardware: teste de velocidade dos discos concluído.");
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"Erro no teste: {ex.Message}";
            Log.Erro($"Teste de disco: {ex}");
        }
        finally
        {
            BtnTestarDiscos.IsEnabled = true;
            BtnVerificar.IsEnabled = true;
        }
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (_carregado) return;
        _carregado = true;
        await VerificarAsync();
    }

    private async void Verificar_Click(object sender, RoutedEventArgs e) => await VerificarAsync();

    private async Task VerificarAsync()
    {
        BtnVerificar.IsEnabled = false;
        TxtStatus.Text = "Verificando memória, monitores, discos, placa de vídeo e o Windows...";
        try
        {
            // Os que precisam de atenção aparecem primeiro
            _itens = (await Hardware.VerificarAsync()).OrderByDescending(d => d.Situacao).ToList();
            _velocidades = [];
            Mostrar();
            var revisar = _itens.Count(d => d.Situacao >= Situacao.Atencao);
            TxtStatus.Text = revisar == 0 ? "Tudo certo com o hardware." : $"{revisar} item(ns) para revisar.";
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"Erro na verificação: {ex.Message}";
            Log.Erro($"Hardware: {ex}");
        }
        finally
        {
            BtnVerificar.IsEnabled = true;
        }
    }

    private void Drivers_Click(object sender, RoutedEventArgs e) => MainWindow.IrPara(typeof(DriversView));

    private void Link_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is Diagnostico { Link: { } link } d) Sistema.Abrir(link, d.ArgumentosLink);
    }

    /// <summary>Troca o Hz do monitor e pergunta se a imagem ficou boa; sem resposta em 15 s, volta.</summary>
    private async void Acao_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not Diagnostico { Alvo: { } monitor } diag) return;

        if (MessageBox.Show($"Trocar para {diag.Valor} Hz?\n\nA tela pode piscar por um instante. Se a imagem sumir ou ficar ruim, " +
                            "é só esperar 15 segundos: o Power Tuning volta para o modo de antes sozinho.",
                "Taxa de atualização", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        int anterior;
        try
        {
            anterior = Monitores.DefinirHz(monitor, diag.Valor);
        }
        catch (Exception ex)
        {
            TxtStatus.Text = ex.Message;
            Log.Erro($"Trocar Hz: {ex.Message}");
            return;
        }

        if (PerguntarSeMantem(diag.Valor))
        {
            Atendimento.Registrar($"Trocou a taxa de atualização do monitor de {anterior} Hz para {diag.Valor} Hz");
            TxtStatus.Text = $"Monitor agora a {diag.Valor} Hz.";
        }
        else
        {
            try { Monitores.DefinirHz(monitor, anterior); } catch (Exception ex) { Log.Erro($"Voltar Hz: {ex.Message}"); }
            TxtStatus.Text = $"Voltou para {anterior} Hz. Se o monitor aceita {diag.Valor} Hz, confira o cabo (DisplayPort ou HDMI 2.0+).";
        }
        await VerificarAsync();
    }

    /// <summary>
    /// Janela "Manter esta taxa?" com contagem regressiva. Fechar, "Voltar" ou o tempo acabar = não manter.
    /// É montada no código (sem XAML) porque é pequena e só existe aqui.
    /// </summary>
    private bool PerguntarSeMantem(int hz)
    {
        var restante = 15;
        var manter = false;
        var texto = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 16), FontSize = 14 };
        var botaoManter = new Wpf.Ui.Controls.Button { Content = "Manter", Appearance = Wpf.Ui.Controls.ControlAppearance.Primary, Margin = new Thickness(0, 0, 8, 0) };
        var botaoVoltar = new Wpf.Ui.Controls.Button { Content = "Voltar" };
        var botoes = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        botoes.Children.Add(botaoManter);
        botoes.Children.Add(botaoVoltar);
        var painel = new StackPanel { Margin = new Thickness(20) };
        painel.Children.Add(texto);
        painel.Children.Add(botoes);

        var janela = new Window
        {
            Title = "Taxa de atualização",
            Content = painel,
            Width = 420,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Window.GetWindow(this),
            Topmost = true,
        };
        janela.SetResourceReference(BackgroundProperty, "FundoBrush");
        janela.SetResourceReference(ForegroundProperty, "TextoBrush");

        void Atualizar() => texto.Text = $"O monitor está a {hz} Hz. A imagem está normal?\n\nVoltando ao modo anterior em {restante} s...";
        Atualizar();

        var relogio = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        relogio.Tick += (_, _) =>
        {
            restante--;
            if (restante <= 0) janela.Close();
            else Atualizar();
        };
        botaoManter.Click += (_, _) => { manter = true; janela.Close(); };
        botaoVoltar.Click += (_, _) => janela.Close();
        janela.Closed += (_, _) => relogio.Stop();

        relogio.Start();
        janela.ShowDialog();
        return manter;
    }
}
