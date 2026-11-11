using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class RedeView : UserControl
{
    private bool _carregado;

    public RedeView()
    {
        InitializeComponent();

        AbaOtimizacoes.Content = new AjustesPagina(
            "Otimizações de rede",
            "Ajustes da pilha de rede do Windows (Nagle, CTCP, IPv6, NetBIOS...).",
            ["Rede"]);
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (_carregado) return;
        _carregado = true;
        await CarregarAdaptadoresAsync();
    }

    private async void AtualizarAdaptadores_Click(object sender, RoutedEventArgs e) => await CarregarAdaptadoresAsync();

    private async Task CarregarAdaptadoresAsync()
    {
        var nomeSelecionado = (ListaAdaptadores.SelectedItem as AdaptadorInfo)?.Nome;
        var adaptadores = await Task.Run(() => Rede.ListarAdaptadores());
        ListaAdaptadores.ItemsSource = adaptadores;
        ListaAdaptadores.SelectedItem = adaptadores.FirstOrDefault(a => a.Nome == nomeSelecionado)
                                        ?? adaptadores.FirstOrDefault(a => a.Gateway.Length > 0);
    }

    // ---------- Console ----------

    private void Escrever(string texto)
    {
        TxtConsole.AppendText(texto + Environment.NewLine);
        TxtConsole.ScrollToEnd();
    }

    /// <summary>Executa um comando mostrando no console o que foi rodado e o que ele respondeu.</summary>
    private async Task RodarAsync(string programa, string argumentos)
    {
        Escrever($"> {programa} {argumentos}");
        Atendimento.Registrar($"Rede: {programa.Replace(".exe", "")} {argumentos}");
        var resultado = await ComandoRunner.ExecutarAsync(programa, argumentos);
        var texto = resultado.Tudo;
        if (string.IsNullOrWhiteSpace(texto))
            texto = resultado.Sucesso ? "(concluído)" : $"(falhou com código {resultado.CodigoSaida})";
        Escrever(texto + Environment.NewLine);
    }

    /// <summary>Trava os botões enquanto algo roda, para não disparar dois comandos juntos.</summary>
    private async Task Ocupado(Func<Task> acao)
    {
        PainelAcoes.IsEnabled = false;
        try { await acao(); }
        catch (Exception ex)
        {
            Escrever($"ERRO: {ex.Message}");
            Log.Erro($"Rede: {ex}");
        }
        finally { PainelAcoes.IsEnabled = true; }
    }

    // ---------- Ações ----------

    private async void Ping_Click(object sender, RoutedEventArgs e)
    {
        var host = TxtHost.Text.Trim();
        if (host.Length == 0) return;

        await Ocupado(async () =>
        {
            Escrever($"> ping {host}");
            using var ping = new Ping();
            for (var i = 0; i < 4; i++)
            {
                try
                {
                    var resposta = await ping.SendPingAsync(host, 2000);
                    Escrever(resposta.Status == IPStatus.Success
                        ? $"Resposta de {resposta.Address}: tempo={resposta.RoundtripTime}ms"
                        : $"Sem resposta: {resposta.Status}");
                }
                catch (PingException ex)
                {
                    Escrever($"Falha: {ex.InnerException?.Message ?? ex.Message}");
                    break;
                }
                await Task.Delay(500);
            }
            Escrever("");
        });
    }

    /// <summary>Diagnóstico em camadas (placa → roteador → internet → DNS → navegação) com veredito.</summary>
    private async void Diagnosticar_Click(object sender, RoutedEventArgs e)
    {
        await Ocupado(async () =>
        {
            Escrever("> Diagnosticar a conexão");
            var r = await DiagnosticoRede.DiagnosticarAsync(linha => Dispatcher.Invoke(() => Escrever("  " + linha)));
            Escrever((r.Funcionando ? "RESULTADO: " : "PROBLEMA: ") + r.Veredito + Environment.NewLine);
        });
    }

    // ---------- Wi-Fi salvo ----------

    private List<RedeWifi> _redesWifi = [];

    private async void ListarWifi_Click(object sender, RoutedEventArgs e)
    {
        PainelWifi.IsEnabled = false;
        TxtWifi.Text = "Lendo as redes salvas...";
        try
        {
            _redesWifi = await WifiSalvo.ListarAsync();
            GradeWifi.ItemsSource = _redesWifi;
            BtnMostrarSenhas.Content = "Mostrar senhas";
            TxtWifi.Text = _redesWifi.Count == 0
                ? "Nenhuma rede Wi-Fi salva (ou o PC não tem Wi-Fi)."
                : $"{_redesWifi.Count} rede(s) salva(s).";
        }
        catch (Exception ex)
        {
            TxtWifi.Text = $"Erro: {ex.Message}";
            Log.Erro($"Wi-Fi salvo: {ex.Message}");
        }
        finally
        {
            PainelWifi.IsEnabled = true;
            BtnMostrarSenhas.IsEnabled = BtnCopiarSenha.IsEnabled = _redesWifi.Count > 0;
        }
    }

    private void MostrarSenhas_Click(object sender, RoutedEventArgs e)
    {
        var mostrar = _redesWifi.Any(r => !r.Mostrar);
        foreach (var rede in _redesWifi) rede.Mostrar = mostrar;   // a grade atualiza sozinha (Observavel)
        BtnMostrarSenhas.Content = mostrar ? "Esconder senhas" : "Mostrar senhas";
    }

    private void CopiarSenha_Click(object sender, RoutedEventArgs e)
    {
        if (GradeWifi.SelectedItem is not RedeWifi rede)
        {
            TxtWifi.Text = "Selecione uma rede na lista.";
            return;
        }
        if (rede.Senha.Length == 0)
        {
            TxtWifi.Text = $"\"{rede.Nome}\" não tem senha salva.";
            return;
        }
        try
        {
            Clipboard.SetText(rede.Senha);
            TxtWifi.Text = $"Senha de \"{rede.Nome}\" copiada.";
        }
        catch (Exception ex)
        {
            TxtWifi.Text = $"Não foi possível copiar agora ({ex.Message}). Tente de novo.";
        }
    }

    private async void FlushDns_Click(object sender, RoutedEventArgs e) =>
        await Ocupado(() => RodarAsync("ipconfig.exe", "/flushdns"));

    private async void RenovarIp_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirmar("Renovar o IP derruba a conexão por alguns segundos (inclusive acessos remotos, como AnyDesk). Continuar?"))
            return;

        await Ocupado(async () =>
        {
            await RodarAsync("ipconfig.exe", "/release");
            await RodarAsync("ipconfig.exe", "/renew");
            await CarregarAdaptadoresAsync();
        });
    }

    private async void Winsock_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirmar("O reset do Winsock corrige problemas de conexão causados por programas que mexeram na pilha de rede. Exige reiniciar o PC depois. Continuar?"))
            return;

        await Ocupado(() => RodarAsync("netsh.exe", "winsock reset"));
    }

    private async void ResetTcpIp_Click(object sender, RoutedEventArgs e)
    {
        if (!Confirmar("Resetar a pilha TCP/IP volta as configurações de IP de todas as placas ao padrão (IPs fixos são perdidos!). Exige reiniciar o PC. Continuar?"))
            return;

        await Ocupado(() => RodarAsync("netsh.exe", "int ip reset"));
    }

    private void Abrir_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string alvo }) Sistema.Abrir(alvo);
    }

    private async void Dns_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string opcao }) return;
        if (ListaAdaptadores.SelectedItem is not AdaptadorInfo adaptador)
        {
            Escrever("Selecione um adaptador na lista primeiro.");
            return;
        }

        // Os comandos do netsh são sempre em inglês, mesmo no Windows em português
        var nome = adaptador.Nome;
        await Ocupado(async () =>
        {
            switch (opcao)
            {
                case "dhcp":
                    await RodarAsync("netsh.exe", $"interface ipv4 set dnsservers name=\"{nome}\" source=dhcp");
                    break;
                case "google":
                    await DefinirDnsAsync(nome, "8.8.8.8", "8.8.4.4");
                    break;
                case "cloudflare":
                    await DefinirDnsAsync(nome, "1.1.1.1", "1.0.0.1");
                    break;
            }
            await RodarAsync("ipconfig.exe", "/flushdns");
            await CarregarAdaptadoresAsync();
        });
    }

    private async Task DefinirDnsAsync(string adaptador, string primario, string secundario)
    {
        await RodarAsync("netsh.exe", $"interface ipv4 set dnsservers name=\"{adaptador}\" source=static address={primario} register=primary validate=no");
        await RodarAsync("netsh.exe", $"interface ipv4 add dnsservers name=\"{adaptador}\" address={secundario} index=2 validate=no");
    }

    private static bool Confirmar(string pergunta) =>
        MessageBox.Show(pergunta, "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
}
