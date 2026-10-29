using System.Reflection;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using PowerTuning.Ajustes;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class ConfiguracoesView : UserControl
{
    public ConfiguracoesView()
    {
        InitializeComponent();

        var versao = Assembly.GetExecutingAssembly().GetName().Version;
        TxtVersao.Text = $"Versão {versao?.ToString(3)}";

        var ehAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        TxtAdmin.Text = ehAdmin ? "Executando como administrador." : "ATENÇÃO: sem permissão de administrador.";

        TxtRenderizacao.Text = App.MaquinaVirtualDetectada is { } vm
            ? $"Máquina virtual detectada ({vm}): desenho pelo processador, sem aceleração de vídeo."
            : "PC físico: desenho com aceleração da placa de vídeo.";

        TxtPasta.Text = $"Dados e log: {Log.Pasta}";

        TxtEmpresa.Text = Configuracoes.Obter(Relatorio.ChaveEmpresa) ?? "";
        TxtContato.Text = Configuracoes.Obter(Relatorio.ChaveContato) ?? "";
        TxtTecnico.Text = Configuracoes.Obter(Relatorio.ChaveTecnico) ?? "";
        Loaded += async (_, _) => await AtualizarAntigosAsync();
    }

    private async Task AtualizarAntigosAsync()
    {
        var pendentes = await Task.Run(AjustesAntigos.Pendentes);
        TxtAntigos.Text = pendentes.Count == 0
            ? "Nada a desfazer neste PC."
            : $"{pendentes.Count} ajuste(s) antigo(s) aplicado(s) aqui: {string.Join(", ", pendentes)}.";
        BtnDesfazerAntigos.IsEnabled = pendentes.Count > 0;
    }

    private async void DesfazerAntigos_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Devolver os valores originais dos ajustes de versões antigas listados?\n\n" +
                            "Alguns só valem depois de reiniciar o PC.",
                "Ajustes de versões antigas", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        BtnDesfazerAntigos.IsEnabled = false;
        TxtAntigos.Text = "Desfazendo...";
        try
        {
            var avisos = await Task.Run(AjustesAntigos.DesfazerTudoAsync);
            await AtualizarAntigosAsync();
            if (avisos > 0) TxtAntigos.Text += $" ({avisos} aviso(s); detalhes no log.)";
        }
        catch (Exception ex)
        {
            TxtAntigos.Text = $"Erro: {ex.Message}";
            Log.Erro($"Ajustes antigos: {ex}");
        }
    }

    private void SalvarEmpresa_Click(object sender, RoutedEventArgs e)
    {
        Configuracoes.Definir(Relatorio.ChaveEmpresa, TxtEmpresa.Text.Trim());
        Configuracoes.Definir(Relatorio.ChaveContato, TxtContato.Text.Trim());
        Configuracoes.Definir(Relatorio.ChaveTecnico, TxtTecnico.Text.Trim());
        TxtEmpresaSalva.Text = "Salvo. Vale para os próximos relatórios (e ao reabrir os antigos).";
    }

    private void AbrirPasta_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(Log.Pasta);
        Sistema.Abrir(Log.Pasta);
    }
}
