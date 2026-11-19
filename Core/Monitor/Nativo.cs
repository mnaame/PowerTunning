using System.Runtime.InteropServices;

namespace PowerTuning.Core;

/// <summary>
/// Funções do Windows (user32, gdi32, shell32) usadas pela barra e pelos ícones da bandeja.
/// A barra não é uma janela WPF: é uma janela "nativa" do Windows, filha da barra de tarefas
/// do Explorer, desenhada com GDI. É o mesmo jeito do TraySense e é o que deixa ela leve.
/// "internal" = só o próprio app enxerga esta classe.
/// </summary>
internal static class Nativo
{
    public const int WM_NULL = 0x0000, WM_DESTROY = 0x0002, WM_NCDESTROY = 0x0082, WM_SETTINGCHANGE = 0x001A,
        WM_DISPLAYCHANGE = 0x007E, WM_DPICHANGED = 0x02E0, WM_POWERBROADCAST = 0x0218, WM_MOUSEACTIVATE = 0x0021,
        WM_LBUTTONUP = 0x0202, WM_RBUTTONUP = 0x0205, WM_CONTEXTMENU = 0x007B, WM_APP = 0x8000,
        WM_DEVICECHANGE = 0x0219, WM_MOUSEMOVE = 0x0200;
    public const int MA_NOACTIVATE = 3, PBT_POWERSETTINGCHANGE = 0x8013, PBT_APMRESUMEAUTOMATIC = 0x0012;

    public const uint WS_POPUP = 0x80000000, WS_CHILD = 0x40000000, WS_CLIPSIBLINGS = 0x04000000;
    public const uint WS_EX_LAYERED = 0x80000, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8;
    public const int GWL_STYLE = -16, GWL_EXSTYLE = -20, GW_CHILD = 5, SW_HIDE = 0;
    public const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40;
    public static readonly IntPtr HWND_TOP = IntPtr.Zero, HWND_TOPMOST = new(-1);

    public const uint MF_STRING = 0x0, MF_CHECKED = 0x8, MF_POPUP = 0x10, MF_SEPARATOR = 0x800, MF_GRAYED = 0x1;
    public const uint TPM_RIGHTBUTTON = 0x2, TPM_RETURNCMD = 0x100, TPM_NONOTIFY = 0x80;

    public const int NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2;
    public const uint NIF_MESSAGE = 0x1, NIF_ICON = 0x2, NIF_TIP = 0x4, NIF_INFO = 0x10, NIIF_WARNING = 0x2;

    public const int SM_CXSMICON = 49, LOGPIXELSY = 90, TRANSPARENT = 1;
    public const int WHITE_BRUSH = 0, BLACK_BRUSH = 4, NULL_BRUSH = 5, NULL_PEN = 8, DEFAULT_GUI_FONT = 17;
    public const int FW_NORMAL = 400, FW_BOLD = 700;
    public const uint NONANTIALIASED_QUALITY = 3, ANTIALIASED_QUALITY = 4, DEFAULT_CHARSET = 1;
    public const uint GGI_MARK_NONEXISTING_GLYPHS = 1, GGO_METRICS = 0, GDI_ERROR = 0xFFFFFFFF;
    public const uint ULW_ALPHA = 2;
    public const uint MSGFLT_ALLOW = 1;

    public delegate IntPtr WndProc(IntPtr janela, int mensagem, IntPtr wp, IntPtr lp);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    public struct SIZE { public int Cx, Cy; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct WNDCLASSEX
    {
        public uint cbSize, style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra, cbWndExtra;
        public IntPtr hInstance, hIcon, hCursor, hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAPINFOHEADER
    {
        public uint biSize;
        public int biWidth, biHeight;
        public ushort biPlanes, biBitCount;
        public uint biCompression, biSizeImage;
        public int biXPelsPerMeter, biYPelsPerMeter;
        public uint biClrUsed, biClrImportant;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct TEXTMETRIC
    {
        public int tmHeight, tmAscent, tmDescent, tmInternalLeading, tmExternalLeading, tmAveCharWidth, tmMaxCharWidth,
            tmWeight, tmOverhang, tmDigitizedAspectX, tmDigitizedAspectY;
        public char tmFirstChar, tmLastChar, tmDefaultChar, tmBreakChar;
        public byte tmItalic, tmUnderlined, tmStruckOut, tmPitchAndFamily, tmCharSet;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct GLYPHMETRICS { public uint gmBlackBoxX, gmBlackBoxY; public POINT gmptGlyphOrigin; public short gmCellIncX, gmCellIncY; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MAT2 { public short eM11f; public short eM11; public short eM12f; public short eM12; public short eM21f; public short eM21; public short eM22f; public short eM22; }

    [StructLayout(LayoutKind.Sequential)]
    public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

    [StructLayout(LayoutKind.Sequential)]
    public struct ICONINFO { public bool fIcon; public int xHotspot, yHotspot; public IntPtr hbmMask, hbmColor; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct NOTIFYICONDATA
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID, uFlags, uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public uint dwState, dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public uint uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POWERBROADCAST_SETTING { public Guid PowerSetting; public uint DataLength; public uint Data; }

    public static int RGB(int r, int g, int b) => (r & 0xFF) | ((g & 0xFF) << 8) | ((b & 0xFF) << 16);
    public static int R(int cor) => cor & 0xFF;
    public static int G(int cor) => (cor >> 8) & 0xFF;
    public static int B(int cor) => (cor >> 16) & 0xFF;

    // ---------- user32 ----------

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern ushort RegisterClassEx(ref WNDCLASSEX classe);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr CreateWindowEx(uint estiloEx, string classe, string titulo, uint estilo, int x, int y, int w, int h,
        IntPtr pai, IntPtr menu, IntPtr instancia, IntPtr parametro);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr DefWindowProc(IntPtr janela, int mensagem, IntPtr wp, IntPtr lp);

    [DllImport("user32.dll")] public static extern bool DestroyWindow(IntPtr janela);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr janela);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr janela);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr janela, int comando);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr janela, int relacao);
    [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetParent(IntPtr filha, IntPtr pai);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr janela, out RECT r);
    [DllImport("user32.dll")] public static extern bool ScreenToClient(IntPtr janela, ref POINT p);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr janela);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int indice);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr janela);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr janela);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr janela, IntPtr dc);
    [DllImport("user32.dll")] public static extern int FillRect(IntPtr dc, ref RECT r, IntPtr pincel);
    [DllImport("user32.dll")] public static extern IntPtr LoadCursor(IntPtr instancia, IntPtr cursor);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    public static extern IntPtr SetWindowLongPtr(IntPtr janela, int indice, IntPtr valor);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    public static extern IntPtr GetWindowLongPtr(IntPtr janela, int indice);

    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr janela, IntPtr depoisDe, int x, int y, int w, int h, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindow(string classe, string? titulo);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindowEx(IntPtr pai, IntPtr depoisDe, string classe, string? titulo);

    [DllImport("user32.dll")]
    public static extern bool PostMessage(IntPtr janela, int mensagem, IntPtr wp, IntPtr lp);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int RegisterWindowMessage(string nome);

    [DllImport("user32.dll")]
    public static extern bool ChangeWindowMessageFilterEx(IntPtr janela, int mensagem, uint acao, IntPtr extra);

    [DllImport("user32.dll")]
    public static extern IntPtr RegisterPowerSettingNotification(IntPtr destino, ref Guid configuracao, int flags);

    [DllImport("user32.dll")]
    public static extern bool UpdateLayeredWindow(IntPtr janela, IntPtr dcTela, IntPtr posicao, ref SIZE tamanho, IntPtr dcOrigem,
        ref POINT origem, int chave, ref BLENDFUNCTION mistura, uint flags);

    [DllImport("user32.dll")] public static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll")] public static extern bool DestroyMenu(IntPtr menu);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool AppendMenu(IntPtr menu, uint flags, IntPtr id, string? texto);

    [DllImport("user32.dll")]
    public static extern int TrackPopupMenu(IntPtr menu, uint flags, int x, int y, int reservado, IntPtr janela, IntPtr r);

    [DllImport("user32.dll")] public static extern IntPtr CreateIconIndirect(ref ICONINFO info);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr icone);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int MessageBox(IntPtr janela, string texto, string titulo, uint tipo);

    // ---------- gdi32 ----------

    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr objeto);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr objeto);
    [DllImport("gdi32.dll")] public static extern IntPtr GetStockObject(int indice);
    [DllImport("gdi32.dll")] public static extern int SetBkMode(IntPtr dc, int modo);
    [DllImport("gdi32.dll")] public static extern int SetTextColor(IntPtr dc, int cor);
    [DllImport("gdi32.dll")] public static extern bool GdiFlush();
    [DllImport("gdi32.dll")] public static extern int GetDeviceCaps(IntPtr dc, int indice);
    [DllImport("gdi32.dll")] public static extern bool RoundRect(IntPtr dc, int x0, int y0, int x1, int y1, int w, int h);
    [DllImport("gdi32.dll")] public static extern bool Ellipse(IntPtr dc, int x0, int y0, int x1, int y1);
    [DllImport("gdi32.dll")] public static extern IntPtr CreatePen(int estilo, int largura, int cor);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateBitmap(int w, int h, uint planos, uint bits, byte[]? dados);

    [DllImport("gdi32.dll")]
    public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER info, uint uso, out IntPtr bits, IntPtr secao, uint deslocamento);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    public static extern bool TextOut(IntPtr dc, int x, int y, string texto, int tamanho);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetTextExtentPoint32W")]
    public static extern bool GetTextExtentPoint32(IntPtr dc, string texto, int tamanho, out SIZE tamanhoTexto);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetTextMetricsW")]
    public static extern bool GetTextMetrics(IntPtr dc, out TEXTMETRIC tm);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateFontW")]
    public static extern IntPtr CreateFont(int altura, int largura, int escape, int orientacao, int peso, uint italico, uint sublinhado,
        uint riscado, uint charset, uint precisaoSaida, uint precisaoRecorte, uint qualidade, uint familia, string fonte);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetTextFaceW")]
    public static extern int GetTextFace(IntPtr dc, int tamanho, [Out] char[] nome);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetGlyphIndicesW")]
    public static extern uint GetGlyphIndices(IntPtr dc, string texto, int tamanho, [Out] ushort[] indices, uint flags);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetGlyphOutlineW")]
    public static extern uint GetGlyphOutline(IntPtr dc, uint caractere, uint formato, out GLYPHMETRICS gm, uint tamanho, IntPtr buffer, ref MAT2 matriz);

    // ---------- shell32 / kernel32 ----------

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern bool Shell_NotifyIcon(int acao, ref NOTIFYICONDATA dados);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr GetModuleHandle(string? modulo);

    [DllImport("kernel32.dll")]
    public static extern bool SetProcessInformation(IntPtr processo, int classe, ref PROCESS_POWER_THROTTLING_STATE dados, int tamanho);

    [DllImport("kernel32.dll")]
    public static extern bool SetProcessWorkingSetSize(IntPtr processo, nint minimo, nint maximo);

    [DllImport("kernel32.dll")]
    public static extern IntPtr GetCurrentProcess();

    [StructLayout(LayoutKind.Sequential)]
    public struct PROCESS_POWER_THROTTLING_STATE { public uint Version, ControlMask, StateMask; }

    /// <summary>
    /// Modo de eficiência (EcoQoS) do Windows 11: o processo roda nos núcleos econômicos e em
    /// frequência baixa. Ligado só quando o app está em segundo plano, sem janela aberta.
    /// </summary>
    public static void ModoEficiencia(bool ligar)
    {
        var estado = new PROCESS_POWER_THROTTLING_STATE { Version = 1, ControlMask = 1, StateMask = ligar ? 1u : 0u };
        SetProcessInformation(GetCurrentProcess(), 4, ref estado, Marshal.SizeOf<PROCESS_POWER_THROTTLING_STATE>()); // ProcessPowerThrottling
    }
}
