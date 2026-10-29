using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace IgorTune.Core;

/// <summary>Resultado de um comando: código de saída e o texto que ele imprimiu.</summary>
public record ResultadoComando(int CodigoSaida, string Saida, string Erro)
{
    // Por convenção, código 0 = sucesso em praticamente todo programa de linha de comando
    public bool Sucesso => CodigoSaida == 0;

    public string Tudo => string.IsNullOrWhiteSpace(Erro)
        ? Saida.Trim()
        : (Saida + Environment.NewLine + Erro).Trim();
}

/// <summary>
/// Executa programas de linha de comando (ipconfig, netsh, sc...) escondidos
/// e captura o que eles escrevem. É o mesmo princípio do "StartInCmd" do RyTuneX,
/// mas chamando o programa direto (sem passar pelo cmd.exe), o que é mais seguro:
/// não há risco de caracteres especiais virarem comandos extras.
/// </summary>
public static class ComandoRunner
{
    public static async Task<ResultadoComando> ExecutarAsync(string programa, string argumentos)
    {
        Log.Info($"Executando: {programa} {argumentos}");

        var codificacao = CodificacaoConsole();
        var info = new ProcessStartInfo
        {
            FileName = programa,
            Arguments = argumentos,
            UseShellExecute = false,      // necessário para capturar a saída
            CreateNoWindow = true,        // não abre a janela preta
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = codificacao,
            StandardErrorEncoding = codificacao,
        };

        using var processo = new Process { StartInfo = info };
        processo.Start();

        // Lê saída e erro em paralelo para o processo nunca travar com buffer cheio
        var tarefaSaida = processo.StandardOutput.ReadToEndAsync();
        var tarefaErro = processo.StandardError.ReadToEndAsync();
        await processo.WaitForExitAsync();

        var resultado = new ResultadoComando(processo.ExitCode, await tarefaSaida, await tarefaErro);
        if (!resultado.Sucesso)
            Log.Erro($"{programa} terminou com código {resultado.CodigoSaida}: {resultado.Tudo}");

        return resultado;
    }

    /// <summary>
    /// Programas antigos do Windows (ipconfig, netsh) escrevem em "página de código OEM"
    /// (850 no Brasil). Sem isso, acentos como "ç" e "ã" aparecem quebrados.
    /// </summary>
    private static Encoding CodificacaoConsole()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        try
        {
            return Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
        }
        catch
        {
            return Encoding.UTF8;
        }
    }
}
