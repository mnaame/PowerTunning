using System.IO;

namespace IgorTune.Core;

/// <summary>
/// Registro de tudo que o app faz, em %LocalAppData%\IgorTune\log.txt.
/// Em suporte isso é ouro: quando algo der errado, você sabe exatamente o que foi executado.
/// </summary>
public static class Log
{
    public static string Pasta { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IgorTune");

    private static readonly string Arquivo = Path.Combine(Pasta, "log.txt");

    // "lock" impede que duas tarefas escrevam no arquivo ao mesmo tempo
    private static readonly object Trava = new();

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
