using System.Management;
using System.Runtime.InteropServices;

namespace PowerTunning.Core;

public class DiscoInfo
{
    public string Nome { get; init; } = "";
    public string Detalhe { get; init; } = "";
    public double PercentualUsado { get; init; }
}

/// <summary>
/// Coleta informações do computador. Usa três fontes diferentes, que valem conhecer:
///  1) Registro do Windows (versão do Windows, nome do processador)
///  2) WMI (placa de vídeo, placa-mãe) - o mesmo que o comando "wmic" ou "Get-CimInstance"
///  3) Funções nativas da kernel32.dll via P/Invoke (memória e uso de CPU)
/// </summary>
public static class SistemaInfo
{
    // ---------- 1) Registro ----------

    public static string VersaoWindows()
    {
        const string caminho = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
        var nome = Registro.Ler(Raiz.HKLM, caminho, "ProductName").Valor?.ToString() ?? "Windows";
        var versao = Registro.Ler(Raiz.HKLM, caminho, "DisplayVersion").Valor?.ToString() ?? "";
        var build = Registro.Ler(Raiz.HKLM, caminho, "CurrentBuild").Valor?.ToString() ?? "0";

        // Curiosidade: o Windows 11 ainda grava "Windows 10" no ProductName.
        // A forma confiável de diferenciar é pelo número do build (22000 ou maior = Windows 11).
        if (int.TryParse(build, out var numeroBuild) && numeroBuild >= 22000)
            nome = nome.Replace("Windows 10", "Windows 11");

        return $"{nome} {versao}".Trim();
    }

    public static string BuildWindows()
    {
        const string caminho = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
        var build = Registro.Ler(Raiz.HKLM, caminho, "CurrentBuild").Valor?.ToString() ?? "?";
        var revisao = Registro.Ler(Raiz.HKLM, caminho, "UBR").Valor?.ToString() ?? "0";
        return $"Build {build}.{revisao}";
    }

    public static string NomeProcessador()
    {
        var nome = Registro.Ler(Raiz.HKLM, @"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString").Valor;
        return nome?.ToString()?.Trim() ?? "Desconhecido";
    }

    // ---------- 2) WMI ----------

    public static string ConsultarWmi(string classe, params string[] campos)
    {
        try
        {
            using var busca = new ManagementObjectSearcher($"SELECT {string.Join(",", campos)} FROM {classe}");
            var linhas = busca.Get()
                .Cast<ManagementBaseObject>()
                .Select(obj => string.Join(" ", campos.Select(c => obj[c]?.ToString()?.Trim())).Trim())
                .Where(linha => !string.IsNullOrWhiteSpace(linha));
            var resultado = string.Join(" + ", linhas);
            return string.IsNullOrWhiteSpace(resultado) ? "Não identificado" : resultado;
        }
        catch (Exception ex)
        {
            Log.Erro($"WMI {classe}: {ex.Message}");
            return "Não identificado";
        }
    }

    public static string PlacasDeVideo() => ConsultarWmi("Win32_VideoController", "Name");
    public static string PlacaMae() => ConsultarWmi("Win32_BaseBoard", "Manufacturer", "Product");
    public static string Bios() => ConsultarWmi("Win32_BIOS", "Manufacturer", "SMBIOSBIOSVersion");

    // ---------- 3) Funções nativas (P/Invoke) ----------

    // Estrutura que a função GlobalMemoryStatusEx preenche (copiada da documentação da Microsoft)
    [StructLayout(LayoutKind.Sequential)]
    private class MEMORYSTATUSEX
    {
        public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX buffer);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out long ocioso, out long kernel, out long usuario);

    public static (ulong Total, ulong EmUso, uint Percentual) Memoria()
    {
        var status = new MEMORYSTATUSEX();
        if (!GlobalMemoryStatusEx(status)) return (0, 0, 0);
        return (status.ullTotalPhys, status.ullTotalPhys - status.ullAvailPhys, status.dwMemoryLoad);
    }

    private static long _ociosoAnterior, _totalAnterior;

    /// <summary>
    /// Uso de CPU em %. O Windows informa quanto tempo a CPU passou ociosa e ocupada
    /// desde que ligou; comparando duas leituras, calculamos o uso no intervalo.
    /// </summary>
    public static double UsoCpu()
    {
        if (!GetSystemTimes(out var ocioso, out var kernel, out var usuario)) return 0;
        var total = kernel + usuario; // o tempo "kernel" já inclui o tempo ocioso

        var deltaOcioso = ocioso - _ociosoAnterior;
        var deltaTotal = total - _totalAnterior;
        var primeiraLeitura = _totalAnterior == 0;

        _ociosoAnterior = ocioso;
        _totalAnterior = total;

        if (primeiraLeitura || deltaTotal <= 0) return 0;
        return Math.Clamp(100.0 * (1.0 - (double)deltaOcioso / deltaTotal), 0, 100);
    }

    // ---------- Outras ----------

    public static string TempoLigado() => Formato.Duracao(TimeSpan.FromMilliseconds(Environment.TickCount64));

    public static List<DiscoInfo> Discos()
    {
        var discos = new List<DiscoInfo>();
        foreach (var unidade in DriveInfo.GetDrives())
        {
            try
            {
                if (!unidade.IsReady || unidade.DriveType != DriveType.Fixed) continue;
                var usado = unidade.TotalSize - unidade.TotalFreeSpace;
                var rotulo = string.IsNullOrWhiteSpace(unidade.VolumeLabel) ? "Disco local" : unidade.VolumeLabel;
                discos.Add(new DiscoInfo
                {
                    Nome = $"{unidade.Name} {rotulo} ({unidade.DriveFormat})",
                    Detalhe = $"{Formato.Bytes(unidade.TotalFreeSpace)} livres de {Formato.Bytes(unidade.TotalSize)}",
                    PercentualUsado = 100.0 * usado / unidade.TotalSize,
                });
            }
            catch (Exception ex)
            {
                Log.Erro($"Disco {unidade.Name}: {ex.Message}");
            }
        }
        return discos;
    }
}
