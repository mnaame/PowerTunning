using System.Diagnostics;
using System.ServiceProcess;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PowerTuning.Ajustes;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class InicioView : UserControl
{
    // DispatcherTimer roda o código na thread da interface, então pode mexer na tela direto
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly MonitorDesempenho _monitor = new();
    private bool _lendo;         // evita duas leituras ao mesmo tempo, se uma demorar mais de 1 s
    private int _segundos;
    private bool _infoFixaCarregada;

    public InicioView()
    {
        InitializeComponent();
        _timer.Tick += async (_, _) => await AtualizarAoVivoAsync();
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        _timer.Start();
        try
        {
            // A pontuação é recalculada sempre que o Início aparece: ajustes podem ter
            // sido ligados ou desligados nas outras telas
            await AtualizarPontuacaoAsync();
            await AtualizarPontosAsync();
            await AtualizarContagensAsync();

            if (_infoFixaCarregada) return;
            _infoFixaCarregada = true;
            await CarregarHardwareAsync();
        }
        catch (Exception ex)
        {
            Log.Erro($"Início: {ex}");
        }
    }

    private void Tela_Unloaded(object sender, RoutedEventArgs e) => _timer.Stop();

    /// <summary>Botões que levam a outra tela: o Tag tem o tipo da tela (ex.: typeof(ReparoView)).</summary>
    private void IrPara_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: Type tela }) MainWindow.IrPara(tela);
    }

    // ---------- 1. Pontuação ----------

    private async Task AtualizarPontuacaoAsync()
    {
        var resultado = await Task.Run(Pontuacao.Calcular);

        Anel.Valor = resultado.Percentual;
        Anel.Classificacao = resultado.Classificacao;
        TxtAtivos.Text = $"Otimizações ativas: {resultado.Ativos} / {resultado.Total}";

        EtiquetaGanho.Visibility = resultado.GanhoPossivel > 0 ? Visibility.Visible : Visibility.Collapsed;
        TxtGanho.Text = $"Ganho possível: +{resultado.GanhoPossivel} pts";

        TxtFrase.Text = resultado.Classificacao switch
        {
            "Excelente" => "Este PC já está com quase todos os ajustes seguros e moderados ligados.",
            "Bom" => "Este PC está bem ajustado. Escolha um domínio ao lado para ver o que ainda falta.",
            _ => "Ainda há vários ajustes seguros desligados. Escolha um domínio ao lado para começar.",
        };

        foreach (var nota in resultado.Dominios)
        {
            var (texto, barra) = nota.Dominio switch
            {
                Dominio.Desempenho => (TxtDesempenho, BarraDesempenho),
                Dominio.Privacidade => (TxtPrivacidade, BarraPrivacidade),
                _ => (TxtUsabilidade, BarraUsabilidade),
            };
            texto.Text = $"{nota.Dominio}: {nota.Percentual}%";
            barra.Value = nota.Percentual;
        }
    }

    // ---------- 2. Pontos de atenção ----------

    /// <summary>
    /// Verificações rápidas (reinício pendente, Windows sem suporte, disco cheio, inicialização pesada...).
    /// Rodam de novo sempre que o Início aparece: o técnico pode ter resolvido algo em outra tela.
    /// </summary>
    private async Task AtualizarPontosAsync()
    {
        var pontos = await Task.Run(PontosDeAtencao.Verificar);

        ListaPontos.ItemsSource = pontos;
        TxtPontosResumo.Text = pontos.Count == 0 ? "" : $"{pontos.Count} para revisar";
        TxtSemPontos.Text = "Nada a apontar nas verificações rápidas. As telas Hardware e Segurança fazem a conferência completa.";
        TxtSemPontos.Visibility = pontos.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>O Core devolve só o nome da tela (ele não conhece as Views); aqui o nome vira o tipo.</summary>
    private void PontoAtencao_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string destino }) return;

        var tela = destino switch
        {
            "Hardware" => typeof(HardwareView),
            "Limpeza" => typeof(LimpezaView),
            "Inicializacao" => typeof(InicializacaoView),
            "Seguranca" => typeof(SegurancaView),
            "Reparo" => typeof(ReparoView),
            _ => null,
        };
        if (tela != null) MainWindow.IrPara(tela);
    }

    // ---------- 3. Ao vivo ----------

    private async Task AtualizarAoVivoAsync()
    {
        if (_lendo) return;
        _lendo = true;
        try
        {
            var leitura = await Task.Run(_monitor.Ler);

            TxtCpuValor.Text = $"{leitura.Cpu:0}%";
            TxtCpuDetalhe.Text = $"{Environment.ProcessorCount} threads · ligado há {SistemaInfo.TempoLigado()}";
            GraficoCpu.Adicionar(leitura.Cpu);

            TxtRamValor.Text = $"{leitura.Ram}%";
            TxtRamDetalhe.Text = $"{Formato.Bytes(leitura.RamEmUso)} em uso";
            GraficoRam.Adicionar(leitura.Ram);

            TxtDiscoValor.Text = $"{leitura.Disco:0}%";
            GraficoDisco.Adicionar(leitura.Disco);

            TxtRedeValor.Text = $"↓ {Formato.Bytes(leitura.RecebidoPorSegundo)}/s";
            TxtRedeDetalhe.Text = $"↑ {Formato.Bytes(leitura.EnvioPorSegundo)}/s enviados";
            GraficoRede.Adicionar(leitura.RecebidoPorSegundo + leitura.EnvioPorSegundo);

            // As contagens mudam devagar: basta atualizar a cada 10 segundos
            if (++_segundos % 10 == 0) await AtualizarContagensAsync();
        }
        catch (Exception ex)
        {
            Log.Erro($"Início (ao vivo): {ex.Message}");
        }
        finally
        {
            _lendo = false;
        }
    }

    // ---------- 4. Sistema ----------

    private async Task AtualizarContagensAsync()
    {
        var (programas, processos, servicos) = await Task.Run(() =>
        {
            // Process e ServiceController seguram recursos do Windows: Dispose em cada um
            var listaProcessos = Process.GetProcesses();
            var totalProcessos = listaProcessos.Length;
            foreach (var p in listaProcessos) p.Dispose();

            var listaServicos = ServiceController.GetServices();
            var totalServicos = listaServicos.Length;
            foreach (var s in listaServicos) s.Dispose();

            return (Apps.ListarProgramas().Count, totalProcessos, totalServicos);
        });

        TxtQtdProgramas.Text = programas.ToString();
        TxtQtdProcessos.Text = processos.ToString();
        TxtQtdServicos.Text = servicos.ToString();
    }

    // ---------- 5. Hardware ----------

    private async Task CarregarHardwareAsync()
    {
        TxtWindows.Text = SistemaInfo.VersaoWindows();
        TxtBuild.Text = SistemaInfo.BuildWindows();
        TxtComputador.Text = Environment.MachineName;
        TxtLigado.Text = $"Usuário {Environment.UserName}";
        TxtCpu.Text = SistemaInfo.NomeProcessador();
        TxtRam.Text = Formato.Bytes(SistemaInfo.Memoria().Total);
        ListaDiscos.ItemsSource = SistemaInfo.Discos();

        // WMI e rede podem demorar: rodamos fora da thread da interface (Task.Run)
        // para a janela não "congelar". O await volta para a interface ao terminar.
        TxtResumoHardware.Text = await Task.Run(SistemaInfo.ResumoHardware);
        TxtGpu.Text = await Task.Run(SistemaInfo.PlacasDeVideo);
        TxtPlacaMae.Text = await Task.Run(SistemaInfo.PlacaMae);
        TxtBios.Text = await Task.Run(SistemaInfo.Bios);
        TxtIp.Text = await Task.Run(Rede.IpPrincipal);
    }
}
