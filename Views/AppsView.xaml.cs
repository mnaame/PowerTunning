using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PowerTunning.Core;

namespace PowerTunning.Views;

public partial class AppsView : UserControl
{
    private List<AppStore> _apps = [];
    private List<ProgramaInstalado> _programas = [];
    private bool _carregado;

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
            TxtStatus.Text = $"{_apps.Count} apps da Store ({_apps.Count(a => a.Sugerido)} sugeridos) · {_programas.Count} programas.";
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"Erro ao listar: {ex.Message}";
            Log.Erro($"Apps: {ex}");
        }
    }

    private void Busca_TextChanged(object sender, TextChangedEventArgs e)
    {
        DicaBusca.Visibility = TxtBusca.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        AplicarFiltro();
    }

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
        try
        {
            var provisionado = ChkProvisionado.IsChecked == true;
            for (var i = 0; i < selecionados.Count; i++)
            {
                var app = selecionados[i];
                TxtStatus.Text = $"Removendo {i + 1} de {selecionados.Count}: {app.NomeAmigavel}...";
                var r = await Apps.RemoverAppStoreAsync(app, provisionado);
                if (!r.Sucesso) falhas.Add(app.NomeAmigavel);
            }
        }
        finally
        {
            AcoesStore.IsEnabled = true;
        }

        await CarregarAsync();
        TxtStatus.Text = falhas.Count == 0
            ? $"{selecionados.Count} app(s) removido(s)."
            : $"Concluído. Não foi possível remover: {string.Join(", ", falhas)} (detalhes no log).";
    }

    private async void Desinstalar_Click(object sender, RoutedEventArgs e)
    {
        if (GradeProgramas.SelectedItem is not ProgramaInstalado programa)
        {
            TxtStatus.Text = "Selecione um programa na lista.";
            return;
        }

        if (MessageBox.Show($"Abrir o desinstalador de \"{programa.Nome}\"?\n\nSiga as instruções na janela que vai aparecer.",
                "Desinstalar", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        AcoesProgramas.IsEnabled = false;
        TxtStatus.Text = $"Aguardando o desinstalador de {programa.Nome}...";
        try
        {
            var r = await Apps.DesinstalarProgramaAsync(programa);
            TxtStatus.Text = r.Sucesso ? $"Desinstalador de {programa.Nome} concluído." : $"O desinstalador terminou com código {r.CodigoSaida}.";
        }
        finally
        {
            AcoesProgramas.IsEnabled = true;
        }
        await CarregarAsync();
    }
}
