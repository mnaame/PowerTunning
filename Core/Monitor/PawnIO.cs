using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;

namespace PowerTuning.Core;

/// <summary>Situação do acesso ao sensor de temperatura da CPU.</summary>
public enum EstadoPawnIO { NaoTentado, Ok, SemDriver, SemModulo, SemAdmin, Falhou, NaoSuportado }

/// <summary>
/// Temperatura da CPU pelo PawnIO, o driver assinado e de código aberto que o LibreHardwareMonitor usa.
/// O Windows não deixa um programa ler o sensor da CPU sozinho: o valor fica num registrador do
/// processador (MSR na Intel, SMN na AMD) que só o núcleo do sistema acessa. O PawnIO executa
/// "módulos" pequenos e assinados que fazem só essa leitura; os dois que usamos ficam dentro do .exe
/// (Assets\PawnIO, licença LGPL-2.1).
/// Lógica portada do TraySense (mesmo autor do Power Tuning).
/// </summary>
public static class PawnIO
{
    public static EstadoPawnIO Estado { get; private set; } = EstadoPawnIO.NaoTentado;

    // Instalador oficial do driver, conferido pelo SHA-256 antes de rodar (o mesmo que o TraySense fixa)
    private const string UrlInstalador = "https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe";
    private const string Sha256Instalador = "1f519a22e47187f70a1379a48ca604981c4fcf694f4e65b734aaa74a9fba3032";

    private const string CaminhoDispositivo = @"\\?\GLOBALROOT\Device\PawnIO";
    private const uint IoctlCarregar = 0xA1B22084;  // IOCTL_PIO_LOAD: entrega o módulo ao driver
    private const uint IoctlExecutar = 0xA1B22104;  // IOCTL_PIO_EXEC: chama uma função do módulo

    private enum Fabricante { Desconhecido, Intel, Amd }

    private static readonly object Trava = new();
    private static SafeFileHandle? _driver;
    private static Fabricante _fabricante;
    private static int _tjMax;        // Intel: temperatura máxima; o sensor informa "quanto falta" para ela
    private static Mutex? _mutexPci;  // AMD: o mesmo mutex que LibreHardwareMonitor, HWiNFO etc. usam no barramento

    /// <summary>True quando o driver está instalado (o dispositivo existe), mesmo sem módulo carregado.</summary>
    public static bool DriverInstalado()
    {
        using var h = CreateFile(CaminhoDispositivo, 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        return !h.IsInvalid || Marshal.GetLastWin32Error() == 5; // 5 = acesso negado: existe, só falta admin
    }

    /// <summary>Abre o driver e carrega o módulo do processador. Pode ser chamado de novo depois de instalar.</summary>
    public static void Iniciar()
    {
        lock (Trava)
        {
            _driver?.Dispose();
            _driver = null;

            _fabricante = LerFabricante();
            if (_fabricante == Fabricante.Desconhecido) { Estado = EstadoPawnIO.NaoSuportado; return; }

            var h = CreateFile(CaminhoDispositivo, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h.IsInvalid)
            {
                Estado = Marshal.GetLastWin32Error() == 5 ? EstadoPawnIO.SemAdmin : EstadoPawnIO.SemDriver;
                h.Dispose();
                return;
            }

            var modulo = LerModulo(_fabricante == Fabricante.Intel ? "IntelMSR.bin" : "AMDFamily17.bin");
            if (modulo == null) { Estado = EstadoPawnIO.SemModulo; h.Dispose(); return; }
            if (!DeviceIoControl(h, IoctlCarregar, modulo, (uint)modulo.Length, null, 0, out _, IntPtr.Zero))
            {
                Log.Erro($"PawnIO: o driver recusou o módulo (erro {Marshal.GetLastWin32Error()}).");
                Estado = EstadoPawnIO.Falhou;
                h.Dispose();
                return;
            }

            _driver = h;
            Estado = EstadoPawnIO.Ok;
            if (_fabricante == Fabricante.Intel)
            {
                // MSR 0x1A2 (IA32_TEMPERATURE_TARGET), bits 16-23 = TjMax. Valor estranho -> 100 °C, o mais comum
                _tjMax = Executar("ioctl_read_msr", 0x1A2, out var v) ? (int)((v >> 16) & 0xFF) : 0;
                if (_tjMax is < 60 or > 130) _tjMax = 100;
            }
            else
            {
                try { _mutexPci ??= new Mutex(false, @"Global\Access_PCI"); }
                catch (Exception ex) { Log.Erro($"PawnIO: mutex Access_PCI: {ex.Message}"); }
            }
            Log.Info($"PawnIO: sensor da CPU ligado ({_fabricante}).");
        }
    }

    /// <summary>Temperatura atual da CPU em °C, ou null quando não dá para ler.</summary>
    public static double? LerTemperatura()
    {
        if (Estado != EstadoPawnIO.Ok) return null;
        lock (Trava)
        {
            if (_driver == null) return null;
            double t;
            if (_fabricante == Fabricante.Intel)
            {
                // MSR 0x1B1 (IA32_PACKAGE_THERM_STATUS), bits 16-22 = graus abaixo do TjMax
                if (!Executar("ioctl_read_msr", 0x1B1, out var v)) return null;
                t = _tjMax - (double)((v >> 16) & 0x7F);
            }
            else
            {
                // Registrador SMN 0x59800 (Tctl) dos Ryzen/EPYC: bits 21-31 em oitavos de grau;
                // com o bit 19 ligado a escala começa em -49 °C
                var pegou = false;
                try { pegou = _mutexPci?.WaitOne(20) ?? true; }
                catch (AbandonedMutexException) { pegou = true; } // o dono anterior fechou sem soltar: agora é nosso
                if (!pegou) return null;
                try
                {
                    if (!Executar("ioctl_read_smn", 0x00059800, out var v)) return null;
                    t = ((v >> 21) & 0x7FF) / 8.0;
                    if ((v & 0x80000) != 0) t -= 49.0;
                }
                finally { _mutexPci?.ReleaseMutex(); }
            }
            return t is > 0 and < 125 ? t : null;
        }
    }

    /// <summary>
    /// Baixa o instalador oficial do PawnIO (GitHub do autor), confere o SHA-256 e instala em silêncio.
    /// O arquivo fica numa pasta em Arquivos de Programas (só administrador grava lá) e é apagado no fim.
    /// </summary>
    public static async Task<(bool Ok, string Mensagem)> InstalarAsync()
    {
        byte[] dados;
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("PowerTuning");
            dados = await http.GetByteArrayAsync(UrlInstalador);
        }
        catch (Exception ex)
        {
            Log.Erro($"PawnIO: download falhou: {ex.Message}");
            return (false, "Não foi possível baixar o instalador do PawnIO do GitHub. Confira a internet.");
        }

        var hash = Convert.ToHexString(SHA256.HashData(dados));
        if (!hash.Equals(Sha256Instalador, StringComparison.OrdinalIgnoreCase))
        {
            Log.Erro($"PawnIO: SHA-256 não confere ({hash}). Instalador NÃO executado.");
            return (false, "O instalador baixado não confere com a assinatura conhecida, por isso não foi executado.");
        }

        var pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PowerTuning");
        var exe = Path.Combine(pasta, "PawnIO_setup.exe");
        try
        {
            var info = Directory.CreateDirectory(pasta);
            if (info.Attributes.HasFlag(FileAttributes.ReparsePoint))
                return (false, "A pasta do Power Tuning em Arquivos de Programas é um atalho (reparse point); instalação cancelada.");
            await File.WriteAllBytesAsync(exe, dados);

            var p = Process.Start(new ProcessStartInfo(exe, "-install -silent")
            {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = pasta,
            });
            if (p == null) return (false, "O instalador do PawnIO não abriu.");
            using (p)
            {
                using var limite = new CancellationTokenSource(TimeSpan.FromMinutes(3));
                await p.WaitForExitAsync(limite.Token);
                if (p.ExitCode is not (0 or 3010)) // 3010 = instalado, pede reinício
                {
                    Log.Erro($"PawnIO: instalador terminou com código {p.ExitCode}.");
                    return (false, $"O instalador do PawnIO informou um erro (código {p.ExitCode}).");
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception or OperationCanceledException)
        {
            Log.Erro($"PawnIO: instalação falhou: {ex.Message}");
            return (false, $"A instalação do PawnIO falhou: {ex.Message}");
        }
        finally
        {
            try { File.Delete(exe); } catch (Exception ex) { Log.Erro($"PawnIO: não apagou {exe}: {ex.Message}"); }
        }

        Log.Info("PawnIO 2.2.0 instalado (SHA-256 conferido).");
#if !MONITOR_LEVE
        // O atendimento só existe na janela do Power Tuning (o monitor leve não tem atendimento aberto)
        Atendimento.Registrar("Instalou o driver PawnIO (sensor de temperatura da CPU)");
#endif
        Iniciar();
        return (true, "Temperatura da CPU ligada.");
    }

    // ---------- detalhes ----------

    private static Fabricante LerFabricante()
    {
        if (!X86Base.IsSupported) return Fabricante.Desconhecido;
        var ebx = (uint)X86Base.CpuId(0, 0).Ebx;          // começo do nome do fabricante
        return ebx switch
        {
            0x756e6547 => Fabricante.Intel,                  // "Genu"ineIntel
            0x68747541 => Fabricante.Amd,                    // "Auth"enticAMD
            _ => Fabricante.Desconhecido,
        };
    }

    private static byte[]? LerModulo(string nome)
    {
        using var s = typeof(PawnIO).Assembly.GetManifestResourceStream($"PowerTuning.Assets.PawnIO.{nome}");
        if (s == null) return null;
        var dados = new byte[s.Length];
        s.ReadExactly(dados);
        return dados;
    }

    /// <summary>Chama uma função do módulo: 32 bytes com o nome + 8 bytes de entrada, 8 bytes de saída.</summary>
    private static bool Executar(string funcao, ulong entrada, out ulong saida)
    {
        saida = 0;
        var pedido = new byte[40];
        System.Text.Encoding.ASCII.GetBytes(funcao, 0, Math.Min(funcao.Length, 31), pedido, 0);
        BitConverter.TryWriteBytes(pedido.AsSpan(32), entrada);
        var resposta = new byte[8];
        if (_driver == null || !DeviceIoControl(_driver, IoctlExecutar, pedido, 40, resposta, 8, out var lidos, IntPtr.Zero) || lidos < 8)
            return false;
        saida = BitConverter.ToUInt64(resposta);
        return true;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateFileW")]
    private static extern SafeFileHandle CreateFile(string nome, uint acesso, uint compartilhar, IntPtr seguranca,
        uint criacao, uint atributos, IntPtr modelo);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(SafeFileHandle dispositivo, uint codigo, byte[]? entrada, uint tamEntrada,
        byte[]? saida, uint tamSaida, out uint lidos, IntPtr sobreposto);
}
