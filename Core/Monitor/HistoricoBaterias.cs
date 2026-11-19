using System.Globalization;

namespace PowerTuning.Core;

/// <summary>Um ponto do histórico: quando, quanto e se estava carregando.</summary>
public readonly record struct PontoBateria(DateTime Quando, int Porcentagem, bool Carregando);

/// <summary>
/// Histórico local da bateria de cada aparelho (só neste PC, nada vai para a internet), em
/// %LocalAppData%\PowerTuning\baterias-historico.tsv: uma linha "data, aparelho, %, carregando".
/// Regras (as mesmas do Wireless Battery): grava no máximo a cada 30 min por aparelho, mais as trocas
/// de carregando/descarregando (com 60 s de intervalo mínimo); só aparelhos acordados e com porcentagem;
/// guarda 30 dias e no máximo uns 2 MB.
/// </summary>
public static class HistoricoBaterias
{
    private static readonly string Arquivo = Path.Combine(Log.Pasta, "baterias-historico.tsv");
    private static readonly object Trava = new();
    private static Dictionary<string, List<PontoBateria>>? _dados;
    private const int DiasGuardados = 30;
    private const long TamanhoMaximo = 2 * 1024 * 1024;

    private static Dictionary<string, List<PontoBateria>> Dados()
    {
        if (_dados != null) return _dados;
        _dados = [];
        try
        {
            if (File.Exists(Arquivo))
                foreach (var linha in File.ReadLines(Arquivo))
                {
                    var p = linha.Split('\t');
                    if (p.Length < 4 || !DateTime.TryParse(p[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var quando) ||
                        !int.TryParse(p[2], out var pct)) continue;
                    if (!_dados.TryGetValue(p[1], out var lista)) _dados[p[1]] = lista = [];
                    lista.Add(new PontoBateria(quando, pct, p[3] == "1"));
                }
        }
        catch (IOException ex) { Log.Erro($"Histórico das baterias: {ex.Message}"); }
        return _dados;
    }

    public static void Registrar(IEnumerable<AparelhoBateria> aparelhos)
    {
        if (!MonitorBarra.Config.HistoricoBaterias) return;
        lock (Trava)
        {
            var dados = Dados();
            var novos = new List<string>();
            foreach (var a in aparelhos)
            {
                if (!a.NaUltimaLeitura || !a.TemPorcentagem || a.Leitura.Dormindo || !a.Leitura.Conectado) continue;
                if (!dados.TryGetValue(a.Chave, out var lista)) dados[a.Chave] = lista = [];
                var ultimo = lista.Count > 0 ? lista[^1] : (PontoBateria?)null;
                var agora = DateTime.Now;
                var trocou = ultimo != null && ultimo.Value.Carregando != a.Leitura.Carregando && (agora - ultimo.Value.Quando).TotalSeconds >= 60;
                if (ultimo != null && !trocou && (agora - ultimo.Value.Quando).TotalMinutes < 30) continue;
                var ponto = new PontoBateria(agora, a.Porcentagem, a.Leitura.Carregando);
                lista.Add(ponto);
                novos.Add(Linha(a.Chave, ponto));
            }
            if (novos.Count == 0) return;
            try
            {
                Directory.CreateDirectory(Log.Pasta);
                File.AppendAllLines(Arquivo, novos);
                if (new FileInfo(Arquivo).Length > TamanhoMaximo || dados.Values.Any(l => l.Count > 0 && l[0].Quando < DateTime.Now.AddDays(-DiasGuardados - 1)))
                    Regravar(dados);
            }
            catch (IOException ex) { Log.Erro($"Histórico das baterias: {ex.Message}"); }
        }
    }

    private static string Linha(string chave, PontoBateria p) =>
        $"{p.Quando.ToString("o", CultureInfo.InvariantCulture)}\t{chave}\t{p.Porcentagem}\t{(p.Carregando ? 1 : 0)}";

    /// <summary>Tira o que passou de 30 dias (e, se ainda estiver grande, os pontos mais velhos) e regrava.</summary>
    private static void Regravar(Dictionary<string, List<PontoBateria>> dados)
    {
        var limite = DateTime.Now.AddDays(-DiasGuardados);
        foreach (var lista in dados.Values) lista.RemoveAll(p => p.Quando < limite);
        var linhas = dados.SelectMany(d => d.Value.Select(p => (p.Quando, Texto: Linha(d.Key, p)))).OrderBy(x => x.Quando).Select(x => x.Texto).ToList();
        while (linhas.Sum(l => (long)l.Length + 2) > TamanhoMaximo && linhas.Count > 0) linhas.RemoveRange(0, Math.Min(500, linhas.Count));
        File.WriteAllLines(Arquivo, linhas);
    }

    public static List<PontoBateria> Pontos(string chave, TimeSpan periodo)
    {
        lock (Trava)
        {
            var desde = DateTime.Now - periodo;
            return Dados().TryGetValue(chave, out var lista) ? lista.Where(p => p.Quando >= desde).ToList() : [];
        }
    }

    public static void Limpar(string chave)
    {
        lock (Trava)
        {
            var dados = Dados();
            if (!dados.Remove(chave)) return;
            try { Regravar(dados); } catch (IOException ex) { Log.Erro($"Histórico das baterias: {ex.Message}"); }
            Log.Info($"Histórico das baterias apagado para {chave}.");
        }
    }

    /// <summary>
    /// Estimativa conservadora de quanto falta para a bateria acabar, pela descarga recente (reta pelos
    /// pontos sem carregar desde a última vez na tomada). Exige pelo menos 4 pontos, 2 horas e 3 pontos
    /// percentuais de queda, e a leitura mais recente com menos de 1 hora. Sem isso, null (não chuta).
    /// </summary>
    public static TimeSpan? TempoRestante(string chave)
    {
        List<PontoBateria> trecho;
        lock (Trava)
        {
            if (!Dados().TryGetValue(chave, out var lista) || lista.Count < 4) return null;
            var inicio = lista.FindLastIndex(p => p.Carregando) + 1;
            trecho = lista.Skip(inicio).ToList();
        }
        if (trecho.Count < 4 || (DateTime.Now - trecho[^1].Quando).TotalHours > 1) return null;
        var horas = (trecho[^1].Quando - trecho[0].Quando).TotalHours;
        if (horas < 2 || trecho[0].Porcentagem - trecho[^1].Porcentagem < 3) return null;

        // Mínimos quadrados: % = a + b * horas
        var x = trecho.Select(p => (p.Quando - trecho[0].Quando).TotalHours).ToArray();
        var y = trecho.Select(p => (double)p.Porcentagem).ToArray();
        double mx = x.Average(), my = y.Average();
        double sxy = x.Zip(y, (a, b) => (a - mx) * (b - my)).Sum(), sxx = x.Sum(a => (a - mx) * (a - mx));
        if (sxx <= 0) return null;
        var porHora = sxy / sxx;
        if (porHora >= -0.1) return null; // praticamente parada: não dá para estimar
        var restante = trecho[^1].Porcentagem / -porHora;
        return restante is > 0 and < 24 * 60 ? TimeSpan.FromHours(restante) : null;
    }
}
