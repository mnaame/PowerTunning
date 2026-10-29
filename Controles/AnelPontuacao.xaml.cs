using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PowerTuning.Controles;

/// <summary>
/// Anel com a nota de 0 a 100. Uso no XAML: &lt;c:AnelPontuacao Valor="72" Classificacao="Bom" /&gt;
///
/// Valor e Classificacao são "DependencyProperty": o tipo de propriedade do WPF que aceita
/// Binding, estilos e animação. Uma propriedade C# comum ({ get; set; }) não aceita.
/// </summary>
public partial class AnelPontuacao : UserControl
{
    // Medidas do desenho (o Viewbox estica para o tamanho real)
    private const double Centro = 60;
    private const double Raio = 60 - 9 / 2.0; // metade da espessura, para o traço não sair da área

    public static readonly DependencyProperty ValorProperty = DependencyProperty.Register(
        nameof(Valor), typeof(double), typeof(AnelPontuacao),
        new PropertyMetadata(0.0, (d, _) => ((AnelPontuacao)d).Desenhar()));

    public static readonly DependencyProperty ClassificacaoProperty = DependencyProperty.Register(
        nameof(Classificacao), typeof(string), typeof(AnelPontuacao),
        new PropertyMetadata("...", (d, e) => ((AnelPontuacao)d).TxtClassificacao.Text = (string)e.NewValue));

    /// <summary>Nota de 0 a 100.</summary>
    public double Valor
    {
        get => (double)GetValue(ValorProperty);
        set => SetValue(ValorProperty, value);
    }

    /// <summary>Texto da etiqueta embaixo do número (Excelente, Bom...).</summary>
    public string Classificacao
    {
        get => (string)GetValue(ClassificacaoProperty);
        set => SetValue(ClassificacaoProperty, value);
    }

    public AnelPontuacao()
    {
        InitializeComponent();
        Desenhar();
    }

    /// <summary>
    /// Monta o arco. A conta é de trigonometria básica: um ponto no círculo fica em
    /// (centro + raio·cos θ, centro + raio·sen θ). Começamos no topo (-90°) e andamos no
    /// sentido horário 3,6° por ponto da nota.
    /// </summary>
    private void Desenhar()
    {
        var valor = Math.Clamp(Valor, 0, 100);
        TxtValor.Text = $"{valor:0}%";

        if (valor <= 0)
        {
            Arco.Data = null;
            return;
        }

        // Um arco de 360° exatos não tem como ser desenhado (início = fim); 359,9° parece fechado
        var graus = Math.Min(valor * 3.6, 359.9);
        var inicio = PontoNoCirculo(-90);
        var fim = PontoNoCirculo(-90 + graus);

        var figura = new PathFigure { StartPoint = inicio, IsClosed = false };
        figura.Segments.Add(new ArcSegment
        {
            Point = fim,
            Size = new Size(Raio, Raio),
            IsLargeArc = graus > 180, // o WPF precisa saber se é o arco "grande" ou o "pequeno"
            SweepDirection = SweepDirection.Clockwise,
        });
        Arco.Data = new PathGeometry([figura]);
    }

    private static Point PontoNoCirculo(double graus)
    {
        var radianos = graus * Math.PI / 180;
        return new Point(Centro + Raio * Math.Cos(radianos), Centro + Raio * Math.Sin(radianos));
    }
}
