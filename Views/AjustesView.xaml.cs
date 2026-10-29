using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using IgorTune.Ajustes;
using IgorTune.Core;

namespace IgorTune.Views;

/// <summary>Um ajuste + se ele está ligado agora (o que o interruptor mostra).</summary>
public class AjusteItem : Observavel
{
    public required Ajuste Modelo { get; init; }

    private bool _ativo;
    public bool Ativo { get => _ativo; set => Definir(ref _ativo, value); }
}

public class GrupoAjustes
{
    public required string Categoria { get; init; }
    public required List<AjusteItem> Itens { get; init; }
}

public partial class AjustesView : UserControl
{
    public AjustesView()
    {
        InitializeComponent();
        Carregar();
    }

    private void Carregar()
    {
        // GroupBy agrupa os ajustes do catálogo pela Categoria
        ListaGrupos.ItemsSource = CatalogoAjustes.Todos
            .GroupBy(a => a.Categoria)
            .Select(grupo => new GrupoAjustes
            {
                Categoria = grupo.Key,
                Itens = grupo.Select(a => new AjusteItem { Modelo = a, Ativo = LerEstado(a) }).ToList(),
            })
            .ToList();
    }

    private static bool LerEstado(Ajuste ajuste)
    {
        try { return MotorAjustes.EstaAplicado(ajuste); }
        catch (Exception ex)
        {
            Log.Erro($"Ler estado {ajuste.Id}: {ex.Message}");
            return false;
        }
    }

    private void Interruptor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: AjusteItem item }) return;

        // Quando o Click dispara, o binding já atualizou item.Ativo com a nova posição
        var ligar = item.Ativo;
        try
        {
            if (ligar) MotorAjustes.Aplicar(item.Modelo);
            else MotorAjustes.Reverter(item.Modelo);

            TxtStatus.Text = $"\"{item.Modelo.Nome}\" {(ligar ? "ativado" : "desativado")}.";
        }
        catch (Exception ex)
        {
            item.Ativo = !ligar; // volta o interruptor, pois não funcionou
            TxtStatus.Text = $"Erro em \"{item.Modelo.Nome}\": {ex.Message}";
            Log.Erro($"Ajuste {item.Modelo.Id}: {ex}");
        }
    }

    private void Recarregar_Click(object sender, RoutedEventArgs e)
    {
        Carregar();
        TxtStatus.Text = "Estado lido novamente do registro.";
    }

    private async void ReiniciarExplorer_Click(object sender, RoutedEventArgs e)
    {
        TxtStatus.Text = "Reiniciando o Explorer...";
        await ComandoRunner.ExecutarAsync("taskkill.exe", "/f /im explorer.exe");
        await Task.Delay(2500);

        // Normalmente o Windows reabre o Explorer sozinho; se não reabrir, abrimos nós
        if (Process.GetProcessesByName("explorer").Length == 0)
            Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });

        TxtStatus.Text = "Explorer reiniciado.";
    }
}
