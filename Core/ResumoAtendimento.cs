using System.Text;

namespace PowerTuning.Core;

/// <summary>Um grupo de ações do atendimento ("Limpeza", "Otimizações do Windows"...).</summary>
/// <param name="Nome">Nome do grupo, como aparece no relatório e no resumo.</param>
/// <param name="Acoes">As ações do grupo, na ordem em que foram feitas.</param>
public record GrupoAcoes(string Nome, List<AcaoAtendimento> Acoes);

/// <summary>Uma etapa do roteiro sugerido do atendimento.</summary>
/// <param name="Destino">Tela que faz a etapa (Hardware, Limpeza...). O Core não conhece as Views: a tela traduz o nome.</param>
/// <param name="Quantidade">Ações já registradas nesta etapa; -1 = etapa sem ações (só conferir).</param>
public record EtapaRoteiro(int Numero, string Titulo, string Dica, string Destino, int Quantidade)
{
    public string Contagem => Quantidade switch
    {
        < 0 => "conferir",
        0 => "nada ainda",
        1 => "1 ação",
        _ => $"{Quantidade} ações",
    };
    public bool Feita => Quantidade > 0;
}

/// <summary>
/// Organiza as ações do atendimento para quem lê: agrupa por assunto (para o relatório e
/// para o resumo do WhatsApp) e monta o roteiro sugerido com a contagem de cada etapa.
///
/// O agrupamento é pelo começo do texto que cada tela grava com Atendimento.Registrar
/// ("Limpeza: ...", "Ligou o ajuste ...", "Reparo: ..."). Texto que não se encaixa em
/// nenhum grupo vai para "Outros": nada se perde.
/// </summary>
public static class ResumoAtendimento
{
    // Grupos, na ordem em que aparecem. O primeiro prefixo que bater vence, por isso
    // "Serviço manual: " vem antes de "Serviço " (serviços do Windows).
    private static readonly (string Grupo, string[] Prefixos)[] Regras =
    [
        ("Serviço manual", [Atendimento.PrefixoManual]),
        ("Limpeza", ["Limpeza:", "Limpou "]),
        ("Programas", ["Removeu o app", "Desinstalou o programa", "Pacotes:", "Kit pós-formatação", "Restaurou as sobras"]),
        ("Inicialização", ["Inicialização:"]),
        ("Otimizações do Windows", ["Ligou o ajuste", "Desligou o ajuste", "Windows Update:", "Desfez um ajuste"]),
        ("Jogos", ["Jogos:"]),
        ("Reparos", ["Reparo:"]),
        ("Rede", ["Rede:"]),
        ("Serviços e processos", ["Serviço ", "Finalizou o processo"]),
        ("Hardware", ["Trocou a taxa", "Instalou o driver"]),
        ("Políticas", ["Removeu a política"]),
        ("Backup", ["Backup antes de formatar"]),
    ];

    // Anotações internas do próprio atendimento: não são serviço feito no PC
    private static readonly string[] Internas =
        ["Atendimento finalizado", "Atendimento cancelado", "Reiniciou o PC para medir", "O Windows não registrou o tempo de boot"];

    public static bool EhInterna(AcaoAtendimento a) => Internas.Any(p => a.Texto.StartsWith(p, StringComparison.Ordinal));

    /// <summary>Nome do grupo de uma ação ("Outros" quando nenhuma regra se aplica).</summary>
    public static string GrupoDe(string texto) =>
        Regras.FirstOrDefault(r => r.Prefixos.Any(p => texto.StartsWith(p, StringComparison.Ordinal))).Grupo ?? "Outros";

    /// <summary>As ações de serviço (sem as internas), agrupadas na ordem fixa dos grupos.</summary>
    public static List<GrupoAcoes> Agrupar(IEnumerable<AcaoAtendimento> acoes)
    {
        var porGrupo = acoes.Where(a => !EhInterna(a)).GroupBy(a => GrupoDe(a.Texto))
            .ToDictionary(g => g.Key, g => g.ToList());

        var ordem = Regras.Select(r => r.Grupo).Append("Outros");
        return ordem.Where(porGrupo.ContainsKey).Select(nome => new GrupoAcoes(nome, porGrupo[nome])).ToList();
    }

    /// <summary>
    /// O texto sem o prefixo do grupo, para listas curtas: "Limpeza: Temporários (1 GB liberados)"
    /// vira "Temporários (1 GB liberados)" e "Ligou o ajuste \"X\"" vira "X".
    /// </summary>
    public static string Curto(string texto)
    {
        foreach (var prefixo in new[] { Atendimento.PrefixoManual, "Limpeza: ", "Inicialização: ", "Reparo: ", "Rede: ", "Jogos: ", "Pacotes: ", "Kit pós-formatação: " })
            if (texto.StartsWith(prefixo, StringComparison.Ordinal)) return texto[prefixo.Length..];

        if (texto.StartsWith("Ligou o ajuste ", StringComparison.Ordinal)) return texto["Ligou o ajuste ".Length..].Trim('"');
        return texto;
    }

    // =====================================================================
    //  Roteiro sugerido
    // =====================================================================

    /// <summary>
    /// A ordem que dá melhor resultado num atendimento: diagnosticar, tirar o peso (lixo e
    /// programas), otimizar, consertar o que sobrou e anotar o serviço feito fora do app.
    /// Cada etapa mostra quantas ações já foram registradas nela.
    /// </summary>
    public static List<EtapaRoteiro> Roteiro(IEnumerable<AcaoAtendimento> acoes)
    {
        var contagem = acoes.Where(a => !EhInterna(a)).GroupBy(a => GrupoDe(a.Texto)).ToDictionary(g => g.Key, g => g.Count());
        int Somar(params string[] grupos) => grupos.Sum(g => contagem.GetValueOrDefault(g));

        return
        [
            new(1, "Diagnóstico", "Veja os avisos de Hardware e Segurança e combine com o cliente o que fazer.", "Hardware", -1),
            new(2, "Limpeza", "Temporários, caches e lixeira. Libera espaço e o Windows volta a se atualizar.", "Limpeza", Somar("Limpeza")),
            new(3, "Programas e inicialização", "Desinstale o que o cliente não usa e tire da inicialização o que não precisa abrir sempre.",
                "Inicializacao", Somar("Programas", "Inicialização")),
            new(4, "Otimizações", "Aplique o preset Recomendado em Otimizar e o que fizer sentido em Privacidade e Recursos.",
                "Otimizar", Somar("Otimizações do Windows")),
            new(5, "Reparos e serviços", "SFC, DISM, rede, serviços e drivers: só o que o diagnóstico apontou.",
                "Reparo", Somar("Reparos", "Rede", "Serviços e processos", "Hardware", "Políticas", "Backup")),
            new(6, "Serviço manual", "Anote abaixo o que foi feito fora do app: limpeza interna, pasta térmica, troca de peça.",
                "", Somar("Serviço manual", "Outros")),
        ];
    }

    // =====================================================================
    //  Resumo para o WhatsApp
    // =====================================================================

    /// <summary>
    /// Texto curto para colar no WhatsApp do cliente. Usa a formatação do próprio WhatsApp:
    /// *negrito* e _itálico_. Cada grupo mostra até 3 itens e "e mais N".
    /// </summary>
    public static string ParaWhatsApp(SessaoAtendimento s, Fotografia antes, Fotografia depois, List<AcaoAtendimento> acoes,
        string empresa, string contato)
    {
        var t = new StringBuilder();
        t.AppendLine(empresa.Length > 0 ? $"*{empresa}*" : "*Relatório do atendimento*");
        t.AppendLine($"Cliente: {s.Cliente}{(s.Os.Length > 0 ? $" · OS {s.Os}" : "")} · {s.Inicio:dd/MM/yyyy}");

        var destaques = Relatorio.Destaques(Comparacao.Comparar(antes, depois), antes, depois);
        if (destaques.Count > 0)
        {
            t.AppendLine().AppendLine("*Principais resultados*");
            foreach (var (titulo, valor, detalhe) in destaques)
                t.AppendLine($"✅ {titulo}: {valor} ({detalhe})");
        }

        var grupos = Agrupar(acoes);
        t.AppendLine().AppendLine($"*O que foi feito* ({grupos.Sum(g => g.Acoes.Count)})");
        if (grupos.Count == 0) t.AppendLine("Só diagnóstico, sem alterações no PC.");
        foreach (var g in grupos)
        {
            var itens = g.Acoes.Select(a => Curto(a.Texto)).Distinct().ToList();
            var lista = string.Join("; ", itens.Take(3)) + (itens.Count > 3 ? $" e mais {itens.Count - 3}" : "");
            t.AppendLine($"• {g.Nome}: {lista}");
        }

        // As recomendações saem inteiras no relatório; aqui só as 4 primeiras
        var recomendacoes = Relatorio.Recomendacoes(depois);
        t.AppendLine().AppendLine("*Recomendações*");
        foreach (var r in recomendacoes.Take(4)) t.AppendLine($"• {r}");
        if (recomendacoes.Count > 4) t.AppendLine("_As demais estão no relatório completo._");

        if (contato.Length > 0) t.AppendLine().AppendLine($"_Dúvidas: {contato}_");
        return t.ToString().TrimEnd();
    }
}
