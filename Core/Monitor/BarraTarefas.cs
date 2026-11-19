using System.Runtime.InteropServices;
using System.Windows.Automation;
using static PowerTuning.Core.Nativo;

namespace PowerTuning.Core;

/// <summary>
/// A barra do Power Tuning em UMA barra de tarefas (a principal ou a de outro monitor).
/// É uma janela "layered" (com transparência por pixel) colocada como FILHA da barra de tarefas do
/// Explorer, à esquerda da bandeja. Se o Windows não aceitar a janela como filha, ela vira uma janela
/// solta "sempre no topo" no mesmo lugar. Porte do BAR do TraySense.
/// </summary>
internal sealed class BarraTarefas : IDisposable
{
    public const string ClasseJanela = "PowerTuningBarra";

    public IntPtr Janela { get; private set; }
    public IntPtr BarraWindows { get; }
    public bool Principal { get; }
    private bool _filha;
    private int _largura;
    private bool _compacta;
    private int _larguraCheia;
    private RECT _ultimaPosicao;
    private string _assinatura = "";
    private readonly DesenhoBarra _desenho = new();

    /// <summary>Avisado quando o modo compacto muda (a barra precisa ser redesenhada).</summary>
    public event Action? PrecisaRedesenhar;

    public BarraTarefas(IntPtr barraWindows, bool principal)
    {
        BarraWindows = barraWindows;
        Principal = principal;
        Janela = CreateWindowEx(WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE, ClasseJanela, "", WS_POPUP,
            0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, GetModuleHandle(null), IntPtr.Zero);
        if (Janela == IntPtr.Zero) return;
        SetWindowLongPtr(Janela, GWL_STYLE, (IntPtr)(WS_CHILD | WS_CLIPSIBLINGS));
        if (SetParent(Janela, barraWindows) != IntPtr.Zero) _filha = true;
        else SetWindowLongPtr(Janela, GWL_STYLE, unchecked((IntPtr)(int)WS_POPUP));
    }

    public bool Viva => Janela != IntPtr.Zero && IsWindow(Janela) && IsWindow(BarraWindows);

    private int Dpi()
    {
        var d = GetDpiForWindow(BarraWindows);
        if (d == 0)
        {
            var dc = GetDC(IntPtr.Zero);
            d = (uint)GetDeviceCaps(dc, LOGPIXELSY);
            ReleaseDC(IntPtr.Zero, dc);
        }
        return Math.Max(96, (int)d);
    }

    private static int Escala(int v, int dpi) => (int)Math.Round((long)v * dpi / 96.0, MidpointRounding.AwayFromZero);

    /// <summary>Desenha os segmentos. Só redesenha quando algum número, cor ou tamanho mudou.</summary>
    public void Desenhar(Segmento[] sg, bool temaClaro, bool forcar, int deslocamento)
    {
        if (Janela == IntPtr.Zero) return;
        var altura = GetWindowRect(BarraWindows, out var tr) ? tr.Bottom - tr.Top : 40;
        var dpi = Dpi();
        _desenho.Dpi = dpi;

        var assinatura = $"{altura}|{dpi}|{temaClaro}|{sg.Length}|{_compacta}|" +
                         string.Concat(sg.Where(s => !s.Glifo).Select(s => $"{s.Texto}{s.Cor:X6}{s.Alfa}|")) +
                         string.Concat(sg.Where(s => s.Glifo).Select(s => $"{(int)s.Caractere}{s.Cor:X6}{s.Alfa},"));
        if (!forcar && assinatura == _assinatura) { Posicionar(deslocamento); return; }
        _assinatura = assinatura;

        var r = _desenho.Desenhar(sg, altura, temaClaro, _compacta);
        _larguraCheia = r.LarguraCheia;
        _largura = r.Largura;
        Aplicar(r);
        Posicionar(deslocamento);
    }

    /// <summary>Entrega os pixels ao Windows (UpdateLayeredWindow), que compõe a janela com transparência.</summary>
    private void Aplicar(DesenhoBarra.Resultado r)
    {
        var info = TelaGdi.Cabecalho(r.Largura, r.Altura);
        var dc = CreateCompatibleDC(IntPtr.Zero);
        var bmp = CreateDIBSection(dc, ref info, 0, out var bits, IntPtr.Zero, 0);
        if (bmp == IntPtr.Zero) { DeleteDC(dc); return; }
        Marshal.Copy(r.Pixels, 0, bits, r.Pixels.Length);
        var antes = SelectObject(dc, bmp);
        var tamanho = new SIZE { Cx = r.Largura, Cy = r.Altura };
        var origem = new POINT();
        var mistura = new BLENDFUNCTION { BlendOp = 0, SourceConstantAlpha = 255, AlphaFormat = 1 }; // AC_SRC_OVER, AC_SRC_ALPHA
        if (!UpdateLayeredWindow(Janela, IntPtr.Zero, IntPtr.Zero, ref tamanho, dc, ref origem, 0, ref mistura, ULW_ALPHA) && _filha)
        {
            VirarJanelaSolta();
            UpdateLayeredWindow(Janela, IntPtr.Zero, IntPtr.Zero, ref tamanho, dc, ref origem, 0, ref mistura, ULW_ALPHA);
        }
        SelectObject(dc, antes);
        DeleteObject(bmp);
        DeleteDC(dc);
    }

    private void VirarJanelaSolta()
    {
        SetParent(Janela, IntPtr.Zero);
        SetWindowLongPtr(Janela, GWL_STYLE, unchecked((IntPtr)(int)WS_POPUP));
        SetWindowLongPtr(Janela, GWL_EXSTYLE, GetWindowLongPtr(Janela, GWL_EXSTYLE) | (IntPtr)WS_EX_TOPMOST);
        _filha = false;
        _ultimaPosicao = default;
        Log.Info("Monitor: a barra de tarefas não aceitou a barra como filha; usando janela solta.");
    }

    /// <summary>
    /// Coloca a barra encostada à esquerda da bandeja (ou do relógio, nas barras secundárias).
    /// Se faltar espaço entre os botões dos apps e a bandeja, passa para o modo compacto.
    /// Barra de tarefas vertical: esconde (o chamador passa para os ícones da bandeja).
    /// </summary>
    public void Posicionar(int deslocamento)
    {
        if (Janela == IntPtr.Zero) return;
        if (!GetWindowRect(BarraWindows, out var tr) || tr.Bottom - tr.Top > tr.Right - tr.Left)
        {
            ShowWindow(Janela, SW_HIDE);
            return;
        }
        var dpi = Dpi();
        var varreu = VarreduraBarras.Resultado(BarraWindows, out var bandejaEsq, out var appsDir);
        if (!varreu)
        {
            var area = FindWindowEx(BarraWindows, IntPtr.Zero, Principal ? "TrayNotifyWnd" : "ClockButton", null);
            bandejaEsq = area != IntPtr.Zero && GetWindowRect(area, out var nr) && nr.Right > nr.Left
                ? nr.Left
                : tr.Right - (Principal ? Escala(280, dpi) : Escala(12, dpi));
            appsDir = tr.Left;
        }
        var h = tr.Bottom - tr.Top;
        var direita = bandejaEsq - Escala(10, dpi) + Escala(deslocamento, dpi);
        var disponivel = direita - (varreu ? appsDir + Escala(6, dpi) : tr.Left);
        // Margem de 10 px para não ficar trocando de modo quando o espaço está no limite
        var compacta = _compacta ? _larguraCheia > disponivel - Escala(10, dpi) : _larguraCheia > disponivel;
        if (compacta != _compacta)
        {
            _compacta = compacta;
            _assinatura = "";
            PrecisaRedesenhar?.Invoke();
        }

        int x = direita - _largura, y = tr.Top;
        if (_filha)
        {
            var p = new POINT { X = x, Y = y };
            ScreenToClient(BarraWindows, ref p);
            x = p.X; y = p.Y;
        }
        var desejada = new RECT { Left = x, Top = y, Right = x + _largura, Bottom = y + h };
        var noTopo = !_filha || GetWindow(BarraWindows, GW_CHILD) == Janela;
        if (!desejada.Equals(_ultimaPosicao) || !noTopo || !IsWindowVisible(Janela))
        {
            SetWindowPos(Janela, _filha ? HWND_TOP : HWND_TOPMOST, x, y, _largura, h, SWP_NOACTIVATE | SWP_SHOWWINDOW);
            _ultimaPosicao = desejada;
        }
        else if (!_filha)
            SetWindowPos(Janela, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    /// <summary>Esquece a posição, para o próximo Posicionar mover de verdade (usado por "mover para a esquerda").</summary>
    public void EsquecerPosicao() => _ultimaPosicao = default;

    public void Dispose()
    {
        var j = Janela;
        Janela = IntPtr.Zero;
        if (j != IntPtr.Zero && IsWindow(j)) DestroyWindow(j);
        _desenho.Dispose();
    }

    /// <summary>A barra principal (Shell_TrayWnd) e as dos outros monitores (Shell_SecondaryTrayWnd).</summary>
    public static List<IntPtr> BarrasDoWindows()
    {
        var lista = new List<IntPtr>();
        var principal = FindWindow("Shell_TrayWnd", null);
        if (principal != IntPtr.Zero) lista.Add(principal);
        var s = IntPtr.Zero;
        while (lista.Count < 8 && (s = FindWindowEx(IntPtr.Zero, s, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) lista.Add(s);
        return lista;
    }
}

/// <summary>
/// Descobre, pela UI Automation (a API de acessibilidade do Windows), onde terminam os botões dos apps
/// e onde começa a bandeja em cada barra de tarefas do Windows 11. Roda na thread de leitura, a cada
/// volta; a barra usa o último resultado. Sem resultado (Windows 10), cai na posição da TrayNotifyWnd.
/// </summary>
internal static class VarreduraBarras
{
    private sealed record Leitura(IntPtr Barra, int BandejaEsq, int AppsDir);

    private static readonly object Trava = new();
    private static List<Leitura> _ultima = [];

    private static CacheRequest? _cache;

    public static bool Resultado(IntPtr barra, out int bandejaEsq, out int appsDir)
    {
        lock (Trava)
        {
            var l = _ultima.FirstOrDefault(x => x.Barra == barra);
            bandejaEsq = l?.BandejaEsq ?? 0;
            appsDir = l?.AppsDir ?? 0;
            return l != null;
        }
    }

    public static void Varrer()
    {
        var principal = FindWindow("Shell_TrayWnd", null);
        var novas = new List<Leitura>();
        foreach (var barra in BarraTarefas.BarrasDoWindows())
        {
            try
            {
                if (VarrerUma(barra, barra == principal, out var bandejaEsq, out var appsDir))
                    novas.Add(new Leitura(barra, bandejaEsq, appsDir));
            }
            catch (Exception ex) when (ex is ElementNotAvailableException or COMException or InvalidOperationException)
            {
                // A barra de tarefas pode mudar no meio da varredura (app abrindo/fechando): tenta na próxima volta
            }
        }
        lock (Trava) _ultima = novas;
    }

    private static bool VarrerUma(IntPtr barra, bool principal, out int bandejaEsq, out int appsDir)
    {
        bandejaEsq = appsDir = 0;
        if (!GetWindowRect(barra, out var tr) ||
            FindWindowEx(barra, IntPtr.Zero, "Windows.UI.Composition.DesktopWindowContentBridge", null) == IntPtr.Zero)
            return false; // não é a barra de tarefas nova (XAML) do Windows 11

        if (_cache == null)
        {
            _cache = new CacheRequest { AutomationElementMode = AutomationElementMode.None, TreeScope = TreeScope.Element };
            _cache.Add(AutomationElement.ClassNameProperty);
            _cache.Add(AutomationElement.BoundingRectangleProperty);
            _cache.Add(AutomationElement.IsOffscreenProperty);
        }

        var raiz = AutomationElement.FromHandle(barra);
        AutomationElementCollection itens;
        using (_cache.Activate()) itens = raiz.FindAll(TreeScope.Descendants, Condition.TrueCondition);

        var larguraBarra = tr.Right - tr.Left;
        var caixas = new List<(System.Windows.Rect R, bool App)>();
        foreach (AutomationElement e in itens)
        {
            var classe = e.GetCachedPropertyValue(AutomationElement.ClassNameProperty) as string ?? "";
            var r = (System.Windows.Rect)e.GetCachedPropertyValue(AutomationElement.BoundingRectangleProperty);
            var foraDaTela = (bool)e.GetCachedPropertyValue(AutomationElement.IsOffscreenProperty);
            if (foraDaTela || r.IsEmpty || r.Width <= 0 || r.Height <= 0 || r.Width >= larguraBarra / 3.0 ||
                r.Top >= tr.Bottom || r.Bottom <= tr.Top || classe == BarraTarefas.ClasseJanela)
                continue;
            var app = classe.StartsWith("Taskbar.", StringComparison.Ordinal) || classe.StartsWith("StartButton", StringComparison.Ordinal) ||
                      classe.StartsWith("SearchBox", StringComparison.Ordinal);
            caixas.Add((r, app));
        }

        int dirApps = tr.Left, esqBandeja = tr.Right;
        var temApps = false;
        foreach (var (r, app) in caixas)
            if (app && r.Right > dirApps) { dirApps = (int)r.Right; temApps = true; }
        foreach (var (r, app) in caixas)
            if (!app && r.Left >= dirApps && r.Left < esqBandeja) esqBandeja = (int)r.Left;
        var area = FindWindowEx(barra, IntPtr.Zero, "TrayNotifyWnd", null);
        if (area != IntPtr.Zero && GetWindowRect(area, out var nr) && nr.Right > nr.Left && nr.Left < esqBandeja) esqBandeja = nr.Left;
        if ((principal && !temApps) || esqBandeja <= dirApps) return false;
        bandejaEsq = esqBandeja;
        appsDir = dirApps;
        return true;
    }
}
