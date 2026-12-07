using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class ReparoView : UserControl
{
    private CancellationTokenSource? _cancelamento;

    // Script do reset do Windows Update: renomeia (não apaga) para poder voltar se precisar
    private const string ScriptResetWu = """
        $servicos = 'wuauserv','cryptSvc','bits','msiserver'
        foreach ($s in $servicos) { Write-Output "Parando $s..."; Stop-Service -Name $s -Force -ErrorAction SilentlyContinue }
        $data = Get-Date -Format 'yyyyMMdd-HHmmss'
        foreach ($p in "$env:SystemRoot\SoftwareDistribution", "$env:SystemRoot\System32\catroot2") {
            if (Test-Path $p) { Rename-Item -Path $p -NewName ((Split-Path $p -Leaf) + ".old-$data") -ErrorAction Continue; Write-Output "Renomeado: $p" }
        }
        foreach ($s in $servicos) { Write-Output "Iniciando $s..."; Start-Service -Name $s -ErrorAction SilentlyContinue }
        Write-Output 'Pronto. Tente o Windows Update novamente.'
        """;

    public ReparoView()
    {
        InitializeComponent();
    }

    private async void Executar_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tarefa }) return;

        if (tarefa == "reset-wu" && MessageBox.Show(
                "Resetar os componentes do Windows Update?\n\nO histórico de atualizações exibido nas Configurações será zerado (as atualizações instaladas continuam).",
                "Resetar Windows Update", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        if (tarefa == "bateria")
        {
            var arquivo = Path.Combine(Path.GetTempPath(), "powertunning-bateria.html");
            var r = await ComandoRunner.ExecutarAsync("powercfg.exe", $"/batteryreport /output \"{arquivo}\"");
            if (r.Sucesso && File.Exists(arquivo)) Sistema.Abrir(arquivo);
            else Escrever("Relatório de bateria indisponível (este PC provavelmente não tem bateria).");
            return;
        }

        (string Programa, string Argumentos, Encoding? Codificacao) comando = tarefa switch
        {
            "dism-scan" => ("dism.exe", "/Online /Cleanup-Image /ScanHealth", null),
            "dism-restore" => ("dism.exe", "/Online /Cleanup-Image /RestoreHealth", null),
            "dism-cleanup" => ("dism.exe", "/Online /Cleanup-Image /StartComponentCleanup", null),
            "sfc" => ("sfc.exe", "/scannow", Encoding.Unicode), // o SFC escreve em UTF-16
            "chkdsk" => ("chkdsk.exe", "C: /scan", null),
            // /O = a otimização certa para cada tipo de disco (TRIM no SSD, desfragmentar no HD);
            // /U mostra o andamento em %, que vira a barra de progresso; /V traz o relatório no fim
            "otimizar" => ("defrag.exe", $"{UnidadeDoSistema()} /O /U /V", null),
            "reset-wu" => ("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " +
                                             Convert.ToBase64String(Encoding.Unicode.GetBytes(ScriptResetWu)), null),
            _ => ("", "", null),
        };
        if (comando.Programa.Length == 0) return;

        var titulo = ((Button)sender).Content?.ToString() ?? tarefa;
        Atendimento.Registrar($"Reparo: {titulo}");
        await ExecutarAoVivoAsync(comando.Programa, comando.Argumentos, comando.Codificacao, titulo);
    }

    // ---------- Soluções rápidas ----------

    /// <summary>
    /// Cada solução: a pergunta de confirmação e a função do Core que resolve.
    /// Um "dicionário" liga o Tag do botão à solução, sem precisar de um if para cada uma.
    /// </summary>
    private static readonly Dictionary<string, (string Pergunta, Func<Action<string>, Task<ResultadoSolucao>> Executar)> Solucoes = new()
    {
        ["fila-impressao"] = ("Destravar a fila de impressão?\n\nO serviço de impressão é reiniciado e TODOS os documentos esperando na fila são apagados " +
                              "(o cliente manda imprimir de novo). Impressoras e drivers continuam instalados.",
                              SolucoesRapidas.LimparFilaImpressaoAsync),
        ["audio"] = ("Reiniciar os serviços de áudio?\n\nO som para por um ou dois segundos em todos os programas.",
                     SolucoesRapidas.ReiniciarAudioAsync),
        ["relogio"] = ("Sincronizar o relógio com o servidor de hora da internet?\n\nSe o serviço Horário do Windows estiver desativado, ele volta para Manual (o padrão).",
                       SolucoesRapidas.AcertarRelogioAsync),
        ["loja"] = ("Reparar a Loja da Microsoft?\n\nA Loja é registrada de novo para esta conta e o cache dela é limpo. No fim o Windows abre a Loja sozinho. " +
                    "Se a Loja tiver sido removida, ela é baixada de novo (precisa de internet).",
                    SolucoesRapidas.RepararLojaAsync),
        ["chkdsk-boot"] = ("Agendar o CHKDSK completo (chkdsk C: /f) para o próximo reinício?\n\nEle roda antes do Windows abrir e pode levar de 5 minutos (SSD) " +
                           "a mais de 1 hora (HD grande). O PC não pode ser desligado durante a verificação.",
                           SolucoesRapidas.AgendarChkdskAsync),
    };

    private async void SolucaoRapida_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string chave } botao || !Solucoes.TryGetValue(chave, out var solucao)) return;
        var titulo = botao.Content?.ToString() ?? chave;
        if (MessageBox.Show(solucao.Pergunta, titulo, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        PainelReparo.IsEnabled = false;
        BarraProgresso.IsIndeterminate = true;
        TxtProgresso.Text = $"{titulo}...";
        Escrever($"> {titulo}");
        try
        {
            // A linha chega de outra thread; Dispatcher.Invoke leva o texto para a thread da tela
            var r = await solucao.Executar(linha => Dispatcher.Invoke(() => Escrever(linha)));
            Escrever((r.Sucesso ? "OK: " : "ATENÇÃO: ") + r.Mensagem + Environment.NewLine);
            TxtProgresso.Text = r.Sucesso ? $"{titulo}: concluído." : $"{titulo}: não deu certo (detalhes no console).";
        }
        catch (Exception ex)
        {
            Escrever($"Erro: {ex.Message}{Environment.NewLine}");
            TxtProgresso.Text = "Erro.";
            Log.Erro($"{titulo}: {ex}");
        }
        finally
        {
            PainelReparo.IsEnabled = true;
            BarraProgresso.IsIndeterminate = false;
        }
    }

    private async Task ExecutarAoVivoAsync(string programa, string argumentos, Encoding? codificacao, string titulo)
    {
        _cancelamento = new CancellationTokenSource();
        PainelReparo.IsEnabled = false;
        BtnCancelar.IsEnabled = true;
        BarraProgresso.IsIndeterminate = true;
        TxtProgresso.Text = $"Executando: {titulo}...";
        Escrever($"> {programa} {(programa == "powershell.exe" ? "(script de reset do Windows Update)" : argumentos)}");

        try
        {
            var codigo = await ComandoRunner.ExecutarAoVivoAsync(programa, argumentos,
                linha => Dispatcher.Invoke(() => ReceberLinha(linha)), codificacao, _cancelamento.Token);
            Escrever(codigo == 0 ? "Concluído com sucesso.\n" : $"Terminou com código {codigo}.\n");
            TxtProgresso.Text = $"{titulo}: terminou (código {codigo}).";
        }
        catch (Exception ex)
        {
            Escrever($"Erro: {ex.Message}");
            TxtProgresso.Text = "Erro.";
        }
        finally
        {
            PainelReparo.IsEnabled = true;
            BtnCancelar.IsEnabled = false;
            BarraProgresso.IsIndeterminate = false;
            BarraProgresso.Value = 0;
            _cancelamento = null;
        }
    }

    /// <summary>Linhas com porcentagem viram barra de progresso em vez de encher o console.</summary>
    private void ReceberLinha(string linha)
    {
        var porcento = Regex.Match(linha, @"(\d{1,3}(?:[.,]\d)?)\s?%");
        if (porcento.Success && linha.Length < 120)
        {
            if (double.TryParse(porcento.Groups[1].Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var valor))
            {
                BarraProgresso.IsIndeterminate = false;
                BarraProgresso.Value = Math.Clamp(valor, 0, 100);
            }
            TxtProgresso.Text = linha.Trim(' ', '[', ']', '=');
            return;
        }
        Escrever(linha);
    }

    private void Cancelar_Click(object sender, RoutedEventArgs e) => _cancelamento?.Cancel();

    /// <summary>"C:" (ou a letra em que o Windows está instalado).</summary>
    private static string UnidadeDoSistema() => (Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\").TrimEnd('\\');

    private async void BackupFormatacao_Click(object sender, RoutedEventArgs e)
    {
        var opcoes = new OpcoesBackup(ChkBkDrivers.IsChecked == true, ChkBkWifi.IsChecked == true,
                                      ChkBkProgramas.IsChecked == true, ChkBkChave.IsChecked == true);
        if (!opcoes.Drivers && !opcoes.Wifi && !opcoes.Programas && !opcoes.Chave)
        {
            Escrever("Marque pelo menos um item do backup.");
            return;
        }

        // OpenFolderDialog: a janela "Selecionar pasta" do Windows (existe no WPF desde o .NET 8)
        var escolha = new Microsoft.Win32.OpenFolderDialog { Title = "Onde salvar o backup? (de preferência no pendrive)" };
        if (escolha.ShowDialog() != true) return;
        var destino = escolha.FolderName;

        var raizSistema = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
        if (destino.StartsWith(raizSistema, StringComparison.OrdinalIgnoreCase) && MessageBox.Show(
                $"A pasta escolhida fica no {raizSistema.TrimEnd('\\')}, o disco que vai ser formatado: o backup seria apagado junto.\n\nContinuar mesmo assim?",
                "Backup antes de formatar", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        // Os drivers de placa de vídeo sozinhos passam de 1 GB; num PC com AMD/NVIDIA o total costuma ficar entre 2 e 4 GB
        try
        {
            var livre = new DriveInfo(Path.GetPathRoot(destino)!).AvailableFreeSpace;
            if (opcoes.Drivers && livre < 5L * 1024 * 1024 * 1024 && MessageBox.Show(
                    $"O destino tem só {Formato.Bytes(livre)} livres. Os drivers costumam ocupar de 2 a 4 GB (o da placa de vídeo é o maior).\n\nContinuar mesmo assim?",
                    "Backup antes de formatar", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
        }
        catch { /* unidade de rede: não dá para medir, segue */ }

        if (opcoes.Wifi && MessageBox.Show(
                "As senhas das redes Wi-Fi (e a chave do Windows, se marcada) ficam em texto legível nessa pasta.\n\n" +
                "Guarde o pendrive com cuidado e apague a pasta depois de restaurar. Continuar?",
                "Backup antes de formatar", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        _cancelamento = new CancellationTokenSource();
        PainelReparo.IsEnabled = false;
        BtnCancelar.IsEnabled = true;
        BarraProgresso.IsIndeterminate = true;
        TxtProgresso.Text = "Fazendo o backup antes de formatar...";
        try
        {
            var r = await BackupFormatacao.FazerAsync(destino, opcoes, linha => Dispatcher.Invoke(() => ReceberLinha(linha)), _cancelamento.Token);
            Escrever($"Backup salvo em {r.Pasta}");
            Escrever($"Salvo: {(r.Feitos.Count > 0 ? string.Join(", ", r.Feitos) : "nada")}." +
                     (r.Falhas.Count > 0 ? $" Não deu: {string.Join(", ", r.Falhas)}." : "") + "\n");
            TxtProgresso.Text = "Backup concluído.";
            Sistema.Abrir(r.Pasta);
        }
        catch (Exception ex)
        {
            Escrever($"Erro no backup: {ex.Message}");
            Log.Erro($"Backup antes de formatar: {ex}");
            TxtProgresso.Text = "Erro.";
        }
        finally
        {
            PainelReparo.IsEnabled = true;
            BtnCancelar.IsEnabled = false;
            BarraProgresso.IsIndeterminate = false;
            _cancelamento = null;
        }
    }

    private void Abrir_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string alvo }) return;
        var partes = alvo.Split(' ', 2);
        Sistema.Abrir(partes[0], partes.Length > 1 ? partes[1] : null);
    }

    private void Escrever(string texto)
    {
        TxtConsole.AppendText(texto + Environment.NewLine);
        TxtConsole.ScrollToEnd();
    }
}
