using System.Windows;
using System.Windows.Controls;
using PowerTunning.Core;

namespace PowerTunning.Views;

public partial class LimpezaView : UserControl
{
    private readonly List<AlvoLimpeza> _alvos = Limpeza.CriarAlvos();

    public LimpezaView()
    {
        InitializeComponent();
        ListaAlvos.ItemsSource = _alvos;
    }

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
            MessageBox.Show($"Erro durante a limpeza: {ex.Message}", "Power Tunning", MessageBoxButton.OK, MessageBoxImage.Error);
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
