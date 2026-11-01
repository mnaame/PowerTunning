using System.Diagnostics.Eventing.Reader;
using System.Text.RegularExpressions;

namespace PowerTuning.Core;

/// <summary>
/// Histórico de problemas dos últimos 30 dias, lido dos registros de eventos do Windows:
/// telas azuis, desligamentos inesperados, erros de hardware (WHEA), erros de disco e programas travando.
/// Cada busca filtra pela ORIGEM e pelo número do evento: o mesmo número (ex.: 153) significa
/// coisas diferentes em origens diferentes, e filtrar só pelo número dá falso alarme.
/// </summary>
public static class Historico
{
    public const int Dias = 30;
    private static readonly long JanelaMs = Dias * 24L * 60 * 60 * 1000;

    /// <summary>Tela azul: o que o código costuma indicar, em português. Tabela própria com os códigos mais comuns.</summary>
    private static readonly Dictionary<uint, (string Nome, string Causa)> CodigosTelaAzul = new()
    {
        [0x0A] = ("IRQL_NOT_LESS_OR_EQUAL", "driver com defeito ou memória RAM"),
        [0x19] = ("BAD_POOL_HEADER", "driver com defeito ou memória RAM"),
        [0x1A] = ("MEMORY_MANAGEMENT", "memória RAM (rode o Diagnóstico de Memória) ou driver"),
        [0x1E] = ("KMODE_EXCEPTION_NOT_HANDLED", "driver com defeito"),
        [0x3B] = ("SYSTEM_SERVICE_EXCEPTION", "driver ou programa com defeito (antivírus e vídeo são os mais comuns)"),
        [0x50] = ("PAGE_FAULT_IN_NONPAGED_AREA", "memória RAM ou driver com defeito"),
        [0x7A] = ("KERNEL_DATA_INPAGE_ERROR", "erro ao ler o disco (disco com defeito ou cabo SATA)"),
        [0x7E] = ("SYSTEM_THREAD_EXCEPTION_NOT_HANDLED", "driver com defeito"),
        [0x9F] = ("DRIVER_POWER_STATE_FAILURE", "driver que falha ao suspender ou acordar o PC"),
        [0xD1] = ("DRIVER_IRQL_NOT_LESS_OR_EQUAL", "driver com defeito (rede e Wi-Fi são os mais comuns)"),
        [0xEF] = ("CRITICAL_PROCESS_DIED", "um processo essencial do Windows parou (rode SFC e DISM na tela Reparo)"),
        [0xF4] = ("CRITICAL_OBJECT_TERMINATION", "disco com defeito ou processo essencial que parou"),
        [0x101] = ("CLOCK_WATCHDOG_TIMEOUT", "processador travou (temperatura, overclock ou BIOS desatualizada)"),
        [0x116] = ("VIDEO_TDR_FAILURE", "a placa de vídeo parou de responder (driver de vídeo, temperatura ou overclock)"),
        [0x117] = ("VIDEO_TDR_TIMEOUT_DETECTED", "a placa de vídeo parou de responder (driver de vídeo, temperatura ou overclock)"),
        [0x124] = ("WHEA_UNCORRECTABLE_ERROR", "erro de hardware: processador, memória ou placa-mãe (temperatura, overclock ou fonte)"),
        [0x133] = ("DPC_WATCHDOG_VIOLATION", "driver travando, normalmente de SSD ou vídeo (atualize o firmware do SSD e o chipset)"),
        [0x139] = ("KERNEL_SECURITY_CHECK_FAILURE", "driver com defeito ou memória RAM"),
        [0x154] = ("UNEXPECTED_STORE_EXCEPTION", "disco ou SSD com problema"),
    };

    /// <summary>"0x116" -> "VIDEO_TDR_FAILURE: a placa de vídeo parou de responder (...)".</summary>
    public static string TraduzirTelaAzul(uint codigo) =>
        CodigosTelaAzul.TryGetValue(codigo, out var t)
            ? $"0x{codigo:X} {t.Nome}: {t.Causa}"
            : $"0x{codigo:X} (código pouco comum: pesquise o número para ver a causa)";

    public static List<Diagnostico> Verificar()
    {
        var lista = new List<Diagnostico>();
        Tentar(lista, TelasAzuis);
        Tentar(lista, DesligamentosInesperados);
        Tentar(lista, ErrosDeHardware);
        Tentar(lista, ErrosDeDisco);
        Tentar(lista, ProgramasTravando);

        if (lista.Count == 0)
            lista.Add(Novo("Nenhum problema nos últimos 30 dias", Situacao.Ok,
                "Sem telas azuis, desligamentos inesperados, erros de hardware ou de disco nos registros do Windows."));
        return lista;
    }

    private static Diagnostico Novo(string titulo, Situacao situacao, string detalhe) =>
        new("Histórico", titulo, situacao, detalhe, Link: "perfmon.exe", TextoLink: "Monitor de Confiabilidade", ArgumentosLink: "/rel");

    private static void Tentar(List<Diagnostico> lista, Func<Diagnostico?> busca)
    {
        try { if (busca() is { } d) lista.Add(d); }
        catch (Exception ex) { Log.Erro($"Histórico: {ex.Message}"); }
    }

    /// <summary>Eventos dos últimos 30 dias de uma origem, com os números pedidos (vazio = qualquer número).</summary>
    private static List<EventRecord> Ler(string log, string[] origens, int[] ids, int nivelMaximo = 0)
    {
        var origem = string.Join(" or ", origens.Select(o => $"@Name='{o}'"));
        var id = ids.Length == 0 ? "" : " and (" + string.Join(" or ", ids.Select(i => $"EventID={i}")) + ")";
        // Level 1 = crítico, 2 = erro, 3 = aviso
        var nivel = nivelMaximo == 0 ? "" : $" and (Level>=1 and Level<={nivelMaximo})";
        var consulta = new EventLogQuery(log, PathType.LogName,
            $"*[System[Provider[{origem}]{id}{nivel} and TimeCreated[timediff(@SystemTime) <= {JanelaMs}]]]")
        {
            ReverseDirection = true,
        };

        var eventos = new List<EventRecord>();
        using var leitor = new EventLogReader(consulta);
        for (var e = leitor.ReadEvent(); e != null && eventos.Count < 500; e = leitor.ReadEvent())
            eventos.Add(e);
        return eventos;
    }

    private static string Quando(IEnumerable<EventRecord> eventos) =>
        eventos.Select(e => e.TimeCreated).Max() is { } ultimo ? $"a última em {ultimo:dd/MM/yyyy HH:mm}" : "";

    // ---------- Cada tipo de problema ----------

    private static Diagnostico? TelasAzuis()
    {
        var eventos = Ler("System", ["Microsoft-Windows-WER-SystemErrorReporting"], [1001]);
        if (eventos.Count == 0) return null;

        // O primeiro dado do evento é o código: "0x00000116 (0xffff..., ...)"
        var codigos = eventos
            .Select(e => Regex.Match(e.Properties.Count > 0 ? e.Properties[0].Value?.ToString() ?? "" : "", @"0x([0-9a-fA-F]+)"))
            .Where(m => m.Success)
            .Select(m => Convert.ToUInt32(m.Groups[1].Value, 16))
            .GroupBy(c => c).OrderByDescending(g => g.Count())
            .Select(g => $"{TraduzirTelaAzul(g.Key)} ({g.Count()}x)")
            .ToList();

        using var _ = new Descartar(eventos);
        return Novo($"{eventos.Count} tela(s) azul(is) nos últimos 30 dias", Situacao.Problema,
            $"{char.ToUpper(Quando(eventos)[0])}{Quando(eventos)[1..]}. " +
            (codigos.Count > 0 ? "Causa provável: " + string.Join("; ", codigos.Take(3)) + "." : "O Windows não gravou o código."));
    }

    private static Diagnostico? DesligamentosInesperados()
    {
        var eventos = Ler("System", ["Microsoft-Windows-Kernel-Power"], [41]);
        if (eventos.Count == 0) return null;

        // Dado 0 = código da tela azul; 0 quer dizer que o PC apagou sem tela azul (energia, botão, travamento)
        var semTelaAzul = eventos.Count(e => e.Properties.Count > 0 && Convert.ToInt64(e.Properties[0].Value ?? 0) == 0);
        var quando = Quando(eventos);
        using var _ = new Descartar(eventos);
        return Novo($"{eventos.Count} desligamento(s) inesperado(s)", eventos.Count >= 3 ? Situacao.Atencao : Situacao.Info,
            $"O PC desligou sem passar pelo \"Desligar\" ({quando}). " +
            (semTelaAzul > 0
                ? "Sem tela azul: falta de energia, botão segurado, fonte fraca ou travamento total. Se o cliente não lembra de ter desligado assim, desconfie da fonte ou de superaquecimento."
                : "Foram telas azuis (veja o item de telas azuis)."));
    }

    private static Diagnostico? ErrosDeHardware()
    {
        // Só erros e críticos: os avisos do WHEA são erros corrigidos sozinhos, comuns e sem efeito
        var eventos = Ler("System", ["Microsoft-Windows-WHEA-Logger"], [], nivelMaximo: 2);
        if (eventos.Count == 0) return null;
        var quando = Quando(eventos);
        using var _ = new Descartar(eventos);
        return Novo($"{eventos.Count} erro(s) de hardware (WHEA)", Situacao.Problema,
            $"O processador ou a placa-mãe relatou erro não corrigido ({quando}). Causas comuns: temperatura alta, overclock/XMP instável, fonte ou BIOS desatualizada.");
    }

    private static Diagnostico? ErrosDeDisco()
    {
        var disco = Ler("System", ["disk"], [7, 11, 51, 153]);
        var ntfs = Ler("System", ["Ntfs", "Microsoft-Windows-Ntfs"], [55]);
        var controladora = Ler("System", ["stornvme", "storahci", "iaStorA", "iaStorAC", "iaStorAVC"], [129]);
        var todos = disco.Concat(ntfs).Concat(controladora).ToList();
        if (todos.Count == 0) return null;

        var grave = disco.Any(e => e.Id == 7) || ntfs.Count > 0;   // setor ruim ou sistema de arquivos corrompido
        var partes = new List<string>();
        if (disco.Count(e => e.Id == 7) is var setores and > 0) partes.Add($"{setores} setor(es) ruim(ns)");
        if (disco.Count(e => e.Id != 7) is var leituras and > 0) partes.Add($"{leituras} falha(s) de leitura/gravação");
        if (ntfs.Count > 0) partes.Add($"{ntfs.Count} erro(s) no sistema de arquivos");
        if (controladora.Count > 0) partes.Add($"{controladora.Count} travamento(s) da controladora do disco");
        var quando = Quando(todos);
        using var _ = new Descartar(todos);
        return Novo("Erros de disco nos últimos 30 dias", grave ? Situacao.Problema : Situacao.Atencao,
            $"{string.Join(", ", partes)} ({quando}). " +
            (grave ? "Faça backup agora e rode o CHKDSK na tela Reparo; setor ruim costuma piorar." : "Confira o cabo SATA e atualize o firmware do SSD; se continuar, faça backup."));
    }

    private static Diagnostico? ProgramasTravando()
    {
        var eventos = Ler("Application", ["Application Error"], [1000]);
        var porPrograma = eventos
            .Select(e => e.Properties.Count > 0 ? e.Properties[0].Value?.ToString() ?? "" : "")
            .Where(n => n.Length > 0 && !n.Equals("PowerTuning.exe", StringComparison.OrdinalIgnoreCase))
            .GroupBy(n => n, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .ToList();
        using var _ = new Descartar(eventos);
        if (porPrograma.Count == 0) return null;

        var total = porPrograma.Sum(g => g.Count());
        var lista = string.Join(", ", porPrograma.Take(5).Select(g => $"{g.Key} ({g.Count()}x)"));
        return Novo($"{total} travamento(s) de programa", porPrograma[0].Count() >= 5 ? Situacao.Atencao : Situacao.Info,
            $"Programas que fecharam com erro: {lista}. Um programa travando várias vezes pede atualização ou reinstalação.");
    }

    /// <summary>EventRecord guarda recursos do Windows: este "using" libera todos de uma vez.</summary>
    private readonly struct Descartar(IEnumerable<EventRecord> eventos) : IDisposable
    {
        public void Dispose()
        {
            foreach (var e in eventos) e.Dispose();
        }
    }
}
