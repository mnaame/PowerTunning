using System.Text.Json;
using Microsoft.Win32;

namespace PowerTuning.Core;

/// <summary>Como um valor do registro estava ANTES de aplicarmos um ajuste.</summary>
public class ValorSalvo
{
    public Raiz Raiz { get; set; }
    public string Caminho { get; set; } = "";
    public string Nome { get; set; } = "";
    public bool Existia { get; set; }
    public string? Valor { get; set; }
    public RegistryValueKind Tipo { get; set; }
}

/// <summary>
/// Guarda o estado original dos ajustes em um arquivo JSON
/// (%LocalAppData%\PowerTuning\backup-ajustes.json), para o "desligar" voltar
/// exatamente ao que estava antes. JSON é o formato padrão de troca de dados
/// em APIs, o mesmo que você vê no n8n e em integrações.
/// </summary>
public static class Backup
{
    private static readonly string Arquivo = Path.Combine(Log.Pasta, "backup-ajustes.json");

    public static bool Existe(string idAjuste) => ArquivoJson.Ler<Dictionary<string, List<ValorSalvo>>>(Arquivo).ContainsKey(idAjuste);

    public static List<ValorSalvo>? Obter(string idAjuste) =>
        ArquivoJson.Ler<Dictionary<string, List<ValorSalvo>>>(Arquivo).TryGetValue(idAjuste, out var v) ? v : null;

    public static void Guardar(string idAjuste, List<ValorSalvo> valores)
    {
        var dados = ArquivoJson.Ler<Dictionary<string, List<ValorSalvo>>>(Arquivo);
        dados[idAjuste] = valores;
        ArquivoJson.Gravar(Arquivo, dados);
    }

    public static void Remover(string idAjuste)
    {
        var dados = ArquivoJson.Ler<Dictionary<string, List<ValorSalvo>>>(Arquivo);
        if (dados.Remove(idAjuste)) ArquivoJson.Gravar(Arquivo, dados);
    }

    /// <summary>
    /// Junta "novos" à foto do ajuste, sem trocar os valores que já estavam guardados.
    /// Se o ajuste ainda não tinha foto, grava a lista inteira.
    /// </summary>
    public static void Complementar(string idAjuste, List<ValorSalvo> novos)
    {
        var dados = ArquivoJson.Ler<Dictionary<string, List<ValorSalvo>>>(Arquivo);
        if (!dados.TryGetValue(idAjuste, out var atuais))
        {
            dados[idAjuste] = novos;
        }
        else
        {
            var faltando = novos.Where(n => !atuais.Any(a => MesmoValor(a, n))).ToList();
            if (faltando.Count == 0) return;
            atuais.AddRange(faltando);
        }
        ArquivoJson.Gravar(Arquivo, dados);
    }

    /// <summary>
    /// Passa a foto de um Id antigo para um Id novo (usado quando o catálogo é reescrito).
    /// Se os dois existirem, junta: o que já estava no Id novo tem preferência.
    /// </summary>
    public static bool RenomearId(string antigo, string novo)
    {
        var dados = ArquivoJson.Ler<Dictionary<string, List<ValorSalvo>>>(Arquivo);
        if (!dados.Remove(antigo, out var valores)) return false;

        if (dados.TryGetValue(novo, out var atuais))
            atuais.AddRange(valores.Where(v => !atuais.Any(a => MesmoValor(a, v))));
        else
            dados[novo] = valores;

        ArquivoJson.Gravar(Arquivo, dados);
        return true;
    }

    /// <summary>Ids que têm foto guardada (inclusive de ajustes que não existem mais no catálogo).</summary>
    public static List<string> Ids() => ArquivoJson.Ler<Dictionary<string, List<ValorSalvo>>>(Arquivo).Keys.ToList();

    private static bool MesmoValor(ValorSalvo a, ValorSalvo b) =>
        a.Raiz == b.Raiz &&
        string.Equals(a.Caminho, b.Caminho, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(a.Nome, b.Nome, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Lembra quais ajustes foram ligados, para os casos em que não dá para descobrir
/// lendo o registro (ex.: ajustes feitos só com comandos, como "powercfg -h off").
/// </summary>
public static class EstadosSalvos
{
    private static readonly string Arquivo = Path.Combine(Log.Pasta, "estado-ajustes.json");

    public static bool? Obter(string idAjuste) =>
        ArquivoJson.Ler<Dictionary<string, bool>>(Arquivo).TryGetValue(idAjuste, out var ligado) ? ligado : null;

    public static void Definir(string idAjuste, bool ligado)
    {
        var dados = ArquivoJson.Ler<Dictionary<string, bool>>(Arquivo);
        dados[idAjuste] = ligado;
        ArquivoJson.Gravar(Arquivo, dados);
    }

    /// <summary>Ids marcados como ligados.</summary>
    public static List<string> Ligados() =>
        ArquivoJson.Ler<Dictionary<string, bool>>(Arquivo).Where(e => e.Value).Select(e => e.Key).ToList();

    public static void Remover(string idAjuste)
    {
        var dados = ArquivoJson.Ler<Dictionary<string, bool>>(Arquivo);
        if (dados.Remove(idAjuste)) ArquivoJson.Gravar(Arquivo, dados);
    }

    /// <summary>Passa o estado de um Id antigo para um novo. Vários antigos num novo: ligado se algum estava.</summary>
    public static bool RenomearId(string antigo, string novo)
    {
        var dados = ArquivoJson.Ler<Dictionary<string, bool>>(Arquivo);
        if (!dados.Remove(antigo, out var ligado)) return false;
        dados[novo] = ligado || (dados.TryGetValue(novo, out var atual) && atual);
        ArquivoJson.Gravar(Arquivo, dados);
        return true;
    }
}

/// <summary>Ler/gravar qualquer objeto em JSON, com tratamento de arquivo inexistente ou corrompido.</summary>
public static class ArquivoJson
{
    // UnsafeRelaxedJsonEscaping: grava "política" em vez de "política" (arquivos legíveis no Bloco de Notas).
    // É seguro aqui porque o JSON nunca vai parar dentro de uma página web.
    private static readonly JsonSerializerOptions Opcoes = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
    private static readonly object Trava = new();

    public static T Ler<T>(string arquivo) where T : new()
    {
        lock (Trava)
        {
            try
            {
                if (!File.Exists(arquivo)) return new T();
                return JsonSerializer.Deserialize<T>(File.ReadAllText(arquivo)) ?? new T();
            }
            catch (Exception ex)
            {
                Log.Erro($"JSON ilegível ({arquivo}): {ex.Message}");
                return new T();
            }
        }
    }

    public static void Gravar<T>(string arquivo, T dados)
    {
        lock (Trava)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(arquivo)!);
            File.WriteAllText(arquivo, JsonSerializer.Serialize(dados, Opcoes));
        }
    }
}
