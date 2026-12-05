using System.Diagnostics;
using System.Text;

namespace PowerTuning.Core;

/// <summary>Ações gerais do Windows usadas por várias telas.</summary>
public static class Sistema
{
    /// <summary>
    /// Fecha e reabre o Explorer (barra de tarefas, área de trabalho, janelas de pasta).
    /// Necessário para alguns ajustes visuais terem efeito sem sair da conta.
    /// </summary>
    public static async Task ReiniciarExplorerAsync()
    {
        await ComandoRunner.ExecutarAsync("taskkill.exe", "/f /im explorer.exe");
        await Task.Delay(2500);

        // Normalmente o Windows reabre o Explorer sozinho; se não reabrir, abrimos nós
        if (Process.GetProcessesByName("explorer").Length == 0)
            Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });
    }

    /// <summary>
    /// Roda um script PowerShell sem se preocupar com aspas: o texto vai codificado
    /// em Base64 (-EncodedCommand), do jeito que o próprio PowerShell recomenda.
    /// </summary>
    public static Task<ResultadoComando> PowerShellAsync(string script) =>
        ComandoRunner.ExecutarAsync("powershell.exe", ArgumentosPowerShell(script), Encoding.UTF8);

    /// <summary>
    /// Os argumentos do powershell.exe para rodar o script codificado (com a saída em UTF-8).
    /// Use com <see cref="ComandoRunner.ExecutarAoVivoAsync"/> quando o script é demorado e a tela
    /// precisa mostrar o andamento ou poder cancelar.
    /// </summary>
    public static string ArgumentosPowerShell(string script)
    {
        // Força a saída em UTF-8 para acentos não virem quebrados
        var completo = "[Console]::OutputEncoding = [Text.Encoding]::UTF8; $ProgressPreference = 'SilentlyContinue'; " + script;
        var codificado = Convert.ToBase64String(Encoding.Unicode.GetBytes(completo));
        return $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {codificado}";
    }

    /// <summary>Abre algo com o programa padrão do Windows: um site, uma pasta, "ms-settings:..." etc.</summary>
    public static void Abrir(string alvo, string? argumentos = null)
    {
        try
        {
            Process.Start(new ProcessStartInfo(alvo) { UseShellExecute = true, Arguments = argumentos ?? "" });
        }
        catch (Exception ex)
        {
            Log.Erro($"Abrir {alvo}: {ex.Message}");
        }
    }

    /// <summary>Cria um ponto de restauração do Windows antes de mudanças grandes.</summary>
    public static Task<ResultadoComando> CriarPontoRestauracaoAsync(string descricao) =>
        PowerShellAsync(
            // Por padrão o Windows só permite 1 ponto a cada 24h; liberamos durante a criação
            "$k='HKLM:\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\SystemRestore'; " +
            "Set-ItemProperty -Path $k -Name SystemRestorePointCreationFrequency -Value 0 -Type DWord -ErrorAction SilentlyContinue; " +
            $"Checkpoint-Computer -Description '{descricao.Replace("'", "")}' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop; " +
            "Remove-ItemProperty -Path $k -Name SystemRestorePointCreationFrequency -ErrorAction SilentlyContinue; " +
            "Write-Output 'Ponto de restauração criado.'");
}
