using Microsoft.Win32;

namespace PowerTuning.Core;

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

    public static ConfigMonitor Carregar()
    {
        if (File.Exists(Arquivo)) return ArquivoJson.Ler<ConfigMonitor>(Arquivo);
        var c = new ConfigMonitor();
        c.ImportarTraySense();
        return c;
    }

    public void Salvar() => ArquivoJson.Gravar(Arquivo, this);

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
