namespace PowerTunning.Ajustes;

/// <summary>
/// Uma otimização liga/desliga. "Ligar" e "Desligar" são as listas de passos
/// executados em cada direção, na ordem em que aparecem.
/// </summary>
public class Ajuste
{
    public string Id { get; init; } = "";          // identificador único, sem espaços
    public string Nome { get; init; } = "";
    public string Descricao { get; init; } = "";
    public string Categoria { get; init; } = "";
    public Risco Risco { get; init; } = Risco.Seguro;
    public string? Aviso { get; init; }             // ex.: "Requer reiniciar o PC"
    public bool ReiniciaExplorer { get; init; }     // reabre a barra de tarefas depois de aplicar

    public List<Acao> Ligar { get; init; } = [];
    public List<Acao> Desligar { get; init; } = [];

    public bool TemAviso => !string.IsNullOrWhiteSpace(Aviso);

    public string RiscoTexto => Risco switch
    {
        Risco.Seguro => "Seguro",
        Risco.Visual => "Visual",
        Risco.Moderado => "Moderado",
        _ => "Cuidado",
    };

    /// <summary>Texto do "Ver o que este ajuste faz": todos os passos de ligar e desligar.</summary>
    public string Detalhes =>
        "AO LIGAR:\n" + string.Join("\n", Ligar.Select(a => "  • " + a.Descrever())) +
        "\n\nAO DESLIGAR:\n" + string.Join("\n", Desligar.Select(a => "  • " + a.Descrever())) +
        "\n\n(Ao desligar, os valores de registro e serviços também voltam ao que estavam antes de você ligar.)";
}
