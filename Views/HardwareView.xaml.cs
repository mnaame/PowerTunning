using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class HardwareView : UserControl
{
    private bool _carregado;

    public HardwareView()
    {
        InitializeComponent();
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
        TxtStatus.Text = "Verificando memória, monitores, discos e placa de vídeo...";
        try
        {
            // Os que precisam de atenção aparecem primeiro
            var itens = (await Hardware.VerificarAsync()).OrderByDescending(d => d.Situacao).ToList();
            ListaItens.ItemsSource = itens;
            var revisar = itens.Count(d => d.Situacao >= Situacao.Atencao);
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
