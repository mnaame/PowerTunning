using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace IgorTune.Core;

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
/// (%LocalAppData%\IgorTune\backup-ajustes.json), para o botão "desligar" desfazer
/// exatamente o que fizemos. JSON é o formato padrão de troca de dados em APIs,
/// o mesmo que você vê no n8n e em integrações.
/// </summary>
public static class Backup
{
    private static readonly string Arquivo = Path.Combine(Log.Pasta, "backup-ajustes.json");
    private static readonly JsonSerializerOptions OpcoesJson = new() { WriteIndented = true };

    public static bool Existe(string idAjuste) => Carregar().ContainsKey(idAjuste);

    public static List<ValorSalvo>? Obter(string idAjuste) =>
        Carregar().TryGetValue(idAjuste, out var valores) ? valores : null;

    public static void Guardar(string idAjuste, List<ValorSalvo> valores)
    {
        var dados = Carregar();
        dados[idAjuste] = valores;
        Salvar(dados);
    }

    public static void Remover(string idAjuste)
    {
        var dados = Carregar();
        if (dados.Remove(idAjuste)) Salvar(dados);
    }

    private static Dictionary<string, List<ValorSalvo>> Carregar()
    {
        try
        {
            if (!File.Exists(Arquivo)) return new();
            return JsonSerializer.Deserialize<Dictionary<string, List<ValorSalvo>>>(File.ReadAllText(Arquivo)) ?? new();
        }
        catch (Exception ex)
        {
            Log.Erro($"Backup ilegível: {ex.Message}");
            return new();
        }
    }

    private static void Salvar(Dictionary<string, List<ValorSalvo>> dados)
    {
        Directory.CreateDirectory(Log.Pasta);
        File.WriteAllText(Arquivo, JsonSerializer.Serialize(dados, OpcoesJson));
    }
}
