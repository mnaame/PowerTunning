using static PowerTuning.Core.Nativo;

namespace PowerTuning.Core;

/// <summary>
/// Um pedaço da barra: um ícone (glifo) ou um texto ("12%", "54°", "VRAM").
/// X, Y, W, Linha e Pequena são preenchidos pelo layout.
/// </summary>
internal struct Segmento
{
    public bool Glifo;
    /// <summary>Caractere da fonte de ícones do Windows (Segoe Fluent Icons); '\0' = placa de vídeo desenhada à mão.</summary>
    public char Caractere;
    /// <summary>Forma desenhada à mão quando a fonte de ícones não tem o caractere (Windows 10): CPU, RAM ou -1.</summary>
    public int FormaReserva;
    public string Texto;
    public int Cor;
    /// <summary>255 = texto normal; menos que isso = rótulo apagado ("VRAM") ou aparelho dormindo.</summary>
    public int Alfa;

    /// <summary>Ícone colado no texto anterior (o ⚡ de "carregando" depois do número), mais estreito.</summary>
    public bool Anexo;
    /// <summary>Ícone com cor própria (Cor/Alfa); sem isso ele usa a cor do texto da barra.</summary>
    public bool Colorir;

    public int X, Y, W, Linha;
    public bool Pequena;

    public static Segmento Icone(char c, int formaReserva = -1) => new() { Glifo = true, Caractere = c, FormaReserva = formaReserva, Texto = "" };
    public static Segmento DeTexto(string t, int cor, int alfa = 255) => new() { Texto = t, Cor = cor, Alfa = alfa, Linha = -1 };

    /// <summary>Ícone com cor própria; anexo = colado ao texto anterior.</summary>
    public static Segmento IconeColorido(char c, int cor, int alfa = 255, bool anexo = false) =>
        new() { Glifo = true, Caractere = c, FormaReserva = -1, Texto = "", Cor = cor, Alfa = alfa, Colorir = true, Anexo = anexo };
}

/// <summary>
/// Desenha a barra (ícones e números) em pixels pré-multiplicados, prontos para UpdateLayeredWindow.
/// Porte do bar_draw/layout do TraySense: tudo é desenhado 4x maior em branco e reduzido; a cor
/// de cada coluna de pixels vem do segmento de texto que está ali (por isso dá para pintar só o "54°" de laranja).
/// No modo compacto (pouco espaço), dois textos seguidos ficam um em cima do outro, em fonte menor.
/// </summary>
internal sealed class DesenhoBarra : IDisposable
{
    public const char IconeCpu = '', IconeRam = '', IconeDisco = '';
    private const int SS = TelaGdi.SS;

    private static readonly byte[] Gama = CriarGama();

    private IntPtr _fonte, _pequena, _icones;
    private int _dpiFontes;
    private readonly Dictionary<char, bool> _temGlifo = [];

    public int Dpi { get; set; } = 96;

    private int SC(int v) => (int)Math.Round((long)v * Dpi / 96.0, MidpointRounding.AwayFromZero);

    private static byte[] CriarGama()
    {
        var lut = new byte[256];
        for (var i = 0; i < 256; i++) lut[i] = (byte)(255.0 * Math.Pow(i / 255.0, 0.8) + 0.5);
        return lut;
    }

    public sealed record Resultado(int Largura, int Altura, int[] Pixels, int LarguraCheia);

    public Resultado Desenhar(Segmento[] sg, int altura, bool temaClaro, bool compacta)
    {
        var H = Math.Clamp(altura, 16, 400);
        var frente = temaClaro ? RGB(0, 0, 0) : RGB(255, 255, 255);
        var HB = H * SS;

        var dcMedida = CreateCompatibleDC(IntPtr.Zero);
        int W, larguraCheia;
        try
        {
            CriarFontes(dcMedida);
            larguraCheia = (Layout(dcMedida, sg, false, HB) + SS - 1) / SS;
            W = compacta ? (Layout(dcMedida, sg, true, HB) + SS - 1) / SS : larguraCheia;
        }
        finally { DeleteDC(dcMedida); }
        W = Math.Clamp(W, 1, 1024);
        var WB = W * SS;

        var corColuna = new int[2, W];
        var alfaColuna = new int[2, W];
        for (var r = 0; r < 2; r++)
            for (var i = 0; i < W; i++) { corColuna[r, i] = frente; alfaColuna[r, i] = 255; }

        int[] grande;
        using (var t = new TelaGdi(WB, HB))
        {
            if (!t.Valida) return new Resultado(W, H, new int[W * H], larguraCheia);
            t.Limpar();
            // Ícones com cor própria pintam as colunas deles antes dos textos (o texto vizinho vence na borda)
            foreach (var s in sg)
            {
                if (!s.Glifo || !s.Colorir) continue;
                for (var k = Math.Max(0, s.X / SS); k <= (s.X + s.W) / SS && k < W; k++)
                    for (var r = 0; r < 2; r++) { corColuna[r, k] = s.Cor; alfaColuna[r, k] = s.Alfa; }
            }
            for (var i = 0; i < sg.Length; i++)
            {
                if (sg[i].Glifo) continue;
                SelectObject(t.Dc, sg[i].Pequena ? _pequena : _fonte);
                TextOut(t.Dc, sg[i].X, sg[i].Y, sg[i].Texto, sg[i].Texto.Length);
                for (var r = 0; r < 2; r++)
                {
                    if (sg[i].Linha >= 0 && sg[i].Linha != r) continue;
                    for (var k = sg[i].X / SS - 1; k <= (sg[i].X + sg[i].W) / SS + 1 && k < W; k++)
                        if (k >= 0) { corColuna[r, k] = sg[i].Cor; alfaColuna[r, k] = sg[i].Alfa; }
                }
            }
            foreach (var s in sg)
                if (s.Glifo && s.Caractere == '\0') DesenharGpu(t.Dc, s.X, HB / 2 - s.W / 2, s.W);
            SelectObject(t.Dc, _icones != IntPtr.Zero ? _icones : _fonte);
            foreach (var s in sg)
            {
                if (!s.Glifo || s.Caractere == '\0' || !TemGlifo(s.Caractere)) continue;
                Tinta(t.Dc, s.Caractere, out var topo, out var h, out var esquerda, out var w);
                TextOut(t.Dc, s.X + (s.W - w) / 2 - esquerda, HB / 2 - (topo + h / 2), s.Caractere.ToString(), 1);
            }
            grande = t.Pixels();
        }

        var px = new int[W * H];
        for (var y = 0; y < H; y++)
            for (var x = 0; x < W; x++)
            {
                var soma = 0;
                for (var j = 0; j < SS; j++)
                {
                    var linha = (y * SS + j) * WB + x * SS;
                    for (var i = 0; i < SS; i++) soma += grande[linha + i] & 0xFF;
                }
                var r = y >= H / 2 ? 1 : 0;
                var a = Gama[soma / (SS * SS)] * alfaColuna[r, x] / 255;
                var c = corColuna[r, x];
                // Alfa 1 (quase invisível) no fundo: sem ele o clique "atravessaria" a barra
                px[y * W + x] = a != 0 ? (a << 24) | ((R(c) * a / 255) << 16) | ((G(c) * a / 255) << 8) | (B(c) * a / 255) : 0x01000000;
            }

        // Windows 10 sem os ícones novos: desenha o chip e o pente à mão
        var gs = SC(16);
        var gy = (H - gs) / 2;
        foreach (var s in sg)
        {
            if (!s.Glifo || s.Caractere == '\0' || TemGlifo(s.Caractere) || s.FormaReserva < 0) continue;
            var lado = Math.Min(gs, 64);
            var cob = DesenhoIcones.CoberturaForma(s.FormaReserva, lado);
            var x0 = s.X / SS;
            for (var y = 0; y < lado; y++)
                for (var xx = 0; xx < lado; xx++)
                {
                    int a = cob[y * lado + xx], xp = x0 + xx, Y = gy + y;
                    if (a == 0 || xp >= W || Y < 0 || Y >= H) continue;
                    px[Y * W + xp] = (a << 24) | ((R(frente) * a / 255) << 16) | ((G(frente) * a / 255) << 8) | (B(frente) * a / 255);
                }
        }
        return new Resultado(W, H, px, larguraCheia);
    }

    /// <summary>Posição de cada segmento; devolve a largura total (em pixels da tela grande).</summary>
    private int Layout(IntPtr dc, Segmento[] sg, bool compacta, int HB)
    {
        int gs = SC(16) * SS, X = SC(4) * SS;
        if (!compacta)
        {
            SelectObject(dc, _fonte);
            Tinta(dc, '0', out var topo, out var h, out _, out _);
            for (var i = 0; i < sg.Length; i++)
            {
                if (sg[i].Glifo)
                {
                    if (i > 0) X += (sg[i].Anexo ? SC(2) : SC(14)) * SS;
                    sg[i].W = sg[i].Anexo ? gs * 5 / 8 : gs;
                }
                else
                {
                    var anterior = i > 0 ? sg[i - 1] : default;
                    X += (anterior.Glifo ? SC(6) : sg[i].Alfa < 255 ? SC(9) : i > 0 && anterior.Alfa < 255 ? SC(4) : SC(5)) * SS;
                    sg[i].W = LarguraTexto(dc, sg[i].Texto);
                    sg[i].Y = HB / 2 - (topo + h / 2);
                    sg[i].Pequena = false;
                    sg[i].Linha = -1;
                }
                sg[i].X = X;
                X += sg[i].W;
            }
            return X + SC(4) * SS;
        }

        SelectObject(dc, _pequena);
        Tinta(dc, '0', out var topoP, out var hP, out _, out _);
        int folga = SC(3) * SS, yCima = HB / 2 - folga / 2 - hP - topoP, yBaixo = HB / 2 + folga / 2 - topoP, yMeio = HB / 2 - hP / 2 - topoP;
        for (var i = 0; i < sg.Length;)
        {
            if (sg[i].Glifo)
            {
                if (i > 0) X += (sg[i].Anexo ? SC(2) : SC(10)) * SS;
                sg[i].X = X; sg[i].W = sg[i].Anexo ? gs * 5 / 8 : gs; X += sg[i].W;
                i++;
                continue;
            }
            int a = i, b = i + 1 < sg.Length && !sg[i + 1].Glifo && sg[i + 1].Alfa == 255 ? i + 1 : -1;
            X += (a > 0 && sg[a - 1].Glifo ? SC(5) : SC(7)) * SS;
            int wa = LarguraTexto(dc, sg[a].Texto), wb = b >= 0 ? LarguraTexto(dc, sg[b].Texto) : 0;
            sg[a].X = X; sg[a].W = wa; sg[a].Pequena = true;
            if (b >= 0)
            {
                sg[a].Y = yCima; sg[a].Linha = 0;
                sg[b].X = X; sg[b].W = wb; sg[b].Pequena = true; sg[b].Y = yBaixo; sg[b].Linha = 1;
            }
            else { sg[a].Y = yMeio; sg[a].Linha = -1; }
            X += Math.Max(wa, wb);
            i = b >= 0 ? b + 1 : a + 1;
        }
        return X + SC(4) * SS;
    }

    private static int LarguraTexto(IntPtr dc, string t)
    {
        GetTextExtentPoint32(dc, t, t.Length, out var s);
        return s.Cx;
    }

    /// <summary>Onde a "tinta" de um caractere começa e termina (sem o espaço em volta), para centralizar.</summary>
    private static void Tinta(IntPtr dc, char c, out int topo, out int altura, out int esquerda, out int largura)
    {
        GetTextMetrics(dc, out var tm);
        var identidade = new MAT2 { eM11 = 1, eM22 = 1 };
        if (GetGlyphOutline(dc, c, GGO_METRICS, out var gm, 0, IntPtr.Zero, ref identidade) == GDI_ERROR)
        {
            topo = tm.tmInternalLeading; altura = tm.tmAscent - tm.tmInternalLeading; esquerda = 0; largura = tm.tmAveCharWidth;
            return;
        }
        topo = tm.tmAscent - gm.gmptGlyphOrigin.Y;
        altura = (int)gm.gmBlackBoxY;
        esquerda = gm.gmptGlyphOrigin.X;
        largura = (int)gm.gmBlackBoxX;
    }

    private bool TemGlifo(char c)
    {
        if (_temGlifo.TryGetValue(c, out var tem)) return tem;
        tem = false;
        if (_icones != IntPtr.Zero)
        {
            var dc = CreateCompatibleDC(IntPtr.Zero);
            var antes = SelectObject(dc, _icones);
            var indice = new ushort[1];
            tem = GetGlyphIndices(dc, c.ToString(), 1, indice, GGI_MARK_NONEXISTING_GLYPHS) != GDI_ERROR && indice[0] != 0xFFFF;
            SelectObject(dc, antes);
            DeleteDC(dc);
        }
        return _temGlifo[c] = tem;
    }

    /// <summary>Cria a fonte só se ela existir no PC (o Windows troca por outra sem avisar).</summary>
    private static IntPtr FonteSeExistir(IntPtr dc, string nome, int px)
    {
        var f = CreateFont(-px, 0, 0, 0, FW_NORMAL, 0, 0, 0, DEFAULT_CHARSET, 0, 0, ANTIALIASED_QUALITY, 0, nome);
        var buffer = new char[32];
        var antes = SelectObject(dc, f);
        var n = GetTextFace(dc, buffer.Length, buffer);
        SelectObject(dc, antes);
        var obtida = new string(buffer, 0, Math.Clamp(n, 0, buffer.Length)).TrimEnd('\0');
        if (!obtida.Equals(nome, StringComparison.OrdinalIgnoreCase)) { DeleteObject(f); return IntPtr.Zero; }
        return f;
    }

    private void CriarFontes(IntPtr dc)
    {
        if (_fonte != IntPtr.Zero && _dpiFontes == Dpi) return;
        ApagarFontes();
        int tp = SC(14) * SS, sp = SC(12) * SS, ip = SC(16) * SS;
        _fonte = FonteSeExistir(dc, "Segoe UI Variable Text", tp);
        if (_fonte == IntPtr.Zero) _fonte = FonteSeExistir(dc, "Segoe UI", tp);
        if (_fonte == IntPtr.Zero) _fonte = CreateFont(-tp, 0, 0, 0, FW_NORMAL, 0, 0, 0, DEFAULT_CHARSET, 0, 0, ANTIALIASED_QUALITY, 0, "Tahoma");
        _pequena = FonteSeExistir(dc, "Segoe UI Variable Text", sp);
        if (_pequena == IntPtr.Zero) _pequena = FonteSeExistir(dc, "Segoe UI", sp);
        if (_pequena == IntPtr.Zero) _pequena = CreateFont(-sp, 0, 0, 0, FW_NORMAL, 0, 0, 0, DEFAULT_CHARSET, 0, 0, ANTIALIASED_QUALITY, 0, "Tahoma");
        _icones = FonteSeExistir(dc, "Segoe Fluent Icons", ip);
        if (_icones == IntPtr.Zero) _icones = FonteSeExistir(dc, "Segoe MDL2 Assets", ip);
        _temGlifo.Clear();
        _dpiFontes = Dpi;
    }

    private void ApagarFontes()
    {
        foreach (var f in new[] { _fonte, _pequena, _icones })
            if (f != IntPtr.Zero) DeleteObject(f);
        _fonte = _pequena = _icones = IntPtr.Zero;
    }

    /// <summary>Placa de vídeo com ventoinha, desenhada com linhas (a fonte de ícones não tem uma boa).</summary>
    private static void DesenharGpu(IntPtr dc, int x0, int y0, int tam)
    {
        int GX(float v) => x0 + (int)(v * tam / 16.0f + 0.5f);
        int GY(float v) => y0 + (int)(v * tam / 16.0f + 0.5f);
        var espessura = Math.Max(1, tam / 16);
        var caneta = CreatePen(0, espessura, RGB(255, 255, 255));
        var canetaAntes = SelectObject(dc, caneta);
        var pincelAntes = SelectObject(dc, GetStockObject(NULL_BRUSH));
        RoundRect(dc, GX(2.5f), GY(3.5f), GX(14.5f), GY(12.5f), GX(3) - GX(0), GY(3) - GY(0));
        Ellipse(dc, GX(6), GY(5.5f), GX(11), GY(10.5f));
        SelectObject(dc, GetStockObject(NULL_PEN));
        SelectObject(dc, GetStockObject(WHITE_BRUSH));
        Ellipse(dc, GX(7.7f), GY(7.2f), GX(9.3f) + 1, GY(8.8f) + 1);
        var branco = GetStockObject(WHITE_BRUSH);
        var r1 = new RECT { Left = GX(0), Top = GY(2), Right = GX(1), Bottom = GY(14.5f) };
        var r2 = new RECT { Left = GX(0), Top = GY(2), Right = GX(2.5f), Bottom = GY(3) };
        var r3 = new RECT { Left = GX(5), Top = GY(13), Right = GX(11), Bottom = GY(14.5f) };
        FillRect(dc, ref r1, branco);
        FillRect(dc, ref r2, branco);
        FillRect(dc, ref r3, branco);
        SelectObject(dc, canetaAntes);
        SelectObject(dc, pincelAntes);
        DeleteObject(caneta);
    }

    public void Dispose() => ApagarFontes();
}
