using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace PowerTunning.Core;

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
/// Executa programas de linha de comando (ipconfig, netsh, sc, sfc, winget...) escondidos
/// e captura o que eles escrevem. É o mesmo princípio do "StartInCmd" do RyTuneX.
/// </summary>
public static class ComandoRunner
{
    public static async Task<ResultadoComando> ExecutarAsync(string programa, string argumentos, Encoding? codificacao = null)
    {
        Log.Info($"Executando: {programa} {Resumir(argumentos)}");

        using var processo = CriarProcesso(programa, argumentos, codificacao);
        processo.Start();

        // Lê saída e erro em paralelo para o processo nunca travar com buffer cheio
        var tarefaSaida = processo.StandardOutput.ReadToEndAsync();
        var tarefaErro = processo.StandardError.ReadToEndAsync();
        await processo.WaitForExitAsync();

        var resultado = new ResultadoComando(processo.ExitCode, await tarefaSaida, await tarefaErro);
        if (!resultado.Sucesso)
            Log.Erro($"{programa} terminou com código {resultado.CodigoSaida}: {Resumir(resultado.Tudo)}");

        return resultado;
    }

    /// <summary>
    /// Igual ao ExecutarAsync, mas entrega cada linha assim que o programa escreve.
    /// Usado em tarefas demoradas (SFC, DISM, winget) para a tela mostrar o progresso.
    /// </summary>
    public static async Task<int> ExecutarAoVivoAsync(string programa, string argumentos, Action<string> aoReceberLinha,
        Encoding? codificacao = null, CancellationToken cancelamento = default)
    {
        Log.Info($"Executando (ao vivo): {programa} {argumentos}");

        using var processo = CriarProcesso(programa, argumentos, codificacao);
        processo.OutputDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) aoReceberLinha(Limpar(e.Data)); };
        processo.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) aoReceberLinha(Limpar(e.Data)); };

        processo.Start();
        processo.BeginOutputReadLine();
        processo.BeginErrorReadLine();

        try
        {
            await processo.WaitForExitAsync(cancelamento);
        }
        catch (OperationCanceledException)
        {
            try { processo.Kill(entireProcessTree: true); } catch { /* já terminou */ }
            aoReceberLinha("(cancelado pelo usuário)");
            return -1;
        }

        Log.Info($"{programa} terminou com código {processo.ExitCode}");
        return processo.ExitCode;
    }

    private static Process CriarProcesso(string programa, string argumentos, Encoding? codificacao)
    {
        var cod = codificacao ?? CodificacaoConsole();
        return new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = programa,
                Arguments = argumentos,
                UseShellExecute = false,      // necessário para capturar a saída
                CreateNoWindow = true,        // não abre a janela preta
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = cod,
                StandardErrorEncoding = cod,
            },
        };
    }

    // O SFC escreve em UTF-16 mesmo redirecionado; os caracteres nulos que sobram são removidos aqui
    private static string Limpar(string linha) => linha.Replace("\0", "").TrimEnd();

    private static string Resumir(string texto) => texto.Length > 300 ? texto[..300] + "..." : texto;

    /// <summary>
    /// Programas antigos do Windows (ipconfig, netsh) escrevem em "página de código OEM"
    /// (850 no Brasil). Sem isso, acentos como "ç" e "ã" aparecem quebrados.
    /// </summary>
    public static Encoding CodificacaoConsole()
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
