using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class AppsView : UserControl
{
    private List<AppStore> _apps = [];
    private List<ProgramaInstalado> _programas = [];
    private bool _carregado;
    private CancellationTokenSource? _espera;   // permite "Parar de esperar" o desinstalador
    private List<Sobra> _sobras = [];
    private string _programaDasSobras = "";

    public AppsView()
    {
        InitializeComponent();
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (_carregado) return;
        _carregado = true;
        AbaStore.IsChecked = true;
        await CarregarAsync();
    }

    private bool NaStore => AbaStore.IsChecked == true;

    private void Aba_Checked(object sender, RoutedEventArgs e)
    {
        PainelSobras.Visibility = Visibility.Collapsed;   // trocar de aba fecha o painel de sobras
        var store = NaStore;
        GradeStore.Visibility = store ? Visibility.Visible : Visibility.Collapsed;
        AcoesStore.Visibility = store ? Visibility.Visible : Visibility.Collapsed;
        GradeProgramas.Visibility = store ? Visibility.Collapsed : Visibility.Visible;
        AcoesProgramas.Visibility = store ? Visibility.Collapsed : Visibility.Visible;
        AplicarFiltro();
    }

    private async void Recarregar_Click(object sender, RoutedEventArgs e) => await CarregarAsync();

    private async Task CarregarAsync()
    {
        TxtStatus.Text = "Carregando apps e programas...";
        try
        {
            _apps = await Apps.ListarAppsStoreAsync();
            _programas = await Task.Run(() => Apps.ListarProgramas());
            GradeStore.ItemsSource = _apps;
            GradeProgramas.ItemsSource = _programas;
            AplicarFiltro();
            var imagem = _apps.Count(a => a.SoNaImagem);
            TxtStatus.Text = $"{_apps.Count} apps da Store ({_apps.Count(a => a.Sugerido)} sugeridos" +
                             (imagem > 0 ? $", {imagem} só na imagem" : "") + $") · {_programas.Count} programas.";
        }
        catch (Exception ex)
        {
            TxtStatus.Text = $"Erro ao listar: {ex.Message}";
            Log.Erro($"Apps: {ex}");
        }
    }

    private void Busca_TextChanged(object sender, TextChangedEventArgs e) => AplicarFiltro();

    private void AplicarFiltro()
    {
        var termo = TxtBusca.Text.Trim();
        bool Contem(string texto) => termo.Length == 0 || texto.Contains(termo, StringComparison.OrdinalIgnoreCase);

        if (GradeStore.ItemsSource != null)
            CollectionViewSource.GetDefaultView(GradeStore.ItemsSource).Filter = o => o is AppStore a && (Contem(a.NomeAmigavel) || Contem(a.Nome));
        if (GradeProgramas.ItemsSource != null)
            CollectionViewSource.GetDefaultView(GradeProgramas.ItemsSource).Filter = o => o is ProgramaInstalado p && (Contem(p.Nome) || Contem(p.Editor));
    }

    private void MarcarSugeridos_Click(object sender, RoutedEventArgs e)
    {
        foreach (var app in _apps) app.Selecionado = app.Sugerido;
        TxtStatus.Text = $"{_apps.Count(a => a.Selecionado)} apps marcados.";
    }

    private void Desmarcar_Click(object sender, RoutedEventArgs e)
    {
        foreach (var app in _apps) app.Selecionado = false;
    }

    private async void RemoverStore_Click(object sender, RoutedEventArgs e)
    {
        var selecionados = _apps.Where(a => a.Selecionado).ToList();
        if (selecionados.Count == 0)
        {
            TxtStatus.Text = "Marque pelo menos um app.";
            return;
        }

        var lista = string.Join("\n• ", selecionados.Take(20).Select(a => a.NomeAmigavel)) + (selecionados.Count > 20 ? "\n• ..." : "");
        if (MessageBox.Show($"Remover {selecionados.Count} app(s)?\n\n• {lista}\n\nA maioria pode ser reinstalada pela Microsoft Store.",
                "Remover apps", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        AcoesStore.IsEnabled = false;
        var falhas = new List<string>();
        var soNasContas = new List<string>();   // saíram das contas, mas não da imagem do Windows
        try
        {
            var daImagem = ChkProvisionado.IsChecked == true;
            for (var i = 0; i < selecionados.Count; i++)
            {
                var app = selecionados[i];
                TxtStatus.Text = $"Removendo {i + 1} de {selecionados.Count}: {app.NomeAmigavel}...";
                var r = await Apps.RemoverAppStoreAsync(app, daImagem);
                if (!r.Removido) falhas.Add(app.NomeAmigavel);
                else if (r.FalhouNaImagem) soNasContas.Add(app.NomeAmigavel);
            }
        }
        finally
        {
            AcoesStore.IsEnabled = true;
        }

        await CarregarAsync();
        var partes = new List<string> { $"{selecionados.Count - falhas.Count} de {selecionados.Count} app(s) removido(s)." };
        if (falhas.Count > 0) partes.Add($"Não foi possível remover: {string.Join(", ", falhas)}.");
        if (soNasContas.Count > 0) partes.Add($"Não saíram da imagem do Windows (podem voltar em contas novas): {string.Join(", ", soNasContas)}.");
        if (partes.Count > 1) partes.Add("Detalhes no log.");
        TxtStatus.Text = string.Join(" ", partes);
    }

    private void GradeProgramas_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // O modo "sem janelas" só existe quando o programa registrou um (ou é MSI)
        var temSilencioso = GradeProgramas.SelectedItem is ProgramaInstalado { TemSilencioso: true };
        ChkSilencioso.IsEnabled = temSilencioso;
        if (!temSilencioso) ChkSilencioso.IsChecked = false;
    }

    private void PararEspera_Click(object sender, RoutedEventArgs e) => _espera?.Cancel();

    /// <summary>
    /// No WPF o clique direito não seleciona a linha sozinho; sem isto, o menu agiria sobre
    /// o programa que estava selecionado antes. Sobe da célula clicada até achar a linha (DataGridRow).
    /// </summary>
    private void GradeProgramas_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (LinhaClicada(e) is { } linha) linha.IsSelected = true;
    }

    /// <summary>Duplo clique numa linha abre a pasta (no cabeçalho ou na barra de rolagem, não faz nada).</summary>
    private void GradeProgramas_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (LinhaClicada(e) != null) AbrirPasta_Click(sender, e);
    }

    private static DataGridRow? LinhaClicada(MouseButtonEventArgs e)
    {
        var elemento = e.OriginalSource as DependencyObject;
        // Run/texto não fazem parte da árvore visual: começa pelo elemento visual mais próximo
        while (elemento != null && elemento is not Visual) elemento = LogicalTreeHelper.GetParent(elemento);
        while (elemento != null && elemento is not DataGridRow) elemento = VisualTreeHelper.GetParent(elemento);
        return elemento as DataGridRow;
    }

    private void AbrirPasta_Click(object sender, RoutedEventArgs e)
    {
        if (GradeProgramas.SelectedItem is not ProgramaInstalado programa)
        {
            TxtStatus.Text = "Selecione um programa na lista.";
            return;
        }

        var pasta = Apps.PastaParaAbrir(programa);
        if (pasta.Length == 0)
        {
            TxtStatus.Text = $"{programa.Nome} não informou a pasta de instalação e ela não foi achada em Program Files.";
            return;
        }
        // Aspas em volta: pastas com espaço ("C:\Program Files\...") chegam inteiras ao Explorador
        Sistema.Abrir("explorer.exe", $"\"{pasta}\"");
        TxtStatus.Text = $"Abrindo {pasta}";
    }

    private async void Desinstalar_Click(object sender, RoutedEventArgs e)
    {
        if (GradeProgramas.SelectedItem is not ProgramaInstalado programa)
        {
            TxtStatus.Text = "Selecione um programa na lista.";
            return;
        }

        var silencioso = ChkSilencioso.IsChecked == true && programa.TemSilencioso;
        var aviso = silencioso
            ? "Ele será removido sem abrir janelas."
            : "Siga as instruções na janela que vai aparecer.";
        if (MessageBox.Show($"Desinstalar \"{programa.Nome}\"?\n\n{aviso}",
                "Desinstalar", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        AcoesProgramas.IsEnabled = false;
        try
        {
            // 1) Ponto de restauração (se falhar, o técnico decide se continua)
            if (ChkPontoRestauracao.IsChecked == true)
            {
                TxtStatus.Text = "Criando ponto de restauração...";
                var ponto = await Sistema.CriarPontoRestauracaoAsync($"Power Tuning: antes de desinstalar {programa.Nome}");
                if (!ponto.Sucesso && MessageBox.Show(
                        "Não foi possível criar o ponto de restauração (a Proteção do Sistema pode estar desligada).\n\nContinuar mesmo assim?",
                        "Ponto de restauração", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                {
                    TxtStatus.Text = "Desinstalação cancelada.";
                    return;
                }
            }

            // 2) Desinstalador, esperando até ele terminar de verdade.
            //    As pistas (pasta, editor, chave) são guardadas ANTES: depois a chave Uninstall some.
            var pistas = PistasPrograma.De(programa);
            TxtStatus.Text = $"Aguardando o desinstalador de {programa.Nome}...";
            _espera = new CancellationTokenSource();
            BtnPararEspera.Visibility = Visibility.Visible;
            var r = await Apps.DesinstalarProgramaAsync(programa, silencioso, _espera.Token);
            BtnPararEspera.Visibility = Visibility.Collapsed;

            await CarregarAsync();
            TxtStatus.Text = r.Mensagem;
            if (!r.Removido) return;

            // 3) Procurar o que ficou para trás
            TxtStatus.Text = $"{r.Mensagem} Procurando sobras...";
            var sobras = await Sobras.ProcurarAsync(pistas);
            MostrarSobras(programa.Nome, sobras, r.Mensagem);
        }
        finally
        {
            BtnPararEspera.Visibility = Visibility.Collapsed;
            _espera?.Dispose();
            _espera = null;
            AcoesProgramas.IsEnabled = true;
        }
    }

    // ---------- Sobras ----------

    /// <summary>Busca manual, para programas que já foram desinstalados antes (usa o texto do filtro).</summary>
    private async void ProcurarSobras_Click(object sender, RoutedEventArgs e)
    {
        var nome = TxtBusca.Text.Trim();
        if (nome.Length == 0 && GradeProgramas.SelectedItem is ProgramaInstalado selecionado)
            nome = selecionado.Nome;
        if (nome.Length == 0)
        {
            TxtStatus.Text = "Digite no filtro o nome do programa que já foi desinstalado e clique em Procurar sobras.";
            return;
        }
        if (_programas.Any(p => p.Nome.Equals(nome, StringComparison.OrdinalIgnoreCase)))
        {
            TxtStatus.Text = $"\"{nome}\" ainda está instalado: use Desinstalar selecionado (as sobras são procuradas no fim).";
            return;
        }

        AcoesProgramas.IsEnabled = false;
        TxtStatus.Text = $"Procurando sobras de \"{nome}\"...";
        try
        {
            var sobras = await Sobras.ProcurarAsync(PistasPrograma.SoNome(nome));
            MostrarSobras(nome, sobras, "");
        }
        finally
        {
            AcoesProgramas.IsEnabled = true;
        }
    }

    private void MostrarSobras(string programa, List<Sobra> sobras, string mensagemAntes)
    {
        if (sobras.Count == 0)
        {
            TxtStatus.Text = $"{mensagemAntes} Nenhuma sobra encontrada.".Trim();
            return;
        }

        _programaDasSobras = programa;
        _sobras = sobras;
        // Cada caixinha marcada/desmarcada atualiza o total lá embaixo
        foreach (var s in _sobras) s.PropertyChanged += (_, _) => AtualizarTotalSobras();
        GradeSobras.ItemsSource = _sobras;
        TxtTituloSobras.Text = $"Sobras de {programa}: {sobras.Count} item(ns)";
        TxtStatus.Text = mensagemAntes;

        GradeProgramas.Visibility = Visibility.Collapsed;
        AcoesProgramas.Visibility = Visibility.Collapsed;
        PainelSobras.Visibility = Visibility.Visible;
        AtualizarTotalSobras();
    }

    private void AtualizarTotalSobras()
    {
        var marcados = _sobras.Where(s => s.Selecionado).ToList();
        TxtTotalSobras.Text = $"{marcados.Count} de {_sobras.Count} marcado(s) · {Formato.Bytes(marcados.Sum(s => s.Bytes))}";
    }

    private void SobrasMarcarTodos_Click(object sender, RoutedEventArgs e)
    {
        foreach (var s in _sobras) s.Selecionado = true;
    }

    private void SobrasSoAlta_Click(object sender, RoutedEventArgs e)
    {
        foreach (var s in _sobras) s.Selecionado = s.Confianca == Confianca.Alta;
    }

    private void FecharSobras_Click(object sender, RoutedEventArgs e) => FecharSobras();

    private void FecharSobras()
    {
        PainelSobras.Visibility = Visibility.Collapsed;
        GradeSobras.ItemsSource = null;
        _sobras = [];
        Aba_Checked(this, new RoutedEventArgs());   // volta a lista e os botões da aba atual
    }

    private async void ApagarSobras_Click(object sender, RoutedEventArgs e)
    {
        var marcados = _sobras.Where(s => s.Selecionado).ToList();
        if (marcados.Count == 0)
        {
            TxtStatus.Text = "Marque pelo menos um item.";
            return;
        }

        var medias = marcados.Count(s => s.Confianca == Confianca.Media);
        var aviso = medias > 0 ? $"\n\nAtenção: {medias} item(ns) de confiança Média estão marcados." : "";
        if (MessageBox.Show(
                $"Apagar {marcados.Count} sobra(s) de \"{_programaDasSobras}\" ({Formato.Bytes(marcados.Sum(s => s.Bytes))})?\n\n" +
                "Pastas e atalhos vão para a Lixeira. Registro, serviços e tarefas ganham backup e podem ser restaurados em Configurações > Desinstalações." + aviso,
                "Apagar sobras", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        PainelSobras.IsEnabled = false;
        TxtStatus.Text = $"Apagando {marcados.Count} sobra(s)...";
        try
        {
            var r = await Desinstalacoes.ApagarAsync(_programaDasSobras, marcados);
            var texto = $"{r.Apagados} sobra(s) de {_programaDasSobras} apagada(s) ({Formato.Bytes(r.Bytes)}).";
            if (r.Falhas > 0) texto += $" {r.Falhas} não saíram (arquivo em uso? detalhes no log).";
            FecharSobras();
            await CarregarAsync();
            TxtStatus.Text = texto;
        }
        finally
        {
            PainelSobras.IsEnabled = true;
        }
    }
}
