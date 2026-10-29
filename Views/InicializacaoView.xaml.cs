using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PowerTunning.Core;

namespace PowerTunning.Views;

public partial class InicializacaoView : UserControl
{
    private List<ItemInicializacao> _itens = [];
    private bool _carregado;

    public InicializacaoView()
    {
        InitializeComponent();
    }

    private void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (_carregado) return;
        _carregado = true;
        Carregar();
    }

    private void Recarregar_Click(object sender, RoutedEventArgs e) => Carregar();

    private void Carregar()
    {
        try
        {
            _itens = Inicializacao.Listar();
            Grade.ItemsSource = _itens;
            AplicarFiltro();
            TxtStatus.Text = $"{_itens.Count} itens · {_itens.Count(i => i.Ativo)} ativos · {_itens.Count(i => !i.Ativo)} desativados.";
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"Erro ao listar: {ex.Message}";
            Log.Erro($"Inicialização: {ex}");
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
            o is ItemInicializacao i && (termo.Length == 0
                                         || i.Nome.Contains(termo, StringComparison.OrdinalIgnoreCase)
                                         || i.Editor.Contains(termo, StringComparison.OrdinalIgnoreCase));
    }

    private void Interruptor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: ItemInicializacao item }) return;
        try
        {
            Inicializacao.DefinirAtivo(item, item.Ativo);
            TxtStatus.Text = $"\"{item.Nome}\" {(item.Ativo ? "ativado" : "desativado")}. Vale a partir do próximo login.";
        }
        catch (Exception ex)
        {
            item.Ativo = !item.Ativo;
            TxtStatus.Text = $"Erro: {ex.Message}";
            Log.Erro($"Inicialização {item.Nome}: {ex}");
        }
    }

    private ItemInicializacao? Selecionado()
    {
        if (Grade.SelectedItem is ItemInicializacao item) return item;
        TxtStatus.Text = "Selecione um item na lista.";
        return null;
    }

    private void AbrirLocal_Click(object sender, RoutedEventArgs e)
    {
        if (Selecionado() is { } item) Inicializacao.AbrirLocal(item);
    }

    private void Remover_Click(object sender, RoutedEventArgs e)
    {
        if (Selecionado() is not { } item) return;
        if (MessageBox.Show($"Remover \"{item.Nome}\" da inicialização de vez?\n\nPrefira desativar (é reversível). " +
                            "O comando removido fica anotado no log caso precise recriar.",
                "Remover", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        try
        {
            Inicializacao.Remover(item);
            Carregar();
            TxtStatus.Text = $"\"{item.Nome}\" removido.";
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"Erro: {ex.Message}";
            Log.Erro($"Remover inicialização {item.Nome}: {ex}");
        }
    }
}
