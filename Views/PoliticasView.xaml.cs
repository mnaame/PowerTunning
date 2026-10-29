using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PowerTunning.Core;

namespace PowerTunning.Views;

public partial class PoliticasView : UserControl
{
    private bool _carregado;

    public PoliticasView()
    {
        InitializeComponent();
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (_carregado) return;
        _carregado = true;
        await CarregarAsync();
    }

    private async void Recarregar_Click(object sender, RoutedEventArgs e) => await CarregarAsync();

    private async Task CarregarAsync()
    {
        try
        {
            var lista = await Task.Run(() => Politicas.Listar());
            Grade.ItemsSource = lista;
            AplicarFiltro();
            var areas = lista.Select(p => p.Area.Split('\\')[0]).Distinct().Count();
            TxtStatus.Text = $"{lista.Count} valores de política em {areas} áreas. Selecione várias linhas com Ctrl ou Shift.";
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"Erro ao ler políticas: {ex.Message}";
            Log.Erro($"Políticas: {ex}");
        }
    }

    private void Busca_TextChanged(object sender, TextChangedEventArgs e)
    {
        DicaBusca.Visibility = TxtBusca.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        AplicarFiltro();
    }

    private void AplicarFiltro()
    {
        if (Grade.ItemsSource == null) return;
        var termo = TxtBusca.Text.Trim();
        CollectionViewSource.GetDefaultView(Grade.ItemsSource).Filter = o =>
            o is PoliticaRegistro p && (termo.Length == 0
                                        || p.Area.Contains(termo, StringComparison.OrdinalIgnoreCase)
                                        || p.Nome.Contains(termo, StringComparison.OrdinalIgnoreCase)
                                        || p.Valor.Contains(termo, StringComparison.OrdinalIgnoreCase));
    }

    private async void Remover_Click(object sender, RoutedEventArgs e)
    {
        var selecionadas = Grade.SelectedItems.OfType<PoliticaRegistro>().ToList();
        if (selecionadas.Count == 0)
        {
            TxtStatus.Text = "Selecione uma ou mais políticas.";
            return;
        }

        if (MessageBox.Show($"Remover {selecionadas.Count} valor(es) de política?\n\nUm backup .reg completo será exportado antes.",
                "Remover políticas", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        PainelAcoes.IsEnabled = false;
        try
        {
            TxtStatus.Text = "Exportando backup...";
            var pasta = await Politicas.ExportarBackupAsync();

            var erros = 0;
            foreach (var politica in selecionadas)
            {
                try { Politicas.Remover(politica); }
                catch (Exception ex)
                {
                    erros++;
                    Log.Erro($"Remover política {politica.Local}\\{politica.Nome}: {ex.Message}");
                }
            }

            await CarregarAsync();
            TxtStatus.Text = $"{selecionadas.Count - erros} removida(s)" + (erros > 0 ? $", {erros} com erro" : "") +
                             $". Backup em: {pasta}. Algumas mudanças só valem após reiniciar.";
        }
        finally
        {
            PainelAcoes.IsEnabled = true;
        }
    }

    private void AbrirBackups_Click(object sender, RoutedEventArgs e)
    {
        var pasta = Path.Combine(Log.Pasta, "backups-politicas");
        Directory.CreateDirectory(pasta);
        Sistema.Abrir(pasta);
    }
}
