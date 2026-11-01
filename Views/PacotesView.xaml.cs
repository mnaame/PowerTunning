using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class PacotesView : UserControl
{
    private bool _carregado;
    private CancellationTokenSource? _cancelamento;
    private List<Kit> _kits = [];

    public PacotesView()
    {
        InitializeComponent();
        CarregarKits();
    }

    // ---------- Kit pós-formatação ----------

    private Kit? KitAtual => CmbKit.SelectedItem as Kit;

    private void CarregarKits(string? manterNome = null)
    {
        _kits = KitProgramas.Listar();
        CmbKit.ItemsSource = null;
        CmbKit.ItemsSource = _kits;
        CmbKit.SelectedItem = _kits.FirstOrDefault(k => k.Nome == manterNome) ?? _kits.FirstOrDefault();
    }

    private void CmbKit_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        GradeKit.ItemsSource = KitAtual?.Programas;

    private void KitMarcarTodos_Click(object sender, RoutedEventArgs e)
    {
        foreach (var p in KitAtual?.Programas ?? []) p.Selecionado = true;
    }

    private void KitDesmarcar_Click(object sender, RoutedEventArgs e)
    {
        foreach (var p in KitAtual?.Programas ?? []) p.Selecionado = false;
    }

    private void KitRemover_Click(object sender, RoutedEventArgs e)
    {
        if (KitAtual is not { } kit || GradeKit.SelectedItem is not ItemKit item)
        {
            Escrever("Selecione um programa do kit (clique na linha).");
            return;
        }
        KitProgramas.Remover(_kits, kit, item);
        CarregarKits(kit.Nome);
        Escrever($"{item.Nome} saiu do kit {kit.Nome}.");
    }

    private void KitRestaurar_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Voltar os kits Básico, Escritório e Jogos para a lista original? Programas que você adicionou somem.",
                "Kits", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        KitProgramas.RestaurarPadrao();
        CarregarKits(KitAtual?.Nome);
        Escrever("Kits padrão restaurados.");
    }

    private void AdicionarAoKit_Click(object sender, RoutedEventArgs e)
    {
        if (Grade.SelectedItem is not PacoteWinget pacote)
        {
            Escrever("Busque e selecione um programa na lista.");
            return;
        }
        if (KitAtual is not { } kit) return;
        Escrever(KitProgramas.Adicionar(_kits, kit, pacote.Id, pacote.Nome)
            ? $"{pacote.Nome} entrou no kit {kit.Nome}. (Para escolher outro kit, troque na aba Kit pós-formatação.)"
            : $"{pacote.Nome} já está no kit {kit.Nome}.");
        CarregarKits(kit.Nome);
    }

    private async void InstalarKit_Click(object sender, RoutedEventArgs e)
    {
        if (KitAtual is not { } kit) return;
        var marcados = kit.Programas.Where(p => p.Selecionado).ToList();
        if (marcados.Count == 0)
        {
            Escrever("Marque pelo menos um programa.");
            return;
        }
        if (MessageBox.Show($"Instalar {marcados.Count} programa(s) do kit {kit.Nome}, um por vez e sem janelas?\n\n" +
                            "Os que já estão instalados são pulados. Pode levar alguns minutos.",
                "Kit pós-formatação", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        foreach (var p in kit.Programas) p.Situacao = p.Selecionado ? "Na fila" : "";
        _cancelamento = new CancellationTokenSource();
        foreach (var botao in AcoesKit.Children.OfType<Button>()) botao.IsEnabled = botao == BtnCancelarKit;
        CmbKit.IsEnabled = false;
        try
        {
            // A linha chega de outra thread; Dispatcher.Invoke manda o texto para a thread da tela
            var r = await KitProgramas.InstalarAsync(marcados, linha => Dispatcher.Invoke(() => Escrever(linha)), _cancelamento.Token);
            Escrever($"{(r.Cancelado ? "Cancelado. " : "Kit concluído. ")}{r.Instalados} instalado(s), {r.JaTinha} já tinha(m), {r.Falhas} falha(s).");
        }
        catch (Win32Exception)
        {
            Escrever("O winget não foi encontrado. Instale ou atualize o \"Instalador de Aplicativo\" pela Microsoft Store.");
        }
        finally
        {
            foreach (var botao in AcoesKit.Children.OfType<Button>()) botao.IsEnabled = botao != BtnCancelarKit;
            CmbKit.IsEnabled = true;
            _cancelamento = null;
        }
    }

    private void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (_carregado) return;
        _carregado = true;
        AbaAtualizacoes.IsChecked = true; // dispara Aba_Checked, que carrega a lista
    }

    private async void Aba_Checked(object sender, RoutedEventArgs e)
    {
        var noKit = AbaKit.IsChecked == true;
        PainelKit.Visibility = noKit ? Visibility.Visible : Visibility.Collapsed;
        Grade.Visibility = noKit ? Visibility.Collapsed : Visibility.Visible;
        PainelAcoes.Visibility = noKit ? Visibility.Collapsed : Visibility.Visible;
        if (noKit)
        {
            PainelBusca.Visibility = Visibility.Collapsed;
            return;   // o kit não precisa consultar o winget ao abrir
        }

        PainelBusca.Visibility = AbaBuscar.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        BtnInstalar.Visibility = AbaBuscar.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        BtnAdicionarKit.Visibility = AbaBuscar.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        BtnAtualizar.Visibility = AbaAtualizacoes.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        BtnAtualizarTodos.Visibility = AbaAtualizacoes.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        BtnDesinstalar.Visibility = AbaInstalados.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        Grade.ItemsSource = null;
        if (AbaBuscar.IsChecked != true) await CarregarAsync();
    }

    private async void Recarregar_Click(object sender, RoutedEventArgs e) => await CarregarAsync();

    private async Task CarregarAsync()
    {
        Escrever(AbaAtualizacoes.IsChecked == true ? "> winget upgrade (procurando atualizações...)" :
                 AbaInstalados.IsChecked == true ? "> winget list (lendo programas instalados...)" :
                 $"> winget search {TxtBusca.Text.Trim()}");
        PainelAcoes.IsEnabled = false;
        try
        {
            var lista = AbaAtualizacoes.IsChecked == true ? await Winget.AtualizacoesAsync()
                      : AbaInstalados.IsChecked == true ? await Winget.InstaladosAsync()
                      : await Winget.BuscarAsync(TxtBusca.Text.Trim());
            Grade.ItemsSource = lista;
            Escrever($"{lista.Count} pacote(s) encontrado(s).");
        }
        catch (Win32Exception)
        {
            Escrever("O winget não foi encontrado. Instale ou atualize o \"Instalador de Aplicativo\" pela Microsoft Store.");
        }
        catch (Exception ex)
        {
            Escrever($"Erro: {ex.Message}");
            Log.Erro($"Winget: {ex}");
        }
        finally
        {
            PainelAcoes.IsEnabled = true;
        }
    }

    private async void TxtBusca_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) await BuscarAsync();
    }

    private async void Buscar_Click(object sender, RoutedEventArgs e) => await BuscarAsync();

    private async Task BuscarAsync()
    {
        if (TxtBusca.Text.Trim().Length < 2)
        {
            Escrever("Digite pelo menos 2 letras para buscar.");
            return;
        }
        await CarregarAsync();
    }

    private async void Acao_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string acao }) return;
        if (Grade.SelectedItem is not PacoteWinget pacote)
        {
            Escrever("Selecione um pacote na lista.");
            return;
        }

        if (acao == "uninstall" && MessageBox.Show($"Desinstalar {pacote.Nome}?", "Desinstalar",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        await ExecutarAoVivoAsync(acao, pacote.Id);
    }

    private async void AtualizarTodos_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Atualizar todos os programas que têm atualização? Alguns instaladores podem abrir janelas.",
                "Atualizar todos", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        await ExecutarAoVivoAsync("upgrade", "--all");
    }

    private async Task ExecutarAoVivoAsync(string acao, string id)
    {
        _cancelamento = new CancellationTokenSource();
        PainelAcoes.IsEnabled = true;
        foreach (var botao in PainelAcoes.Children.OfType<Button>()) botao.IsEnabled = botao == BtnCancelar;

        Escrever($"> winget {acao} {id}");
        Atendimento.Registrar(acao switch
        {
            "install" => $"Pacotes: instalou {id}",
            "uninstall" => $"Pacotes: desinstalou {id}",
            _ => id == "--all" ? "Pacotes: atualizou todos os programas pelo winget" : $"Pacotes: atualizou {id}",
        });
        try
        {
            // A linha chega de outra thread; Dispatcher.Invoke manda o texto para a thread da tela
            var codigo = await Winget.AcaoAoVivoAsync(acao, id, linha => Dispatcher.Invoke(() => Escrever(linha)), _cancelamento.Token);
            Escrever(codigo == 0 ? "Concluído." : $"Terminou com código {codigo}.");
        }
        catch (Exception ex)
        {
            Escrever($"Erro: {ex.Message}");
        }
        finally
        {
            foreach (var botao in PainelAcoes.Children.OfType<Button>()) botao.IsEnabled = botao != BtnCancelar;
            _cancelamento = null;
        }

        if (AbaBuscar.IsChecked != true) await CarregarAsync();
    }

    private void Cancelar_Click(object sender, RoutedEventArgs e) => _cancelamento?.Cancel();

    private void Escrever(string texto)
    {
        // O winget desenha animações que poluem o console: a barra de progresso (█▒) e o
        // "girar" (linhas com um único - \ | /). Mostramos só o resto. Uma linha "-----"
        // inteira é o separador da tabela do winget e continua aparecendo.
        if (texto.Contains('█') || texto.Contains('▒')) return;
        if (texto.Trim() is "-" or "\\" or "|" or "/") return;
        TxtConsole.AppendText(texto + Environment.NewLine);
        TxtConsole.ScrollToEnd();
    }
}
