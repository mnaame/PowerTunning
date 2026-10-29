using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PowerTuning.Ajustes;
using PowerTuning.Ajustes.Catalogo;
using PowerTuning.Core;
using SymbolRegular = Wpf.Ui.Controls.SymbolRegular;

namespace PowerTuning.Views;

/// <summary>Um ajuste + o que o interruptor mostra (ligado? ocupado?).</summary>
public class AjusteItem : Observavel
{
    public required Ajuste Modelo { get; init; }

    // Usado para agrupar a lista por categoria
    public string Categoria => Modelo.Categoria;

    /// <summary>Ícone do cartão. Um nome digitado errado no catálogo vira a engrenagem, em vez de dar erro.</summary>
    public SymbolRegular Simbolo =>
        Enum.TryParse<SymbolRegular>(Modelo.IconeFinal, out var simbolo) ? simbolo : SymbolRegular.Settings20;

    public bool ValePontos => Pontuacao.Pontos(Modelo.Risco) > 0;
    public string PontosTexto => $"+{Pontuacao.Pontos(Modelo.Risco)} pts";

    private bool _ativo;
    public bool Ativo { get => _ativo; set => Definir(ref _ativo, value); }

    private bool _livre = true;
    public bool Livre { get => _livre; set => Definir(ref _livre, value); }

    // Tem valor original guardado (o Power Tuning ligou e ainda não desfez)
    private bool _temBackup;
    public bool TemBackup { get => _temBackup; set => Definir(ref _temBackup, value); }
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
    private Preset _preset = Preset.Recomendado;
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

        // Nome de ícone digitado errado no catálogo vira engrenagem na tela; o log avisa qual foi
        foreach (var item in _itens.Where(i => !Enum.IsDefined(typeof(SymbolRegular), i.Modelo.IconeFinal)))
            Log.Erro($"Ícone inexistente no ajuste {item.Modelo.Id}: {item.Modelo.IconeFinal}");

        // A "visão" agrupa e filtra a lista sem alterar a lista original
        _visao = CollectionViewSource.GetDefaultView(_itens);
        _visao.GroupDescriptions.Add(new PropertyGroupDescription(nameof(AjusteItem.Categoria)));
        _visao.Filter = obj => obj is AjusteItem item && PassaNoFiltro(item);
        ListaAjustes.ItemsSource = _visao;

        CriarChips();
        CriarPresets();
        AtualizarModoWu();
        AtualizarCabecalho();
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (_estadosLidos) return;
        _estadosLidos = true;
        TxtHardware.Text = await Task.Run(SistemaInfo.ResumoHardware);
        await LerEstadosAsync();
    }

    /// <summary>Lê no registro se cada ajuste está ligado (fora da thread da tela para não travar).</summary>
    private async Task LerEstadosAsync()
    {
        TxtStatus.Text = "Lendo o estado atual dos ajustes...";
        var estados = await Task.Run(() => _itens.Select(i => (LerEstado(i.Modelo), Backup.Existe(i.Modelo.Id))).ToList());
        for (var i = 0; i < _itens.Count; i++) (_itens[i].Ativo, _itens[i].TemBackup) = estados[i];
        AtualizarCabecalho();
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

    // ---------- Cabeçalho ----------

    /// <summary>Recalcula a nota e os números do cabeçalho. Chamado sempre que um ajuste muda.</summary>
    private void AtualizarCabecalho()
    {
        var (percentual, ganho) = Pontuacao.Nota(_itens.Select(i => (i.Modelo, i.Ativo)));
        Anel.Valor = percentual;
        Anel.Classificacao = Pontuacao.Classificar(percentual);

        TxtAtivos.Text = $"Ativos: {_itens.Count(i => i.Ativo)} / {_itens.Count}";
        EtiquetaGanho.Visibility = ganho > 0 ? Visibility.Visible : Visibility.Collapsed;
        TxtGanho.Text = $"Ganho: +{ganho} pts";

        TxtRecomendado.Text = $"Recomendado: {_itens.Count(i => i.Modelo.Risco == Risco.Seguro && !i.Ativo)}";
        TxtRestauracoes.Text = $"Restaurações: {_itens.Count(i => i.TemBackup)}";
        BtnAplicar.Content = $"Aplicar {_preset.Abreviado()} ({PendentesDoPreset().Count})";
    }

    /// <summary>Os três botões Rec. / Seguro / Avanç. São RadioButtons: só um fica marcado.</summary>
    private void CriarPresets()
    {
        var dicas = new Dictionary<Preset, string>
        {
            [Preset.Recomendado] = "Só os ajustes Seguros.",
            [Preset.Seguro] = "Seguros e Visuais (aparência).",
            [Preset.Avancado] = "Seguros e Moderados. Leia os avisos amarelos antes de aplicar.",
        };

        foreach (var preset in Enum.GetValues<Preset>())
        {
            var botao = new RadioButton
            {
                Content = preset.Abreviado(),
                Tag = preset,
                ToolTip = dicas[preset] + " Ajustes de Cuidado nunca entram em preset.",
                GroupName = $"presets-{TxtTitulo.Text}",
                Style = (Style)FindResource("Chip"),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                IsChecked = preset == _preset,
            };
            botao.Checked += (_, _) =>
            {
                _preset = preset;
                AtualizarCabecalho();
            };
            PainelPresets.Children.Add(botao);
        }
    }

    private List<AjusteItem> PendentesDoPreset() =>
        _itens.Where(i => Pontuacao.EntraNoPreset(i.Modelo.Risco, _preset) && !i.Ativo && i.Livre).ToList();

    /// <summary>Trava (ou libera) os botões que mexem em vários ajustes de uma vez.</summary>
    private void TravarLote(bool travar)
    {
        PainelLote.IsEnabled = !travar;
        PainelFerramentas.IsEnabled = !travar;
    }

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

    private void Busca_TextChanged(object sender, TextChangedEventArgs e) => AplicarFiltro();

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

            (item.Ativo, item.TemBackup) = await Task.Run(() => (LerEstado(item.Modelo), Backup.Existe(item.Modelo.Id)));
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
            AtualizarCabecalho();
        }
    }

    private async void RestaurarItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: AjusteItem item })
            await AlternarAsync(item, ligar: false, reiniciarExplorer: true);
    }

    // ---------- Em lote: Aplicar, Visualizar, Reverter ----------

    private async void Aplicar_Click(object sender, RoutedEventArgs e)
    {
        var pendentes = PendentesDoPreset();
        if (pendentes.Count == 0)
        {
            TxtStatus.Text = $"Todos os ajustes do preset {_preset.Abreviado()} desta página já estão ligados.";
            return;
        }

        var resposta = MessageBox.Show(
            $"Ligar {pendentes.Count} ajustes desta página (preset {_preset.Abreviado()})?\n\n" +
            "Criar um ponto de restauração antes? (recomendado)\n\n" +
            "Sim = criar o ponto e aplicar\nNão = aplicar sem ponto\nCancelar = não fazer nada",
            "Aplicar ajustes", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (resposta == MessageBoxResult.Cancel) return;

        TravarLote(true);
        try
        {
            if (resposta == MessageBoxResult.Yes && !await CriarPontoAsync()) return;
            await AlternarVariosAsync(pendentes, ligar: true);
        }
        finally
        {
            TravarLote(false);
        }
    }

    private void Visualizar_Click(object sender, RoutedEventArgs e)
    {
        var pendentes = PendentesDoPreset();
        if (pendentes.Count == 0)
        {
            MessageBox.Show($"Nada a aplicar: todos os ajustes do preset {_preset.Abreviado()} desta página já estão ligados.",
                "Visualizar", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        // Lista longa não cabe na caixa de mensagem: mostra os 25 primeiros e o total
        var linhas = pendentes.Take(25).Select(i => $"• {i.Modelo.Nome} ({i.Modelo.RiscoTexto})").ToList();
        if (pendentes.Count > 25) linhas.Add($"... e mais {pendentes.Count - 25}.");

        MessageBox.Show(
            $"O botão \"Aplicar {_preset.Abreviado()}\" vai ligar {pendentes.Count} ajustes:\n\n" + string.Join("\n", linhas),
            "Visualizar", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void Reverter_Click(object sender, RoutedEventArgs e)
    {
        var alterados = _itens.Where(i => i.TemBackup && i.Livre).ToList();
        if (alterados.Count == 0)
        {
            TxtStatus.Text = "Nenhum ajuste desta página foi ligado pelo Power Tuning. Nada a reverter.";
            return;
        }

        if (MessageBox.Show(
                $"Desfazer {alterados.Count} ajustes desta página ligados pelo Power Tuning?\n\n" +
                "Os valores que estavam antes serão restaurados.",
                "Reverter", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        TravarLote(true);
        try { await AlternarVariosAsync(alterados, ligar: false); }
        finally { TravarLote(false); }
    }

    private async Task AlternarVariosAsync(List<AjusteItem> itens, bool ligar)
    {
        var avisos = 0;
        for (var i = 0; i < itens.Count; i++)
        {
            avisos += await AlternarAsync(itens[i], ligar, reiniciarExplorer: false);
            TxtStatus.Text = $"{(ligar ? "Aplicando" : "Revertendo")} {i + 1} de {itens.Count}...";
        }

        // O Explorer é reiniciado uma vez só, no fim, e não a cada ajuste
        if (itens.Any(p => p.Modelo.ReiniciaExplorer)) await Sistema.ReiniciarExplorerAsync();

        TxtStatus.Text = $"{itens.Count} ajustes {(ligar ? "aplicados" : "revertidos")}" +
                         (avisos > 0 ? $" ({avisos} avisos no log)" : "") +
                         ". Alguns só valem depois de reiniciar o PC.";
    }

    // ---------- Ponto de restauração e Explorer ----------

    private async void PontoRestauracao_Click(object sender, RoutedEventArgs e)
    {
        TravarLote(true);
        try { await CriarPontoAsync(); }
        finally { TravarLote(false); }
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
            "SoSeguranca" => "só segurança (fica na versão atual do Windows e recebe as correções mensais)",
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
            Atendimento.Registrar($"Windows Update: modo \"{((Button)sender).Content}\"");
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
    "Desempenho, jogos, resposta do sistema, energia e Windows Update.",
    ["Meus ajustes", "Desempenho", "Jogos", "Resposta e uso", "Energia", "Sistema"],
    mostrarWindowsUpdate: true);

public class PrivacidadePagina() : AjustesPagina(
    "Privacidade",
    "Telemetria do Windows e dos programas, anúncios, histórico e recursos de IA.",
    ["Privacidade", "Telemetria de programas", "IA e Copilot"]);

public class RecursosPagina() : AjustesPagina(
    "Recursos",
    "Aparência, notificações, menu de contexto e acesso remoto.",
    ["Interface", "Notificações", "Menu de contexto", "Segurança e acesso remoto"]);
