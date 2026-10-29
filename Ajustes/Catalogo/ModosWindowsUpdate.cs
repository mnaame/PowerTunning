using PowerTuning.Core;
using static PowerTuning.Core.Raiz;
using static PowerTuning.Ajustes.Acoes;

namespace PowerTuning.Ajustes.Catalogo;

/// <summary>
/// Os 4 modos do Windows Update do cartão no Otimizar. Cada método devolve a lista de passos.
///
/// Princípios:
///  - Usamos as políticas documentadas do Windows Update (pasta Policies\...\WindowsUpdate).
///  - Nunca apagamos a chave de políticas INTEIRA: num PC de empresa, ela pode ter regras da
///    TI do cliente. Cada modo grava e remove só os valores que o próprio app usa.
///  - Cada modo começa limpando o que os outros modos gravam, para trocar de modo sem sobras.
/// </summary>
public static class ModosWindowsUpdate
{
    private const string Wu = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate";
    private const string Au = Wu + @"\AU";
    private const string VersaoWindows = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    // Tarefas que disparam busca, download e reinício por atualização
    private const string TarefasOrquestrador = @"\Microsoft\Windows\UpdateOrchestrator\";

    /// <summary>Volta ao comportamento de fábrica do Windows.</summary>
    public static List<Acao> Padrao() =>
    [
        .. LimparValoresDosModos(),
        // Valores gravados pelos modos das versões até a 0.3 do app
        ApagarValor(HKLM, Wu, "DisableWindowsUpdateAccess"),
        ApagarValor(HKLM, Wu, "DoNotConnectToWindowsUpdateInternetLocations"),
        ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Config", "DODownloadMode"),
        ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Speech", "AllowSpeechModelUpdate"),
        ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\Maintenance", "MaintenanceDisabled"),
        .. ServicosDeFabrica(),
        PS($"Get-ScheduledTask -TaskPath '{TarefasOrquestrador}' -ErrorAction SilentlyContinue | Enable-ScheduledTask -ErrorAction SilentlyContinue | Out-Null"),
        PS(@"Get-ScheduledTask -TaskPath '\Microsoft\Windows\WaaSMedic\' -ErrorAction SilentlyContinue | Enable-ScheduledTask -ErrorAction SilentlyContinue | Out-Null"),
        Cmd("net start wuauserv"),
    ];

    /// <summary>
    /// Fica na versão atual do Windows (ex.: 24H2) recebendo só as atualizações mensais de
    /// segurança e correção, e nunca reinicia sozinho com alguém usando o PC.
    /// Usa a política oficial "Selecionar a versão de destino" (TargetReleaseVersion).
    /// </summary>
    public static List<Acao> SoSeguranca()
    {
        var versao = Registro.Ler(HKLM, VersaoWindows, "DisplayVersion").Valor?.ToString();
        var build = Registro.Ler(HKLM, VersaoWindows, "CurrentBuild").Valor?.ToString();
        var produto = int.TryParse(build, out var numero) && numero >= 22000 ? "Windows 11" : "Windows 10";

        List<Acao> passos = [.. LimparValoresDosModos(), .. ServicosDeFabrica()];
        if (!string.IsNullOrWhiteSpace(versao))
        {
            passos.Add(Dword(HKLM, Wu, "TargetReleaseVersion", 1));
            passos.Add(Texto(HKLM, Wu, "ProductVersion", produto));
            passos.Add(Texto(HKLM, Wu, "TargetReleaseVersionInfo", versao));
        }
        // Reforço para versões sem "DisplayVersion": adia as atualizações de recurso por 1 ano
        passos.Add(Dword(HKLM, Wu, "DeferFeatureUpdates", 1));
        passos.Add(Dword(HKLM, Wu, "DeferFeatureUpdatesPeriodInDays", 365));
        passos.Add(Dword(HKLM, Au, "NoAutoRebootWithLoggedOnUsers", 1));
        return passos;
    }

    /// <summary>Avisa quando houver atualização e só baixa/instala quando o usuário mandar.</summary>
    public static List<Acao> Manual() =>
    [
        .. LimparValoresDosModos(),
        .. ServicosDeFabrica(),
        Dword(HKLM, Au, "NoAutoUpdate", 0),
        Dword(HKLM, Au, "AUOptions", 2), // 2 = avisar antes de baixar
        Dword(HKLM, Au, "NoAutoRebootWithLoggedOnUsers", 1),
    ];

    /// <summary>Desliga as atualizações automáticas. Não recomendado: o PC fica sem correções de segurança.</summary>
    public static List<Acao> Desativado() =>
    [
        .. LimparValoresDosModos(),
        Dword(HKLM, Au, "NoAutoUpdate", 1),
        Cmd("net stop wuauserv"),
        Servico("wuauserv", Acoes.Desativado),
        Servico("UsoSvc", Acoes.Desativado),
        PS($"Get-ScheduledTask -TaskPath '{TarefasOrquestrador}' -ErrorAction SilentlyContinue | Disable-ScheduledTask -ErrorAction SilentlyContinue | Out-Null"),
    ];

    /// <summary>Remove todos os valores que algum dos modos grava (e só eles).</summary>
    private static List<Acao> LimparValoresDosModos() =>
    [
        ApagarValor(HKLM, Wu, "TargetReleaseVersion"),
        ApagarValor(HKLM, Wu, "ProductVersion"),
        ApagarValor(HKLM, Wu, "TargetReleaseVersionInfo"),
        ApagarValor(HKLM, Wu, "DeferFeatureUpdates"),
        ApagarValor(HKLM, Wu, "DeferFeatureUpdatesPeriodInDays"),
        ApagarValor(HKLM, Wu, "DeferQualityUpdates"),
        ApagarValor(HKLM, Wu, "DeferQualityUpdatesPeriodInDays"),
        ApagarValor(HKLM, Au, "NoAutoUpdate"),
        ApagarValor(HKLM, Au, "AUOptions"),
        ApagarValor(HKLM, Au, "NoAutoRebootWithLoggedOnUsers"),
    ];

    /// <summary>Tipo de inicialização de fábrica dos serviços de atualização.</summary>
    private static List<Acao> ServicosDeFabrica() =>
    [
        Servico("wuauserv", Acoes.Manual),
        Servico("UsoSvc", Automatico),
        Servico("BITS", Acoes.Manual),
        Servico("DoSvc", Automatico),
    ];
}
