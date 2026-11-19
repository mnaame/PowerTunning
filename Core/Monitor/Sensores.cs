using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace PowerTuning.Core;

/// <summary>As 7 medidas do monitor da barra de tarefas, na ordem dos bits da máscara.</summary>
public enum Medida { CpuUso, CpuTemp, Ram, GpuUso, GpuTemp, Vram, SsdTemp }

/// <summary>
/// Lê CPU, RAM, GPU, VRAM e as temperaturas (CPU, GPU e SSD) para a barra do Power Tuning.
/// Lógica portada do TraySense (mesmo autor), com as mesmas fontes de dados:
/// - CPU: GetSystemTimes (diferença entre duas leituras, como o Gerenciador de Tarefas);
/// - RAM: GlobalMemoryStatusEx;
/// - GPU e VRAM: contadores "GPU Engine" e "GPU Adapter Memory" (PDH) filtrados pela placa principal;
/// - temperatura da GPU: D3DKMT (o mesmo dado do Gerenciador de Tarefas) ou, na NVIDIA, a nvml.dll;
/// - temperatura da CPU: PawnIO (ver PawnIO.cs) ou, sem ele, a "Thermal Zone" do ACPI;
/// - temperatura do SSD: IOCTL_STORAGE_QUERY_PROPERTY no disco do Windows.
/// Crie um objeto e chame Ler() sempre no mesmo intervalo (a CPU é calculada pela diferença).
/// </summary>
public sealed class Sensores : IDisposable
{
    public const int Quantidade = 7;
    public const uint TodasAsMedidas = (1u << Quantidade) - 1;

    public static readonly string[] Nomes =
        ["Uso da CPU", "Temperatura da CPU", "Uso da RAM", "Uso da GPU", "Temperatura da GPU", "Uso da VRAM", "Temperatura do SSD"];

    public static bool EhTemperatura(Medida m) => m is Medida.CpuTemp or Medida.GpuTemp or Medida.SsdTemp;

    /// <summary>Quais medidas ler (bit 0 = CpuUso ... bit 6 = SsdTemp).</summary>
    public uint Mascara { get; private set; } = TodasAsMedidas;

    private readonly double[] _valor = new double[Quantidade];
    private readonly bool[] _ok = new bool[Quantidade];

    public double Valor(Medida m) => _valor[(int)m];
    public bool Ok(Medida m) => _ok[(int)m];
    public bool Ligada(Medida m) => (Mascara & (1u << (int)m)) != 0;

    public double RamUsadaGB { get; private set; }
    public double RamTotalGB { get; private set; }
    public double VramUsadaGB { get; private set; }
    public double VramTotalGB => _vramTotal / 1073741824.0;
    public string NomeGpu { get; private set; } = "";

    private volatile bool _remontar = true;
    private IntPtr _consulta, _contTermica, _contMotor, _contMemoria;
    private byte[] _buffer = new byte[16 * 1024];

    private bool _temGpu;
    private ulong _vramTotal;
    private string _luid = "";      // "luid_0x00000000_0x0000D1C3": aparece no nome de cada contador da placa
    private uint _adaptadorKmt;
    private IntPtr _nvDispositivo;
    private NvTemperatura? _nvTemperatura;

    private SafeFileHandle? _disco;
    private uint _contadorDisco;
    private ulong _ociosoAnterior, _totalAnterior;

    public Sensores()
    {
        IniciarGpu();
        IniciarDisco();
        PawnIO.Iniciar();
        LerCpu(); // primeira leitura: só guarda a base para a próxima
    }

    public void DefinirMascara(uint mascara)
    {
        if ((mascara & TodasAsMedidas) == 0) return; // pelo menos uma ligada
        Mascara = mascara & TodasAsMedidas;
        _remontar = true;
    }

    /// <summary>Depois de instalar o PawnIO a temperatura da CPU muda de fonte: remonta a consulta.</summary>
    public void Remontar() => _remontar = true;

    /// <summary>Faz uma leitura de tudo o que está ligado. Rápido (milissegundos), mas chame fora da tela.</summary>
    public void Ler()
    {
        if (_remontar) { _remontar = false; MontarConsulta(); }
        if (Ligada(Medida.CpuUso)) LerCpu();
        if (Ligada(Medida.Ram)) LerRam();
        if (_consulta != IntPtr.Zero && PdhCollectQueryData(_consulta) == 0)
        {
            if (_contTermica != IntPtr.Zero) LerZonaTermica();
            if (_contMotor != IntPtr.Zero) LerUsoGpu();
            if (_contMemoria != IntPtr.Zero) LerVram();
        }
        if (Ligada(Medida.GpuTemp)) LerTempGpu();
        if (Ligada(Medida.CpuTemp))
        {
            if (PawnIO.LerTemperatura() is { } t) Definir(Medida.CpuTemp, t);
            else if (_contTermica == IntPtr.Zero) _ok[(int)Medida.CpuTemp] = false;
        }
        // A temperatura do SSD muda devagar: lê a cada 5 voltas (ou enquanto ainda não leu)
        if (Ligada(Medida.SsdTemp) && (_contadorDisco++ % 5 == 0 || !Ok(Medida.SsdTemp))) LerTempSsd();
    }

    private void Definir(Medida m, double valor)
    {
        _valor[(int)m] = valor;
        _ok[(int)m] = true;
    }

    // ---------- CPU e RAM ----------

    private void LerCpu()
    {
        if (!GetSystemTimes(out var ocioso, out var nucleo, out var usuario)) return;
        ulong total = nucleo + usuario; // o tempo do núcleo já inclui o ocioso
        if (_totalAnterior != 0 && total > _totalAnterior)
            Definir(Medida.CpuUso, 100.0 * (1.0 - (double)(ocioso - _ociosoAnterior) / (total - _totalAnterior)));
        _ociosoAnterior = ocioso;
        _totalAnterior = total;
    }

    private void LerRam()
    {
        var m = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (!GlobalMemoryStatusEx(ref m) || m.ullTotalPhys == 0) return;
        RamTotalGB = m.ullTotalPhys / 1073741824.0;
        RamUsadaGB = (m.ullTotalPhys - m.ullAvailPhys) / 1073741824.0;
        Definir(Medida.Ram, 100.0 * (m.ullTotalPhys - m.ullAvailPhys) / m.ullTotalPhys);
    }

    // ---------- contadores PDH (GPU, VRAM, zona térmica) ----------

    private void MontarConsulta()
    {
        if (_consulta != IntPtr.Zero) { PdhCloseQuery(_consulta); _consulta = IntPtr.Zero; }
        _contTermica = _contMotor = _contMemoria = IntPtr.Zero;
        if (!Ligada(Medida.CpuTemp) && !Ligada(Medida.GpuUso) && !Ligada(Medida.Vram)) return;
        if (PdhOpenQuery(null, IntPtr.Zero, out _consulta) != 0) { _consulta = IntPtr.Zero; return; }

        // Nomes em inglês (PdhAddEnglishCounter) funcionam em qualquer idioma do Windows
        if (Ligada(Medida.CpuTemp) && PawnIO.Estado != EstadoPawnIO.Ok &&
            PdhAddEnglishCounter(_consulta, @"\Thermal Zone Information(*)\Temperature", IntPtr.Zero, out _contTermica) != 0)
            _contTermica = IntPtr.Zero;
        if (_temGpu && Ligada(Medida.GpuUso) &&
            PdhAddEnglishCounter(_consulta, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero, out _contMotor) != 0)
            _contMotor = IntPtr.Zero;
        if (_temGpu && Ligada(Medida.Vram) &&
            PdhAddEnglishCounter(_consulta, @"\GPU Adapter Memory(*)\Dedicated Usage", IntPtr.Zero, out _contMemoria) != 0)
            _contMemoria = IntPtr.Zero;
        PdhCollectQueryData(_consulta); // contadores de taxa precisam de uma coleta de base
    }

    /// <summary>Itens (nome da instância, valor) de um contador com curinga (*).</summary>
    private List<(string Nome, double Valor)>? Itens(IntPtr contador)
    {
        var tamanho = (uint)_buffer.Length;
        var h = GCHandle.Alloc(_buffer, GCHandleType.Pinned);
        uint status, quantidade;
        try { status = PdhGetFormattedCounterArray(contador, FormatoDouble, ref tamanho, out quantidade, h.AddrOfPinnedObject()); }
        finally { h.Free(); }
        if (status == MaisDados)
        {
            _buffer = new byte[tamanho];
            h = GCHandle.Alloc(_buffer, GCHandleType.Pinned);
            try { status = PdhGetFormattedCounterArray(contador, FormatoDouble, ref tamanho, out quantidade, h.AddrOfPinnedObject()); }
            finally { h.Free(); }
        }
        if (status != 0) return null;

        // PDH_FMT_COUNTERVALUE_ITEM_W: ponteiro do nome (8), CStatus (4) + alinhamento (4), double (8) = 24 bytes.
        // Os nomes apontam para dentro do próprio buffer, então leio enquanto ele está fixo na memória.
        var lista = new List<(string, double)>((int)quantidade);
        h = GCHandle.Alloc(_buffer, GCHandleType.Pinned);
        try
        {
            var inicio = h.AddrOfPinnedObject();
            for (var i = 0; i < quantidade; i++)
            {
                var item = inicio + i * 24;
                var cStatus = (uint)Marshal.ReadInt32(item, 8);
                if (cStatus is not (0 or 1)) continue; // PDH_CSTATUS_VALID_DATA / NEW_DATA
                var nome = Marshal.PtrToStringUni(Marshal.ReadIntPtr(item)) ?? "";
                lista.Add((nome, BitConverter.Int64BitsToDouble(Marshal.ReadInt64(item, 16))));
            }
        }
        finally { h.Free(); }
        return lista;
    }

    private bool DaPlaca(string nomeInstancia) => nomeInstancia.Contains(_luid, StringComparison.OrdinalIgnoreCase);

    private void LerZonaTermica()
    {
        _ok[(int)Medida.CpuTemp] = false;
        var itens = Itens(_contTermica);
        if (itens == null) return;
        var maior = itens.Count > 0 ? itens.Max(i => i.Valor) : 0;
        if (maior > 200) Definir(Medida.CpuTemp, maior - 273.15); // vem em Kelvin
    }

    /// <summary>
    /// Igual ao Gerenciador de Tarefas: soma o uso de cada motor (3D, cópia, vídeo...) de todos os
    /// processos e mostra o motor mais ocupado.
    /// </summary>
    private void LerUsoGpu()
    {
        _ok[(int)Medida.GpuUso] = false;
        var itens = Itens(_contMotor);
        if (itens == null) return;
        var motores = new double[64];
        foreach (var (nome, valor) in itens)
        {
            if (!DaPlaca(nome)) continue;
            var pos = nome.IndexOf("_eng_", StringComparison.Ordinal);
            if (pos < 0) continue;
            var fim = pos + 5;
            while (fim < nome.Length && char.IsDigit(nome[fim])) fim++;
            if (int.TryParse(nome.AsSpan(pos + 5, fim - pos - 5), out var k) && k is >= 0 and < 64) motores[k] += valor;
        }
        Definir(Medida.GpuUso, Math.Min(100, motores.Max()));
    }

    private void LerVram()
    {
        _ok[(int)Medida.Vram] = false;
        var itens = Itens(_contMemoria);
        if (itens == null || _vramTotal == 0) return;
        var daPlaca = itens.Where(i => DaPlaca(i.Nome)).ToList();
        if (daPlaca.Count == 0) return;
        var usada = daPlaca.Sum(i => i.Valor);
        VramUsadaGB = usada / 1073741824.0;
        Definir(Medida.Vram, 100.0 * usada / _vramTotal);
    }

    // ---------- placa de vídeo ----------

    /// <summary>Escolhe a placa com mais memória dedicada (ignora o adaptador de software da Microsoft).</summary>
    private void IniciarGpu()
    {
        try
        {
            var iid = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"); // IDXGIFactory1
            if (CreateDXGIFactory1(ref iid, out var fabrica) != 0) return;
            try
            {
                // DXGI é COM: os métodos ficam numa tabela (vtable). EnumAdapters1 é o 13º (índice 12), GetDesc1 o 11º (10)
                var enumerar = Metodo<EnumAdapters1Fn>(fabrica, 12);
                for (uint i = 0; enumerar(fabrica, i, out var adaptador) == 0; i++)
                {
                    try
                    {
                        if (Metodo<GetDesc1Fn>(adaptador, 10)(adaptador, out var d) != 0) continue;
                        if ((d.Flags & 2) != 0 || d.VendorId == 0x1414) continue; // software / Microsoft Basic Render
                        if (_temGpu && (ulong)d.DedicatedVideoMemory <= _vramTotal) continue;
                        _vramTotal = (ulong)d.DedicatedVideoMemory;
                        _luidPlaca = d.AdapterLuid;
                        _temGpu = true;
                        NomeGpu = d.Description.Length > 64 ? d.Description[..64] : d.Description;
                    }
                    finally { Marshal.Release(adaptador); }
                }
            }
            finally { Marshal.Release(fabrica); }
        }
        catch (Exception ex) { Log.Erro($"Sensores: placa de vídeo: {ex.Message}"); }
        if (!_temGpu) return;

        _luid = $"luid_0x{(uint)_luidPlaca.HighPart:X8}_0x{_luidPlaca.LowPart:X8}";
        var abrir = new D3DKMT_OPENADAPTERFROMLUID { AdapterLuid = _luidPlaca };
        if (D3DKMTOpenAdapterFromLuid(ref abrir) == 0) _adaptadorKmt = abrir.hAdapter;

        // Sem temperatura pelo D3DKMT (drivers antigos), tenta a biblioteca da NVIDIA
        if (TempKmt() == null) IniciarNvml();
        Log.Info($"Sensores: GPU \"{NomeGpu}\", {Formato.Bytes((long)_vramTotal)} de VRAM, " +
                 $"temperatura por {(TempKmt() != null ? "D3DKMT" : _nvTemperatura != null ? "NVML" : "nenhuma fonte")}.");
    }

    private LUID _luidPlaca;

    private double? TempKmt()
    {
        if (_adaptadorKmt == 0) return null;
        var dados = new D3DKMT_ADAPTER_PERFDATA();
        var h = GCHandle.Alloc(dados, GCHandleType.Pinned);
        try
        {
            var q = new D3DKMT_QUERYADAPTERINFO
            {
                hAdapter = _adaptadorKmt, Type = 62, // KMTQAITYPE_ADAPTERPERFDATA
                pPrivateDriverData = h.AddrOfPinnedObject(), PrivateDriverDataSize = (uint)Marshal.SizeOf<D3DKMT_ADAPTER_PERFDATA>(),
            };
            if (D3DKMTQueryAdapterInfo(ref q) != 0) return null;
            dados = (D3DKMT_ADAPTER_PERFDATA)h.Target!;
        }
        finally { h.Free(); }
        return dados.Temperature == 0 ? null : dados.Temperature / 10.0; // décimos de grau
    }

    private void IniciarNvml()
    {
        var caminhos = new[]
        {
            Path.Combine(Environment.SystemDirectory, "nvml.dll"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"NVIDIA Corporation\NVSMI\nvml.dll"),
        };
        foreach (var caminho in caminhos)
        {
            if (!File.Exists(caminho) || !NativeLibrary.TryLoad(caminho, out var nv)) continue;
            if (NativeLibrary.TryGetExport(nv, "nvmlInit_v2", out var pInit) &&
                NativeLibrary.TryGetExport(nv, "nvmlDeviceGetHandleByIndex_v2", out var pHandle) &&
                NativeLibrary.TryGetExport(nv, "nvmlDeviceGetTemperature", out var pTemp) &&
                Marshal.GetDelegateForFunctionPointer<NvInit>(pInit)() == 0 &&
                Marshal.GetDelegateForFunctionPointer<NvHandle>(pHandle)(0, out _nvDispositivo) == 0)
            {
                _nvTemperatura = Marshal.GetDelegateForFunctionPointer<NvTemperatura>(pTemp);
                return;
            }
            NativeLibrary.Free(nv);
        }
    }

    private void LerTempGpu()
    {
        _ok[(int)Medida.GpuTemp] = false;
        if (TempKmt() is { } t) Definir(Medida.GpuTemp, t);
        else if (_nvTemperatura != null && _nvTemperatura(_nvDispositivo, 0, out var nt) == 0) Definir(Medida.GpuTemp, nt);
    }

    // ---------- SSD ----------

    /// <summary>Abre o disco físico onde está o Windows (acesso 0 = só consultas, sem ler dados).</summary>
    private void IniciarDisco()
    {
        uint numero = 0;
        var letra = Path.GetPathRoot(Environment.SystemDirectory)?[0] ?? 'C';
        using (var volume = CreateFile($@"\\.\{letra}:", 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
        {
            var b = new byte[256];
            if (!volume.IsInvalid && DeviceIoControl(volume, IoctlExtensoesDoVolume, null, 0, b, (uint)b.Length, out _, IntPtr.Zero))
                numero = BitConverter.ToUInt32(b, 8); // VOLUME_DISK_EXTENTS.Extents[0].DiskNumber
        }
        var disco = CreateFile($@"\\.\PhysicalDrive{numero}", 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (disco.IsInvalid) disco.Dispose();
        else _disco = disco;
    }

    private void LerTempSsd()
    {
        _ok[(int)Medida.SsdTemp] = false;
        if (_disco == null) return;
        var pedido = new byte[12];
        BitConverter.TryWriteBytes(pedido.AsSpan(0), 52); // StorageDeviceTemperatureProperty
        BitConverter.TryWriteBytes(pedido.AsSpan(4), 0);  // PropertyStandardQuery
        var b = new byte[512];
        if (!DeviceIoControl(_disco, IoctlConsultarPropriedade, pedido, 12, b, (uint)b.Length, out var lidos, IntPtr.Zero)) return;

        // STORAGE_TEMPERATURE_DATA_DESCRIPTOR: Version, Size (4 + 4), Critical, Warning (2 + 2), InfoCount (2, no byte 12),
        // reservado até o byte 24; depois um STORAGE_TEMPERATURE_INFO de 16 bytes por sensor (Temperature no byte 2)
        if (lidos < 40) return;
        var quantidade = BitConverter.ToUInt16(b, 12);
        var maior = -1000;
        for (var i = 0; i < quantidade && 24 + (i + 1) * 16 <= lidos; i++)
            maior = Math.Max(maior, BitConverter.ToInt16(b, 24 + i * 16 + 2));
        if (maior is > 0 and < 150) Definir(Medida.SsdTemp, maior);
    }

    public void Dispose()
    {
        if (_consulta != IntPtr.Zero) { PdhCloseQuery(_consulta); _consulta = IntPtr.Zero; }
        if (_adaptadorKmt != 0)
        {
            var fechar = new D3DKMT_CLOSEADAPTER { hAdapter = _adaptadorKmt };
            D3DKMTCloseAdapter(ref fechar);
            _adaptadorKmt = 0;
        }
        _disco?.Dispose();
    }

    // ---------- API do Windows ----------

    private const uint FormatoDouble = 0x00000200 | 0x00008000;  // PDH_FMT_DOUBLE | PDH_FMT_NOCAP100
    private const uint MaisDados = 0x800007D2;                   // PDH_MORE_DATA
    private const uint IoctlExtensoesDoVolume = 0x00560000;      // IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS
    private const uint IoctlConsultarPropriedade = 0x002D1400;   // IOCTL_STORAGE_QUERY_PROPERTY

    private static T Metodo<T>(IntPtr objetoCom, int indice) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(objetoCom), indice * IntPtr.Size));

    private delegate int EnumAdapters1Fn(IntPtr eu, uint indice, out IntPtr adaptador);
    private delegate int GetDesc1Fn(IntPtr eu, out DXGI_ADAPTER_DESC1 descricao);
    private delegate int NvInit();
    private delegate int NvHandle(uint indice, out IntPtr dispositivo);
    private delegate int NvTemperatura(IntPtr dispositivo, int sensor, out uint graus);

    [StructLayout(LayoutKind.Sequential)]
    private struct LUID { public uint LowPart; public int HighPart; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DXGI_ADAPTER_DESC1
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint VendorId, DeviceId, SubSysId, Revision;
        public nuint DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
        public LUID AdapterLuid;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct D3DKMT_OPENADAPTERFROMLUID { public LUID AdapterLuid; public uint hAdapter; }

    [StructLayout(LayoutKind.Sequential)]
    private struct D3DKMT_CLOSEADAPTER { public uint hAdapter; }

    [StructLayout(LayoutKind.Sequential)]
    private struct D3DKMT_QUERYADAPTERINFO { public uint hAdapter; public int Type; public IntPtr pPrivateDriverData; public uint PrivateDriverDataSize; }

    [StructLayout(LayoutKind.Sequential)]
    private struct D3DKMT_ADAPTER_PERFDATA
    {
        public uint PhysicalAdapterIndex;
        public ulong MemoryFrequency, MaxMemoryFrequency, MaxMemoryFrequencyOC, MemoryBandwidth, PCIEBandwidth;
        public uint FanRPM, Power, Temperature;
        public byte PowerStateOverride;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out ulong ocioso, out ulong nucleo, out ulong usuario);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, EntryPoint = "PdhOpenQueryW")]
    private static extern uint PdhOpenQuery(string? fonte, IntPtr usuario, out IntPtr consulta);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, EntryPoint = "PdhAddEnglishCounterW")]
    private static extern uint PdhAddEnglishCounter(IntPtr consulta, string caminho, IntPtr usuario, out IntPtr contador);

    [DllImport("pdh.dll")]
    private static extern uint PdhCollectQueryData(IntPtr consulta);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, EntryPoint = "PdhGetFormattedCounterArrayW")]
    private static extern uint PdhGetFormattedCounterArray(IntPtr contador, uint formato, ref uint tamanho, out uint quantidade, IntPtr itens);

    [DllImport("pdh.dll")]
    private static extern uint PdhCloseQuery(IntPtr consulta);

    [DllImport("dxgi.dll")]
    private static extern int CreateDXGIFactory1(ref Guid iid, out IntPtr fabrica);

    [DllImport("gdi32.dll")]
    private static extern int D3DKMTOpenAdapterFromLuid(ref D3DKMT_OPENADAPTERFROMLUID dados);

    [DllImport("gdi32.dll")]
    private static extern int D3DKMTQueryAdapterInfo(ref D3DKMT_QUERYADAPTERINFO dados);

    [DllImport("gdi32.dll")]
    private static extern int D3DKMTCloseAdapter(ref D3DKMT_CLOSEADAPTER dados);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateFileW")]
    private static extern SafeFileHandle CreateFile(string nome, uint acesso, uint compartilhar, IntPtr seguranca,
        uint criacao, uint atributos, IntPtr modelo);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(SafeFileHandle dispositivo, uint codigo, byte[]? entrada, uint tamEntrada,
        byte[]? saida, uint tamSaida, out uint lidos, IntPtr sobreposto);
}
