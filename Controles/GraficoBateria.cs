using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PowerTuning.Core;

namespace PowerTuning.Controles;

/// <summary>
/// Gráfico do histórico de bateria: tempo no eixo X (24 h, 7 dias ou 30 dias até agora), 0 a 100% no Y.
/// Pontos separados por mais de 2 horas (24 h) ou 12 horas (7/30 dias) não são ligados: o buraco mostra que
/// não houve leitura, sem inventar valores. Trechos carregando saem em azul.
/// Desenha com formas do WPF (Polyline, Line) dentro de um Canvas e se redesenha quando muda de tamanho.
/// </summary>
public class GraficoBateria : Canvas
{
    private List<PontoBateria> _pontos = [];
    private TimeSpan _periodo = TimeSpan.FromHours(24);

    public GraficoBateria()
    {
        ClipToBounds = true;
        SizeChanged += (_, _) => Desenhar();
    }

    public void Mostrar(List<PontoBateria> pontos, TimeSpan periodo)
    {
        _pontos = pontos;
        _periodo = periodo;
        Desenhar();
    }

    private Brush Pincel(string chave) => (Brush)FindResource(chave);

    private void Desenhar()
    {
        Children.Clear();
        double w = ActualWidth, h = ActualHeight;
        if (w < 20 || h < 20) return;
        const double margemEsq = 34, margemBaixo = 18;
        double larg = w - margemEsq, alt = h - margemBaixo;

        // Linhas de 0, 25, 50, 75 e 100%
        foreach (var p in new[] { 0, 25, 50, 75, 100 })
        {
            var y = alt - alt * p / 100.0;
            Children.Add(new Line { X1 = margemEsq, X2 = w, Y1 = y, Y2 = y, Stroke = Pincel("BordaBrush"), StrokeThickness = 1 });
            var rotulo = new TextBlock { Text = $"{p}%", FontSize = 10, Foreground = Pincel("TextoSecBrush") };
            SetLeft(rotulo, 0);
            SetTop(rotulo, Math.Clamp(y - 7, 0, alt - 12));
            Children.Add(rotulo);
        }

        var fim = DateTime.Now;
        var inicio = fim - _periodo;
        // Marcas de tempo no eixo X: 4 divisões
        for (var i = 0; i <= 4; i++)
        {
            var t = inicio + _periodo * i / 4;
            var x = margemEsq + larg * i / 4;
            var texto = _periodo.TotalHours <= 24 ? t.ToString("HH:mm") : t.ToString("dd/MM");
            var rotulo = new TextBlock { Text = texto, FontSize = 10, Foreground = Pincel("TextoSecBrush") };
            SetLeft(rotulo, Math.Clamp(x - 14, margemEsq, w - 30));
            SetTop(rotulo, alt + 2);
            Children.Add(rotulo);
        }

        if (_pontos.Count == 0) return;
        var buraco = _periodo.TotalHours <= 24 ? TimeSpan.FromHours(2) : TimeSpan.FromHours(12);
        Point Posicao(PontoBateria p) => new(
            margemEsq + larg * Math.Clamp((p.Quando - inicio).TotalSeconds / _periodo.TotalSeconds, 0, 1),
            alt - alt * Math.Clamp(p.Porcentagem, 0, 100) / 100.0);

        Polyline? linha = null;
        PontoBateria? anterior = null;
        foreach (var p in _pontos)
        {
            var quebra = anterior == null || p.Quando - anterior.Value.Quando > buraco || p.Carregando != anterior.Value.Carregando;
            if (quebra)
            {
                linha = new Polyline
                {
                    Stroke = Pincel(p.Carregando ? "DestaqueClaroBrush" : "SucessoBrush"), StrokeThickness = 2,
                    StrokeLineJoin = PenLineJoin.Round,
                };
                // Continua do ponto anterior quando só mudou o carregando (sem buraco de tempo)
                if (anterior != null && p.Quando - anterior.Value.Quando <= buraco) linha.Points.Add(Posicao(anterior.Value));
                Children.Add(linha);
            }
            linha!.Points.Add(Posicao(p));
            anterior = p;
        }
        // Ponto sozinho: uma bolinha, para não sumir
        foreach (var l in Children.OfType<Polyline>().Where(l => l.Points.Count == 1).ToList())
        {
            var c = new Ellipse { Width = 5, Height = 5, Fill = l.Stroke };
            SetLeft(c, l.Points[0].X - 2.5);
            SetTop(c, l.Points[0].Y - 2.5);
            Children.Add(c);
        }
    }
}
