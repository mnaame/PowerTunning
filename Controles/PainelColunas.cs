using System.Windows;
using System.Windows.Controls;

namespace PowerTuning.Controles;

/// <summary>
/// Painel que distribui os itens em colunas de largura igual, como o UniformGrid, mas com a altura
/// de cada LINHA definida pelo item mais alto daquela linha.
///
/// Por que existe: no UniformGrid todas as células têm a altura do item mais alto da lista inteira.
/// Bastava um cartão com texto longo para todos os outros ganharem um espaço vazio embaixo
/// (telas Hardware e Segurança).
///
/// Um painel próprio do WPF tem duas etapas: "medir" (perguntar a cada filho de quanto espaço ele
/// precisa) e "arrumar" (dizer a cada filho onde ele fica). São os dois métodos abaixo.
/// </summary>
public class PainelColunas : Panel
{
    public static readonly DependencyProperty ColunasProperty = DependencyProperty.Register(
        nameof(Colunas), typeof(int), typeof(PainelColunas),
        new FrameworkPropertyMetadata(2, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public int Colunas
    {
        get => (int)GetValue(ColunasProperty);
        set => SetValue(ColunasProperty, value);
    }

    protected override Size MeasureOverride(Size disponivel)
    {
        var colunas = Math.Max(1, Colunas);
        // Dentro de um painel que não limita a largura, cada item usa a largura que pedir
        var semLimite = double.IsInfinity(disponivel.Width);
        var larguraColuna = semLimite ? double.PositiveInfinity : disponivel.Width / colunas;

        double alturaTotal = 0, alturaLinha = 0, maiorLargura = 0;
        for (var i = 0; i < InternalChildren.Count; i++)
        {
            var filho = InternalChildren[i];
            filho.Measure(new Size(larguraColuna, double.PositiveInfinity));
            alturaLinha = Math.Max(alturaLinha, filho.DesiredSize.Height);
            maiorLargura = Math.Max(maiorLargura, filho.DesiredSize.Width);

            // Fim de uma linha (ou da lista): soma a altura dela e começa outra
            if (i % colunas == colunas - 1 || i == InternalChildren.Count - 1)
            {
                alturaTotal += alturaLinha;
                alturaLinha = 0;
            }
        }
        return new Size(semLimite ? maiorLargura * colunas : disponivel.Width, alturaTotal);
    }

    protected override Size ArrangeOverride(Size final)
    {
        var colunas = Math.Max(1, Colunas);
        var larguraColuna = final.Width / colunas;

        double y = 0;
        for (var inicio = 0; inicio < InternalChildren.Count; inicio += colunas)
        {
            var fim = Math.Min(inicio + colunas, InternalChildren.Count);

            double alturaLinha = 0;
            for (var i = inicio; i < fim; i++)
                alturaLinha = Math.Max(alturaLinha, InternalChildren[i].DesiredSize.Height);

            // Todos os itens da linha recebem a mesma altura: os cartões ficam alinhados embaixo
            for (var i = inicio; i < fim; i++)
                InternalChildren[i].Arrange(new Rect((i - inicio) * larguraColuna, y, larguraColuna, alturaLinha));

            y += alturaLinha;
        }
        return final;
    }
}
