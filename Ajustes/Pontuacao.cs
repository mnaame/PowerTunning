namespace PowerTuning.Ajustes;

/// <summary>Os três "domínios" em que a nota é dividida no Início.</summary>
public enum Dominio
{
    Desempenho,
    Privacidade,
    Usabilidade,
}

/// <summary>Nota de um domínio: pontos dos ajustes ligados ÷ pontos possíveis.</summary>
public record NotaDominio(Dominio Dominio, int Pontos, int Possiveis)
{
    public int Percentual => Pontuacao.Percentual(Pontos, Possiveis);
}

public record ResultadoPontuacao(
    int Percentual,
    string Classificacao,
    int Ativos,
    int Total,
    int GanhoPossivel,
    IReadOnlyList<NotaDominio> Dominios);

/// <summary>
/// Calcula a pontuação de otimização do PC.
///
/// Regras:
///  - Só contam ajustes Seguros (3 pontos) e Moderados (2 pontos). Visual é gosto pessoal e
///    Cuidado depende do uso do cliente, então nenhum dos dois entra na nota.
///  - Nota = pontos dos ajustes ligados ÷ pontos possíveis.
///  - "Ganho possível" = quanto a nota geral sobe se ligar todos os Seguros que faltam.
/// </summary>
public static class Pontuacao
{
    public static int Pontos(Risco risco) => risco switch
    {
        Risco.Seguro => 3,
        Risco.Moderado => 2,
        _ => 0,
    };

    public static Dominio DominioDe(string categoria) => categoria switch
    {
        "Privacidade" or "Telemetria de programas" or "IA e Copilot" => Dominio.Privacidade,
        "Interface" or "Notificações" or "Menu de contexto" or "Sistema" or "Segurança e acesso remoto" => Dominio.Usabilidade,
        _ => Dominio.Desempenho, // Desempenho, Jogos, Resposta e uso, Energia, Rede e Meus ajustes
    };

    public static string Classificar(int percentual) => percentual switch
    {
        >= 85 => "Excelente",
        >= 65 => "Bom",
        >= 40 => "Razoável",
        _ => "Fraco",
    };

    public static int Percentual(int pontos, int possiveis) =>
        possiveis == 0 ? 0 : (int)Math.Round(100.0 * pontos / possiveis);

    /// <summary>
    /// Lê o estado de todos os ajustes (registro, serviços). Demora um pouco:
    /// chame dentro de Task.Run para não travar a tela.
    /// </summary>
    public static ResultadoPontuacao Calcular()
    {
        var ajustes = CatalogoAjustes.Todos;
        var ligados = ajustes.ToDictionary(a => a.Id, MotorAjustes.EstaAplicado);

        var dominios = Enum.GetValues<Dominio>()
            .Select(d =>
            {
                var doDominio = ajustes.Where(a => DominioDe(a.Categoria) == d).ToList();
                return new NotaDominio(d,
                    doDominio.Where(a => ligados[a.Id]).Sum(a => Pontos(a.Risco)),
                    doDominio.Sum(a => Pontos(a.Risco)));
            })
            .ToList();

        var (percentual, ganho) = Nota(ajustes.Select(a => (a, ligados[a.Id])));

        return new ResultadoPontuacao(
            percentual,
            Classificar(percentual),
            ligados.Count(l => l.Value),
            ajustes.Count,
            ganho,
            dominios);
    }

    /// <summary>
    /// Nota de um grupo qualquer de ajustes, cujo estado (ligado ou não) já é conhecido.
    /// Usada pela nota geral e pelo cabeçalho de cada página de ajustes.
    /// </summary>
    public static (int Percentual, int GanhoPossivel) Nota(IEnumerable<(Ajuste Ajuste, bool Ligado)> itens)
    {
        int pontos = 0, possiveis = 0, faltando = 0;
        foreach (var (ajuste, ligado) in itens)
        {
            var valor = Pontos(ajuste.Risco);
            possiveis += valor;
            if (ligado) pontos += valor;
            else if (ajuste.Risco == Risco.Seguro) faltando += valor;
        }

        var percentual = Percentual(pontos, possiveis);
        return (percentual, Percentual(pontos + faltando, possiveis) - percentual);
    }

    // ---------- Presets das páginas de ajustes ----------

    /// <summary>
    /// Quais riscos cada preset liga. Cuidado nunca entra: depende de como o cliente usa o PC.
    /// </summary>
    public static bool EntraNoPreset(Risco risco, Preset preset) => preset switch
    {
        Preset.Recomendado => risco == Risco.Seguro,
        Preset.Seguro => risco is Risco.Seguro or Risco.Visual,
        Preset.Avancado => risco is Risco.Seguro or Risco.Moderado,
        _ => false,
    };
}

/// <summary>Conjuntos de ajustes que o botão "Aplicar" liga de uma vez.</summary>
public enum Preset
{
    Recomendado, // só Seguros
    Seguro,      // Seguros + Visuais
    Avancado,    // Seguros + Moderados
}

public static class PresetExtensoes
{
    /// <summary>Nome curto do preset, usado no seletor e no botão "Aplicar Rec. (6)".</summary>
    public static string Abreviado(this Preset preset) => preset switch
    {
        Preset.Recomendado => "Rec.",
        Preset.Seguro => "Seguro",
        _ => "Avanç.",
    };
}
