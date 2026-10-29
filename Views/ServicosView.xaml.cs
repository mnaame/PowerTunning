using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class ServicosView : UserControl
{
    // ObservableCollection avisa a tabela quando itens entram/saem
    private readonly ObservableCollection<ServicoItem> _servicos = new();
    private readonly ICollectionView _visao;

    public ServicosView()
    {
        InitializeComponent();
        Grade.ItemsSource = _servicos;

        // A "visão" permite filtrar sem mexer na lista original
        _visao = CollectionViewSource.GetDefaultView(_servicos);
        _visao.Filter = obj => obj is ServicoItem s && PassaNoFiltro(s);
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (_servicos.Count == 0) await CarregarAsync();
    }

    private async void Atualizar_Click(object sender, RoutedEventArgs e) => await CarregarAsync();

    private async Task CarregarAsync(string? selecionarNome = null)
    {
        TxtStatus.Text = "Carregando serviços...";
        try
        {
            var lista = await Task.Run(() => ServicosWindows.Listar());
            _servicos.Clear();
            foreach (var servico in lista) _servicos.Add(servico);

            AtualizarContagem();
            TxtStatus.Text = "";

            if (selecionarNome != null)
            {
                Grade.SelectedItem = _servicos.FirstOrDefault(s => s.Nome == selecionarNome);
                if (Grade.SelectedItem != null) Grade.ScrollIntoView(Grade.SelectedItem);
            }
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"Erro ao listar serviços: {ex.Message}";
            Log.Erro($"Serviços: {ex}");
        }
    }

    private bool PassaNoFiltro(ServicoItem s)
    {
        var termo = TxtBusca.Text.Trim();
        if (termo.Length == 0) return true;
        return s.NomeExibicao.Contains(termo, StringComparison.OrdinalIgnoreCase)
            || s.Nome.Contains(termo, StringComparison.OrdinalIgnoreCase);
    }

    private void Busca_TextChanged(object sender, TextChangedEventArgs e)
    {
        _visao?.Refresh();
        AtualizarContagem();
    }

    /// <summary>Título com o total, ou "12 de 281" quando há busca.</summary>
    private void AtualizarContagem()
    {
        var visiveis = _visao.Cast<object>().Count();
        TxtTitulo.Text = visiveis == _servicos.Count
            ? $"Serviços ({_servicos.Count})"
            : $"Serviços ({visiveis} de {_servicos.Count})";
    }

    private ServicoItem? Selecionado()
    {
        if (Grade.SelectedItem is ServicoItem s) return s;
        TxtStatus.Text = "Selecione um serviço na lista primeiro.";
        return null;
    }

    private async void MudarInicio_Click(object sender, RoutedEventArgs e)
    {
        if (Selecionado() is not { } servico || sender is not Button { Tag: string modo }) return;

        if (modo == "disabled" && !Confirmar($"Desativar o serviço \"{servico.NomeExibicao}\"?\n\nTipo atual: {servico.Inicializacao}"))
            return;

        await Executar(async () =>
        {
            Log.Info($"Serviço {servico.Nome}: inicialização '{servico.Inicializacao}' -> '{modo}'");
            var resultado = await ServicosWindows.MudarInicializacaoAsync(servico.Nome, modo);
            TxtStatus.Text = resultado.Sucesso
                ? $"\"{servico.NomeExibicao}\" alterado com sucesso."
                : $"Falhou: {resultado.Tudo}";
        }, servico.Nome);
    }

    private async void Iniciar_Click(object sender, RoutedEventArgs e)
    {
        if (Selecionado() is not { } servico) return;
        await Executar(async () =>
        {
            TxtStatus.Text = $"Iniciando \"{servico.NomeExibicao}\"...";
            await ServicosWindows.IniciarAsync(servico.Nome);
            TxtStatus.Text = $"\"{servico.NomeExibicao}\" iniciado.";
        }, servico.Nome);
    }

    private async void Parar_Click(object sender, RoutedEventArgs e)
    {
        if (Selecionado() is not { } servico) return;
        if (!Confirmar($"Parar o serviço \"{servico.NomeExibicao}\"?\n\nServiços que dependem dele também serão parados.")) return;

        await Executar(async () =>
        {
            TxtStatus.Text = $"Parando \"{servico.NomeExibicao}\"...";
            await ServicosWindows.PararAsync(servico.Nome);
            TxtStatus.Text = $"\"{servico.NomeExibicao}\" parado.";
        }, servico.Nome);
    }

    /// <summary>Roda uma ação com os botões travados, trata erro e recarrega a lista no fim.</summary>
    private async Task Executar(Func<Task> acao, string nomeServico)
    {
        PainelAcoes.IsEnabled = false;
        var mensagem = "";
        try
        {
            await acao();
            mensagem = TxtStatus.Text;
        }
        catch (Exception ex)
        {
            mensagem = $"Erro: {ex.Message}";
            Log.Erro($"Serviço {nomeServico}: {ex}");
        }
        finally
        {
            PainelAcoes.IsEnabled = true;
        }

        await CarregarAsync(nomeServico);
        TxtStatus.Text = mensagem;
    }

    private static bool Confirmar(string pergunta) =>
        MessageBox.Show(pergunta, "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
}
