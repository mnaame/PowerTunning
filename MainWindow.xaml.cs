using System.Windows;
using System.Windows.Controls;
using PowerTuning.Core;
using PowerTuning.Views;
using Wpf.Ui.Abstractions;
using Wpf.Ui.Controls;

namespace PowerTuning;

public partial class MainWindow : FluentWindow
{
    public MainWindow()
    {
        InitializeComponent();

        // Sem Mica, o WPF-UI pinta o fundo da janela (barra de título e menu) com o
        // "ApplicationBackgroundBrush" dos recursos DA JANELA. Se não achar, usa um cinza fixo (#202020).
        Resources["ApplicationBackgroundBrush"] = FindResource("FundoBrush");

        Navegacao.SetPageProviderService(new ProvedorDeTelas());

        // Abre o Início; ou o Atendimento, quando o app voltou de "Reiniciar e medir o boot"
        Loaded += (_, _) => Navegacao.Navigate(App.ContinuarAtendimento ? typeof(AtendimentoView) : typeof(InicioView));

        // A faixa azul acompanha o atendimento: aparece ao iniciar, conta as ações, some ao encerrar
        Atendimento.Mudou += AoMudarAtendimento;
        AtualizarFaixaAtendimento();
    }

    private void AoMudarAtendimento() => Dispatcher.BeginInvoke(AtualizarFaixaAtendimento);

    /// <summary>
    /// Com o monitor ligado, o app continua aberto depois que a janela fecha. Sem cancelar a inscrição,
    /// o evento estático seguraria esta janela fechada na memória.
    /// </summary>
    protected override void OnClosed(EventArgs e)
    {
        Atendimento.Mudou -= AoMudarAtendimento;
        base.OnClosed(e);
    }

    private void AtualizarFaixaAtendimento()
    {
        if (Atendimento.Atual is not { } sessao)
        {
            FaixaAtendimento.Visibility = Visibility.Collapsed;
            return;
        }
        FaixaAtendimento.Visibility = Visibility.Visible;
        var os = sessao.Os.Length > 0 ? $" · OS {sessao.Os}" : "";
        TxtFaixaAtendimento.Text = $"●  Atendimento em andamento: {sessao.Cliente}{os} · desde {sessao.Inicio:HH:mm} · " +
                                   $"{Atendimento.QuantidadeAcoes} ação(ões) registrada(s)";
    }

    private void VerAtendimento_Click(object sender, RoutedEventArgs e) => IrPara(typeof(AtendimentoView));

    /// <summary>
    /// Abre uma tela pelo menu, como se o usuário tivesse clicado nele (o item fica marcado).
    /// Uso, de qualquer tela: MainWindow.IrPara(typeof(LimpezaView)).
    /// </summary>
    public static void IrPara(Type tela)
    {
        if (Application.Current.MainWindow is MainWindow janela) janela.Navegacao.Navigate(tela);
    }

    /// <summary>
    /// O Core não conhece as telas (fica separado da interface), então ele indica o destino pelo
    /// nome: "Limpeza", "Hardware"... Aqui o nome vira o tipo da tela. Nome desconhecido não faz nada.
    /// </summary>
    public static void IrPara(string nome)
    {
        Type? tela = nome switch
        {
            "Hardware" => typeof(HardwareView),
            "Drivers" => typeof(DriversView),
            "Limpeza" => typeof(LimpezaView),
            "Inicializacao" => typeof(InicializacaoView),
            "Seguranca" => typeof(SegurancaView),
            "Reparo" => typeof(ReparoView),
            "Otimizar" => typeof(OtimizarPagina),
            "Apps" => typeof(AppsView),
            "Rede" => typeof(RedeView),
            "Atendimento" => typeof(AtendimentoView),
            "Monitor" => typeof(MonitorView),
            "Jogos" => typeof(JogosView),
            _ => null,
        };
        if (tela != null) IrPara(tela);
    }

    /// <summary>
    /// O menu (NavigationView) pede uma tela pelo tipo, por exemplo typeof(LimpezaView), e
    /// esta classe entrega. Cada tela é criada uma vez e guardada, para não perder o estado
    /// (busca digitada, listas carregadas) ao trocar de menu.
    /// </summary>
    private sealed class ProvedorDeTelas : INavigationViewPageProvider
    {
        private readonly Dictionary<Type, object> _telas = new();

        public object? GetPage(Type tipo)
        {
            if (_telas.TryGetValue(tipo, out var tela)) return tela;

            // Activator cria um objeto a partir do tipo, como se fosse "new LimpezaView()"
            var nova = (UserControl)Activator.CreateInstance(tipo)!;
            nova.Margin = new Thickness(28, 16, 28, 20); // respiro entre a tela e as bordas

            // A área de conteúdo do menu é um Frame, e o Frame não repassa a cor do texto para a
            // tela de dentro. Sem esta linha, todo texto sem cor própria sairia preto.
            nova.SetResourceReference(Control.ForegroundProperty, "TextFillColorPrimaryBrush");
            _telas[tipo] = nova;
            return nova;
        }
    }
}
