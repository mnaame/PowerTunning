using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace PowerTuning.Controles;

/// <summary>
/// Gráfico pequeno dos últimos 60 valores: uma linha (Polyline) com a área de baixo
/// preenchida em degradê (Polygon). Uso: &lt;c:MiniGrafico Maximo="100" /&gt; e, no código,
/// grafico.Adicionar(valor) a cada leitura.
///
/// É um Canvas (painel onde cada filho fica numa posição exata) com só dois desenhos dentro.
/// Não tem XAML: tudo é montado aqui no construtor.
/// </summary>
public class MiniGrafico : Canvas
{
    public const int Pontos = 60;

    private readonly Queue<double> _valores = new();
    private readonly Polyline _linha = new() { StrokeThickness = 1.6, StrokeLineJoin = PenLineJoin.Round };
    private readonly Polygon _area = new();

    public static readonly DependencyProperty MaximoProperty = DependencyProperty.Register(
        nameof(Maximo), typeof(double), typeof(MiniGrafico),
        new PropertyMetadata(0.0, (d, _) => ((MiniGrafico)d).Redesenhar()));

    /// <summary>Valor do topo do gráfico. 0 = automático (usa o maior valor da janela de 60 s).</summary>
    public double Maximo
    {
        get => (double)GetValue(MaximoProperty);
        set => SetValue(MaximoProperty, value);
    }

    public MiniGrafico()
    {
        ClipToBounds = true;
        Children.Add(_area);
        Children.Add(_linha);

        // As cores vêm da paleta (Cores.xaml). SetResourceReference = "DynamicResource" pelo código.
        _linha.SetResourceReference(Shape.StrokeProperty, "DestaqueBrush");
        var cor = (Color)Application.Current.FindResource("DestaqueCor");
        _area.Fill = new LinearGradientBrush(
            Color.FromArgb(110, cor.R, cor.G, cor.B), Color.FromArgb(0, cor.R, cor.G, cor.B), 90);

        SizeChanged += (_, _) => Redesenhar();
    }

    public void Adicionar(double valor)
    {
        _valores.Enqueue(Math.Max(0, valor));
        while (_valores.Count > Pontos) _valores.Dequeue();
        Redesenhar();
    }

    private void Redesenhar()
    {
        var largura = ActualWidth;
        var altura = ActualHeight;
        if (largura <= 0 || altura <= 0) return;

        // Arredonda os cantos de baixo junto com o cartão (o cartão tem raio 8)
        Clip = new RectangleGeometry(new Rect(0, 0, largura, altura), 8, 8);

        var maximo = Maximo > 0 ? Maximo : Math.Max(_valores.DefaultIfEmpty(0).Max() * 1.2, 1);
        var passo = largura / (Pontos - 1);

        // Os valores mais novos ficam à direita; se ainda não há 60, a linha começa no meio
        var pontos = new PointCollection();
        var x = largura - (_valores.Count - 1) * passo;
        foreach (var valor in _valores)
        {
            // No WPF o Y cresce para baixo, por isso "altura - ..."
            var y = altura - Math.Min(valor / maximo, 1) * (altura - 2) - 1;
            pontos.Add(new Point(x, y));
            x += passo;
        }
        _linha.Points = pontos;

        // A área é a mesma linha, fechada pelos dois cantos de baixo
        var area = new PointCollection(pontos);
        if (pontos.Count > 0)
        {
            area.Add(new Point(pontos[^1].X, altura));
            area.Add(new Point(pontos[0].X, altura));
        }
        _area.Points = area;
    }
}
