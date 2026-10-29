namespace PowerTuning.Ajustes;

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

    /// <summary>
    /// Nome de um ícone do WPF-UI (lista em https://github.com/microsoft/fluentui-system-icons),
    /// ex.: "Games20". Se ficar vazio, o cartão usa o ícone padrão da categoria.
    /// </summary>
    public string? Icone { get; init; }

    public List<Acao> Ligar { get; init; } = [];
    public List<Acao> Desligar { get; init; } = [];

    public bool TemAviso => !string.IsNullOrWhiteSpace(Aviso);

    public string IconeFinal => Icone ?? IconePadrao(Categoria);

    public static string IconePadrao(string categoria) => categoria switch
    {
        "Meus ajustes" => "Star20",
        "Desempenho" => "Rocket20",
        "Jogos" => "Games20",
        "Resposta e uso" => "Timer20",
        "Energia" => "Flash20",
        "Rede" => "Globe20",
        "Privacidade" => "EyeOff20",
        "Telemetria de programas" => "DataUsage20",
        "IA e Copilot" => "Sparkle20",
        "Interface" => "PaintBrush20",
        "Notificações" => "Alert20",
        "Menu de contexto" => "TextBulletListSquare20",
        "Segurança e acesso remoto" => "ShieldLock20",
        _ => "Settings20", // Sistema e categorias novas
    };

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
