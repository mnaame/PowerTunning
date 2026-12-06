using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PowerTuning.Core;

/// <summary>Um aparelho como o BatteryHub informa (campos do --json, que o autor mantém estáveis).</summary>
public sealed class LeituraBateria
{
    [JsonPropertyName("key")] public string Chave { get; set; } = "";
    [JsonPropertyName("name")] public string Nome { get; set; } = "";
    [JsonPropertyName("via")] public string Via { get; set; } = "";
    /// <summary>mouse, headset, keyboard, gamepad, phone ou other.</summary>
    [JsonPropertyName("kind")] public string Tipo { get; set; } = "other";
    /// <summary>0 a 100, ou negativo quando o aparelho só informa um nível ("High", "Low").</summary>
    [JsonPropertyName("percent")] public int Porcentagem { get; set; } = -1;
    [JsonPropertyName("level")] public string Nivel { get; set; } = "";
    [JsonPropertyName("detail")] public string Detalhe { get; set; } = "";
    [JsonPropertyName("charging")] public bool Carregando { get; set; }
    [JsonPropertyName("asleep")] public bool Dormindo { get; set; }
    [JsonPropertyName("connected")] public bool Conectado { get; set; } = true;
    [JsonPropertyName("millivolts")] public int Milivolts { get; set; }
    /// <summary>Quanto tempo (s) o último valor continua valendo se o aparelho sumir numa leitura.</summary>
    [JsonPropertyName("graceSec")] public int CarenciaSeg { get; set; }
}

/// <summary>
/// O BatteryHub (antigo Wireless Battery, GPL-3.0) como "motor" das baterias. Ele conversa direto com mais de
/// 100 marcas de mouse, headset, teclado e controle; o Power Tuning só roda "BatteryHub.exe --json" e lê a resposta.
/// Assim o código dele continua separado do nosso (programa à parte, como a licença permite) e o reconhecimento dos
/// aparelhos é exatamente o dele. O HeadsetControl (GPL-3.0) vem junto no zip e é usado pelo próprio BatteryHub.
///
/// Segurança: o zip oficial é baixado do GitHub do projeto e conferido pelo SHA-256 publicado; os arquivos ficam em
/// Arquivos de Programas (só administrador grava lá), e o .exe é conferido de novo antes de cada uso.
/// </summary>
public static class MotorBatteryHub
{
    public const string Versao = "1.1.0";
    private const string UrlZip = "https://github.com/krisgfx9/Wireless-Device-Battery-Monitor/releases/download/v1.1.0/BatteryHub-1.1.0-portable.zip";
    private const string Sha256Zip = "7a97a1ff0aefa895386077093b23a714df549a08fad3b1b9c37ccf2100a27026";
    private const string Sha256Exe = "c0c4d87299b6a97f610aedcf6916870b1226d59d9cf586484ff9fe63f4b8a924";
    public const string UrlProjeto = "https://github.com/krisgfx9/Wireless-Device-Battery-Monitor";

    public static string Pasta => PastaDosTestes ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PowerTuning", "BatteryHub");

    /// <summary>Só para o projeto de testes: instala numa pasta temporária em vez de Arquivos de Programas.</summary>
    internal static string? PastaDosTestes { get; set; }
    private static string Exe => Path.Combine(Pasta, "BatteryHub.exe");

    private static bool _exeConferido;

    public static bool Instalado => File.Exists(Exe);

    /// <summary>Baixa e instala o BatteryHub portátil (uns 1,5 MB). Devolve (ok, mensagem para o usuário).</summary>
    public static async Task<(bool Ok, string Mensagem)> InstalarAsync()
    {
        byte[] zip;
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("PowerTuning");
            zip = await http.GetByteArrayAsync(UrlZip);
        }
        catch (Exception ex)
        {
            Log.Erro($"BatteryHub: download falhou: {ex.Message}");
            return (false, "Não foi possível baixar o BatteryHub do GitHub. Confira a internet.");
        }
        var hash = Convert.ToHexString(SHA256.HashData(zip));
        if (!hash.Equals(Sha256Zip, StringComparison.OrdinalIgnoreCase))
        {
            Log.Erro($"BatteryHub: SHA-256 do zip não confere ({hash}). Nada foi instalado.");
            return (false, "O arquivo baixado não confere com a assinatura publicada pelo autor, por isso não foi instalado.");
        }

        try
        {
            var pai = Directory.CreateDirectory(Path.GetDirectoryName(Pasta)!);
            if (pai.Attributes.HasFlag(FileAttributes.ReparsePoint))
                return (false, "A pasta do Power Tuning em Arquivos de Programas é um atalho (reparse point); instalação cancelada.");
            if (Directory.Exists(Pasta)) Directory.Delete(Pasta, recursive: true);
            Directory.CreateDirectory(Pasta);
            using (var leitor = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read))
            {
                foreach (var item in leitor.Entries)
                {
                    // Só arquivos soltos na raiz do zip: nada de "..\" escapando da pasta
                    if (item.FullName.Contains('/') || item.FullName.Contains('\\') || item.Name.Length == 0) continue;
                    item.ExtractToFile(Path.Combine(Pasta, item.Name), overwrite: true);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Log.Erro($"BatteryHub: instalação falhou: {ex.Message}");
            return (false, $"A instalação do BatteryHub falhou: {ex.Message}");
        }
        _exeConferido = false;
        if (!ConferirExe()) return (false, "O BatteryHub.exe extraído não confere com o esperado.");
        Log.Info($"BatteryHub {Versao} instalado em {Pasta} (SHA-256 conferido).");
        return (true, "Baterias ligadas.");
    }

    public static void Remover()
    {
        try
        {
            if (Directory.Exists(Pasta)) Directory.Delete(Pasta, recursive: true);
            Log.Info("BatteryHub removido.");
        }
        catch (Exception ex) { Log.Erro($"BatteryHub: não removeu {Pasta}: {ex.Message}"); }
    }

    private static bool ConferirExe()
    {
        if (_exeConferido) return true;
        try
        {
            using var f = File.OpenRead(Exe);
            _exeConferido = Convert.ToHexString(SHA256.HashData(f)).Equals(Sha256Exe, StringComparison.OrdinalIgnoreCase);
        }
        catch (IOException) { _exeConferido = false; }
        if (!_exeConferido) Log.Erro("BatteryHub: o .exe instalado não confere com o SHA-256 esperado; não será executado.");
        return _exeConferido;
    }

    /// <summary>
    /// Uma leitura de todos os aparelhos (leva uns 2 a 3 segundos: ele pergunta a cada receptor USB e Bluetooth).
    /// Devolve null quando o motor não está instalado ou falhou.
    /// </summary>
    public static async Task<List<LeituraBateria>?> LerAsync(CancellationToken cancelar = default)
    {
        if (!Instalado || !ConferirExe()) return null;
        try
        {
            using var p = Process.Start(new ProcessStartInfo(Exe, "--json")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8, WorkingDirectory = Pasta,
            });
            if (p == null) return null;
            var saida = p.StandardOutput.ReadToEndAsync(cancelar);
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelar);
            limite.CancelAfter(TimeSpan.FromSeconds(30));
            try { await p.WaitForExitAsync(limite.Token); }
            catch (OperationCanceledException)
            {
                try { p.Kill(); } catch (InvalidOperationException) { }
                if (cancelar.IsCancellationRequested) throw;
                Log.Erro("BatteryHub: a leitura passou de 30 s e foi interrompida.");
                return null;
            }
            var json = await saida;
            return JsonSerializer.Deserialize(json, JsonMonitor.Default.ListLeituraBateria) ?? [];
        }
        catch (Exception ex) when (ex is JsonException or System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            Log.Erro($"BatteryHub: leitura falhou: {ex.Message}");
            return null;
        }
    }
}
