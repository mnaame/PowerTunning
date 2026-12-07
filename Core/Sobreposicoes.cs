namespace PowerTuning.Core;

/// <summary>Um programa instalado que desenha por cima dos jogos, e onde desligar isso nele.</summary>
/// <param name="Link">Página das Configurações do Windows que resolve (só a da Game Bar tem).</param>
public record Sobreposicao(string Programa, string ComoDesligar, string? Link = null, string TextoLink = "")
{
    public bool TemLink => Link != null;
}

/// <summary>
/// Sobreposições (overlays): Discord, Steam, NVIDIA, AMD, RivaTuner... Cada uma desenha por cima do
/// jogo e gasta um pouco de placa de vídeo; quando são várias ao mesmo tempo, aparecem travadinhas e
/// conflitos de atalho. O app só APONTA e explica onde desligar: esses programas guardam a opção em
/// arquivos próprios, que eles mesmos regravam enquanto estão abertos, então mexer por fora não funciona.
/// </summary>
public static class Sobreposicoes
{
    // Nome na lista de programas → como desligar. "Exato" evita que "Steam" pegue "Steamworks".
    private static readonly (string Nome, bool Exato, string Programa, string ComoDesligar)[] Conhecidas =
    [
        ("Discord", true, "Discord",
            "No Discord: Configurações do usuário > Sobreposição de jogo > desligue \"Ativar sobreposição no jogo\"."),
        ("Steam", true, "Steam",
            "Na Steam: Steam > Configurações > Em jogo > desligue a sobreposição da Steam durante o jogo. Dá para desligar só num jogo, nas Propriedades dele."),
        ("NVIDIA App", false, "NVIDIA App",
            "No NVIDIA App: Configurações > desligue a sobreposição do NVIDIA App (a que abre com Alt+Z). A gravação instantânea vai junto."),
        ("NVIDIA GeForce Experience", false, "GeForce Experience",
            "No GeForce Experience: Configurações > Geral > desligue \"Sobreposição no jogo\". A NVIDIA trocou este programa pelo NVIDIA App."),
        ("AMD Software", false, "AMD Software (Adrenalin)",
            "No AMD Software (Alt+R): Configurações > Preferências > desligue \"Sobreposição no jogo\"."),
        ("RivaTuner Statistics Server", false, "RivaTuner (contador na tela)",
            "O contador de FPS e temperatura na tela é do RivaTuner, que abre junto com o MSI Afterburner. Desligue \"Show On-Screen Display\" nele ou feche-o quando o cliente não precisa."),
        ("Overwolf", false, "Overwolf",
            "Os apps do Overwolf desenham por cima do jogo. Se o cliente não usa, desinstale; senão, desligue a sobreposição nas configurações de cada app dele."),
        ("Medal", false, "Medal",
            "O Medal grava clipes em segundo plano e mostra avisos por cima do jogo. Se o cliente não usa, desinstale ou tire da inicialização."),
    ];

    /// <summary>As sobreposições dos programas instalados, e a da Xbox Game Bar, que vem com o Windows.</summary>
    public static List<Sobreposicao> Detectar()
    {
        var instalados = Apps.ListarProgramas().Select(p => p.Nome).ToList();

        var achadas = Conhecidas
            .Where(c => instalados.Any(n => c.Exato
                ? n.Equals(c.Nome, StringComparison.OrdinalIgnoreCase)
                : n.StartsWith(c.Nome, StringComparison.OrdinalIgnoreCase)))
            .Select(c => new Sobreposicao(c.Programa, c.ComoDesligar))
            .ToList();

        achadas.Add(new Sobreposicao("Xbox Game Bar (Windows)",
            "Abre com Win+G e é a que menos pesa. A gravação em segundo plano dela tem ajuste próprio em Otimizar > Jogos " +
            "(\"Sem gravação de jogo em segundo plano\").",
            "ms-settings:gaming-gamebar", "Configurações da Game Bar"));
        return achadas;
    }
}
