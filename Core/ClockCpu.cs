using System.Management;
using System.Text.RegularExpressions;

namespace PowerTuning.Core;

/// <summary>
/// Velocidade (clock) do processador, do jeito que o Gerenciador de Tarefas mostra em "Velocidade":
/// frequência base × "% de desempenho do processador". Esse percentual passa de 100 quando o turbo
/// está ativo e cai quando o plano de energia segura o processador (ex.: "Economia de energia").
///
/// Serve de prova para o cliente: com o plano certo, o clock SOB CARGA sobe (o vídeo que inspirou
/// isto mostrou 1,7 GHz no modo economia contra 4,3 GHz em alto desempenho). Parado, todo processador
/// moderno baixa o clock para economizar, e isso é normal.
/// </summary>
public static class ClockCpu
{
    // Classe de contadores do WMI: o nome não muda com o idioma do Windows (os do PerfMon mudam)
    public const string Consulta =
        "SELECT PercentProcessorPerformance, ProcessorFrequency FROM Win32_PerfFormattedData_Counters_ProcessorInformation WHERE Name = '_Total'";

    /// <summary>Clock atual em GHz (0 se não deu para ler). Usa WMI: chame fora da thread da tela.</summary>
    public static double LerGhz(ManagementObjectSearcher busca)
    {
        try
        {
            foreach (var item in busca.Get())
            {
                using (item)
                    return Calcular(Convert.ToDouble(item["ProcessorFrequency"]), Convert.ToDouble(item["PercentProcessorPerformance"]));
            }
        }
        catch (Exception ex)
        {
            Log.Erro($"Clock da CPU: {ex.Message}");
        }
        return 0;
    }

    /// <summary>Frequência base em MHz × percentual de desempenho → GHz.</summary>
    internal static double Calcular(double frequenciaBaseMhz, double percentualDesempenho) =>
        frequenciaBaseMhz > 0 && percentualDesempenho > 0 ? frequenciaBaseMhz * percentualDesempenho / 100 / 1000 : 0;

    /// <summary>"3,8 GHz" (vazio quando não deu para ler).</summary>
    public static string Texto(double ghz) => ghz > 0 ? $"{ghz:0.0} GHz" : "";

    /// <summary>
    /// Ocupa todos os núcleos por uns 3 segundos e devolve o maior clock lido nesse tempo (0 = falhou).
    /// O contador "formatado" do WMI é a média desde a consulta anterior, por isso a primeira leitura
    /// só zera a média; as que valem vêm com a carga já rodando.
    /// </summary>
    public static async Task<double> MedirSobCargaAsync()
    {
        using var busca = new ManagementObjectSearcher(Consulta);
        using var parar = new CancellationTokenSource();
        var token = parar.Token;

        // Uma thread "girando em falso" por núcleo lógico: carga cheia, sem gravar nada
        var threads = Enumerable.Range(0, Environment.ProcessorCount).Select(_ => new Thread(() =>
        {
            var x = 0UL;
            while (!token.IsCancellationRequested) x++;
            GC.KeepAlive(x);
        }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }).ToList();

        try
        {
            await Task.Run(() => LerGhz(busca));   // zera a média
            threads.ForEach(t => t.Start());
            await Task.Delay(1500);                // o processador leva um instante para subir o clock

            var maior = 0.0;
            for (var i = 0; i < 3; i++)
            {
                await Task.Delay(500);
                maior = Math.Max(maior, await Task.Run(() => LerGhz(busca)));
            }
            return Math.Round(maior, 2);
        }
        finally
        {
            parar.Cancel();
            foreach (var t in threads.Where(t => t.IsAlive)) t.Join(1000);
        }
    }

    /// <summary>
    /// Nome do plano de energia ativo ("Equilibrado", "Alto desempenho"...), pelo "powercfg /getactivescheme",
    /// que responde "GUID do Esquema de Energia: 381b4222-... (Equilibrado)". Vazio se não deu para ler.
    /// </summary>
    public static async Task<string> PlanoDeEnergiaAsync()
    {
        try
        {
            var r = await ComandoRunner.ExecutarAsync("powercfg.exe", "/getactivescheme");
            return r.Sucesso ? NomeDoPlano(r.Saida) : "";
        }
        catch (Exception ex)
        {
            Log.Erro($"Plano de energia: {ex.Message}");
            return "";
        }
    }

    internal static string NomeDoPlano(string saida)
    {
        var m = Regex.Match(saida, @"\(([^()]+)\)\s*$", RegexOptions.Multiline);
        return m.Success ? m.Groups[1].Value.Trim() : "";
    }
}
