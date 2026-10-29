namespace PowerTuning.Core;

/// <summary>
/// Registro de tudo que o app faz, em %LocalAppData%\PowerTuning\log.txt.
/// Em suporte isso é ouro: quando algo der errado, você sabe exatamente o que foi executado.
/// </summary>
public static class Log
{
    public static string Pasta { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PowerTuning");

    private static readonly string Arquivo = Path.Combine(Pasta, "log.txt");

    // "lock" impede que duas tarefas escrevam no arquivo ao mesmo tempo
    private static readonly object Trava = new();

    /// <summary>
    /// Até a versão 0.2 o app se chamava "Power Tunning" e guardava tudo em %LocalAppData%\PowerTunning.
    /// Move essa pasta para o nome novo, para não perder o log e os backups dos ajustes (o "desfazer").
    /// Chamado uma vez, no início do app.
    /// </summary>
    public static void MigrarPastaAntiga()
    {
        var antiga = Path.Combine(Path.GetDirectoryName(Pasta)!, "PowerTunning");
        if (!Directory.Exists(antiga) || Directory.Exists(Pasta)) return;

        try
        {
            Directory.Move(antiga, Pasta);
            Info($"Pasta de dados antiga movida: {antiga} -> {Pasta}");
        }
        catch (Exception ex)
        {
            Erro($"Não foi possível mover a pasta antiga {antiga}: {ex.Message}");
        }
    }

    public static void Info(string mensagem) => Escrever("INFO", mensagem);
    public static void Erro(string mensagem) => Escrever("ERRO", mensagem);

    private static void Escrever(string nivel, string mensagem)
    {
        try
        {
            lock (Trava)
            {
                Directory.CreateDirectory(Pasta);
                File.AppendAllText(Arquivo,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{nivel}] {mensagem}{Environment.NewLine}");
            }
        }
        catch
        {
            // Falha ao gravar log nunca deve derrubar o app
        }
    }
}
