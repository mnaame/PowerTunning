using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class AppsView : UserControl
{
    private List<AppStore> _apps = [];
    private List<ProgramaInstalado> _programas = [];
    private bool _carregado;
    private CancellationTokenSource? _espera;   // permite "Parar de esperar" o desinstalador

    public AppsView()
    {
        InitializeComponent();
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (_carregado) return;
        _carregado = true;
        AbaStore.IsChecked = true;
        await CarregarAsync();
    }

    private bool NaStore => AbaStore.IsChecked == true;

    private void Aba_Checked(object sender, RoutedEventArgs e)
    {
        var store = NaStore;
        GradeStore.Visibility = store ? Visibility.Visible : Visibility.Collapsed;
        AcoesStore.Visibility = store ? Visibility.Visible : Visibility.Collapsed;
        GradeProgramas.Visibility = store ? Visibility.Collapsed : Visibility.Visible;
        AcoesProgramas.Visibility = store ? Visibility.Collapsed : Visibility.Visible;
        AplicarFiltro();
    }

    private async void Recarregar_Click(object sender, RoutedEventArgs e) => await CarregarAsync();

    private async Task CarregarAsync()
    {
        TxtStatus.Text = "Carregando apps e programas...";
        try
        {
            _apps = await Apps.ListarAppsStoreAsync();
            _programas = await Task.Run(() => Apps.ListarProgramas());
            GradeStore.ItemsSource = _apps;
            GradeProgramas.ItemsSource = _programas;
            AplicarFiltro();
            var imagem = _apps.Count(a => a.SoNaImagem);
            TxtStatus.Text = $"{_apps.Count} apps da Store ({_apps.Count(a => a.Sugerido)} sugeridos" +
                             (imagem > 0 ? $", {imagem} só na imagem" : "") + $") · {_programas.Count} programas.";
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"Erro ao listar: {ex.Message}";
            Log.Erro($"Apps: {ex}");
        }
    }

    private void Busca_TextChanged(object sender, TextChangedEventArgs e) => AplicarFiltro();

    private void AplicarFiltro()
    {
        var termo = TxtBusca.Text.Trim();
        bool Contem(string texto) => termo.Length == 0 || texto.Contains(termo, StringComparison.OrdinalIgnoreCase);

        if (GradeStore.ItemsSource != null)
            CollectionViewSource.GetDefaultView(GradeStore.ItemsSource).Filter = o => o is AppStore a && (Contem(a.NomeAmigavel) || Contem(a.Nome));
        if (GradeProgramas.ItemsSource != null)
            CollectionViewSource.GetDefaultView(GradeProgramas.ItemsSource).Filter = o => o is ProgramaInstalado p && (Contem(p.Nome) || Contem(p.Editor));
    }

    private void MarcarSugeridos_Click(object sender, RoutedEventArgs e)
    {
        foreach (var app in _apps) app.Selecionado = app.Sugerido;
        TxtStatus.Text = $"{_apps.Count(a => a.Selecionado)} apps marcados.";
    }

    private void Desmarcar_Click(object sender, RoutedEventArgs e)
    {
        foreach (var app in _apps) app.Selecionado = false;
    }

    private async void RemoverStore_Click(object sender, RoutedEventArgs e)
    {
        var selecionados = _apps.Where(a => a.Selecionado).ToList();
        if (selecionados.Count == 0)
        {
            TxtStatus.Text = "Marque pelo menos um app.";
            return;
        }

        var lista = string.Join("\n• ", selecionados.Take(20).Select(a => a.NomeAmigavel)) + (selecionados.Count > 20 ? "\n• ..." : "");
        if (MessageBox.Show($"Remover {selecionados.Count} app(s)?\n\n• {lista}\n\nA maioria pode ser reinstalada pela Microsoft Store.",
                "Remover apps", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        AcoesStore.IsEnabled = false;
        var falhas = new List<string>();
        var soNasContas = new List<string>();   // saíram das contas, mas não da imagem do Windows
        try
        {
            var daImagem = ChkProvisionado.IsChecked == true;
            for (var i = 0; i < selecionados.Count; i++)
            {
                var app = selecionados[i];
                TxtStatus.Text = $"Removendo {i + 1} de {selecionados.Count}: {app.NomeAmigavel}...";
                var r = await Apps.RemoverAppStoreAsync(app, daImagem);
                if (!r.Removido) falhas.Add(app.NomeAmigavel);
                else if (r.FalhouNaImagem) soNasContas.Add(app.NomeAmigavel);
            }
        }
        finally
        {
            AcoesStore.IsEnabled = true;
        }

        await CarregarAsync();
        var partes = new List<string> { $"{selecionados.Count - falhas.Count} de {selecionados.Count} app(s) removido(s)." };
        if (falhas.Count > 0) partes.Add($"Não foi possível remover: {string.Join(", ", falhas)}.");
        if (soNasContas.Count > 0) partes.Add($"Não saíram da imagem do Windows (podem voltar em contas novas): {string.Join(", ", soNasContas)}.");
        if (partes.Count > 1) partes.Add("Detalhes no log.");
        TxtStatus.Text = string.Join(" ", partes);
    }

    private void GradeProgramas_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // O modo "sem janelas" só existe quando o programa registrou um (ou é MSI)
        var temSilencioso = GradeProgramas.SelectedItem is ProgramaInstalado { TemSilencioso: true };
        ChkSilencioso.IsEnabled = temSilencioso;
        if (!temSilencioso) ChkSilencioso.IsChecked = false;
    }

    private void PararEspera_Click(object sender, RoutedEventArgs e) => _espera?.Cancel();

    private async void Desinstalar_Click(object sender, RoutedEventArgs e)
    {
        if (GradeProgramas.SelectedItem is not ProgramaInstalado programa)
        {
            TxtStatus.Text = "Selecione um programa na lista.";
            return;
        }

        var silencioso = ChkSilencioso.IsChecked == true && programa.TemSilencioso;
        var aviso = silencioso
            ? "Ele será removido sem abrir janelas."
            : "Siga as instruções na janela que vai aparecer.";
        if (MessageBox.Show($"Desinstalar \"{programa.Nome}\"?\n\n{aviso}",
                "Desinstalar", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        AcoesProgramas.IsEnabled = false;
        try
        {
            // 1) Ponto de restauração (se falhar, o técnico decide se continua)
            if (ChkPontoRestauracao.IsChecked == true)
            {
                TxtStatus.Text = "Criando ponto de restauração...";
                var ponto = await Sistema.CriarPontoRestauracaoAsync($"Power Tuning: antes de desinstalar {programa.Nome}");
                if (!ponto.Sucesso && MessageBox.Show(
                        "Não foi possível criar o ponto de restauração (a Proteção do Sistema pode estar desligada).\n\nContinuar mesmo assim?",
                        "Ponto de restauração", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                {
                    TxtStatus.Text = "Desinstalação cancelada.";
                    return;
                }
            }

            // 2) Desinstalador, esperando até ele terminar de verdade
            TxtStatus.Text = $"Aguardando o desinstalador de {programa.Nome}...";
            _espera = new CancellationTokenSource();
            BtnPararEspera.Visibility = Visibility.Visible;
            var r = await Apps.DesinstalarProgramaAsync(programa, silencioso, _espera.Token);
            TxtStatus.Text = r.Mensagem;
        }
        finally
        {
            BtnPararEspera.Visibility = Visibility.Collapsed;
            _espera?.Dispose();
            _espera = null;
            AcoesProgramas.IsEnabled = true;
        }

        var mensagem = TxtStatus.Text;
        await CarregarAsync();
        TxtStatus.Text = mensagem;
    }
}
