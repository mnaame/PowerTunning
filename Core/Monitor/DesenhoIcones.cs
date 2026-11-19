using System.Runtime.InteropServices;
using static PowerTuning.Core.Nativo;

namespace PowerTuning.Core;

/// <summary>
/// Uma "tela" de desenho GDI na memória (DIB de 32 bits, de cima para baixo).
/// O texto e as formas são desenhados em branco, maiores (SS vezes) do que o tamanho final, e depois
/// reduzidos: a média dos pixels vira a "cobertura" (0 a 255) de cada pixel final, que dá bordas suaves
/// (supersampling). É a técnica do TraySense, que deixa os ícones nítidos em qualquer escala.
/// </summary>
internal sealed class TelaGdi : IDisposable
{
    public const int SS = 4;
    public IntPtr Dc { get; }
    public int Largura { get; }
    public int Altura { get; }
    private readonly IntPtr _bitmap, _anterior, _bits;

    /// <summary>Escala das formas: elas são descritas numa grade 16x16 e P() converte para pixels.</summary>
    public int S { get; set; }

    public TelaGdi(int largura, int altura)
    {
        Largura = largura;
        Altura = altura;
        Dc = CreateCompatibleDC(IntPtr.Zero);
        var info = Cabecalho(largura, altura);
        _bitmap = CreateDIBSection(Dc, ref info, 0, out _bits, IntPtr.Zero, 0);
        _anterior = SelectObject(Dc, _bitmap);
        SetBkMode(Dc, TRANSPARENT);
        SetTextColor(Dc, RGB(255, 255, 255));
    }

    public static BITMAPINFOHEADER Cabecalho(int largura, int altura) => new()
    {
        biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>(), biWidth = largura, biHeight = -altura, biPlanes = 1, biBitCount = 32,
    };

    public bool Valida => _bitmap != IntPtr.Zero;

    public void Limpar() => Marshal.Copy(new int[Largura * Altura], 0, _bits, Largura * Altura);

    public int[] Pixels()
    {
        GdiFlush();
        var px = new int[Largura * Altura];
        Marshal.Copy(_bits, px, 0, px.Length);
        return px;
    }

    /// <summary>Reduz a tela (que tem SS vezes o tamanho final) para a cobertura de cada pixel final.</summary>
    public byte[] Cobertura(int larguraFinal, int alturaFinal)
    {
        var px = Pixels();
        var cob = new byte[larguraFinal * alturaFinal];
        for (var y = 0; y < alturaFinal; y++)
            for (var x = 0; x < larguraFinal; x++)
            {
                var soma = 0;
                for (var j = 0; j < SS; j++)
                {
                    var linha = (y * SS + j) * Largura + x * SS;
                    for (var i = 0; i < SS; i++) soma += px[linha + i] & 0xFF;
                }
                cob[y * larguraFinal + x] = (byte)(soma / (SS * SS));
            }
        return cob;
    }

    public int P(float v) => (int)(v * S / 16.0f + 0.5f);

    public void Caixa(float x0, float y0, float x1, float y1, bool cheia)
    {
        var r = new RECT { Left = P(x0), Top = P(y0), Right = P(x1), Bottom = P(y1) };
        FillRect(Dc, ref r, GetStockObject(cheia ? WHITE_BRUSH : BLACK_BRUSH));
    }

    public void CaixaRedonda(float x0, float y0, float x1, float y1, float raio, bool cheia)
    {
        SelectObject(Dc, GetStockObject(cheia ? WHITE_BRUSH : BLACK_BRUSH));
        SelectObject(Dc, GetStockObject(NULL_PEN));
        RoundRect(Dc, P(x0), P(y0), P(x1) + 1, P(y1) + 1, P(raio * 2), P(raio * 2));
    }

    public void Dispose()
    {
        SelectObject(Dc, _anterior);
        if (_bitmap != IntPtr.Zero) DeleteObject(_bitmap);
        DeleteDC(Dc);
    }
}

/// <summary>Formas desenhadas à mão (chip de CPU, pente de RAM, placa de vídeo) e o ícone da bandeja.</summary>
internal static class DesenhoIcones
{
    public const int FormaCpu = 0, FormaRam = 1, FormaGpu = 2, FormaBateria = 3;

    // Forma de cada medida e se ela é temperatura (temperatura vira o ícone cheio, colorido pelo calor)
    private static readonly int[] FormaDe = [FormaCpu, FormaCpu, FormaRam, FormaGpu, FormaGpu, FormaRam, FormaRam];

    // Cor de cada medida no tema escuro e no claro (temperaturas usam Calor())
    private static readonly int[] CorEscuro = [RGB(80, 190, 255), 0, RGB(185, 145, 255), RGB(118, 215, 90), 0, RGB(118, 215, 90), 0];
    private static readonly int[] CorClaro = [RGB(0, 100, 180), 0, RGB(110, 60, 200), RGB(35, 135, 30), 0, RGB(35, 135, 30), 0];

    private static readonly IntPtr[,] Fontes = new IntPtr[4, 4]; // [forma, quantidade de dígitos]

    /// <summary>Desenha a forma na grade 16x16 e devolve a área de dentro (onde vão a barra de nível e o número).</summary>
    public static float[] Forma(TelaGdi t, int forma, bool solida)
    {
        switch (forma)
        {
            case FormaCpu:
                for (var i = 0; i < 4; i++)
                {
                    float a = 3 + 3 * i;   // "perninhas" do chip nos 4 lados
                    t.Caixa(a, 0, a + 1, 1.25f, true); t.Caixa(a, 14.75f, a + 1, 16, true);
                    t.Caixa(0, a, 1.25f, a + 1, true); t.Caixa(14.75f, a, 16, a + 1, true);
                }
                t.CaixaRedonda(1, 1, 15, 15, 1.5f, true);
                if (!solida) t.CaixaRedonda(2, 2, 14, 14, 0.6f, false);
                return [1.75f, 1.75f, 14.25f, 14.25f];
            case FormaRam:
                foreach (var x in new float[] { 1, 3, 5, 10, 12, 14 }) t.Caixa(x, 13, x + 1, 15.5f, true); // contatos do pente
                t.CaixaRedonda(0, 0.5f, 16, 13.5f, 1, true);
                if (!solida) t.CaixaRedonda(1, 1.5f, 15, 12.5f, 0.4f, false);
                return [0.75f, 1.25f, 15.25f, 12.75f];
            case FormaBateria:
                t.Caixa(14.5f, 5.5f, 16, 10.5f, true);  // polo da pilha
                t.CaixaRedonda(0, 2.5f, 14.75f, 13.5f, 1.2f, true);
                if (!solida) t.CaixaRedonda(1, 3.5f, 13.75f, 12.5f, 0.5f, false);
                return [1.5f, 4, 13.25f, 12];
            default:
                t.Caixa(0, 0.5f, 1, 16, true);   // suporte da placa
                t.Caixa(0, 0.5f, 2, 1.5f, true);
                t.Caixa(5, 13, 9, 15.5f, true);  // conector PCIe
                t.Caixa(10, 13, 14, 15.5f, true);
                t.CaixaRedonda(1.75f, 0.5f, 16, 13.5f, 1, true);
                if (!solida) t.CaixaRedonda(2.75f, 1.5f, 15, 12.5f, 0.4f, false);
                return [2.5f, 1.25f, 15.25f, 12.75f];
        }
    }

    /// <summary>Cor da temperatura: azul (fria) -> verde -> amarelo -> laranja -> vermelho (90 °C ou mais).</summary>
    public static int Calor(double t)
    {
        double[] T = [35, 55, 70, 80, 90];
        int[] C = [RGB(60, 170, 255), RGB(70, 210, 110), RGB(250, 205, 50), RGB(255, 135, 40), RGB(255, 45, 45)];
        if (t <= T[0]) return C[0];
        for (var i = 1; i < 5; i++)
        {
            if (t >= T[i]) continue;
            var k = (t - T[i - 1]) / (T[i] - T[i - 1]);
            int a = C[i - 1], b = C[i];
            return RGB((int)(R(a) + (R(b) - R(a)) * k), (int)(G(a) + (G(b) - G(a)) * k), (int)(B(a) + (B(b) - B(a)) * k));
        }
        return C[4];
    }

    public static void ApagarFontes()
    {
        for (var a = 0; a < 4; a++)
            for (var b = 0; b < 4; b++)
                if (Fontes[a, b] != IntPtr.Zero) { DeleteObject(Fontes[a, b]); Fontes[a, b] = IntPtr.Zero; }
    }

    /// <summary>Maior fonte condensada em que "000" (com a quantidade de dígitos do texto) cabe na área.</summary>
    private static IntPtr FontePara(TelaGdi t, int forma, int digitos, int larguraArea, int alturaArea)
    {
        if (Fontes[forma, digitos] != IntPtr.Zero) return Fontes[forma, digitos];
        for (var h = alturaArea * 3 / 2; h > 4; h -= 1 + h / 24)
        {
            var f = CreateFont(-h, 0, 0, 0, FW_BOLD, 0, 0, 0, DEFAULT_CHARSET, 0, 0, NONANTIALIASED_QUALITY, 0, "Bahnschrift SemiBold Condensed");
            var antes = SelectObject(t.Dc, f);
            GetTextExtentPoint32(t.Dc, "000", digitos, out var s);
            GetTextMetrics(t.Dc, out var tm);
            SelectObject(t.Dc, antes);
            if (s.Cx <= larguraArea && tm.tmAscent - tm.tmInternalLeading <= alturaArea) return Fontes[forma, digitos] = f;
            DeleteObject(f);
        }
        return Fontes[forma, digitos] = GetStockObject(DEFAULT_GUI_FONT);
    }

    private static void Sobrepor(ref double r, ref double g, ref double b, ref double a, int cor, double alfa)
    {
        var na = alfa + a * (1 - alfa);
        if (na <= 0) return;
        r = (R(cor) * alfa + r * a * (1 - alfa)) / na;
        g = (G(cor) * alfa + g * a * (1 - alfa)) / na;
        b = (B(cor) * alfa + b * a * (1 - alfa)) / na;
        a = na;
    }

    /// <summary>
    /// Pixels (ARGB, sem pré-multiplicar) do ícone de uma medida na bandeja: a forma colorida,
    /// o nível de uso preenchendo de baixo para cima e o número no meio.
    /// </summary>
    public static int[] PixelsIcone(Medida medida, string texto, bool ok, double valor, bool temaClaro, int tamanho)
    {
        var m = (int)medida;
        var temperatura = Sensores.EhTemperatura(medida);
        var forma = FormaDe[m];
        var solida = temperatura && ok;
        var S = tamanho * TelaGdi.SS;
        var cob = new byte[3][];
        float[] dentro = [0, 0, 0, 0];

        using (var t = new TelaGdi(S, S) { S = S })
        {
            if (!t.Valida) return new int[tamanho * tamanho];
            for (var camada = 0; camada < 3; camada++)
            {
                t.Limpar();
                if (camada == 0) dentro = Forma(t, forma, solida);
                else if (camada == 1)
                {
                    if (!temperatura && ok)
                    {
                        var p = Math.Clamp(valor, 0, 100);
                        var y = dentro[3] - (dentro[3] - dentro[1]) * (float)p / 100.0f;
                        if (p > 0.5) t.Caixa(dentro[0], y, dentro[2], dentro[3], true);
                    }
                }
                else
                {
                    int ix = t.P(dentro[0]), iy = t.P(dentro[1]), iw = t.P(dentro[2]) - ix, ih = t.P(dentro[3]) - iy;
                    var folga = S / 64;
                    var antes = SelectObject(t.Dc, FontePara(t, forma, Math.Min(texto.Length, 3), iw - 2 * folga, ih - 2 * folga));
                    GetTextMetrics(t.Dc, out var tm);
                    GetTextExtentPoint32(t.Dc, texto, texto.Length, out var ts);
                    var alturaMaiuscula = tm.tmAscent - tm.tmInternalLeading;
                    TextOut(t.Dc, ix + (iw - ts.Cx) / 2, iy + (ih - alturaMaiuscula) / 2 - tm.tmInternalLeading, texto, texto.Length);
                    SelectObject(t.Dc, antes);
                }
                cob[camada] = t.Cobertura(tamanho, tamanho);
            }
        }

        var cor = !ok ? RGB(140, 140, 140) : temperatura ? Calor(valor) : (temaClaro ? CorClaro : CorEscuro)[m];
        var frente = temaClaro ? RGB(25, 25, 25) : RGB(255, 255, 255);
        var px = new int[tamanho * tamanho];
        for (var i = 0; i < px.Length; i++)
        {
            double F = cob[0][i] / 255.0, Bv = cob[1][i] / 255.0, T = cob[2][i] / 255.0;
            double r = 0, g = 0, b = 0, a = 0;
            if (solida) Sobrepor(ref r, ref g, ref b, ref a, cor, F * (1 - T)); // número "vazado" no ícone cheio
            else
            {
                Sobrepor(ref r, ref g, ref b, ref a, cor, Bv * 0.42);
                Sobrepor(ref r, ref g, ref b, ref a, cor, F);
                Sobrepor(ref r, ref g, ref b, ref a, frente, T);
            }
            var A = (int)(a * 255 + 0.5);
            px[i] = A != 0 ? (A << 24) | ((int)(r + .5) << 16) | ((int)(g + .5) << 8) | (int)(b + .5) : 0;
        }
        return px;
    }

    /// <summary>
    /// Ícone de bateria de um aparelho na bandeja: a pilha com a carga preenchendo da esquerda para a
    /// direita e a porcentagem no meio. Cor: vermelha com 15% ou menos, azul carregando, verde nos outros casos.
    /// </summary>
    public static int[] PixelsIconeBateria(int porcentagem, string texto, int cor, bool temaClaro, int tamanho)
    {
        var S = tamanho * TelaGdi.SS;
        var cob = new byte[3][];
        float[] dentro = [0, 0, 0, 0];
        using (var t = new TelaGdi(S, S) { S = S })
        {
            if (!t.Valida) return new int[tamanho * tamanho];
            for (var camada = 0; camada < 3; camada++)
            {
                t.Limpar();
                if (camada == 0) dentro = Forma(t, FormaBateria, false);
                else if (camada == 1)
                {
                    var p = Math.Clamp(porcentagem, 0, 100);
                    if (p > 0) t.Caixa(dentro[0], dentro[1], dentro[0] + (dentro[2] - dentro[0]) * p / 100f, dentro[3], true);
                }
                else
                {
                    int ix = t.P(dentro[0]), iy = t.P(dentro[1]), iw = t.P(dentro[2]) - ix, ih = t.P(dentro[3]) - iy;
                    var antes = SelectObject(t.Dc, FontePara(t, FormaBateria, Math.Min(texto.Length, 3), iw - S / 32, ih - S / 32));
                    GetTextMetrics(t.Dc, out var tm);
                    GetTextExtentPoint32(t.Dc, texto, texto.Length, out var ts);
                    var alturaMaiuscula = tm.tmAscent - tm.tmInternalLeading;
                    TextOut(t.Dc, ix + (iw - ts.Cx) / 2, iy + (ih - alturaMaiuscula) / 2 - tm.tmInternalLeading, texto, texto.Length);
                    SelectObject(t.Dc, antes);
                }
                cob[camada] = t.Cobertura(tamanho, tamanho);
            }
        }
        var frente = temaClaro ? RGB(25, 25, 25) : RGB(255, 255, 255);
        var px = new int[tamanho * tamanho];
        for (var i = 0; i < px.Length; i++)
        {
            double r = 0, g = 0, b = 0, a = 0;
            Sobrepor(ref r, ref g, ref b, ref a, cor, cob[1][i] / 255.0 * 0.55);
            Sobrepor(ref r, ref g, ref b, ref a, cor, cob[0][i] / 255.0);
            Sobrepor(ref r, ref g, ref b, ref a, frente, cob[2][i] / 255.0);
            var A = (int)(a * 255 + 0.5);
            px[i] = A != 0 ? (A << 24) | ((int)(r + .5) << 16) | ((int)(g + .5) << 8) | (int)(b + .5) : 0;
        }
        return px;
    }

    /// <summary>Transforma pixels ARGB num HICON (o chamador apaga com DestroyIcon).</summary>
    public static IntPtr CriarIcone(int[] px, int tamanho)
    {
        var info = TelaGdi.Cabecalho(tamanho, tamanho);
        var cor = CreateDIBSection(IntPtr.Zero, ref info, 0, out var bits, IntPtr.Zero, 0);
        if (cor == IntPtr.Zero) return IntPtr.Zero;
        Marshal.Copy(px, 0, bits, px.Length);
        var mascara = CreateBitmap(tamanho, tamanho, 1, 1, new byte[8 * 64]);
        var ii = new ICONINFO { fIcon = true, hbmMask = mascara, hbmColor = cor };
        var icone = CreateIconIndirect(ref ii);
        DeleteObject(mascara);
        DeleteObject(cor);
        return icone;
    }

    /// <summary>Cobertura (0-255) de uma forma, para desenhar o chip/pente quando falta a fonte de ícones do Windows.</summary>
    public static byte[] CoberturaForma(int forma, int tamanho)
    {
        var S = tamanho * TelaGdi.SS;
        using var t = new TelaGdi(S, S) { S = S };
        if (!t.Valida) return new byte[tamanho * tamanho];
        t.Limpar();
        Forma(t, forma, false);
        return t.Cobertura(tamanho, tamanho);
    }
}
