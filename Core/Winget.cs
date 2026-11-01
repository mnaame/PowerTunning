using System.Text;
using System.Text.RegularExpressions;

namespace PowerTuning.Core;

public class PacoteWinget
{
    public string Nome { get; init; } = "";
    public string Id { get; init; } = "";
    public string Versao { get; init; } = "";
    public string Disponivel { get; init; } = "";
    public string Origem { get; init; } = "";
}

/// <summary>
/// Integração com o winget, o gerenciador de pacotes oficial do Windows.
/// O winget imprime TABELAS de texto; aqui "lemos" essas tabelas pela posição das
/// colunas no cabeçalho. Essa técnica (parsing de saída de CLI) é muito comum em automação.
/// </summary>
public static class Winget
{
    private const string Padrao = "--accept-source-agreements --disable-interactivity";
    private static readonly HashSet<string> Origens = new(StringComparer.OrdinalIgnoreCase) { "winget", "msstore" };

    /// <summary>O winget escreve versões desconhecidas como "&lt; 1.2"; juntamos o "&lt;" com o número.</summary>
    private static List<string> JuntarMenorQue(string[] palavras)
    {
        var lista = new List<string>();
        for (var i = 0; i < palavras.Length; i++)
        {
            if ((palavras[i] == "<" || palavras[i] == ">") && i + 1 < palavras.Length)
                lista.Add(palavras[i] + " " + palavras[++i]);
            else
                lista.Add(palavras[i]);
        }
        return lista;
    }

    public static async Task<List<PacoteWinget>> BuscarAsync(string termo) =>
        Interpretar((await ExecutarAsync($"search \"{termo.Replace("\"", "")}\" {Padrao}")).Saida);

    public static async Task<List<PacoteWinget>> InstaladosAsync() =>
        Interpretar((await ExecutarAsync($"list {Padrao}")).Saida);

    public static async Task<List<PacoteWinget>> AtualizacoesAsync() =>
        Interpretar((await ExecutarAsync($"upgrade {Padrao}")).Saida);

    private static Task<ResultadoComando> ExecutarAsync(string argumentos) =>
        ComandoRunner.ExecutarAsync("winget.exe", argumentos, Encoding.UTF8);

    /// <summary>Instalar/atualizar/desinstalar mostrando o progresso linha a linha.</summary>
    /// <param name="silencioso">--silent: o instalador não abre janelas (usado pelo kit pós-formatação).</param>
    public static Task<int> AcaoAoVivoAsync(string acao, string id, Action<string> aoReceberLinha, CancellationToken cancelamento,
        bool silencioso = false)
    {
        var extras = (acao == "uninstall" ? "" : " --accept-package-agreements") + (silencioso ? " --silent" : "");
        var alvo = id == "--all" ? "--all" : $"--id \"{id}\" -e";
        return ComandoRunner.ExecutarAoVivoAsync("winget.exe", $"{acao} {alvo} {Padrao}{extras}", aoReceberLinha, Encoding.UTF8, cancelamento);
    }

    public static List<PacoteWinget> Interpretar(string saida)
    {
        // O winget redesenha o progresso com \r; ficamos só com o último "desenho" de cada linha
        var linhas = saida.Replace("\r\n", "\n").Split('\n')
                          .Select(l => l.Contains('\r') ? l[(l.LastIndexOf('\r') + 1)..] : l)
                          .ToList();

        var separador = linhas.FindIndex(l => l.Length > 10 && l.Trim().All(c => c == '-'));
        if (separador < 1) return [];

        var cabecalho = linhas[separador - 1];
        var colunas = Regex.Matches(cabecalho, @"\S+").Select(m => (Titulo: m.Value, Inicio: m.Index)).ToList();

        int Coluna(string padrao) => colunas.FindIndex(c => Regex.IsMatch(c.Titulo, padrao, RegexOptions.IgnoreCase));
        int iId = Coluna("^id$"), iDisp = Coluna("^(dispon|available)");
        if (iId < 0) return [];
        var inicioId = colunas[iId].Inicio;

        var pacotes = new List<PacoteWinget>();
        foreach (var linha in linhas.Skip(separador + 1))
        {
            if (string.IsNullOrWhiteSpace(linha)) break;   // fim da tabela
            if (linha.Length <= inicioId) continue;          // linha de rodapé ("3 atualizações disponíveis")

            // O nome pode ter espaços, então vem pela posição da coluna.
            // ID e versões não têm espaços, então o resto vem "palavra por palavra" (mais robusto
            // quando um nome comprido desalinha a linha).
            var nome = linha[..inicioId].Trim();
            var palavras = JuntarMenorQue(linha[inicioId..].Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (palavras.Count == 0 || nome.Length == 0) continue;

            // Se a linha estiver deslocada, o começo do ID ficou colado no fim do nome: corrige
            if (!linha[inicioId - 1].Equals(' '))
            {
                var corte = linha.LastIndexOf(' ', inicioId - 1);
                if (corte < 0) continue;
                nome = linha[..corte].Trim();
                palavras = JuntarMenorQue(linha[(corte + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries));
            }

            var temOrigem = palavras.Count >= 2 && Origens.Contains(palavras[^1]);
            var semOrigem = temOrigem ? palavras.Take(palavras.Count - 1).ToList() : palavras;

            pacotes.Add(new PacoteWinget
            {
                Nome = nome,
                Id = semOrigem[0],
                Versao = semOrigem.Count > 1 ? semOrigem[1] : "",
                Disponivel = iDisp >= 0 && semOrigem.Count > 2 ? semOrigem[2] : "",
                Origem = temOrigem ? palavras[^1] : "",
            });
        }
        return pacotes;
    }
}
