using PowerTuning.Ajustes.Catalogo;

namespace PowerTuning.Ajustes;

/// <summary>Junta todos os catálogos num só lugar. A tela de Ajustes lê daqui.</summary>
public static class CatalogoAjustes
{
    /// <summary>Ordem em que as categorias aparecem na tela.</summary>
    public static readonly string[] OrdemCategorias =
    [
        "Meus ajustes", "Desempenho", "Jogos", "Resposta e uso", "Energia", "Rede", "Privacidade",
        "Telemetria de programas", "IA e Copilot", "Interface", "Notificações",
        "Menu de contexto", "Sistema", "Segurança e acesso remoto",
    ];

    // "Lazy" = só monta a lista na primeira vez que alguém pedir, e reaproveita depois
    private static readonly Lazy<List<Ajuste>> _todos = new(() =>
    {
        var lista = MeusAjustes.Todos()
            .Concat(Privacidade.Todos())
            .Concat(Desempenho.Todos())
            .Concat(CatalogoRyTuneX.Todos())
            .Concat(CatalogoAvancado.Todos())
            .ToList();

        // Proteção contra Id repetido (fácil de acontecer ao copiar um bloco)
        var repetidos = lista.GroupBy(a => a.Id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (repetidos.Count > 0)
            throw new InvalidOperationException($"Ajustes com Id repetido: {string.Join(", ", repetidos)}");

        return lista
            .OrderBy(a => PosicaoCategoria(a.Categoria))
            .ThenBy(a => a.Nome)
            .ToList();
    });

    public static List<Ajuste> Todos => _todos.Value;

    /// <summary>Categorias que não estão na lista de ordem vão para o fim.</summary>
    private static int PosicaoCategoria(string categoria)
    {
        var posicao = Array.IndexOf(OrdemCategorias, categoria);
        return posicao < 0 ? int.MaxValue : posicao;
    }
}
