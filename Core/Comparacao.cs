namespace PowerTuning.Core;

/// <summary>Resultado de uma linha da comparação.</summary>
public enum Tendencia
{
    Melhorou,
    Piorou,
    Igual,
    SemDado, // faltou a medida antes ou depois
}

/// <summary>Uma linha "antes → depois" (usada pela tela e pelo relatório HTML).</summary>
public record LinhaComparacao(string Titulo, string Antes, string Depois, string Variacao, Tendencia Tendencia, string Nota = "");

/// <summary>
/// Compara duas fotografias. Para cada medida, sabe se "menor é melhor" (boot, processos)
/// ou "maior é melhor" (espaço livre, pontuação) e calcula a variação.
/// </summary>
public static class Comparacao
{
    public static List<LinhaComparacao> Comparar(Fotografia antes, Fotografia depois)
    {
        var linhas = new List<LinhaComparacao>();

        // Boot: só compara se o DEPOIS tem uma medida nova (de um boot feito no atendimento)
        var notaBoot = !antes.BootRecente ? "A medida de antes era do último boot completo registrado pelo Windows." : "";
        if (antes.BootSegundos is { } b1 && depois.BootSegundos is { } b2 && depois.BootData > antes.Data)
            linhas.Add(Numero("Tempo de boot", b1, b2, v => $"{v:0.#} s", menorMelhor: true, emPercentual: true, notaBoot));
        else
            linhas.Add(new("Tempo de boot", Segundos(antes.BootSegundos), "não medido", "", Tendencia.SemDado,
                "Para medir, use \"Reiniciar e medir o boot\" ao finalizar."));

        linhas.Add(Numero("Programas na inicialização", antes.InicializacaoAtivos, depois.InicializacaoAtivos,
            v => $"{v:0}", menorMelhor: true));
        linhas.Add(Numero("Processos abertos", antes.Processos, depois.Processos, v => $"{v:0}", menorMelhor: true,
            nota: "Varia com os programas abertos no momento."));
        linhas.Add(Numero("Serviços rodando", antes.ServicosRodando, depois.ServicosRodando, v => $"{v:0}", menorMelhor: true));
        linhas.Add(Numero("Memória em uso", antes.RamUsoPercentual, depois.RamUsoPercentual, v => $"{v:0}%", menorMelhor: true,
            nota: "Varia com os programas abertos no momento."));
        linhas.Add(Numero("Lixo no disco", antes.LixoBytes, depois.LixoBytes, v => Formato.Bytes(v), menorMelhor: true,
            formatoVariacao: VariacaoEmBytes));
        linhas.Add(Numero("Espaço livre no C:", antes.DiscoLivreBytes, depois.DiscoLivreBytes, v => Formato.Bytes(v),
            menorMelhor: false, formatoVariacao: VariacaoEmBytes));
        linhas.Add(Numero("Pontuação de otimização", antes.Pontuacao, depois.Pontuacao, v => $"{v:0}%", menorMelhor: false,
            formatoVariacao: v => $"{(v >= 0 ? "+" : "−")}{Math.Abs(v):0} pts"));
        linhas.Add(Numero("Itens de segurança OK", antes.SegurancaOk, depois.SegurancaOk,
            v => $"{v:0} de {depois.SegurancaTotal}", menorMelhor: false));

        // Clock sob carga: só quando foi medido nas duas fotografias (as de versões antigas não têm)
        if (antes.ClockCargaGhz > 0 && depois.ClockCargaGhz > 0)
        {
            var plano = antes.PlanoEnergia.Length > 0 && depois.PlanoEnergia.Length > 0 && antes.PlanoEnergia != depois.PlanoEnergia
                ? $"Plano de energia: {antes.PlanoEnergia} → {depois.PlanoEnergia}. "
                : "";
            linhas.Add(Numero("Clock do processador sob carga", antes.ClockCargaGhz, depois.ClockCargaGhz, v => $"{v:0.0} GHz",
                menorMelhor: false, emPercentual: true,
                nota: plano + "Varia alguns por cento com a temperatura. Em notebook, compare sempre na tomada."));
        }

        // Velocidade do disco: só quando foi medida nas duas fotografias
        if (antes.DiscoLeituraMBs > 0 && depois.DiscoLeituraMBs > 0)
            linhas.Add(Numero("Leitura do disco C:", antes.DiscoLeituraMBs, depois.DiscoLeituraMBs, v => $"{v:0} MB/s",
                menorMelhor: false, emPercentual: true,
                nota: "No mesmo disco a velocidade quase não muda; ela salta quando o disco é trocado (ex.: HD por SSD)."));

        return linhas;
    }

    /// <summary>
    /// Monta uma linha numérica. "emPercentual" mostra a variação como -54%; senão, como
    /// diferença simples (-12). Variações abaixo de 1% contam como "igual" (ruído de medida).
    /// </summary>
    private static LinhaComparacao Numero(string titulo, double antes, double depois, Func<double, string> formato,
        bool menorMelhor, bool emPercentual = false, string nota = "", Func<double, string>? formatoVariacao = null)
    {
        var diferenca = depois - antes;
        var percentual = antes != 0 ? 100 * diferenca / antes : 0;

        var tendencia = diferenca == 0 || Math.Abs(percentual) < 1
            ? Tendencia.Igual
            : (diferenca < 0) == menorMelhor ? Tendencia.Melhorou : Tendencia.Piorou;

        var variacao = tendencia == Tendencia.Igual ? "="
            : formatoVariacao != null ? formatoVariacao(diferenca)
            : emPercentual ? $"{(diferenca >= 0 ? "+" : "−")}{Math.Abs(percentual):0}%"
            : $"{(diferenca >= 0 ? "+" : "−")}{Math.Abs(diferenca):0}";

        return new(titulo, formato(antes), formato(depois), variacao, tendencia, nota);
    }

    /// <summary>"+10,7 MB" / "−1,2 GB": sem isso a variação saía em bytes crus (ex.: +11199832).</summary>
    private static string VariacaoEmBytes(double v) => $"{(v >= 0 ? "+" : "−")}{Formato.Bytes(Math.Abs(v))}";

    private static string Segundos(double? valor) => valor is { } v ? $"{v:0.#} s" : "—";
}
