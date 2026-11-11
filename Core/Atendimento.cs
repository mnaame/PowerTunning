namespace PowerTuning.Core;

/// <summary>Dados de um atendimento (gravados em sessao.json dentro da pasta dele).</summary>
public class SessaoAtendimento
{
    public string Cliente { get; set; } = "";
    public string Os { get; set; } = "";
    public string Observacoes { get; set; } = "";
    public DateTime Inicio { get; set; }
    public DateTime? Fim { get; set; }
    public string Situacao { get; set; } = "Em andamento"; // Em andamento, Concluído ou Cancelado
    public string Pasta { get; set; } = "";

    /// <summary>Quando o PC foi reiniciado para medir o boot (null = não foi).</summary>
    public DateTime? ReinicioEm { get; set; }
}

/// <summary>Uma ação feita durante o atendimento, com a hora.</summary>
public record AcaoAtendimento(DateTime Hora, string Texto);

/// <summary>Um atendimento já gravado em disco (para o histórico).</summary>
public record AtendimentoSalvo(SessaoAtendimento Sessao, bool TemDepois, bool TemRelatorio);

/// <summary>
/// O atendimento em andamento: cliente, fotografia ANTES e a lista de tudo que foi feito.
///
/// Fica em %LocalAppData%\PowerTuning\atendimentos\AAAA-MM-DD_Cliente_OS\:
///   sessao.json     quem, quando, observações e situação
///   antes.json      a fotografia do PC no início
///   depois.json     a fotografia do PC no fim
///   acoes.json      cada ação com a hora
///   relatorio.html  o relatório para o cliente (Fase 2C)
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

    /// <summary>Argumento com que a tarefa agendada abre o app depois de reiniciar.</summary>
    public const string ArgumentoContinuar = "--continuar-atendimento";
    private const string NomeTarefa = "PowerTuning-ContinuarAtendimento";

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
    /// Fotografa o PC e abre o atendimento. Demora de 5 a 30 segundos.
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

        ArquivoJson.Gravar(Path.Combine(sessao.Pasta, "antes.json"), antes);
        ArquivoJson.Gravar(Path.Combine(sessao.Pasta, "acoes.json"), new List<AcaoAtendimento>());
        Salvar(sessao);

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

    /// <summary>Começo do texto das anotações feitas à mão (serviço feito fora do app).</summary>
    public const string PrefixoManual = "Serviço manual: ";

    /// <summary>
    /// Anota um serviço feito fora do app (limpeza interna, pasta térmica, troca de SSD...).
    /// Vai para a mesma lista das ações automáticas, com o prefixo que o relatório usa para agrupar.
    /// </summary>
    public static void Anotar(string texto)
    {
        var limpo = string.Join(" ", texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (limpo.Length == 0) return;
        if (limpo.Length > 300) limpo = limpo[..300];
        Registrar(PrefixoManual + limpo);
        Log.Info($"Atendimento: anotação manual ({limpo.Length} caracteres)");
    }

    public static List<AcaoAtendimento> Acoes() => Atual is { } sessao ? LerAcoes(sessao.Pasta) : [];
    public static Fotografia? Antes() => Atual is { } sessao ? LerFotografia(sessao.Pasta, "antes") : null;

    // ---------- Fim do atendimento ----------

    /// <summary>
    /// Tira a fotografia DEPOIS e encerra o atendimento. Devolve a sessão encerrada
    /// (com a pasta), para a tela mostrar a comparação e o relatório.
    /// </summary>
    public static async Task<SessaoAtendimento> FinalizarAsync(IProgress<string>? progresso = null)
    {
        if (Atual is not { } sessao) throw new InvalidOperationException("Nenhum atendimento em andamento.");

        var depois = await Fotografia.TirarAsync(progresso);
        ArquivoJson.Gravar(Path.Combine(sessao.Pasta, "depois.json"), depois);
        Registrar("Atendimento finalizado: fotografia DEPOIS tirada");

        Encerrar(sessao, "Concluído", depois.Data);
        Log.Info($"Atendimento concluído: {sessao.Cliente}");

        // O relatório sai junto. Se falhar, o atendimento continua encerrado e dá para gerar depois.
        try { Relatorio.Gerar(sessao); }
        catch (Exception ex) { Log.Erro($"Gerar relatório: {ex}"); }
        return sessao;
    }

    /// <summary>Fecha o atendimento sem relatório. A pasta com o que já foi gravado fica guardada.</summary>
    public static void Cancelar()
    {
        if (Atual is not { } sessao) return;
        Registrar("Atendimento cancelado (sem relatório)");
        Encerrar(sessao, "Cancelado", DateTime.Now);
        Log.Info($"Atendimento cancelado: {sessao.Cliente}");
    }

    private static void Encerrar(SessaoAtendimento sessao, string situacao, DateTime fim)
    {
        sessao.Situacao = situacao;
        sessao.Fim = fim;
        ArquivoJson.Gravar(Path.Combine(sessao.Pasta, "sessao.json"), sessao);

        lock (Trava)
        {
            Atual = null;
            QuantidadeAcoes = 0;
        }
        try { File.Delete(ArquivoAtual); }
        catch (Exception ex) { Log.Erro($"Encerrar atendimento: {ex.Message}"); }
        Mudou?.Invoke();
    }

    // ---------- Reiniciar e medir o boot ----------

    /// <summary>
    /// Prepara a volta e reinicia o PC em 10 segundos.
    ///
    /// Por que tarefa agendada e não a chave RunOnce: o Windows BLOQUEIA, sem avisar,
    /// programas que exigem administrador nas chaves Run/RunOnce, e o Power Tuning exige.
    /// Uma tarefa "ao fazer logon, com privilégios mais altos" abre o app já como
    /// administrador e nem mostra a janela do UAC. O app apaga a tarefa ao abrir.
    /// </summary>
    public static async Task ReiniciarParaMedirBootAsync()
    {
        if (Atual is not { } sessao) throw new InvalidOperationException("Nenhum atendimento em andamento.");

        var exe = Environment.ProcessPath ?? throw new InvalidOperationException("Não foi possível descobrir o caminho do app.");
        var usuario = $"{Environment.UserDomainName}\\{Environment.UserName}";
        // /IT = só roda com o usuário logado (dispensa senha); /RL HIGHEST = como administrador
        var criar = await ComandoRunner.ExecutarAsync("schtasks.exe",
            $"/Create /F /TN \"{NomeTarefa}\" /SC ONLOGON /RL HIGHEST /IT /RU \"{usuario}\" " +
            $"/TR \"\\\"{exe}\\\" {ArgumentoContinuar}\"");
        if (!criar.Sucesso)
            throw new InvalidOperationException($"Não foi possível agendar a volta do app: {criar.Tudo}");

        sessao.ReinicioEm = DateTime.Now;
        Salvar(sessao);
        Registrar("Reiniciou o PC para medir o tempo de boot");

        await ComandoRunner.ExecutarAsync("shutdown.exe", "/r /t 10 /c \"Power Tuning: reiniciando para medir o tempo de boot.\"");
    }

    /// <summary>Apaga a tarefa da volta (chamado sempre que o app abre por ela).</summary>
    public static Task RemoverTarefaDeVoltaAsync() =>
        ComandoRunner.ExecutarAsync("schtasks.exe", $"/Delete /F /TN \"{NomeTarefa}\"");

    // ---------- Histórico ----------

    /// <summary>Todos os atendimentos gravados, do mais novo para o mais antigo.</summary>
    public static List<AtendimentoSalvo> Historico()
    {
        if (!Directory.Exists(PastaAtendimentos)) return [];

        var lista = new List<AtendimentoSalvo>();
        foreach (var pasta in Directory.EnumerateDirectories(PastaAtendimentos))
        {
            var arquivo = Path.Combine(pasta, "sessao.json");
            if (!File.Exists(arquivo)) continue;
            var sessao = ArquivoJson.Ler<SessaoAtendimento>(arquivo);
            sessao.Pasta = pasta; // se a pasta foi copiada de outro PC, vale o caminho daqui
            lista.Add(new AtendimentoSalvo(sessao,
                File.Exists(Path.Combine(pasta, "depois.json")),
                File.Exists(Path.Combine(pasta, "relatorio.html"))));
        }
        return lista.OrderByDescending(a => a.Sessao.Inicio).ToList();
    }

    public static Fotografia? LerFotografia(string pasta, string qual)
    {
        var arquivo = Path.Combine(pasta, $"{qual}.json");
        return File.Exists(arquivo) ? ArquivoJson.Ler<Fotografia>(arquivo) : null;
    }

    public static List<AcaoAtendimento> LerAcoes(string pasta) =>
        ArquivoJson.Ler<List<AcaoAtendimento>>(Path.Combine(pasta, "acoes.json"));

    // ---------- Pasta e arquivos ----------

    /// <summary>Grava a sessão na pasta dela e no "ponteiro" do atendimento aberto.</summary>
    private static void Salvar(SessaoAtendimento sessao)
    {
        ArquivoJson.Gravar(Path.Combine(sessao.Pasta, "sessao.json"), sessao);
        ArquivoJson.Gravar(ArquivoAtual, sessao);
    }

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
