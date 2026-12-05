using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class ProcessosView : UserControl
{
    // Processos que derrubam o Windows se forem finalizados
    private static readonly HashSet<string> Criticos = new(StringComparer.OrdinalIgnoreCase)
    {
        "System", "Idle", "smss", "csrss", "wininit", "winlogon", "services", "lsass", "svchost", "dwm", "Registry", "Memory Compression",
    };

    private List<ProcessoItem> _processos = [];

    public ProcessosView()
    {
        InitializeComponent();
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e) => await CarregarAsync();

    private async void Atualizar_Click(object sender, RoutedEventArgs e) => await CarregarAsync();

    private bool _carregando;

    private async Task CarregarAsync()
    {
        if (_carregando) return;
        _carregando = true;
        PainelAcoes.IsEnabled = false;
        TxtStatus.Text = "Medindo o uso de CPU (1 segundo)...";
        try
        {
            // 1 segundo de amostra: tempo suficiente para a CPU de cada processo ficar estável
            var lista = await Task.Run(() => Processos.Listar(TimeSpan.FromSeconds(1)));
            // Quem mais pesa primeiro: CPU alta e, entre os parados, os que mais usam memória
            _processos = lista.OrderByDescending(p => p.Cpu >= 1 ? p.Cpu : 0).ThenByDescending(p => p.MemoriaBytes).ToList();

            Grade.ItemsSource = _processos;
            AplicarFiltro();
            TxtResumo.Text = $"{_processos.Count} processos · CPU {Math.Min(100, _processos.Sum(p => p.Cpu)):0}% · " +
                             $"{Formato.Bytes(_processos.Sum(p => p.MemoriaBytes))} de memória em uso · {_processos.Sum(p => p.Threads)} threads. " +
                             "Clique no título da coluna para ordenar.";
            await MostrarMemoriaAsync();
            TxtStatus.Text = "";
        }
        finally
        {
            _carregando = false;
            PainelAcoes.IsEnabled = true;
        }
    }

    /// <summary>Linha "Memória em cache: ..." abaixo do resumo.</summary>
    private async Task MostrarMemoriaAsync()
    {
        var m = await Task.Run(MemoriaCache.Ler);
        TxtMemoria.Text = m == null
            ? ""
            : $"Memória em cache: {Formato.Bytes(m.EmCache)} · livre: {Formato.Bytes(m.Livre)} · " +
              $"disponível para programas: {Formato.Bytes(m.Disponivel)} de {Formato.Bytes(m.Total)}.";
    }

    private async void LiberarMemoria_Click(object sender, RoutedEventArgs e)
    {
        // Regra 2 do projeto: ação que mexe no sistema pede confirmação. Aqui ela também explica ao
        // técnico o que esperar, para não prometer ao cliente um ganho que não existe.
        if (MessageBox.Show(
                "Esvaziar a memória em cache (lista de espera) do Windows?\n\n" +
                "Nenhum programa é fechado e nada se perde. O Windows guarda ali o que leu do disco para abrir " +
                "mais rápido da próxima vez e devolve esse espaço sozinho quando um programa precisa.\n\n" +
                "Ajuda em PCs com pouca RAM ou com engasgos em jogos. O efeito é temporário: o cache volta a encher " +
                "com o uso, e a próxima abertura de programas fica um pouco mais lenta.",
                "Liberar memória em cache", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        PainelAcoes.IsEnabled = false;
        TxtStatus.Text = "Liberando a memória em cache...";
        try
        {
            var r = await Task.Run(MemoriaCache.Liberar);
            TxtStatus.Text = $"Memória em cache: {Formato.Bytes(r.Antes.EmCache)} → {Formato.Bytes(r.Depois.EmCache)} " +
                             $"({Formato.Bytes(r.Liberado)} liberados). Disponível agora: {Formato.Bytes(r.Depois.Disponivel)}.";
            await MostrarMemoriaAsync();
        }
        catch (Exception ex)
        {
            Log.Erro($"Liberar memória em cache: {ex.Message}");
            TxtStatus.Text = $"Não foi possível liberar a memória em cache: {ex.Message}";
        }
        finally
        {
            PainelAcoes.IsEnabled = true;
        }
    }

    private void Busca_TextChanged(object sender, TextChangedEventArgs e) => AplicarFiltro();

    private void AplicarFiltro()
    {
        if (Grade.ItemsSource == null) return;
        var termo = TxtBusca.Text.Trim();
        var visao = CollectionViewSource.GetDefaultView(Grade.ItemsSource);
        visao.Filter = o =>
            o is ProcessoItem p && (termo.Length == 0 || p.Nome.Contains(termo, StringComparison.OrdinalIgnoreCase) ||
                                    p.Descricao.Contains(termo, StringComparison.OrdinalIgnoreCase) || p.Pid.ToString() == termo);

        // Título com o total, ou "12 de 165" quando há filtro
        var visiveis = visao.Cast<object>().Count();
        TxtTitulo.Text = visiveis == _processos.Count
            ? $"Processos ({_processos.Count})"
            : $"Processos ({visiveis} de {_processos.Count})";
    }

    private async void Finalizar_Click(object sender, RoutedEventArgs e)
    {
        var selecionados = Grade.SelectedItems.OfType<ProcessoItem>().ToList();
        if (selecionados.Count == 0)
        {
            TxtStatus.Text = "Selecione um ou mais processos.";
            return;
        }

        var criticos = selecionados.Where(p => Criticos.Contains(p.Nome)).Select(p => p.Nome).Distinct().ToList();
        if (criticos.Count > 0)
        {
            MessageBox.Show($"Estes processos são do sistema e não podem ser finalizados pelo Power Tuning:\n\n{string.Join(", ", criticos)}",
                "Processo protegido", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var nomes = string.Join(", ", selecionados.Select(p => $"{p.Nome} ({p.Pid})"));
        if (MessageBox.Show($"Finalizar {nomes}?\n\nDados não salvos nesses programas serão perdidos.",
                "Finalizar processo", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        var erros = 0;
        foreach (var item in selecionados)
        {
            try
            {
                using var p = Process.GetProcessById(item.Pid);
                p.Kill();
                Log.Info($"Processo finalizado: {item.Nome} ({item.Pid})");
                Atendimento.Registrar($"Finalizou o processo {item.Nome}");
            }
            catch (Exception ex)
            {
                erros++;
                Log.Erro($"Finalizar {item.Nome}: {ex.Message}");
            }
        }

        await Task.Delay(500);
        await CarregarAsync();
        TxtStatus.Text = erros == 0 ? "Processo(s) finalizado(s)." : $"{erros} processo(s) não puderam ser finalizados (acesso negado ou já fechados).";
    }

    private void AbrirLocal_Click(object sender, RoutedEventArgs e)
    {
        if (Grade.SelectedItem is not ProcessoItem item) return;
        if (item.Caminho.Length == 0)
        {
            TxtStatus.Text = "O Windows não informa o arquivo deste processo (processo protegido do sistema ou do antivírus).";
            return;
        }
        Sistema.Abrir("explorer.exe", $"/select,\"{item.Caminho}\"");
    }
}
