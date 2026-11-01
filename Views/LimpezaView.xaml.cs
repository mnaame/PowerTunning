using System.Windows;
using System.Windows.Controls;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class LimpezaView : UserControl
{
    private readonly List<AlvoLimpeza> _alvos = Limpeza.CriarAlvos();
    private PastaUso? _pastaAtual;
    private CancellationTokenSource? _cancelarUso;

    public LimpezaView()
    {
        InitializeComponent();
        ListaAlvos.ItemsSource = _alvos;
        CmbUnidade.ItemsSource = TesteDisco.Unidades();
        CmbUnidade.SelectedIndex = 0;
    }

    private void Aba_Checked(object sender, RoutedEventArgs e)
    {
        // O IsChecked="True" do XAML dispara isto enquanto a tela ainda está sendo montada
        if (PainelUso == null || RolagemAlvos == null || AcoesLimpeza == null) return;
        var uso = AbaUso.IsChecked == true;
        PainelUso.Visibility = uso ? Visibility.Visible : Visibility.Collapsed;
        RolagemAlvos.Visibility = uso ? Visibility.Collapsed : Visibility.Visible;
        AcoesLimpeza.Visibility = uso ? Visibility.Collapsed : Visibility.Visible;
        TxtResultado.Text = uso
            ? "Mostra as pastas e os arquivos que mais ocupam espaço. Só leitura: para apagar, use a Limpeza ou o Explorador."
            : "";
    }

    // ---------- O que ocupa o disco ----------

    private async void Varrer_Click(object sender, RoutedEventArgs e)
    {
        if (CmbUnidade.SelectedItem is not string unidade) return;
        _cancelarUso = new CancellationTokenSource();
        BtnVarrer.IsEnabled = false;
        CmbUnidade.IsEnabled = false;
        BtnCancelarUso.IsEnabled = true;
        // Progress<T> entrega o texto na thread da tela, mesmo vindo da varredura em segundo plano
        var progresso = new Progress<string>(texto => TxtResultado.Text = texto);
        try
        {
            var r = await UsoDisco.VarrerAsync(unidade, progresso, _cancelarUso.Token);
            GradeArquivos.ItemsSource = r.Maiores;
            MostrarPasta(r.Raiz);
            var drive = new DriveInfo(unidade);
            TxtResultado.Text = $"{unidade.TrimEnd('\\')}: {Formato.Bytes(drive.TotalSize - drive.AvailableFreeSpace)} usados de {Formato.Bytes(drive.TotalSize)}. " +
                                $"{r.PastasLidas:N0} pastas lidas" + (r.PastasSemAcesso > 0 ? $" ({r.PastasSemAcesso} sem permissão de leitura)." : ".") +
                                " Pastas do Windows (WinSxS) podem parecer maiores do que ocupam de verdade.";
        }
        catch (OperationCanceledException)
        {
            TxtResultado.Text = "Análise cancelada.";
        }
        catch (Exception ex)
        {
            TxtResultado.Text = $"Erro na análise: {ex.Message}";
            Log.Erro($"Uso do disco: {ex}");
        }
        finally
        {
            BtnVarrer.IsEnabled = true;
            CmbUnidade.IsEnabled = true;
            BtnCancelarUso.IsEnabled = false;
            _cancelarUso = null;
        }
    }

    private void MostrarPasta(PastaUso pasta)
    {
        _pastaAtual = pasta;
        var linhas = new List<PastaUso>(pasta.Filhas);
        // Os arquivos que ficam soltos na pasta aparecem como uma linha a mais
        if (pasta.BytesArquivosSoltos > 0)
            linhas.Add(new PastaUso { Caminho = pasta.Caminho, Nome = "(arquivos nesta pasta)", Bytes = pasta.BytesArquivosSoltos, Pai = pasta });
        GradePastas.ItemsSource = linhas.OrderByDescending(l => l.Bytes).ToList();
        TxtCaminhoUso.Text = $"{pasta.Caminho}  —  {pasta.Tamanho}";
        BtnVoltarUso.IsEnabled = pasta.Pai != null;
        BtnAbrirUso.IsEnabled = true;
    }

    private void GradePastas_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (GradePastas.SelectedItem is PastaUso { TemFilhas: true } pasta) MostrarPasta(pasta);
        else if (GradePastas.SelectedItem is PastaUso) TxtResultado.Text = "Esta pasta não tem subpastas grandes para mostrar.";
    }

    private void VoltarUso_Click(object sender, RoutedEventArgs e)
    {
        if (_pastaAtual?.Pai is { } pai) MostrarPasta(pai);
    }

    private void AbrirUso_Click(object sender, RoutedEventArgs e)
    {
        var alvo = (GradePastas.SelectedItem as PastaUso)?.Caminho ?? _pastaAtual?.Caminho;
        if (alvo != null) Sistema.Abrir("explorer.exe", $"\"{alvo}\"");
    }

    private void CancelarUso_Click(object sender, RoutedEventArgs e) => _cancelarUso?.Cancel();

    private async void Analisar_Click(object sender, RoutedEventArgs e) => await AnalisarAsync();

    private async Task AnalisarAsync()
    {
        DefinirOcupado(true, "Analisando...");
        try
        {
            long total = 0;
            foreach (var alvo in _alvos)
            {
                alvo.Tamanho = "...";
                alvo.Bytes = await Task.Run(() => Limpeza.CalcularTamanho(alvo));
                alvo.Tamanho = Formato.Bytes(alvo.Bytes);
                total += alvo.Bytes;
            }
            var selecionado = _alvos.Where(a => a.Selecionado).Sum(a => a.Bytes);
            TxtResultado.Text = $"Total encontrado: {Formato.Bytes(total)} (selecionados: {Formato.Bytes(selecionado)})";
        }
        catch (Exception ex)
        {
            TxtResultado.Text = $"Erro na análise: {ex.Message}";
            Log.Erro($"Análise: {ex}");
        }
        finally
        {
            DefinirOcupado(false);
        }
    }

    private async void Limpar_Click(object sender, RoutedEventArgs e)
    {
        var selecionados = _alvos.Where(a => a.Selecionado).ToList();
        if (selecionados.Count == 0)
        {
            TxtResultado.Text = "Nenhum item selecionado.";
            return;
        }

        var nomes = string.Join("\n• ", selecionados.Select(a => a.Nome));
        var resposta = MessageBox.Show($"Apagar os arquivos de:\n\n• {nomes}\n\nDeseja continuar?",
            "Confirmar limpeza", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (resposta != MessageBoxResult.Yes) return;

        DefinirOcupado(true, "Limpando...");
        long liberado = 0;
        int falhas = 0;
        try
        {
            foreach (var alvo in selecionados)
            {
                TxtResultado.Text = $"Limpando: {alvo.Nome}...";
                if (alvo.EhLixeira)
                {
                    var antes = Limpeza.TamanhoLixeira();
                    Limpeza.EsvaziarLixeira(); // funções da Shell rodam melhor na thread da interface
                    liberado += antes;
                    continue;
                }

                var resultado = await Limpeza.LimparAlvoAsync(alvo);
                liberado += resultado.BytesLiberados;
                falhas += resultado.Falhas;
            }
        }
        catch (Exception ex)
        {
            Log.Erro($"Limpeza: {ex}");
            MessageBox.Show($"Erro durante a limpeza: {ex.Message}", "Power Tuning", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            DefinirOcupado(false);
        }

        await AnalisarAsync();
        TxtResultado.Text = $"Liberados {Formato.Bytes(liberado)}." +
                            (falhas > 0 ? $" {falhas} arquivos estavam em uso e foram mantidos." : "");
    }

    private void DefinirOcupado(bool ocupado, string? mensagem = null)
    {
        BtnAnalisar.IsEnabled = !ocupado;
        BtnLimpar.IsEnabled = !ocupado;
        if (mensagem != null) TxtResultado.Text = mensagem;
    }
}
