using System.Runtime.InteropServices;

namespace PowerTuning.Core;

/// <summary>Um monitor ligado: resolução e taxa de atualização (Hz) atual e a maior disponível.</summary>
/// <param name="Dispositivo">Nome interno do Windows (ex.: \\.\DISPLAY1), usado para trocar o modo.</param>
public record MonitorInfo(string Dispositivo, string Nome, int Largura, int Altura, int Bits, int HzAtual, int HzMaximo)
{
    public string Resolucao => $"{Largura} x {Altura}";
}

/// <summary>
/// Monitores e taxa de atualização pela API do Windows (user32: EnumDisplayDevices,
/// EnumDisplaySettings, ChangeDisplaySettingsEx), a mesma que a tela "Configurações de vídeo" usa.
/// O WMI (Win32_VideoController) informa um Hz só por placa de vídeo; aqui é por monitor.
/// </summary>
public static class Monitores
{
    public static List<MonitorInfo> Listar()
    {
        var lista = new List<MonitorInfo>();
        var saida = NovoDispositivo();
        for (uint i = 0; EnumDisplayDevices(null, i, ref saida, 0); i++, saida = NovoDispositivo())
        {
            if ((saida.StateFlags & ConectadoNaAreaDeTrabalho) == 0) continue;

            var atual = NovoModo();
            if (!EnumDisplaySettings(saida.DeviceName, ModoAtual, ref atual)) continue;

            // Maior Hz entre os modos com a MESMA resolução e cor (trocar a resolução não é o objetivo)
            var maximo = (int)atual.dmDisplayFrequency;
            var modo = NovoModo();
            for (var m = 0; EnumDisplaySettings(saida.DeviceName, m, ref modo); m++, modo = NovoModo())
            {
                if (modo.dmPelsWidth == atual.dmPelsWidth && modo.dmPelsHeight == atual.dmPelsHeight &&
                    modo.dmBitsPerPel == atual.dmBitsPerPel && (modo.dmDisplayFlags & Entrelacado) == 0)
                    maximo = Math.Max(maximo, (int)modo.dmDisplayFrequency);
            }

            // O monitor é o dispositivo "filho" da saída de vídeo. Com a opção NomeDaInterface, o DeviceID vem
            // como \\?\DISPLAY#AOC2402#5&abc&0&UID1#{...}, que serve para achar o nome real (EDID) no WMI.
            var monitor = NovoDispositivo();
            var nome = saida.DeviceString;
            if (EnumDisplayDevices(saida.DeviceName, 0, ref monitor, NomeDaInterface))
                nome = NomeReal(monitor.DeviceID) ?? (monitor.DeviceString.Length > 0 ? monitor.DeviceString : nome);
            var numero = saida.DeviceName.Replace(@"\\.\DISPLAY", "");

            lista.Add(new MonitorInfo(saida.DeviceName, $"Tela {numero} ({nome})", (int)atual.dmPelsWidth, (int)atual.dmPelsHeight,
                (int)atual.dmBitsPerPel, (int)atual.dmDisplayFrequency, maximo));
        }
        return lista;
    }

    /// <summary>
    /// Troca a taxa de atualização de um monitor, mantendo a resolução. Primeiro pergunta ao driver
    /// se o modo é aceito (CDS_TEST); só então aplica e grava. Devolve o Hz anterior, para poder voltar.
    /// </summary>
    public static int DefinirHz(string dispositivo, int hz, bool soTestar = false)
    {
        var modo = NovoModo();
        if (!EnumDisplaySettings(dispositivo, ModoAtual, ref modo))
            throw new InvalidOperationException("Não foi possível ler o modo atual do monitor.");

        var anterior = (int)modo.dmDisplayFrequency;
        modo.dmDisplayFrequency = (uint)hz;
        modo.dmFields = CampoFrequencia | CampoLargura | CampoAltura | CampoCor;

        var teste = ChangeDisplaySettingsEx(dispositivo, ref modo, IntPtr.Zero, CdsTest, IntPtr.Zero);
        if (teste != Sucesso) throw new InvalidOperationException($"O monitor não aceita {hz} Hz nesta resolução (código {teste}).");
        if (soTestar) return anterior;

        var r = ChangeDisplaySettingsEx(dispositivo, ref modo, IntPtr.Zero, CdsGravar, IntPtr.Zero);
        if (r is not (Sucesso or PrecisaReiniciar))
            throw new InvalidOperationException($"O Windows recusou a troca para {hz} Hz (código {r}).");

        Log.Info($"Monitor {dispositivo}: {anterior} Hz -> {hz} Hz");
        return anterior;
    }

    /// <summary>
    /// Nome gravado no próprio monitor (EDID), ex.: "AOC 24G2". O Windows chama quase todos de
    /// "Monitor PnP genérico"; o nome real fica na classe WmiMonitorID (root\wmi).
    /// </summary>
    private static string? NomeReal(string idInterface)
    {
        try
        {
            // \\?\DISPLAY#AOC2402#5&abc&0&UID1#{guid}  ->  DISPLAY\AOC2402\5&abc&0&UID1
            var partes = idInterface.Split('#');
            if (partes.Length < 3) return null;
            var instancia = $@"{partes[0].Replace(@"\\?\", "")}\{partes[1]}\{partes[2]}";

            using var busca = new System.Management.ManagementObjectSearcher(@"root\wmi", "SELECT InstanceName, UserFriendlyName FROM WmiMonitorID");
            foreach (var m in busca.Get())
            {
                if (m["InstanceName"] is not string nomeInstancia ||
                    !nomeInstancia.StartsWith(instancia, StringComparison.OrdinalIgnoreCase)) continue;
                if (m["UserFriendlyName"] is not ushort[] letras) return null;
                var texto = new string(letras.TakeWhile(c => c != 0).Select(c => (char)c).ToArray()).Trim();
                return texto.Length > 0 ? texto : null;
            }
        }
        catch (Exception ex) { Log.Erro($"Nome do monitor: {ex.Message}"); }
        return null;
    }

    // ---------- API do Windows ----------

    private const uint NomeDaInterface = 0x1;            // EDD_GET_DEVICE_INTERFACE_NAME
    private const uint ConectadoNaAreaDeTrabalho = 0x1;  // DISPLAY_DEVICE_ATTACHED_TO_DESKTOP
    private const int ModoAtual = -1;                     // ENUM_CURRENT_SETTINGS
    private const uint Entrelacado = 0x2;                 // DM_INTERLACED
    private const uint CampoCor = 0x40000, CampoLargura = 0x80000, CampoAltura = 0x100000, CampoFrequencia = 0x400000;
    private const uint CdsGravar = 0x1, CdsTest = 0x2;    // CDS_UPDATEREGISTRY, CDS_TEST
    private const int Sucesso = 0, PrecisaReiniciar = 1;  // DISP_CHANGE_SUCCESSFUL, DISP_CHANGE_RESTART

    private static DISPLAY_DEVICE NovoDispositivo() => new() { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
    private static DEVMODE NovoModo() => new() { dmSize = (ushort)Marshal.SizeOf<DEVMODE>() };

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    // Versão "de vídeo" da estrutura DEVMODE (a parte de impressora não interessa aqui)
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public ushort dmSpecVersion;
        public ushort dmDriverVersion;
        public ushort dmSize;
        public ushort dmDriverExtra;
        public uint dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public uint dmDisplayOrientation;
        public uint dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel;
        public uint dmPelsWidth;
        public uint dmPelsHeight;
        public uint dmDisplayFlags;
        public uint dmDisplayFrequency;
        public uint dmICMMethod;
        public uint dmICMIntent;
        public uint dmMediaType;
        public uint dmDitherType;
        public uint dmReserved1;
        public uint dmReserved2;
        public uint dmPanningWidth;
        public uint dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettingsEx(string lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, uint dwflags, IntPtr lParam);
}
