using PowerTuning.Core;
using static PowerTuning.Core.Raiz;
using static PowerTuning.Ajustes.Acoes;

namespace PowerTuning.Ajustes;

/// <summary>
/// "Restos" de ajustes que existiam nas versões até a 0.3 e saíram do catálogo novo.
///
/// Dois tipos de resto:
///  1. Backup órfão: o app guardou os valores originais do registro, mas o ajuste não existe
///     mais (então não há interruptor para desfazer). Restauramos a foto guardada.
///  2. Mudança por comando (bcdedit, netsh...): não fica no registro, então o backup não cobre.
///     Para esses, a lista abaixo diz como voltar ao padrão do Windows.
/// A tela Configurações mostra quantos restos existem e desfaz todos de uma vez.
/// </summary>
public static class AjustesAntigos
{
    private static readonly Dictionary<string, List<Acao>> DesfazerPorComando = new()
    {
        ["HPET"] = [Cmd("bcdedit /deletevalue useplatformtick"), Cmd("bcdedit /deletevalue useplatformclock")],
        ["DynamicTick"] = [Cmd("bcdedit /deletevalue disabledynamictick")],
        ["CTCP"] =
        [
            Cmd("netsh int tcp set supplemental template=internet congestionprovider=default"),
            PS("Set-NetTCPSetting -SettingName Internet,InternetCustom -CongestionProvider Default -ErrorAction SilentlyContinue"),
        ],
        ["ECN"] = [Cmd("netsh int tcp set global ecncapability=default")],
        ["RSS"] = [Cmd("netsh int tcp set global rss=enabled")],
        ["SMBv2"] = [PS("Set-SmbServerConfiguration -EnableSMB2Protocol $true -Force")],
        ["GpuDriverTweaks"] =
        [
            PS(@"Get-ChildItem 'HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}' -ErrorAction SilentlyContinue |
                 Where-Object { $_.PSChildName -match '^\d{4}$' } | ForEach-Object {
                   Remove-ItemProperty -Path $_.PSPath -ErrorAction SilentlyContinue -Name EnableULPS,PP_GPUPowerDownEnabled,DisablePowerGating,
                     DisableVCEPowerGating,EnableAspmL0s,EnableAspmL1,DisableDynamicPstate,Display1_DisableAsyncFlips,AdaptiveVsyncEnable }"),
        ],
        // Menus que criavam chaves inteiras no HKCR (o backup só devolve os valores, não apaga a chave)
        ["TakeOwnership"] = [ApagarChave(HKCR, @"*\shell\runas"), ApagarChave(HKCR, @"Directory\shell\runas")],
        ["CopyFilePath"] = [ApagarChave(HKCR, @"*\shell\CopyFilePath")],
    };

    /// <summary>Ids com algo a desfazer: backup de ajuste que não existe mais, ou comando marcado como aplicado.</summary>
    public static List<string> Pendentes()
    {
        var existentes = CatalogoAjustes.Todos.Select(a => a.Id).ToHashSet();
        var orfaos = Backup.Ids().Where(id => !existentes.Contains(id));
        var porComando = EstadosSalvos.Ligados().Where(DesfazerPorComando.ContainsKey);
        return orfaos.Concat(porComando).Distinct().ToList();
    }

    /// <summary>Desfaz todos os restos. Devolve quantos passos deram aviso (detalhes no log).</summary>
    public static async Task<int> DesfazerTudoAsync()
    {
        var avisos = 0;
        foreach (var id in Pendentes())
        {
            Log.Info($"Desfazendo ajuste de versão antiga: {id}");
            if (DesfazerPorComando.TryGetValue(id, out var acoes))
                avisos += await MotorAjustes.ExecutarAsync(acoes);
            avisos += await MotorAjustes.RestaurarBackupAsync(id);
            EstadosSalvos.Remover(id);
        }
        return avisos;
    }
}
