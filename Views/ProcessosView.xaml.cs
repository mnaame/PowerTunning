using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PowerTunning.Core;

namespace PowerTunning.Views;

public class ProcessoItem
{
    public string Nome { get; init; } = "";
    public int Pid { get; init; }
    public long MemoriaBytes { get; init; }
    public string Memoria => Formato.Bytes(MemoriaBytes);
    public int Threads { get; init; }
}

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

    private async Task CarregarAsync()
    {
        _processos = await Task.Run(() =>
        {
            var lista = new List<ProcessoItem>();
            foreach (var p in Process.GetProcesses())
            {
                using (p)
                {
                    try
                    {
                        lista.Add(new ProcessoItem { Nome = p.ProcessName, Pid = p.Id, MemoriaBytes = p.WorkingSet64, Threads = p.Threads.Count });
                    }
                    catch
                    {
                        // o processo terminou enquanto líamos: ignora
                    }
                }
            }
            return lista.OrderByDescending(p => p.MemoriaBytes).ToList();
        });

        Grade.ItemsSource = _processos;
        AplicarFiltro();
        TxtResumo.Text = $"{_processos.Count} processos · {Formato.Bytes(_processos.Sum(p => p.MemoriaBytes))} de memória em uso · " +
                         $"{_processos.Sum(p => p.Threads)} threads. Clique no título da coluna para ordenar.";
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
            o is ProcessoItem p && (termo.Length == 0 || p.Nome.Contains(termo, StringComparison.OrdinalIgnoreCase) || p.Pid.ToString() == termo);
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
            MessageBox.Show($"Estes processos são do sistema e não podem ser finalizados pelo Power Tunning:\n\n{string.Join(", ", criticos)}",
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
        try
        {
            using var p = Process.GetProcessById(item.Pid);
            var caminho = p.MainModule?.FileName;
            if (caminho != null) Sistema.Abrir("explorer.exe", $"/select,\"{caminho}\"");
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"Não foi possível descobrir o arquivo: {ex.Message}";
        }
    }
}
