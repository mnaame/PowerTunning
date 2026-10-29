using System.Reflection;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using PowerTunning.Views;

namespace PowerTunning;

public partial class MainWindow : Window
{
    // Cada tela é criada uma vez e guardada aqui, para não perder o estado ao trocar de menu
    private readonly Dictionary<string, UserControl> _telas = new();

    public MainWindow()
    {
        InitializeComponent();

        var versao = Assembly.GetExecutingAssembly().GetName().Version;
        TxtVersao.Text = $"Versão {versao?.ToString(3)}";

        var ehAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        TxtAdmin.Text = ehAdmin ? "Executando como administrador" : "ATENÇÃO: sem permissão de administrador";

        // Marcar aqui (e não no XAML) garante que "Conteudo" já existe quando o evento disparar
        MenuInicio.IsChecked = true;
    }

    private void Menu_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton { Tag: string chave }) return;

        if (!_telas.TryGetValue(chave, out var tela))
        {
            tela = chave switch
            {
                "inicio" => new InicioView(),
                "limpeza" => new LimpezaView(),
                "ajustes" => new AjustesView(),
                "apps" => new AppsView(),
                "inicializacao" => new InicializacaoView(),
                "processos" => new ProcessosView(),
                "servicos" => new ServicosView(),
                "pacotes" => new PacotesView(),
                "rede" => new RedeView(),
                "reparo" => new ReparoView(),
                "seguranca" => new SegurancaView(),
                "politicas" => new PoliticasView(),
                _ => throw new ArgumentException($"Tela desconhecida: {chave}"),
            };
            _telas[chave] = tela;
        }

        Conteudo.Content = tela;
    }
}
