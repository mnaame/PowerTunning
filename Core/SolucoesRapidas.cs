using System.Diagnostics;
using System.Globalization;
using System.ServiceProcess;

namespace PowerTuning.Core;

/// <summary>Resultado de uma solução rápida: deu certo ou não, e a frase para o técnico.</summary>
public record ResultadoSolucao(bool Sucesso, string Mensagem);

/// <summary>
/// Consertos rápidos dos chamados mais comuns de suporte: impressora com fila travada, som que
/// sumiu, relógio errado, Loja da Microsoft que não abre e CHKDSK completo no próximo reinício.
/// Cada um usa só ferramentas do próprio Windows, escreve o que está fazendo em "linha" (o console
/// da tela) e fica registrado no atendimento. A confirmação com o técnico é feita pela tela.
/// </summary>
public static class SolucoesRapidas
{
    private static readonly TimeSpan EsperaServico = TimeSpan.FromSeconds(25);

    // =====================================================================
    //  Fila de impressão travada
    // =====================================================================

    /// <summary>A pasta onde o Windows guarda os documentos esperando para imprimir.</summary>
    public static string PastaFilaImpressao => Path.Combine(Environment.SystemDirectory, @"spool\PRINTERS");

    /// <summary>
    /// Para o serviço de impressão (Spooler), apaga os documentos presos na fila e liga de novo.
    /// É o que resolve o "documento travado que não sai nem cancela". Os documentos da fila se perdem
    /// (o cliente manda imprimir de novo); impressoras e drivers continuam instalados.
    /// </summary>
    public static async Task<ResultadoSolucao> LimparFilaImpressaoAsync(Action<string> linha)
    {
        using var spooler = new ServiceController("Spooler");
        if (spooler.StartType == ServiceStartMode.Disabled)
            return new(false, "O serviço de impressão (Spooler) está desativado. Ative em Serviços (inicialização Automática) e tente de novo.");

        linha("Parando o serviço de impressão (Spooler)...");
        await PararAsync(spooler);

        var documentos = Directory.Exists(PastaFilaImpressao)
            ? Directory.GetFiles(PastaFilaImpressao, "*.SPL").Length
            : 0;
        linha($"Apagando {documentos} documento(s) da fila em {PastaFilaImpressao}...");
        var r = await Task.Run(() => Limpeza.LimparPasta(PastaFilaImpressao, "*"));

        linha("Ligando o serviço de impressão...");
        await IniciarAsync(spooler);

        var mensagem = documentos == 0
            ? "A fila já estava vazia; o serviço de impressão foi reiniciado. Se a impressora continua parada, confira o cabo/Wi-Fi dela e se está \"Offline\" em Configurações > Impressoras."
            : $"Fila destravada: {documentos} documento(s) removido(s) e serviço reiniciado. Peça para o cliente mandar imprimir de novo.";
        if (r.Falhas > 0) mensagem += $" ({r.Falhas} arquivo(s) não saíram; reinicie o PC se a fila voltar a travar.)";
        Atendimento.Registrar($"Reparo: fila de impressão destravada ({documentos} documento(s) removido(s))");
        return new(true, mensagem);
    }

    // =====================================================================
    //  Som
    // =====================================================================

    /// <summary>
    /// Reinicia os dois serviços de áudio do Windows. Resolve o "ícone do som com X" e o som que
    /// some depois de trocar fone/HDMI. Programas tocando som param por um segundo.
    /// O Audiosrv depende do AudioEndpointBuilder: para na ordem Audiosrv → Builder e liga ao contrário.
    /// </summary>
    public static async Task<ResultadoSolucao> ReiniciarAudioAsync(Action<string> linha)
    {
        using var audio = new ServiceController("Audiosrv");
        using var construtor = new ServiceController("AudioEndpointBuilder");
        if (audio.StartType == ServiceStartMode.Disabled || construtor.StartType == ServiceStartMode.Disabled)
            return new(false, "Um dos serviços de áudio está desativado (Áudio do Windows ou Construtor de Pontos de Extremidade). Volte a inicialização dele para Automática em Serviços.");

        linha("Parando o Áudio do Windows (Audiosrv)...");
        await PararAsync(audio);
        linha("Parando o Construtor de Pontos de Extremidade de Áudio...");
        await PararAsync(construtor);
        linha("Ligando os dois de novo...");
        await IniciarAsync(construtor);
        await IniciarAsync(audio);

        Atendimento.Registrar("Reparo: serviços de áudio reiniciados");
        return new(true, "Serviços de áudio reiniciados. Se continuar sem som, confira o dispositivo de saída padrão (ícone do som) e o driver na tela Hardware.");
    }

    // =====================================================================
    //  Relógio
    // =====================================================================

    /// <summary>
    /// Sincroniza o relógio com o servidor de hora da Microsoft. Relógio errado quebra sites
    /// ("sua conexão não é particular"), o Windows Update e a ativação.
    /// Se o PC estiver num domínio de empresa, a hora vem do servidor da empresa: aí só pedimos
    /// a sincronização, sem mudar a configuração.
    /// </summary>
    public static async Task<ResultadoSolucao> AcertarRelogioAsync(Action<string> linha)
    {
        linha($"Hora do PC agora: {DateTime.Now:dd/MM/yyyy HH:mm:ss} · fuso: {TimeZoneInfo.Local.DisplayName}");

        using var servico = new ServiceController("W32Time");
        if (servico.StartType == ServiceStartMode.Disabled)
        {
            // Desativado à mão (otimizador "agressivo"): volta para Manual, que é o padrão do Windows
            linha("O serviço Horário do Windows estava desativado: voltando para Manual (padrão do Windows)...");
            await ComandoRunner.ExecutarAsync("sc.exe", "config W32Time start= demand");
            Atendimento.Registrar("Serviço W32Time: inicialização mudou para Manual");
        }
        linha("Ligando o serviço Horário do Windows...");
        await IniciarAsync(servico);

        linha("> w32tm /resync /force");
        var r = await ComandoRunner.ExecutarAsync("w32tm.exe", "/resync /force");
        if (!r.Sucesso && !NoDominio())
        {
            // Sem fonte de hora configurada: refaz a configuração padrão (time.windows.com) e tenta de novo
            linha("Sem fonte de hora. Configurando o servidor padrão time.windows.com e tentando de novo...");
            await ComandoRunner.ExecutarAsync("w32tm.exe", "/config /manualpeerlist:time.windows.com,0x9 /syncfromflags:manual /update");
            await Task.Delay(1500);
            r = await ComandoRunner.ExecutarAsync("w32tm.exe", "/resync /force");
        }
        if (r.Tudo.Length > 0) linha(r.Tudo);
        linha($"Hora do PC depois: {DateTime.Now:dd/MM/yyyy HH:mm:ss}");

        if (!r.Sucesso)
            return new(false, "O Windows não conseguiu sincronizar a hora. Confira se há internet (Rede > Diagnosticar a conexão) e se o firewall do roteador libera a porta 123 (NTP).");

        Atendimento.Registrar("Reparo: relógio sincronizado com a internet");
        return new(true, $"Relógio sincronizado. Confira o fuso horário: {TimeZoneInfo.Local.DisplayName}. Fuso errado deixa a hora errada mesmo sincronizada (ajuste em Configurações > Hora e idioma).");
    }

    /// <summary>True quando o PC faz parte de um domínio de empresa (a hora vem do servidor da empresa).</summary>
    private static bool NoDominio()
    {
        try
        {
            using var busca = new System.Management.ManagementObjectSearcher("SELECT PartOfDomain FROM Win32_ComputerSystem");
            return busca.Get().Cast<System.Management.ManagementBaseObject>().Any(c => c["PartOfDomain"] is true);
        }
        catch { return false; }
    }

    // =====================================================================
    //  Loja da Microsoft
    // =====================================================================

    private const string ScriptReregistrarLoja = """
        $loja = Get-AppxPackage -AllUsers -Name Microsoft.WindowsStore
        if (-not $loja) { Write-Output 'NAO_INSTALADA'; exit 0 }
        foreach ($p in $loja) {
            Write-Output "Registrando de novo: $($p.Name) $($p.Version)"
            Add-AppxPackage -DisableDevelopmentMode -Register "$($p.InstallLocation)\AppXManifest.xml" -ErrorAction Continue
        }
        Write-Output 'OK'
        """;

    /// <summary>
    /// Registra a Loja de novo para esta conta e limpa o cache dela (wsreset). Resolve a Loja que
    /// não abre, fecha sozinha ou não baixa. Se a Loja foi removida (debloat), o "wsreset -i"
    /// baixa e reinstala em segundo plano. No fim o próprio Windows abre a Loja.
    /// </summary>
    public static async Task<ResultadoSolucao> RepararLojaAsync(Action<string> linha)
    {
        linha("Registrando a Loja de novo para esta conta...");
        var r = await Sistema.PowerShellAsync(ScriptReregistrarLoja);
        foreach (var l in r.Tudo.Split('\n', StringSplitOptions.RemoveEmptyEntries)) linha(l.Trim());

        if (r.Saida.Contains("NAO_INSTALADA"))
        {
            linha("> wsreset.exe -i (a Loja não está instalada: baixando de novo)");
            await ComandoRunner.ExecutarAsync("wsreset.exe", "-i");
            Atendimento.Registrar("Reparo: reinstalação da Loja da Microsoft pedida (wsreset -i)");
            return new(true, "A Loja não estava instalada (provavelmente removida por um \"debloat\"). O Windows está baixando de novo em segundo plano: em alguns minutos ela aparece no Iniciar. Precisa de internet.");
        }

        linha("> wsreset.exe (limpando o cache da Loja; ela abre sozinha no fim)");
        await ComandoRunner.ExecutarAsync("wsreset.exe", "");
        Atendimento.Registrar("Reparo: Loja da Microsoft registrada de novo e cache limpo");
        return new(true, "Loja registrada de novo e cache limpo. Se ela ainda não baixar, confira a data/hora (Acertar o relógio) e se a conta Microsoft está conectada.");
    }

    // =====================================================================
    //  CHKDSK no próximo reinício
    // =====================================================================

    /// <summary>
    /// Agenda o "chkdsk C: /f" para o próximo reinício: com o Windows ligado o C: está em uso, então
    /// a correção completa só roda antes do Windows abrir. O chkdsk pergunta "agendar? (S/N)" no
    /// idioma do Windows; respondemos pela entrada do programa e depois conferimos no registro
    /// (BootExecute) que o agendamento foi gravado mesmo.
    /// </summary>
    public static async Task<ResultadoSolucao> AgendarChkdskAsync(Action<string> linha)
    {
        var unidade = Path.GetPathRoot(Environment.SystemDirectory)!.TrimEnd('\\');
        var sim = LetraSim(CultureInfo.InstalledUICulture);
        linha($"> chkdsk {unidade} /f  (resposta \"{sim}\" para agendar)");

        var info = new ProcessStartInfo("chkdsk.exe", $"{unidade} /f")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = ComandoRunner.CodificacaoConsole(),
        };
        using (var processo = Process.Start(info)!)
        {
            await processo.StandardInput.WriteLineAsync(sim);
            processo.StandardInput.Close();
            var saida = await processo.StandardOutput.ReadToEndAsync();
            await processo.WaitForExitAsync();
            foreach (var l in saida.Split('\n', StringSplitOptions.RemoveEmptyEntries).TakeLast(3)) linha(l.Trim());
        }

        if (!ChkdskAgendado(unidade))
            return new(false, $"O Windows não confirmou o agendamento. Rode à mão num Prompt de Comando como administrador: chkdsk {unidade} /f e responda S.");

        Atendimento.Registrar($"Reparo: CHKDSK {unidade} /f agendado para o próximo reinício");
        return new(true, $"CHKDSK agendado. Ele roda no próximo reinício, antes do Windows abrir: leva de 5 minutos (SSD) a mais de 1 hora (HD grande). Não desligue o PC durante a verificação.");
    }

    /// <summary>"Sim" no idioma do Windows, do jeito que o chkdsk espera (S em português e espanhol).</summary>
    public static string LetraSim(CultureInfo idioma) => idioma.TwoLetterISOLanguageName switch
    {
        "pt" or "es" or "it" => "S",
        "fr" => "O",
        "de" or "nl" => "J",
        _ => "Y",
    };

    /// <summary>
    /// O chkdsk agendado aparece no valor BootExecute como "autocheck autochk /p \??\C:"
    /// (o /p força a verificação mesmo com o disco "limpo"). É o que o próprio Windows lê no boot.
    /// </summary>
    public static bool ChkdskAgendado(string unidade)
    {
        var valor = Registro.Ler(Raiz.HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager", "BootExecute").Valor;
        var linhas = valor as string[] ?? [valor?.ToString() ?? ""];
        return linhas.Any(l => l.Contains("autochk", StringComparison.OrdinalIgnoreCase) &&
                               l.Contains($@"\??\{unidade}", StringComparison.OrdinalIgnoreCase));
    }

    // =====================================================================
    //  Serviços (parar e ligar esperando o Windows confirmar)
    // =====================================================================

    private static Task PararAsync(ServiceController servico) => Task.Run(() =>
    {
        servico.Refresh();
        if (servico.Status == ServiceControllerStatus.Stopped) return;
        servico.Stop();
        servico.WaitForStatus(ServiceControllerStatus.Stopped, EsperaServico);
        Log.Info($"Serviço {servico.ServiceName} parado");
    });

    private static Task IniciarAsync(ServiceController servico) => Task.Run(() =>
    {
        servico.Refresh();
        if (servico.Status == ServiceControllerStatus.Running) return;
        servico.Start();
        servico.WaitForStatus(ServiceControllerStatus.Running, EsperaServico);
        Log.Info($"Serviço {servico.ServiceName} iniciado");
    });
}
