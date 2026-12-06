using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace PowerTuning.Core;

/// <summary>
/// O "tradutor" JSON do monitor, gerado na compilação (source generator) em vez de descoberto na hora.
/// Por que: o monitor leve é "aparado" (trimming) e o JSON por reflexão não funciona nele.
/// Cada tipo que o monitor grava ou lê em JSON precisa estar listado aqui.
/// </summary>
[JsonSerializable(typeof(ConfigMonitor))]
[JsonSerializable(typeof(List<LeituraBateria>))]
internal sealed partial class JsonMonitor : JsonSerializerContext;

/// <summary>Onde a barra aparece quando há mais de um monitor.</summary>
public enum MostrarEm { Principal, Todas, Outras }

/// <summary>Barra com números na barra de tarefas, ou um ícone por medida na bandeja.</summary>
public enum ModoMonitor { Barra, Bandeja }

/// <summary>
/// Preferências do monitor da barra de tarefas, em %LocalAppData%\PowerTuning\monitor.json.
/// Na primeira vez, importa as opções do TraySense (HKCU\Software\TraySense), se ele já foi usado neste PC.
/// </summary>
public sealed class ConfigMonitor
{
    /// <summary>A barra (ou os ícones) aparece na barra de tarefas.</summary>
    public bool Ligado { get; set; }
    public uint Mascara { get; set; } = Sensores.TodasAsMedidas;
    public int IntervaloMs { get; set; } = 2000;
    public ModoMonitor Modo { get; set; } = ModoMonitor.Barra;
    public int Deslocamento { get; set; }
    public MostrarEm MostrarEm { get; set; } = MostrarEm.Principal;
    /// <summary>Já perguntou se quer ligar a temperatura da CPU (pergunta uma vez só, como o TraySense).</summary>
    public bool PerguntouTempCpu { get; set; }

    // ---------- baterias (BatteryHub) ----------
    public bool Baterias { get; set; }
    public int IntervaloBateriasSeg { get; set; } = 60;
    public List<string> AparelhosOcultos { get; set; } = [];
    public Dictionary<string, int> LimiteAviso { get; set; } = [];      // chave do aparelho -> % (0 = sem aviso)
    public Dictionary<string, string> NomesAparelhos { get; set; } = []; // chave do aparelho -> nome escolhido
    public bool HistoricoBaterias { get; set; } = true;

    private static readonly string Arquivo = Path.Combine(Log.Pasta, "monitor.json");
    private static readonly object Trava = new();

    // JSON legível no Bloco de Notas ("política" em vez de "í"), como o ArquivoJson do Power Tuning
    private static readonly JsonMonitor Json = new(new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });

    /// <summary>As opções gravadas (ou as padrão, se o arquivo não existe ou não deu para ler).</summary>
    public static ConfigMonitor Carregar()
    {
        if (!File.Exists(Arquivo))
        {
            var c = new ConfigMonitor();
            c.ImportarTraySense();
            return c;
        }
        return TentarCarregar() ?? new ConfigMonitor();
    }

    /// <summary>
    /// Lê o monitor.json; null se não deu (o outro programa pode estar gravando bem nessa hora: tenta 3 vezes).
    /// Dois programas usam este arquivo: o Power Tuning e o monitor leve.
    /// </summary>
    public static ConfigMonitor? TentarCarregar()
    {
        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                lock (Trava) return JsonSerializer.Deserialize(File.ReadAllText(Arquivo), Json.ConfigMonitor);
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
                if (tentativa == 3)
                {
                    Log.Erro($"Monitor: não leu o monitor.json: {ex.Message}");
                    return null;
                }
                Thread.Sleep(50);
            }
        }
    }

    /// <summary>
    /// Grava as opções. Primeiro num arquivo temporário e depois troca de uma vez (o outro programa nunca lê
    /// um arquivo pela metade). No Power Tuning, avisa o monitor leve para reler.
    /// </summary>
    public void Salvar()
    {
        try
        {
            lock (Trava)
            {
                Directory.CreateDirectory(Log.Pasta);
                var temporario = Arquivo + ".tmp";
                File.WriteAllText(temporario, JsonSerializer.Serialize(this, Json.ConfigMonitor));
                for (var tentativa = 1; ; tentativa++)
                {
                    try { File.Move(temporario, Arquivo, overwrite: true); break; }
                    catch (IOException) when (tentativa < 5) { Thread.Sleep(50); } // o outro programa está lendo
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Erro($"Monitor: não gravou o monitor.json: {ex.Message}");
            return;
        }
#if !MONITOR_LEVE
        MonitorLeve.AvisarMudanca();
#endif
    }

    private void ImportarTraySense()
    {
        try
        {
            using var chave = Registry.CurrentUser.OpenSubKey(@"Software\TraySense");
            if (chave == null) return;
            if (chave.GetValue("Mask2") is int m && (m & Sensores.TodasAsMedidas) != 0) Mascara = (uint)m & Sensores.TodasAsMedidas;
            if (chave.GetValue("Interval") is int i && i is >= 500 and <= 60000) IntervaloMs = i;
            if (chave.GetValue("Mode") is int modo && modo is 0 or 1) Modo = (ModoMonitor)modo;
            if (chave.GetValue("Offset") is int d) Deslocamento = d;
            if (chave.GetValue("ShowOn") is int onde && onde is >= 0 and <= 2) MostrarEm = (MostrarEm)onde;
            PerguntouTempCpu = chave.GetValue("AskedCpuTemp") is int p && p != 0;
            Log.Info("Monitor: opções importadas do TraySense.");
        }
        catch (Exception ex) { Log.Erro($"Monitor: importar TraySense: {ex.Message}"); }
    }
}
