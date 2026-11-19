using System.Windows;
using System.Windows.Controls;
using PowerTuning.Core;
using SymbolRegular = Wpf.Ui.Controls.SymbolRegular;

namespace PowerTuning.Views;

/// <summary>Um número da fotografia, do jeito que o cartão mostra.</summary>
public record IndicadorTela(SymbolRegular Icone, string Titulo, string Valor, string Detalhe, bool Alerta = false);

/// <summary>Uma linha do histórico.</summary>
public record ItemHistorico(SessaoAtendimento Sessao, bool TemDepois, string Resumo);

public partial class AtendimentoView : UserControl
{
    // Tempo máximo esperando o Windows gravar a medição do boot depois de reiniciar
    private static readonly TimeSpan EsperaBoot = TimeSpan.FromMinutes(5);

    private CancellationTokenSource? _esperaBoot;
    private SessaoAtendimento? _resultadoAberto; // atendimento encerrado mostrado no PainelResultado
    private bool _finalizando;

    public AtendimentoView()
    {
        InitializeComponent();
    }

    // O evento pode vir de outra thread (ex.: um ajuste aplicado em Task.Run).
    // Dispatcher.BeginInvoke "agenda" a atualização na thread da tela.
    private void AoMudarAtendimento() => Dispatcher.BeginInvoke(Atualizar);

    /// <summary>
    /// Cancela a inscrição no evento estático ao sair da tela. Sem isso, o evento (que vive enquanto o app
    /// vive) seguraria esta tela, e a janela inteira, na memória depois de fechada, com o app em segundo plano.
    /// </summary>
    private void Tela_Unloaded(object sender, RoutedEventArgs e) => Atendimento.Mudou -= AoMudarAtendimento;

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        Atendimento.Mudou -= AoMudarAtendimento; // Loaded pode vir mais de uma vez: nunca inscrever em dobro
        Atendimento.Mudou += AoMudarAtendimento;
        Atualizar();

        // O app foi aberto pela tarefa agendada depois de reiniciar: mede o boot e finaliza sozinho
        if (App.ContinuarAtendimento && Atendimento.Atual?.ReinicioEm != null)
        {
            App.ContinuarAtendimento = false;
            await FinalizarAsync(esperarBoot: true);
        }
    }

    private void Atualizar()
    {
        var sessao = Atendimento.Atual;
        var mostrandoResultado = _resultadoAberto != null && sessao == null;

        PainelNovo.Visibility = sessao == null && !mostrandoResultado ? Visibility.Visible : Visibility.Collapsed;
        PainelAtivo.Visibility = sessao != null ? Visibility.Visible : Visibility.Collapsed;
        PainelResultado.Visibility = mostrandoResultado ? Visibility.Visible : Visibility.Collapsed;

        if (sessao == null)
        {
            if (!mostrandoResultado) AtualizarHistorico();
            return;
        }

        TxtCliente2.Text = sessao.Cliente;
        TxtDetalhesSessao.Text = (sessao.Os.Length > 0 ? $"OS {sessao.Os} · " : "") +
                                 $"iniciado em {sessao.Inicio:dd/MM/yyyy} às {sessao.Inicio:HH:mm}" +
                                 (sessao.ReinicioEm is { } r ? $" · PC reiniciado às {r:HH:mm}" : "");
        TxtObservacoes2.Text = sessao.Observacoes.Length > 0 ? $"Reclamação: {sessao.Observacoes}" : "";
        TxtObservacoes2.Visibility = sessao.Observacoes.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        BtnFinalizar.Content = sessao.ReinicioEm != null ? "Medir o boot e finalizar" : "Finalizar e medir o depois";

        if (Atendimento.Antes() is { } antes) ListaIndicadores.ItemsSource = Indicadores(antes);

        var acoes = Atendimento.Acoes();

        // Roteiro: cada etapa com quantas ações já foram feitas nela
        var roteiro = ResumoAtendimento.Roteiro(acoes);
        ListaRoteiro.ItemsSource = roteiro;
        TxtRoteiroResumo.Text = $"{roteiro.Count(e => e.Feita)} de {roteiro.Count(e => e.Quantidade >= 0)} etapas com ações";

        // Mais recentes no topo
        acoes.Reverse();
        ListaAcoes.ItemsSource = acoes;
        TxtTituloAcoes.Text = $"Ações registradas ({acoes.Count})";
        TxtSemAcoes.Visibility = acoes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void AtualizarHistorico()
    {
        var itens = Atendimento.Historico().Select(a => new ItemHistorico(
            a.Sessao,
            a.TemDepois,
            string.Join(" · ", new[]
            {
                a.Sessao.Os.Length > 0 ? $"OS {a.Sessao.Os}" : "",
                a.Sessao.Situacao,
                a.Sessao.Observacoes,
            }.Where(t => t.Length > 0)))).ToList();

        ListaHistorico.ItemsSource = itens;
        TxtSemHistorico.Visibility = itens.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Transforma a fotografia nos cartões da tela.</summary>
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

    // ---------- Início ----------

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

    // ---------- Fim ----------

    private async void Finalizar_Click(object sender, RoutedEventArgs e)
    {
        if (Atendimento.Atual is not { } sessao || _finalizando) return;

        // Já reiniciou neste atendimento: só falta medir
        if (sessao.ReinicioEm != null)
        {
            await FinalizarAsync(esperarBoot: true);
            return;
        }

        var escolha = MessageBox.Show(
            "Como medir o DEPOIS?\n\n" +
            "Sim = Reiniciar e medir o boot (recomendado)\n" +
            "     O PC reinicia em 10 segundos. Na volta, o Power Tuning abre sozinho,\n" +
            "     espera o Windows medir o boot e finaliza o atendimento.\n" +
            "     Salve e feche os arquivos abertos antes.\n\n" +
            "Não = Medir agora, sem reiniciar\n" +
            "     O tempo de boot fica sem comparação.\n\n" +
            "Cancelar = voltar",
            "Finalizar atendimento", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);

        if (escolha == MessageBoxResult.No) await FinalizarAsync(esperarBoot: false);
        else if (escolha == MessageBoxResult.Yes) await ReiniciarAsync();
    }

    private async Task ReiniciarAsync()
    {
        try
        {
            MostrarFinalizando("Agendando a volta do app e reiniciando em 10 segundos...", podePular: false);
            await Atendimento.ReiniciarParaMedirBootAsync();
        }
        catch (Exception ex)
        {
            EsconderFinalizando();
            MessageBox.Show($"Não foi possível preparar o reinício:\n\n{ex.Message}\n\nUse \"Não\" (medir agora) ou reinicie manualmente " +
                            "e depois clique em Finalizar.", "Reiniciar", MessageBoxButton.OK, MessageBoxImage.Warning);
            Log.Erro($"Reiniciar para medir o boot: {ex}");
        }
    }

    /// <summary>
    /// Tira o DEPOIS e encerra. Com esperarBoot, antes espera (até 5 min) o Windows gravar
    /// a medição do boot feito depois do reinício; o botão "Medir sem esperar" pula a espera.
    /// </summary>
    private async Task FinalizarAsync(bool esperarBoot)
    {
        if (Atendimento.Atual is not { } sessao || _finalizando) return;
        _finalizando = true;
        try
        {
            if (esperarBoot && sessao.ReinicioEm is { } reinicio)
            {
                MostrarFinalizando("Aguardando o Windows registrar o tempo de boot. Ele faz isso de 1 a 3 minutos " +
                                   "depois de ligar; o app espera até 5 minutos.", podePular: true);
                _esperaBoot = new CancellationTokenSource();
                var medido = await Fotografia.AguardarBootAsync(reinicio, EsperaBoot, _esperaBoot.Token);
                if (!medido) Atendimento.Registrar("O Windows não registrou o tempo de boot a tempo");
            }

            MostrarFinalizando("Tirando a fotografia DEPOIS...", podePular: false);
            var progresso = new Progress<string>(passo => TxtFinalizando.Text = $"Fotografia DEPOIS: {passo}");
            var encerrada = await Atendimento.FinalizarAsync(progresso);
            AbrirResultado(encerrada);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Não foi possível finalizar:\n\n{ex.Message}", "Atendimento", MessageBoxButton.OK, MessageBoxImage.Error);
            Log.Erro($"Finalizar atendimento: {ex}");
        }
        finally
        {
            _finalizando = false;
            EsconderFinalizando();
        }
    }

    private void MedirSemEsperar_Click(object sender, RoutedEventArgs e) => _esperaBoot?.Cancel();

    private void MostrarFinalizando(string texto, bool podePular)
    {
        TxtFinalizando.Text = texto;
        PainelFinalizando.Visibility = Visibility.Visible;
        BtnMedirSemEsperar.Visibility = podePular ? Visibility.Visible : Visibility.Collapsed;
        PainelBotoesAtivo.IsEnabled = false;
    }

    private void EsconderFinalizando()
    {
        PainelFinalizando.Visibility = Visibility.Collapsed;
        PainelBotoesAtivo.IsEnabled = true;
    }

    // ---------- Resultado ----------

    private void AbrirResultado(SessaoAtendimento sessao)
    {
        var antes = Atendimento.LerFotografia(sessao.Pasta, "antes");
        var depois = Atendimento.LerFotografia(sessao.Pasta, "depois");
        if (antes == null || depois == null) return;

        _resultadoAberto = sessao;
        TxtResultadoCliente.Text = $"Resultado: {sessao.Cliente}";
        TxtResultadoDetalhe.Text = (sessao.Os.Length > 0 ? $"OS {sessao.Os} · " : "") +
                                   $"{sessao.Inicio:dd/MM/yyyy HH:mm} até {sessao.Fim:HH:mm} · " +
                                   $"{Atendimento.LerAcoes(sessao.Pasta).Count(a => !ResumoAtendimento.EhInterna(a))} ações registradas";
        ListaComparacao.ItemsSource = Comparacao.Comparar(antes, depois);
        TxtResultadoStatus.Visibility = Visibility.Collapsed;   // o aviso do atendimento anterior não vale para este

        Atualizar();
        Rolagem.ScrollToTop();
    }

    private void VerResultado_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ItemHistorico item }) AbrirResultado(item.Sessao);
    }

    private void FecharResultado_Click(object sender, RoutedEventArgs e)
    {
        _resultadoAberto = null;
        Atualizar();
    }

    /// <summary>Refaz o relatório antes de abrir: assim ele pega os dados da empresa mais recentes.</summary>
    private void AbrirRelatorio_Click(object sender, RoutedEventArgs e)
    {
        if (_resultadoAberto is not { } sessao) return;
        try
        {
            Sistema.Abrir(Relatorio.Gerar(sessao));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Não foi possível gerar o relatório:\n\n{ex.Message}", "Relatório", MessageBoxButton.OK, MessageBoxImage.Error);
            Log.Erro($"Relatório: {ex}");
        }
    }

    private void AbrirPastaResultado_Click(object sender, RoutedEventArgs e)
    {
        if (_resultadoAberto is { } sessao) Sistema.Abrir(sessao.Pasta);
    }

    /// <summary>Gera o PDF pelo Edge (sem abrir janela) e mostra o arquivo selecionado no Explorer.</summary>
    private async void SalvarPdf_Click(object sender, RoutedEventArgs e)
    {
        if (_resultadoAberto is not { } sessao) return;
        PainelBotoesResultado.IsEnabled = false;
        MostrarStatusResultado("Gerando o PDF...");
        try
        {
            if (await Relatorio.SalvarPdfAsync(sessao) is { } pdf)
            {
                MostrarStatusResultado($"PDF salvo: {pdf}");
                // /select abre a pasta já com o arquivo marcado, pronto para arrastar para o WhatsApp ou e-mail
                Sistema.Abrir("explorer.exe", $"/select,\"{pdf}\"");
            }
            else
            {
                MostrarStatusResultado("O Microsoft Edge não está instalado neste PC. Abra o relatório e use Ctrl + P → \"Salvar como PDF\".");
            }
        }
        catch (Exception ex)
        {
            MostrarStatusResultado(ex.Message);
            Log.Erro($"Salvar PDF: {ex}");
        }
        finally
        {
            PainelBotoesResultado.IsEnabled = true;
        }
    }

    private void CopiarWhatsApp_Click(object sender, RoutedEventArgs e)
    {
        if (_resultadoAberto is not { } sessao) return;
        var antes = Atendimento.LerFotografia(sessao.Pasta, "antes");
        var depois = Atendimento.LerFotografia(sessao.Pasta, "depois");
        if (antes == null || depois == null) return;

        var texto = ResumoAtendimento.ParaWhatsApp(sessao, antes, depois, Atendimento.LerAcoes(sessao.Pasta),
            Configuracoes.Obter(Relatorio.ChaveEmpresa) ?? "", Configuracoes.Obter(Relatorio.ChaveContato) ?? "");
        try
        {
            // A Área de Transferência é o "Ctrl + C" do Windows: depois é só colar (Ctrl + V) na conversa
            Clipboard.SetText(texto);
            MostrarStatusResultado("Resumo copiado. Cole (Ctrl + V) na conversa do cliente no WhatsApp; os *asteriscos* viram negrito lá.");
        }
        catch (Exception ex)
        {
            // Outro programa pode estar segurando a Área de Transferência naquele instante
            MostrarStatusResultado($"Não foi possível copiar agora ({ex.Message}). Tente de novo.");
            Log.Erro($"Copiar resumo: {ex.Message}");
        }
    }

    private void MostrarStatusResultado(string texto)
    {
        TxtResultadoStatus.Text = texto;
        TxtResultadoStatus.Visibility = Visibility.Visible;
    }

    // ---------- Roteiro e anotação manual ----------

    private void EtapaRoteiro_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string destino }) return;
        // A etapa "Serviço manual" não tem tela: leva ao campo de anotação
        if (destino.Length == 0) TxtAnotacao.Focus();
        else MainWindow.IrPara(destino);
    }

    private void Anotar_Click(object sender, RoutedEventArgs e) => Anotar();

    private void TxtAnotacao_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) Anotar();
    }

    private void Anotar()
    {
        if (TxtAnotacao.Text.Trim().Length == 0)
        {
            TxtAnotacao.Focus();
            return;
        }
        Atendimento.Anotar(TxtAnotacao.Text);   // o evento Mudou atualiza a lista sozinho
        TxtAnotacao.Text = "";
    }

    // ---------- Pastas e cancelar ----------

    private void AbrirPasta_Click(object sender, RoutedEventArgs e)
    {
        if (Atendimento.Atual is { } sessao) Sistema.Abrir(sessao.Pasta);
    }

    private void AbrirPastaHistorico_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ItemHistorico item }) Sistema.Abrir(item.Sessao.Pasta);
    }

    private void Cancelar_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Encerrar este atendimento sem gerar relatório?\n\nA pasta com a fotografia e as ações fica guardada.",
                "Cancelar atendimento", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            Atendimento.Cancelar();
    }
}
