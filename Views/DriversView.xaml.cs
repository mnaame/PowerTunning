using System.Windows;
using System.Windows.Controls;
using PowerTuning.Core;

namespace PowerTuning.Views;

/// <summary>
/// Tela Drivers: aba Windows Update (busca, compara com o instalado e instala os marcados) e aba
/// Fabricantes (ferramentas oficiais de vídeo, chipset e marcas de PC). A lógica fica em
/// Core/Drivers e Core/FerramentasFabricante; aqui só chamamos e mostramos.
/// </summary>
public partial class DriversView : UserControl
{
    private List<DriverDisponivel> _drivers = [];
    private CancellationTokenSource? _cancelamento;
    private bool _ocupado;
    private bool _fabricantesCarregados;
    private BloqueiosDrivers? _bloqueios;

    public DriversView()
    {
        InitializeComponent();
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (!_ocupado) await ConferirBloqueiosAsync();
    }

    private async void Aba_Checked(object sender, RoutedEventArgs e)
    {
        if (PainelWindowsUpdate == null) return;   // o Checked do XAML dispara antes da tela existir
        var fabricantes = AbaFabricantes.IsChecked == true;
        PainelWindowsUpdate.Visibility = fabricantes ? Visibility.Collapsed : Visibility.Visible;
        PainelFabricantes.Visibility = fabricantes ? Visibility.Visible : Visibility.Collapsed;
        if (fabricantes && !_fabricantesCarregados) await CarregarFabricantesAsync();
    }

    // ---------- Bloqueios ----------

    private async Task ConferirBloqueiosAsync()
    {
        _bloqueios = await Task.Run(Drivers.ConferirBloqueios);
        CartaoBloqueio.Visibility = _bloqueios.Algum ? Visibility.Visible : Visibility.Collapsed;
        if (_bloqueios.ServicoDesativado)
        {
            TxtBloqueioTitulo.Text = "O Windows Update está desativado";
            TxtBloqueio.Text = "Com o serviço desativado, a busca de drivers não funciona. Escolha outro modo do Windows Update " +
                               "(\"Manual\" ou \"Padrão do Windows\") em Otimizar > Sistema e volte aqui.";
            BtnResolverBloqueio.Content = "Ir para Otimizar";
        }
        else if (_bloqueios.AjusteSemDrivers)
        {
            TxtBloqueioTitulo.Text = "O ajuste \"Windows Update não troca drivers\" está ligado";
            TxtBloqueio.Text = "Ele faz o Windows Update deixar os drivers de fora, então a busca pode voltar vazia. " +
                               "Se ele foi ligado de propósito (um driver do Windows Update dava problema), use a aba Fabricantes.";
            BtnResolverBloqueio.Content = "Desligar o ajuste";
        }
    }

    private async void ResolverBloqueio_Click(object sender, RoutedEventArgs e)
    {
        if (_bloqueios is not { } b) return;
        if (b.ServicoDesativado)
        {
            MainWindow.IrPara(typeof(OtimizarPagina));
            return;
        }

        if (MessageBox.Show(
                "Desligar o ajuste \"Windows Update não troca drivers\"?\n\n" +
                "O Windows Update volta a oferecer drivers (aqui e nas atualizações automáticas). " +
                "Dá para ligar de novo em Otimizar > Sistema.",
                "Drivers", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        BtnResolverBloqueio.IsEnabled = false;
        try
        {
            await Task.Run(Drivers.LiberarDriversNoWindowsUpdateAsync);
            Escrever("Ajuste \"Windows Update não troca drivers\" desligado.");
        }
        catch (Exception ex)
        {
            Log.Erro($"Drivers: desligar o ajuste: {ex.Message}");
            Escrever($"Não foi possível desligar o ajuste: {ex.Message}");
        }
        finally
        {
            BtnResolverBloqueio.IsEnabled = true;
        }
        await ConferirBloqueiosAsync();
    }

    // ---------- Windows Update ----------

    private async void Procurar_Click(object sender, RoutedEventArgs e)
    {
        Ocupar(true, podeCancelar: true);
        TxtStatus.Text = "Procurando no Windows Update...";
        try
        {
            // A linha chega de outra thread; Dispatcher.Invoke manda o texto para a thread da tela
            var r = await Drivers.BuscarAsync(l => Dispatcher.Invoke(() => Escrever(l)), _cancelamento!.Token);
            if (r.Erro != null)
            {
                TxtStatus.Text = r.Erro;
                Escrever(r.Erro);
                return;
            }

            _drivers = r.Drivers;
            Grade.ItemsSource = _drivers;
            var marcados = _drivers.Count(d => d.Marcado);
            TxtStatus.Text = _drivers.Count == 0
                ? "Nenhum driver pendente no Windows Update. Para vídeo e chipset, veja a aba Fabricantes."
                : $"{_drivers.Count} driver(s) oferecido(s), {marcados} marcado(s). Os desmarcados têm o motivo na coluna Aviso.";
            Escrever(TxtStatus.Text);
        }
        catch (Exception ex)
        {
            Log.Erro($"Drivers: procurar: {ex.Message}");
            TxtStatus.Text = $"Erro ao procurar: {ex.Message}";
        }
        finally
        {
            Ocupar(false);
        }
    }

    private async void Instalar_Click(object sender, RoutedEventArgs e)
    {
        var escolhidos = _drivers.Where(d => d.Marcado).ToList();
        if (escolhidos.Count == 0)
        {
            TxtStatus.Text = "Marque pelo menos um driver.";
            return;
        }

        // Confirmação com a lista, e um alerta extra para o que veio desmarcado e o técnico marcou
        var arriscados = escolhidos.Where(d => d.Aviso.Length > 0).ToList();
        var texto = $"Instalar {escolhidos.Count} driver(s) pelo Windows Update?\n\n" +
                    string.Join("\n", escolhidos.Select(d => $"• {d.Aparelho}: {d.AtualCompleto}  →  {d.NovoCompleto}")) +
                    "\n\nAntes, o app cria um ponto de restauração.";
        if (arriscados.Count > 0)
            texto += "\n\nATENÇÃO:\n" + string.Join("\n", arriscados.Select(d => $"• {d.Aparelho}: {d.AvisoDetalhe}"));
        if (MessageBox.Show(texto, "Instalar drivers", MessageBoxButton.YesNo,
                arriscados.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        Ocupar(true, podeCancelar: false);
        try
        {
            // Ponto de restauração: se falhar (proteção do sistema desligada, por exemplo), o técnico decide
            TxtStatus.Text = "Criando ponto de restauração...";
            Escrever("Criando ponto de restauração...");
            var ponto = await Sistema.CriarPontoRestauracaoAsync("Power Tuning - antes de atualizar drivers");
            if (ponto.Sucesso)
                Escrever("Ponto de restauração criado.");
            else if (MessageBox.Show(
                         "Não foi possível criar o ponto de restauração (a Proteção do Sistema pode estar desligada).\n\n" +
                         "Continuar mesmo assim? Se um driver der problema, ainda dá para usar \"Reverter driver\" no Gerenciador de Dispositivos.",
                         "Instalar drivers", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            {
                TxtStatus.Text = "Instalação cancelada (sem ponto de restauração).";
                return;
            }

            TxtStatus.Text = "Instalando...";
            BtnCancelar.IsEnabled = true;
            var r = await Drivers.InstalarAsync(escolhidos,
                l => Dispatcher.Invoke(() => Escrever(l)),
                etapa => Dispatcher.Invoke(() => MostrarEtapa(etapa)),
                _cancelamento!.Token);

            TxtStatus.Text = r.Cancelado
                ? $"Cancelado. {r.Instalados} instalado(s) antes de cancelar."
                : $"{r.Instalados} instalado(s), {r.Falhas} com falha.{(r.PrecisaReiniciar ? " Reinicie o PC para terminar." : "")}";
            Escrever(TxtStatus.Text);
            if (r.Instalados > 0)
                Escrever("Se algum aparelho parar de funcionar: Gerenciador de Dispositivos > aparelho > Propriedades > Driver > Reverter driver " +
                         "(ou o ponto de restauração).");

            if (r.PrecisaReiniciar && MessageBox.Show(
                    "O Windows pediu para reiniciar para terminar a instalação dos drivers.\n\nReiniciar agora? (salve o que estiver aberto)",
                    "Drivers", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                Log.Info("Drivers: reiniciando o PC a pedido do técnico.");
                await ComandoRunner.ExecutarAsync("shutdown.exe", "/r /t 10 /c \"Power Tuning: reiniciando para terminar a instalação dos drivers.\"");
            }
        }
        catch (Exception ex)
        {
            Log.Erro($"Drivers: instalar: {ex.Message}");
            TxtStatus.Text = $"Erro na instalação: {ex.Message}";
        }
        finally
        {
            Ocupar(false);
        }
    }

    /// <summary>
    /// Durante a INSTALAÇÃO o Cancelar fica travado: interromper o Windows no meio da troca de um
    /// driver pode deixar o aparelho sem driver. Na conferência e no download dá para cancelar.
    /// </summary>
    private void MostrarEtapa(EtapaDrivers etapa)
    {
        BtnCancelar.IsEnabled = etapa != EtapaDrivers.Instalando;
        TxtStatus.Text = etapa switch
        {
            EtapaDrivers.Conferindo => "Conferindo os drivers no Windows Update...",
            EtapaDrivers.Baixando => "Baixando...",
            _ => "Instalando (não dá para cancelar agora: interromper pode deixar o aparelho sem driver)...",
        };
    }

    private void Gerenciador_Click(object sender, RoutedEventArgs e) => Sistema.Abrir("devmgmt.msc");

    // ---------- Fabricantes ----------

    private async Task CarregarFabricantesAsync()
    {
        _fabricantesCarregados = true;
        TxtFabricantes.Text = "Verificando o hardware e os programas instalados...";
        try
        {
            var lista = await FerramentasFabricante.ListarAsync();
            ListaFerramentas.ItemsSource = lista;
            TxtFabricantes.Text = lista.Count == 0
                ? "Nenhuma ferramenta de fabricante para este PC (placa de vídeo e fabricante não reconhecidos). Use a aba Windows Update."
                : "O Windows Update costuma ter drivers de vídeo e chipset mais antigos. Para eles, use o programa oficial da marca, sugerido pelo hardware deste PC.";
        }
        catch (Exception ex)
        {
            _fabricantesCarregados = false;
            Log.Erro($"Drivers: fabricantes: {ex.Message}");
            TxtFabricantes.Text = $"Erro ao verificar o hardware: {ex.Message}";
        }
    }

    private async void InstalarFerramenta_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not FerramentaFabricante f || f.IdWinget == null) return;
        if (MessageBox.Show($"Instalar o {f.Nome} pelo winget?\n\n{f.Motivo}.\n\nÉ o programa oficial do fabricante; depois de instalado, abra-o para atualizar os drivers.",
                "Drivers", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        Ocupar(true, podeCancelar: true);
        try
        {
            Escrever($"> winget install {f.IdWinget}");
            var codigo = await FerramentasFabricante.InstalarAsync(f, l => Dispatcher.Invoke(() => Escrever(l)), _cancelamento!.Token);
            Escrever(codigo == 0 ? $"{f.Nome} instalado. Clique em Abrir para procurar os drivers." : $"O winget terminou com código {codigo}.");
        }
        catch (Exception ex)
        {
            Log.Erro($"Drivers: instalar {f.Nome}: {ex.Message}");
            Escrever($"Erro: {ex.Message}");
        }
        finally
        {
            Ocupar(false);
        }
    }

    private void AbrirFerramenta_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is FerramentaFabricante f) FerramentasFabricante.Abrir(f);
    }

    private void SiteFerramenta_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is FerramentaFabricante f) Sistema.Abrir(f.Site);
    }

    // ---------- Comum ----------

    private void Cancelar_Click(object sender, RoutedEventArgs e) => _cancelamento?.Cancel();

    /// <summary>Trava os botões enquanto algo roda (regra 4 do projeto). Só o Cancelar fica livre, quando pode.</summary>
    private void Ocupar(bool ocupado, bool podeCancelar = false)
    {
        _ocupado = ocupado;
        if (ocupado)
        {
            _cancelamento = new CancellationTokenSource();
        }
        else
        {
            _cancelamento?.Dispose();
            _cancelamento = null;
        }

        BtnProcurar.IsEnabled = !ocupado;
        BtnInstalar.IsEnabled = !ocupado && _drivers.Count > 0;
        BtnResolverBloqueio.IsEnabled = !ocupado;
        BtnCancelar.IsEnabled = ocupado && podeCancelar;
        Grade.IsEnabled = !ocupado;
        ListaFerramentas.IsEnabled = !ocupado;
    }

    private void Escrever(string texto)
    {
        // O winget desenha barras de progresso com estes caracteres: não servem no console
        if (texto.Trim().Trim('█', '▒', '-', '\\', '|', '/').Length == 0) return;
        TxtConsole.AppendText(texto + Environment.NewLine);
        TxtConsole.ScrollToEnd();
    }
}
