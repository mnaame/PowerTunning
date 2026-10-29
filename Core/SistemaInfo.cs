using System.Management;
using System.Runtime.InteropServices;

namespace PowerTuning.Core;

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

    /// <summary>Núcleos físicos (Environment.ProcessorCount conta threads, que costumam ser o dobro).</summary>
    public static int Nucleos()
    {
        var texto = ConsultarWmi("Win32_Processor", "NumberOfCores");
        // Com dois processadores físicos, o WMI devolve "8 + 8"
        return texto.Split('+').Sum(parte => int.TryParse(parte.Trim(), out var n) ? n : 0);
    }

    /// <summary>
    /// "SSD" ou "HD" para o disco onde o Windows está instalado. Usa a parte de
    /// armazenamento do WMI (root\Microsoft\Windows\Storage), a mesma do Get-PhysicalDisk.
    /// </summary>
    public static string TipoDiscoDoWindows()
    {
        try
        {
            var letra = Path.GetPathRoot(Environment.SystemDirectory)![0];
            const string escopo = @"root\Microsoft\Windows\Storage";

            using var particoes = new ManagementObjectSearcher(escopo, $"SELECT DiskNumber FROM MSFT_Partition WHERE DriveLetter = '{letra}'");
            var numero = particoes.Get().Cast<ManagementBaseObject>().Select(p => p["DiskNumber"]?.ToString()).FirstOrDefault();
            if (numero is null) return "";

            using var discos = new ManagementObjectSearcher(escopo, $"SELECT MediaType FROM MSFT_PhysicalDisk WHERE DeviceId = '{numero}'");
            var tipo = discos.Get().Cast<ManagementBaseObject>().Select(d => Convert.ToInt32(d["MediaType"])).FirstOrDefault();
            return tipo switch { 4 => "SSD", 3 => "HD", _ => "" }; // 0 = não informado (comum em VM)
        }
        catch (Exception ex)
        {
            Log.Erro($"Tipo do disco: {ex.Message}");
            return "";
        }
    }

    /// <summary>
    /// Resumo curto para as etiquetas: "6 núcleos · 16 GB RAM · SSD · Windows 11".
    /// Usa WMI (lento) e não muda com o app aberto: é calculado uma vez e reaproveitado (Lazy).
    /// </summary>
    public static string ResumoHardware() => _resumoHardware.Value;

    private static readonly Lazy<string> _resumoHardware = new(MontarResumoHardware);

    private static string MontarResumoHardware()
    {
        var partes = new List<string>();
        var nucleos = Nucleos();
        if (nucleos > 0) partes.Add($"{nucleos} núcleos");
        partes.Add($"{Math.Round(Memoria().Total / 1024.0 / 1024 / 1024)} GB RAM");
        var disco = TipoDiscoDoWindows();
        if (disco.Length > 0) partes.Add(disco);
        partes.Add(VersaoWindows().Contains("Windows 11") ? "Windows 11" : "Windows 10");
        return string.Join(" · ", partes);
    }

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
