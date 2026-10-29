namespace PowerTunning.Core;

/// <summary>Preferências simples do app (texto chave -> valor), em %LocalAppData%\PowerTunning\config.json.</summary>
public static class Configuracoes
{
    private static readonly string Arquivo = Path.Combine(Log.Pasta, "config.json");

    public static string? Obter(string chave) =>
        ArquivoJson.Ler<Dictionary<string, string>>(Arquivo).TryGetValue(chave, out var valor) ? valor : null;

    public static void Definir(string chave, string valor)
    {
        var dados = ArquivoJson.Ler<Dictionary<string, string>>(Arquivo);
        dados[chave] = valor;
        ArquivoJson.Gravar(Arquivo, dados);
    }
}
