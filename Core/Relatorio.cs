using System.Net;
using System.Reflection;
using System.Text;

namespace PowerTuning.Core;

/// <summary>
/// Gera o relatorio.html do atendimento: um arquivo só, com o CSS dentro, fundo branco e
/// pronto para imprimir (Ctrl + P → "Salvar como PDF" vira o PDF para mandar ao cliente).
///
/// Por que HTML e não PDF direto: abre em qualquer navegador, é fácil de mudar o visual
/// (é só texto) e não precisa de biblioteca. Todo texto que veio do usuário (nome do
/// cliente, observações) passa por WebUtility.HtmlEncode, para um "&lt;" no nome não
/// quebrar a página.
/// </summary>
public static class Relatorio
{
    // Chaves dos dados da empresa em config.json (preenchidos em Configurações)
    public const string ChaveEmpresa = "empresa-nome";
    public const string ChaveContato = "empresa-contato";
    public const string ChaveTecnico = "empresa-tecnico";

    /// <summary>Gera (ou refaz) o relatório do atendimento e devolve o caminho do arquivo.</summary>
    public static string Gerar(SessaoAtendimento sessao)
    {
        var antes = Atendimento.LerFotografia(sessao.Pasta, "antes")
                    ?? throw new InvalidOperationException("Este atendimento não tem a fotografia ANTES.");
        var depois = Atendimento.LerFotografia(sessao.Pasta, "depois")
                     ?? throw new InvalidOperationException("Este atendimento ainda não foi finalizado (falta a fotografia DEPOIS).");
        var acoes = Atendimento.LerAcoes(sessao.Pasta);
        var linhas = Comparacao.Comparar(antes, depois);

        var html = Montar(sessao, antes, depois, acoes, linhas);
        var arquivo = Path.Combine(sessao.Pasta, "relatorio.html");
        File.WriteAllText(arquivo, html, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        Log.Info($"Relatório gerado: {arquivo}");
        return arquivo;
    }

    // =====================================================================
    //  Montagem do HTML
    // =====================================================================

    private static string Montar(SessaoAtendimento s, Fotografia antes, Fotografia depois,
        List<AcaoAtendimento> acoes, List<LinhaComparacao> linhas)
    {
        var empresa = Configuracoes.Obter(ChaveEmpresa) ?? "";
        var contato = Configuracoes.Obter(ChaveContato) ?? "";
        var tecnico = Configuracoes.Obter(ChaveTecnico) ?? "";
        var versao = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3);

        var h = new StringBuilder();
        h.Append($"""
            <!DOCTYPE html>
            <html lang="pt-BR">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>Relatório de atendimento · {E(s.Cliente)}</title>
            <style>{Css}</style>
            </head>
            <body>
            <main>
            <header>
              <div>
                <div class="marca">{(empresa.Length > 0 ? E(empresa) : "Relatório de atendimento")}</div>
                {(contato.Length > 0 ? $"<div class=\"suave\">{E(contato)}</div>" : "")}
              </div>
              <div class="direita">
                <div class="titulo-doc">Relatório de atendimento</div>
                <div class="suave">{s.Inicio:dd/MM/yyyy}{(s.Os.Length > 0 ? $" · OS {E(s.Os)}" : "")}</div>
              </div>
            </header>

            <section class="cliente">
              <div><span class="rotulo">Cliente</span><strong>{E(s.Cliente)}</strong></div>
              <div><span class="rotulo">Início</span>{s.Inicio:dd/MM/yyyy HH:mm}</div>
              <div><span class="rotulo">Fim</span>{s.Fim:dd/MM/yyyy HH:mm}</div>
              {(tecnico.Length > 0 ? $"<div><span class=\"rotulo\">Técnico</span>{E(tecnico)}</div>" : "")}
            </section>
            {(s.Observacoes.Length > 0 ? $"<p class=\"queixa\"><span class=\"rotulo\">Reclamação do cliente</span>{E(s.Observacoes)}</p>" : "")}
            """);

        // ---- Destaques ----
        var destaques = Destaques(linhas, antes, depois);
        if (destaques.Count > 0)
        {
            h.Append("<h2>Principais resultados</h2><section class=\"destaques\">");
            foreach (var (titulo, valor, detalhe) in destaques)
                h.Append($"<div class=\"destaque\"><div class=\"rotulo\">{E(titulo)}</div><div class=\"grande\">{E(valor)}</div><div class=\"bom\">{E(detalhe)}</div></div>");
            h.Append("</section>");
        }

        // ---- Antes x depois ----
        h.Append("""
            <h2>Antes e depois</h2>
            <table class="comparacao">
            <thead><tr><th>Medida</th><th>Antes</th><th></th><th>Depois</th><th>Variação</th></tr></thead>
            <tbody>
            """);
        foreach (var l in linhas)
        {
            var (classe, seta) = l.Tendencia switch
            {
                Tendencia.Melhorou => ("bom", "✓ melhorou"),
                Tendencia.Piorou => ("atencao", "! piorou"),
                Tendencia.Igual => ("suave", "sem mudança"),
                _ => ("suave", ""),
            };
            var variacao = l.Tendencia is Tendencia.Melhorou or Tendencia.Piorou ? $"{E(l.Variacao)} <small>{seta}</small>" : seta;
            h.Append($"<tr><td>{E(l.Titulo)}{(l.Nota.Length > 0 ? $"<div class=\"nota\">{E(l.Nota)}</div>" : "")}</td>" +
                     $"<td class=\"num suave\">{E(l.Antes)}</td><td class=\"seta\">→</td><td class=\"num\"><strong>{E(l.Depois)}</strong></td>" +
                     $"<td class=\"num {classe}\">{variacao}</td></tr>");
        }
        h.Append("</tbody></table>");

        // ---- O que foi feito ----
        var feitas = acoes.Where(a => !a.Texto.StartsWith("Atendimento finalizado")).ToList();
        h.Append($"<h2>O que foi feito ({feitas.Count})</h2>");
        if (feitas.Count == 0)
            h.Append("<p class=\"suave\">Nenhuma alteração registrada: o atendimento foi só de diagnóstico.</p>");
        else
        {
            h.Append("<table class=\"acoes\"><tbody>");
            foreach (var a in feitas)
                h.Append($"<tr><td class=\"hora\">{a.Hora:HH:mm}</td><td>{E(a.Texto)}</td></tr>");
            h.Append("</tbody></table>");
        }

        // ---- Recomendações ----
        h.Append("<h2>Recomendações</h2><ul class=\"recomendacoes\">");
        foreach (var r in Recomendacoes(depois))
            h.Append($"<li>{E(r)}</li>");
        h.Append("</ul>");

        // ---- Equipamento ----
        h.Append($"""
            <h2>Equipamento</h2>
            <table class="equipamento"><tbody>
            <tr><td>Sistema</td><td>{E(depois.Windows)}</td></tr>
            <tr><td>Processador</td><td>{E(depois.Processador)}</td></tr>
            <tr><td>Memória RAM</td><td>{Formato.Bytes(depois.RamTotalBytes)}</td></tr>
            <tr><td>Placa de vídeo</td><td>{E(depois.PlacaDeVideo)}</td></tr>
            <tr><td>Discos</td><td>{E(string.Join(" · ", depois.Discos.Select(d => $"{d.Nome} ({d.Tipo}, saúde {d.Saude})".Replace(" (, ", " ("))))}</td></tr>
            </tbody></table>

            <footer>
              {(tecnico.Length > 0 ? $"<div class=\"assinatura\"><div class=\"linha\"></div>{E(tecnico)}</div>" : "")}
              <div class="suave">Relatório gerado em {DateTime.Now:dd/MM/yyyy HH:mm} pelo Power Tuning {versao}.
              Medidas feitas pelo próprio Windows; números de memória e processos variam com o que está aberto no momento.</div>
            </footer>
            </main>
            </body>
            </html>
            """);

        return h.ToString();
    }

    /// <summary>
    /// Até 4 números grandes no topo, só do que melhorou, na ordem de importância para o cliente.
    /// </summary>
    private static List<(string Titulo, string Valor, string Detalhe)> Destaques(
        List<LinhaComparacao> linhas, Fotografia antes, Fotografia depois)
    {
        var lista = new List<(string, string, string)>();
        LinhaComparacao? Linha(string titulo) => linhas.FirstOrDefault(l => l.Titulo == titulo && l.Tendencia == Tendencia.Melhorou);

        if (Linha("Tempo de boot") is { } boot)
            lista.Add(("Tempo para ligar", $"{boot.Antes} → {boot.Depois}", $"{boot.Variacao} mais rápido"));

        var liberado = depois.DiscoLivreBytes - antes.DiscoLivreBytes;
        if (liberado > 100L * 1024 * 1024)
            lista.Add(("Espaço liberado", Formato.Bytes(liberado), $"agora {Formato.Bytes(depois.DiscoLivreBytes)} livres no C:"));

        if (Linha("Programas na inicialização") is { } ini)
            lista.Add(("Programas abrindo com o Windows", $"{ini.Antes} → {ini.Depois}", $"{ini.Variacao} programas"));

        if (Linha("Pontuação de otimização") is { } nota)
            lista.Add(("Pontuação de otimização", $"{nota.Antes} → {nota.Depois}", $"{nota.Variacao} · {depois.Classificacao}"));

        return lista.Take(4).ToList();
    }

    /// <summary>Recomendações automáticas a partir da fotografia DEPOIS.</summary>
    public static List<string> Recomendacoes(Fotografia f)
    {
        var lista = new List<string>();

        foreach (var disco in f.Discos.Where(d => d.Saude is "Falha" or "Atenção"))
            lista.Add($"O disco \"{disco.Nome}\" informou saúde \"{disco.Saude}\". Faça backup dos arquivos importantes o quanto antes e programe a troca do disco.");

        if (f.DiscoDoWindows == "HD" || f.DiscoLeituraMBs is > 0 and < 150)
        {
            var medido = f.DiscoLeituraMBs > 0
                ? $" O disco C: leu a {f.DiscoLeituraMBs:0} MB/s; um SSD SATA faz cerca de 500 MB/s ({Math.Max(2, Math.Round(500 / f.DiscoLeituraMBs))}x mais)."
                : "";
            lista.Add((f.DiscoDoWindows == "HD" ? "O Windows está instalado num HD mecânico." : "O disco do Windows está lento.") + medido +
                      " A troca por um SSD é a melhoria de velocidade mais perceptível: o PC liga e abre programas várias vezes mais rápido.");
        }

        var livre = f.DiscoTotalBytes > 0 ? 100.0 * f.DiscoLivreBytes / f.DiscoTotalBytes : 100;
        if (livre < 15)
            lista.Add($"O disco C: está com só {livre:0}% livre ({Formato.Bytes(f.DiscoLivreBytes)}). Mova fotos e vídeos para um HD externo ou para a nuvem: o Windows precisa de espaço para se atualizar.");

        var ramGb = f.RamTotalBytes / 1024.0 / 1024 / 1024;
        if (ramGb < 7.5)
            lista.Add($"O PC tem {ramGb:0} GB de memória RAM. Hoje 8 GB é o mínimo para navegar e usar o Office com folga (16 GB para jogos e edição).");
        else if (f.RamUsoPercentual >= 85)
            lista.Add($"A memória estava {f.RamUsoPercentual}% ocupada no fim do atendimento. Se o PC continuar lento com vários programas abertos, vale aumentar a RAM.");

        if (f.BootSegundos is > 60 && f.BootRecente)
            lista.Add($"O PC ainda leva {f.BootSegundos:0} segundos para ligar. Acima de 1 minuto costuma indicar disco lento ou muitos programas na inicialização.");

        if (f.InicializacaoAtivos >= 10)
            lista.Add($"Ainda há {f.InicializacaoAtivos} programas abrindo junto com o Windows. Desinstale os que não usa.");

        if (f.SegurancaAtencao.Count > 0)
            lista.Add("Itens de segurança para revisar: " + string.Join("; ", f.SegurancaAtencao) + ".");

        // Tela Hardware: memória sem XMP/canal único, monitor abaixo do Hz, disco quente/gasto, driver velho
        lista.AddRange(f.HardwareAtencao);

        if (lista.Count == 0)
            lista.Add("Nenhum problema importante encontrado. Recomendamos uma revisão preventiva a cada 6 meses.");

        lista.Add("Mantenha o Windows Update e o antivírus ligados e faça backup dos arquivos importantes regularmente.");
        return lista;
    }

    private static string E(string? texto) => WebUtility.HtmlEncode(texto ?? "");

    // =====================================================================
    //  Visual (CSS embutido). Fundo branco, azul da marca e regras de impressão.
    // =====================================================================
    private const string Css = """
        * { box-sizing: border-box; }
        body { margin: 0; background: #eef1f5; color: #1c2430; font: 14px/1.5 "Segoe UI", Arial, sans-serif; }
        main { max-width: 860px; margin: 24px auto; background: #fff; padding: 40px 44px; border-radius: 10px; box-shadow: 0 2px 14px rgba(0,0,0,.08); }
        header { display: flex; justify-content: space-between; align-items: flex-end; border-bottom: 3px solid #2F80ED; padding-bottom: 14px; margin-bottom: 18px; }
        .marca { font-size: 22px; font-weight: 700; color: #2F80ED; }
        .titulo-doc { font-size: 16px; font-weight: 600; }
        .direita { text-align: right; }
        .suave { color: #6b7684; }
        .rotulo { display: block; font-size: 11px; text-transform: uppercase; letter-spacing: .04em; color: #6b7684; }
        .cliente { display: flex; flex-wrap: wrap; gap: 8px 36px; }
        .queixa { background: #f4f7fb; border-left: 3px solid #2F80ED; padding: 8px 12px; margin: 14px 0 0; }
        h2 { font-size: 16px; margin: 28px 0 10px; color: #1c2430; }
        .destaques { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 12px; }
        .destaque { border: 1px solid #dfe5ec; border-radius: 8px; padding: 12px 14px; }
        .grande { font-size: 22px; font-weight: 700; margin: 2px 0; }
        .bom { color: #1f8a3a; font-weight: 600; }
        .atencao { color: #b7791f; font-weight: 600; }
        table { width: 100%; border-collapse: collapse; }
        th { text-align: left; font-size: 12px; color: #6b7684; font-weight: 600; border-bottom: 2px solid #dfe5ec; padding: 6px 8px; }
        td { border-bottom: 1px solid #edf0f4; padding: 7px 8px; vertical-align: top; }
        .num { white-space: nowrap; }
        .seta { color: #9aa4b1; width: 20px; }
        .nota { font-size: 11px; color: #8a94a1; }
        small { font-weight: 400; }
        .acoes .hora { width: 56px; color: #2F80ED; font-family: Consolas, monospace; }
        .equipamento td:first-child { width: 140px; color: #6b7684; }
        .recomendacoes li { margin-bottom: 6px; }
        footer { margin-top: 36px; font-size: 12px; }
        .assinatura { width: 260px; margin: 30px 0 18px; text-align: center; }
        .assinatura .linha { border-top: 1px solid #1c2430; margin-bottom: 4px; }
        @page { size: A4; margin: 14mm; }
        @media print {
          body { background: #fff; }
          main { margin: 0; padding: 0; box-shadow: none; max-width: none; }
          h2, tr, .destaque { break-inside: avoid; }
        }
        """;
}
