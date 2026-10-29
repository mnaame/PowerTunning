using System.Windows;
using System.Windows.Controls;
using PowerTuning.Core;
using SymbolRegular = Wpf.Ui.Controls.SymbolRegular;

namespace PowerTuning.Views;

/// <summary>Um número da fotografia, do jeito que o cartão mostra.</summary>
public record IndicadorTela(SymbolRegular Icone, string Titulo, string Valor, string Detalhe, bool Alerta = false);

public partial class AtendimentoView : UserControl
{
    public AtendimentoView()
    {
        InitializeComponent();

        // O evento pode vir de outra thread (ex.: um ajuste aplicado em Task.Run).
        // Dispatcher.BeginInvoke "agenda" a atualização na thread da tela.
        Atendimento.Mudou += () => Dispatcher.BeginInvoke(Atualizar);
    }

    private void Tela_Loaded(object sender, RoutedEventArgs e) => Atualizar();

    private void Atualizar()
    {
        var sessao = Atendimento.Atual;
        PainelNovo.Visibility = sessao == null ? Visibility.Visible : Visibility.Collapsed;
        PainelAtivo.Visibility = sessao == null ? Visibility.Collapsed : Visibility.Visible;
        if (sessao == null) return;

        TxtCliente2.Text = sessao.Cliente;
        TxtDetalhesSessao.Text = (sessao.Os.Length > 0 ? $"OS {sessao.Os} · " : "") +
                                 $"iniciado em {sessao.Inicio:dd/MM/yyyy} às {sessao.Inicio:HH:mm}";
        TxtObservacoes2.Text = sessao.Observacoes.Length > 0 ? $"Reclamação: {sessao.Observacoes}" : "";
        TxtObservacoes2.Visibility = sessao.Observacoes.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

        if (Atendimento.Antes() is { } antes) ListaIndicadores.ItemsSource = Indicadores(antes);

        // Mais recentes no topo
        var acoes = Atendimento.Acoes();
        acoes.Reverse();
        ListaAcoes.ItemsSource = acoes;
        TxtTituloAcoes.Text = $"Ações registradas ({acoes.Count})";
        TxtSemAcoes.Visibility = acoes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Transforma a fotografia nos cartões da tela. A Fase 2B reaproveita isto para o DEPOIS.</summary>
    public static List<IndicadorTela> Indicadores(Fotografia f)
    {
        var lista = new List<IndicadorTela>();

        if (f.BootSegundos is { } boot)
            lista.Add(new(SymbolRegular.Timer20, "Tempo de boot", $"{boot:0.#} s",
                f.BootRecente ? $"medido em {f.BootData:dd/MM HH:mm}" : $"medida antiga ({f.BootData:dd/MM/yyyy})",
                Alerta: !f.BootRecente));
        else
            lista.Add(new(SymbolRegular.Timer20, "Tempo de boot", "—", "o Windows não registrou", Alerta: true));

        lista.Add(new(SymbolRegular.Ram20, "Memória em uso", $"{f.RamUsoPercentual}%",
            $"{Formato.Bytes(f.RamEmUsoBytes)} de {Formato.Bytes(f.RamTotalBytes)}", Alerta: f.RamUsoPercentual >= 80));
        lista.Add(new(SymbolRegular.TaskListLtr20, "Processos", f.Processos.ToString(),
            $"{f.ServicosRodando} de {f.Servicos} serviços rodando"));
        lista.Add(new(SymbolRegular.Power20, "Inicialização", $"{f.InicializacaoAtivos} ativos",
            $"de {f.InicializacaoTotal} programas", Alerta: f.InicializacaoAtivos >= 10));

        var livre = f.DiscoTotalBytes > 0 ? 100.0 * f.DiscoLivreBytes / f.DiscoTotalBytes : 0;
        lista.Add(new(SymbolRegular.HardDrive20, "Espaço livre no C:", Formato.Bytes(f.DiscoLivreBytes),
            $"{livre:0}% de {Formato.Bytes(f.DiscoTotalBytes)}", Alerta: livre < 15));
        lista.Add(new(SymbolRegular.Broom20, "Lixo encontrado", Formato.Bytes(f.LixoBytes), "temporários, caches e relatórios"));

        var discosRuins = f.Discos.Where(d => d.Saude != "OK").ToList();
        lista.Add(new(SymbolRegular.HardDrive20, "Saúde dos discos",
            f.Discos.Count == 0 ? "—" : discosRuins.Count == 0 ? "OK" : discosRuins[0].Saude,
            f.Discos.Count == 0 ? "não informada" : string.Join(" · ", f.Discos.Select(d => $"{d.Tipo} {d.Saude}".Trim())),
            Alerta: discosRuins.Count > 0));

        lista.Add(new(SymbolRegular.Shield20, "Segurança", $"{f.SegurancaOk} de {f.SegurancaTotal} OK",
            f.SegurancaAtencao.Count == 0 ? "nada a apontar" : string.Join("; ", f.SegurancaAtencao),
            Alerta: f.SegurancaAtencao.Count > 0));

        lista.Add(new(SymbolRegular.Gauge20, "Pontuação de otimização", $"{f.Pontuacao}%",
            $"{f.Classificacao} · {f.AjustesAtivos} de {f.AjustesTotal} ajustes ativos"));

        return lista;
    }

    private async void Iniciar_Click(object sender, RoutedEventArgs e)
    {
        if (TxtCliente.Text.Trim().Length == 0)
        {
            MessageBox.Show("Informe o nome do cliente.", "Novo atendimento", MessageBoxButton.OK, MessageBoxImage.Information);
            TxtCliente.Focus();
            return;
        }

        BtnIniciar.IsEnabled = false;
        PainelProgresso.Visibility = Visibility.Visible;
        // Progress<T> pega o texto vindo de outra thread e entrega na thread da tela
        var progresso = new Progress<string>(passo => TxtProgresso.Text = passo);
        try
        {
            await Atendimento.IniciarAsync(TxtCliente.Text, TxtOs.Text, TxtObservacoes.Text, progresso);
            TxtCliente.Text = TxtOs.Text = TxtObservacoes.Text = "";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Não foi possível iniciar o atendimento:\n\n{ex.Message}", "Atendimento",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Log.Erro($"Iniciar atendimento: {ex}");
        }
        finally
        {
            BtnIniciar.IsEnabled = true;
            PainelProgresso.Visibility = Visibility.Collapsed;
        }
    }

    private void AbrirPasta_Click(object sender, RoutedEventArgs e)
    {
        if (Atendimento.Atual is { } sessao) Sistema.Abrir(sessao.Pasta);
    }

    private void Cancelar_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Encerrar este atendimento sem gerar relatório?\n\nA pasta com a fotografia e as ações fica guardada.",
                "Cancelar atendimento", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            Atendimento.Cancelar();
    }
}
