using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PowerTuning.Ajustes;
using PowerTuning.Ajustes.Catalogo;
using PowerTuning.Core;

namespace PowerTuning.Views;

/// <summary>Um ajuste + o que o interruptor mostra (ligado? ocupado?).</summary>
public class AjusteItem : Observavel
{
    public required Ajuste Modelo { get; init; }

    // Usado para agrupar a lista por categoria
    public string Categoria => Modelo.Categoria;

    public string CorRisco => Modelo.Risco switch
    {
        Risco.Seguro => "#2E75B6",
        Risco.Visual => "#607D8B",
        Risco.Moderado => "#C27000",
        _ => "#B42828",
    };

    private bool _ativo;
    public bool Ativo { get => _ativo; set => Definir(ref _ativo, value); }

    private bool _livre = true;
    public bool Livre { get => _livre; set => Definir(ref _livre, value); }
}

/// <summary>
/// Página de ajustes reutilizável: mostra só as categorias que recebe.
/// Otimizar, Privacidade e Recursos são esta mesma página com categorias diferentes
/// (veja as classes no fim do arquivo), e a tela Rede usa uma para os ajustes de rede.
/// </summary>
public partial class AjustesPagina : UserControl
{
    private readonly List<AjusteItem> _itens;
    private readonly ICollectionView _visao;
    private readonly bool _mostrarWindowsUpdate;
    private string _categoria = "Todas";
    private bool _estadosLidos;

    private static readonly CompareInfo Comparador = new CultureInfo("pt-BR").CompareInfo;

    public AjustesPagina(string titulo, string descricao, string[] categorias, bool mostrarWindowsUpdate = false)
    {
        InitializeComponent();

        TxtTitulo.Text = titulo;
        TxtDescricao.Text = descricao;
        _mostrarWindowsUpdate = mostrarWindowsUpdate;

        _itens = CatalogoAjustes.Todos
            .Where(a => categorias.Contains(a.Categoria))
            .Select(a => new AjusteItem { Modelo = a })
            .ToList();

        // A "visão" agrupa e filtra a lista sem alterar a lista original
        _visao = CollectionViewSource.GetDefaultView(_itens);
        _visao.GroupDescriptions.Add(new PropertyGroupDescription(nameof(AjusteItem.Categoria)));
        _visao.Filter = obj => obj is AjusteItem item && PassaNoFiltro(item);
        ListaAjustes.ItemsSource = _visao;

        CriarChips();
        AtualizarModoWu();
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (_estadosLidos) return;
        _estadosLidos = true;
        await LerEstadosAsync();
    }

    /// <summary>Lê no registro se cada ajuste está ligado (fora da thread da tela para não travar).</summary>
    private async Task LerEstadosAsync()
    {
        TxtStatus.Text = "Lendo o estado atual dos ajustes...";
        var estados = await Task.Run(() => _itens.Select(i => LerEstado(i.Modelo)).ToList());
        for (var i = 0; i < _itens.Count; i++) _itens[i].Ativo = estados[i];
        AtualizarResumo();
        TxtStatus.Text = "";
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

    private void AtualizarResumo() =>
        TxtResumo.Text = $"{_itens.Count} ajustes · {_itens.Count(i => i.Ativo)} ligados. " +
                         "Ao desligar, o app restaura os valores que estavam antes.";

    // ---------- Filtros ----------

    private void CriarChips()
    {
        var categorias = new List<string> { "Todas" };
        categorias.AddRange(_itens.Select(i => i.Categoria).Distinct());

        foreach (var categoria in categorias)
        {
            var total = categoria == "Todas" ? _itens.Count : _itens.Count(i => i.Categoria == categoria);
            var chip = new RadioButton
            {
                Content = $"{categoria} ({total})",
                Tag = categoria,
                GroupName = $"categorias-{TxtTitulo.Text}", // um grupo por página, senão uma desmarca a outra
                Style = (Style)FindResource("Chip"),
            };
            chip.Checked += Chip_Checked;
            PainelCategorias.Children.Add(chip);
        }
        ((RadioButton)PainelCategorias.Children[0]).IsChecked = true;

        // Com uma categoria só, os chips não ajudam em nada
        if (categorias.Count == 2) PainelCategorias.Visibility = Visibility.Collapsed;
    }

    private void Chip_Checked(object sender, RoutedEventArgs e)
    {
        _categoria = ((RadioButton)sender).Tag as string ?? "Todas";
        AplicarFiltro();
    }

    private void Busca_TextChanged(object sender, TextChangedEventArgs e)
    {
        DicaBusca.Visibility = TxtBusca.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        AplicarFiltro();
    }

    private void AplicarFiltro()
    {
        _visao.Refresh();
        var semBusca = TxtBusca.Text.Trim().Length == 0;
        CartaoWindowsUpdate.Visibility = _mostrarWindowsUpdate && semBusca && _categoria is "Todas" or "Sistema"
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private bool PassaNoFiltro(AjusteItem item)
    {
        if (_categoria != "Todas" && item.Categoria != _categoria) return false;

        var termo = TxtBusca.Text.Trim();
        if (termo.Length == 0) return true;

        // IgnoreNonSpace: "noticias" encontra "Notícias" (ignora acentos)
        bool Contem(string texto) => Comparador.IndexOf(texto, termo, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
        return Contem(item.Modelo.Nome) || Contem(item.Modelo.Descricao) || Contem(item.Modelo.Id) || Contem(item.Categoria);
    }

    // ---------- Liga/desliga ----------

    private async void Interruptor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: AjusteItem item }) return;

        // Quando o Click dispara, o binding já atualizou item.Ativo com a nova posição
        var ligar = item.Ativo;
        await AlternarAsync(item, ligar, reiniciarExplorer: true);
    }

    private async Task<int> AlternarAsync(AjusteItem item, bool ligar, bool reiniciarExplorer)
    {
        item.Livre = false;
        TxtStatus.Text = $"{(ligar ? "Ligando" : "Desligando")} \"{item.Modelo.Nome}\"...";
        try
        {
            // Task.Run: os comandos rodam fora da thread da tela, então a janela não congela
            var resultado = ligar
                ? await Task.Run(() => MotorAjustes.AplicarAsync(item.Modelo))
                : await Task.Run(() => MotorAjustes.ReverterAsync(item.Modelo));

            if (reiniciarExplorer && item.Modelo.ReiniciaExplorer)
                await Sistema.ReiniciarExplorerAsync();

            item.Ativo = await Task.Run(() => LerEstado(item.Modelo));
            TxtStatus.Text = $"\"{item.Modelo.Nome}\" {(ligar ? "ligado" : "desligado")}" +
                             (resultado.Avisos > 0 ? $" com {resultado.Avisos} aviso(s); detalhes no log." : ".");
            return resultado.Avisos;
        }
        catch (Exception ex)
        {
            item.Ativo = !ligar; // volta o interruptor, pois não funcionou
            TxtStatus.Text = $"Erro em \"{item.Modelo.Nome}\": {ex.Message}";
            Log.Erro($"Ajuste {item.Modelo.Id}: {ex}");
            return 1;
        }
        finally
        {
            item.Livre = true;
            AtualizarResumo();
        }
    }

    private async void AplicarRecomendados_Click(object sender, RoutedEventArgs e)
    {
        var pendentes = _itens.Where(i => i.Modelo.Risco == Risco.Seguro && !i.Ativo && i.Livre).ToList();
        if (pendentes.Count == 0)
        {
            TxtStatus.Text = "Todos os ajustes desta página marcados como Seguro já estão ligados.";
            return;
        }

        var resposta = MessageBox.Show(
            $"Ligar {pendentes.Count} ajustes desta página marcados como \"Seguro\"?\n\n" +
            "Criar um ponto de restauração antes? (recomendado)\n\n" +
            "Sim = criar o ponto e aplicar\nNão = aplicar sem ponto\nCancelar = não fazer nada",
            "Aplicar recomendados", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (resposta == MessageBoxResult.Cancel) return;

        PainelBotoes.IsEnabled = false;
        try
        {
            if (resposta == MessageBoxResult.Yes && !await CriarPontoAsync()) return;

            var avisos = 0;
            for (var i = 0; i < pendentes.Count; i++)
            {
                avisos += await AlternarAsync(pendentes[i], ligar: true, reiniciarExplorer: false);
                TxtStatus.Text = $"Aplicando {i + 1} de {pendentes.Count}...";
            }

            if (pendentes.Any(p => p.Modelo.ReiniciaExplorer)) await Sistema.ReiniciarExplorerAsync();

            TxtStatus.Text = $"{pendentes.Count} ajustes aplicados" + (avisos > 0 ? $" ({avisos} avisos no log)" : "") +
                             ". Alguns só valem depois de reiniciar o PC.";
        }
        finally
        {
            PainelBotoes.IsEnabled = true;
        }
    }

    // ---------- Ponto de restauração e Explorer ----------

    private async void PontoRestauracao_Click(object sender, RoutedEventArgs e)
    {
        PainelBotoes.IsEnabled = false;
        try { await CriarPontoAsync(); }
        finally { PainelBotoes.IsEnabled = true; }
    }

    private async Task<bool> CriarPontoAsync()
    {
        TxtStatus.Text = "Criando ponto de restauração (pode levar até 1 minuto)...";
        var r = await Sistema.CriarPontoRestauracaoAsync("Power Tuning - antes dos ajustes");
        if (r.Sucesso)
        {
            TxtStatus.Text = "Ponto de restauração criado.";
            return true;
        }

        TxtStatus.Text = "Não foi possível criar o ponto de restauração.";
        var continuar = MessageBox.Show(
            "Não foi possível criar o ponto de restauração. Normalmente é porque a Proteção do Sistema está " +
            "desligada no disco C: (Painel de Controle > Sistema > Proteção do Sistema).\n\n" +
            $"Detalhe: {r.Tudo}\n\nContinuar mesmo assim?",
            "Ponto de restauração", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        return continuar == MessageBoxResult.Yes;
    }

    private async void ReiniciarExplorer_Click(object sender, RoutedEventArgs e)
    {
        TxtStatus.Text = "Reiniciando o Explorer...";
        await Sistema.ReiniciarExplorerAsync();
        TxtStatus.Text = "Explorer reiniciado.";
    }

    // ---------- Windows Update ----------

    private void AtualizarModoWu()
    {
        var modo = Configuracoes.Obter("windows-update");
        TxtModoWu.Text = "Modo atual: " + (modo switch
        {
            "SoSeguranca" => "só segurança (atualizações de recurso adiadas por 1 ano)",
            "Manual" => "manual (avisa antes de baixar)",
            "Desativado" => "DESATIVADO",
            "Padrao" => "padrão do Windows",
            _ => "não alterado pelo Power Tuning",
        });
    }

    private async void ModoWu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string modo }) return;

        if (modo == "Desativado" && MessageBox.Show(
                "Desativar o Windows Update deixa o PC sem correções de segurança.\n\nContinuar?",
                "Windows Update", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        var acoes = modo switch
        {
            "SoSeguranca" => ModosWindowsUpdate.SoSeguranca(),
            "Manual" => ModosWindowsUpdate.Manual(),
            "Desativado" => ModosWindowsUpdate.Desativado(),
            _ => ModosWindowsUpdate.Padrao(),
        };

        PainelWu.IsEnabled = false;
        TxtStatus.Text = "Aplicando modo do Windows Update...";
        try
        {
            var avisos = await Task.Run(() => MotorAjustes.ExecutarAsync(acoes));
            Configuracoes.Definir("windows-update", modo);
            AtualizarModoWu();
            TxtStatus.Text = "Modo do Windows Update aplicado" + (avisos > 0 ? $" ({avisos} avisos no log)." : ".");
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"Erro: {ex.Message}";
            Log.Erro($"Windows Update {modo}: {ex}");
        }
        finally
        {
            PainelWu.IsEnabled = true;
        }
    }
}

// As páginas do menu. Cada uma é a AjustesPagina com as suas categorias.
// Elas existem como classes separadas porque o menu (NavigationView) abre as telas pelo tipo.

public class OtimizarPagina() : AjustesPagina(
    "Otimizar",
    "Desempenho, jogos, resposta do sistema e Windows Update.",
    ["Meus ajustes", "Desempenho", "Jogos", "Resposta e uso", "Sistema"],
    mostrarWindowsUpdate: true);

public class PrivacidadePagina() : AjustesPagina(
    "Privacidade",
    "Telemetria do Windows e dos programas, anúncios, histórico e recursos de IA.",
    ["Privacidade", "Telemetria de programas", "IA e Copilot"]);

public class RecursosPagina() : AjustesPagina(
    "Recursos",
    "Aparência, notificações, menu de contexto e acesso remoto.",
    ["Interface", "Notificações", "Menu de contexto", "Segurança e acesso remoto"]);
