namespace PowerTuning.Core;

/// <summary>Dados de um atendimento (gravados em sessao.json dentro da pasta dele).</summary>
public class SessaoAtendimento
{
    public string Cliente { get; set; } = "";
    public string Os { get; set; } = "";
    public string Observacoes { get; set; } = "";
    public DateTime Inicio { get; set; }
    public string Pasta { get; set; } = "";
}

/// <summary>Uma ação feita durante o atendimento, com a hora.</summary>
public record AcaoAtendimento(DateTime Hora, string Texto);

/// <summary>
/// O atendimento em andamento: cliente, fotografia ANTES e a lista de tudo que foi feito.
///
/// Fica em %LocalAppData%\PowerTuning\atendimentos\AAAA-MM-DD_Cliente_OS\:
///   sessao.json  quem, quando e observações
///   antes.json   a fotografia do PC no início
///   acoes.json   cada ação com a hora
/// O arquivo atendimento-atual.json (na pasta de dados) diz qual atendimento está aberto,
/// para ele continuar mesmo se o app for fechado no meio.
///
/// Qualquer parte do app chama Atendimento.Registrar("...") quando altera algo no PC.
/// Fora de um atendimento, Registrar não faz nada.
/// </summary>
public static class Atendimento
{
    public static readonly string PastaAtendimentos = Path.Combine(Log.Pasta, "atendimentos");
    private static readonly string ArquivoAtual = Path.Combine(Log.Pasta, "atendimento-atual.json");
    private static readonly object Trava = new();

    public static SessaoAtendimento? Atual { get; private set; }
    public static int QuantidadeAcoes { get; private set; }

    /// <summary>
    /// Avisa que algo mudou (atendimento iniciado, ação registrada, atendimento encerrado).
    /// "event" é o jeito do C# de uma classe avisar outras sem conhecê-las: quem quiser
    /// saber se inscreve com "Atendimento.Mudou += MeuMetodo". Pode ser disparado de
    /// qualquer thread: na tela, use o Dispatcher antes de mexer em controles.
    /// </summary>
    public static event Action? Mudou;

    /// <summary>Retoma o atendimento que estava aberto quando o app foi fechado. Chamado no OnStartup.</summary>
    public static void Carregar()
    {
        try
        {
            if (!File.Exists(ArquivoAtual)) return;
            var sessao = ArquivoJson.Ler<SessaoAtendimento>(ArquivoAtual);
            if (sessao.Cliente.Length == 0 || !Directory.Exists(sessao.Pasta)) return;

            Atual = sessao;
            QuantidadeAcoes = Acoes().Count;
            Log.Info($"Atendimento retomado: {sessao.Cliente} ({sessao.Pasta})");
        }
        catch (Exception ex)
        {
            Log.Erro($"Retomar atendimento: {ex.Message}");
        }
    }

    /// <summary>
    /// Fotografa o PC e abre o atendimento. Demora de 10 a 30 segundos.
    /// "progresso" recebe o passo atual ("Medindo o disco...") para mostrar na tela.
    /// </summary>
    public static async Task<SessaoAtendimento> IniciarAsync(string cliente, string os, string observacoes, IProgress<string>? progresso = null)
    {
        if (Atual != null) throw new InvalidOperationException("Já existe um atendimento em andamento.");

        var antes = await Fotografia.TirarAsync(progresso);

        var sessao = new SessaoAtendimento
        {
            Cliente = cliente.Trim(),
            Os = os.Trim(),
            Observacoes = observacoes.Trim(),
            Inicio = antes.Data,
            Pasta = CriarPasta(cliente, os, antes.Data),
        };

        ArquivoJson.Gravar(Path.Combine(sessao.Pasta, "sessao.json"), sessao);
        ArquivoJson.Gravar(Path.Combine(sessao.Pasta, "antes.json"), antes);
        ArquivoJson.Gravar(Path.Combine(sessao.Pasta, "acoes.json"), new List<AcaoAtendimento>());
        ArquivoJson.Gravar(ArquivoAtual, sessao);

        lock (Trava)
        {
            Atual = sessao;
            QuantidadeAcoes = 0;
        }
        Log.Info($"Atendimento iniciado: {sessao.Cliente} / OS {sessao.Os} em {sessao.Pasta}");
        Mudou?.Invoke();
        return sessao;
    }

    /// <summary>Anota uma ação no atendimento aberto. Sem atendimento, não faz nada.</summary>
    public static void Registrar(string texto)
    {
        if (Atual is not { } sessao) return;
        try
        {
            lock (Trava)
            {
                var arquivo = Path.Combine(sessao.Pasta, "acoes.json");
                var acoes = ArquivoJson.Ler<List<AcaoAtendimento>>(arquivo);
                acoes.Add(new AcaoAtendimento(DateTime.Now, texto));
                ArquivoJson.Gravar(arquivo, acoes);
                QuantidadeAcoes = acoes.Count;
            }
            Mudou?.Invoke();
        }
        catch (Exception ex)
        {
            // Uma falha ao anotar nunca pode atrapalhar a ação em si
            Log.Erro($"Registrar ação do atendimento: {ex.Message}");
        }
    }

    public static List<AcaoAtendimento> Acoes() =>
        Atual is { } sessao ? ArquivoJson.Ler<List<AcaoAtendimento>>(Path.Combine(sessao.Pasta, "acoes.json")) : [];

    public static Fotografia? Antes() =>
        Atual is { } sessao && File.Exists(Path.Combine(sessao.Pasta, "antes.json"))
            ? ArquivoJson.Ler<Fotografia>(Path.Combine(sessao.Pasta, "antes.json"))
            : null;

    /// <summary>Fecha o atendimento sem relatório. A pasta com o que já foi gravado fica guardada.</summary>
    public static void Cancelar()
    {
        if (Atual is not { } sessao) return;
        Registrar("Atendimento cancelado (sem relatório)");
        lock (Trava)
        {
            Atual = null;
            QuantidadeAcoes = 0;
        }
        try { File.Delete(ArquivoAtual); }
        catch (Exception ex) { Log.Erro($"Cancelar atendimento: {ex.Message}"); }
        Log.Info($"Atendimento cancelado: {sessao.Cliente}");
        Mudou?.Invoke();
    }

    // ---------- Pasta ----------

    /// <summary>AAAA-MM-DD_Cliente_OS, sem caracteres proibidos; se já existir, ganha _2, _3...</summary>
    private static string CriarPasta(string cliente, string os, DateTime data)
    {
        var nome = $"{data:yyyy-MM-dd}_{Limpar(cliente)}";
        if (os.Trim().Length > 0) nome += $"_{Limpar(os)}";

        var pasta = Path.Combine(PastaAtendimentos, nome);
        for (var i = 2; Directory.Exists(pasta); i++)
            pasta = Path.Combine(PastaAtendimentos, $"{nome}_{i}");

        Directory.CreateDirectory(pasta);
        return pasta;
    }

    /// <summary>Troca por "_" os caracteres que o Windows não aceita em nome de pasta.</summary>
    private static string Limpar(string texto)
    {
        var proibidos = Path.GetInvalidFileNameChars();
        var limpo = new string(texto.Trim().Select(c => proibidos.Contains(c) ? '_' : c).ToArray());
        return limpo.Length > 40 ? limpo[..40] : limpo;
    }
}
