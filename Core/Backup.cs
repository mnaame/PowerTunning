using System.Text.Json;
using Microsoft.Win32;

namespace PowerTunning.Core;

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
/// (%LocalAppData%\PowerTunning\backup-ajustes.json), para o "desligar" voltar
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
}

/// <summary>Ler/gravar qualquer objeto em JSON, com tratamento de arquivo inexistente ou corrompido.</summary>
public static class ArquivoJson
{
    private static readonly JsonSerializerOptions Opcoes = new() { WriteIndented = true };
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
