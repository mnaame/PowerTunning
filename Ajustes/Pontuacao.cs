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
        _ => Dominio.Desempenho, // Desempenho, Jogos, Resposta e uso, Rede e Meus ajustes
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

        var pontos = dominios.Sum(d => d.Pontos);
        var possiveis = dominios.Sum(d => d.Possiveis);
        var percentual = Percentual(pontos, possiveis);

        var pontosFaltando = ajustes
            .Where(a => a.Risco == Risco.Seguro && !ligados[a.Id])
            .Sum(a => Pontos(a.Risco));

        return new ResultadoPontuacao(
            percentual,
            Classificar(percentual),
            ligados.Count(l => l.Value),
            ajustes.Count,
            Percentual(pontos + pontosFaltando, possiveis) - percentual,
            dominios);
    }
}
