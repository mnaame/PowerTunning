using System.Security;
using System.Security.Principal;
using System.Text;

namespace PowerTuning.Core;

/// <summary>
/// "Iniciar com o Windows" do monitor: uma tarefa agendada ao fazer logon, com privilégios mais altos,
/// que abre o Power Tuning em segundo plano (sem janela, só a barra).
///
/// Por que tarefa e não a chave Run: o Windows ignora, sem avisar, programas que pedem administrador
/// nas chaves Run (o Power Tuning pede, por causa do manifest).
/// Por que copiar o .exe para Arquivos de Programas (como o TraySense faz): a tarefa roda como
/// administrador; se ela apontasse para a Área de Trabalho, qualquer programa do usuário poderia trocar
/// o arquivo e ganhar administrador no próximo logon. Em Arquivos de Programas só administrador grava.
/// </summary>
public static class InicioAutomatico
{
    public const string Argumento = "--segundo-plano";
    private const string NomeTarefa = "PowerTuning-Monitor";

    private static string PastaCopia => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PowerTuning");
    private static string Copia => Path.Combine(PastaCopia, "PowerTuning.exe");

    /// <summary>
    /// O .exe publicado é um arquivo só (single-file). Rodando pelo Visual Studio/dotnet run o app tem
    /// várias DLLs ao lado, e copiar só o .exe não funcionaria: aí a tarefa aponta para o próprio .exe.
    /// </summary>
    private static bool ArquivoUnico => !File.Exists(Path.Combine(AppContext.BaseDirectory, "PowerTuning.dll"));

    /// <summary>A tarefa existe (o Agendador guarda cada tarefa como um arquivo em System32\Tasks).</summary>
    public static bool Ligado => File.Exists(Path.Combine(Environment.SystemDirectory, "Tasks", NomeTarefa));

    public static Task AlternarAsync() => Ligado ? DesligarAsync() : LigarAsync();

    public static async Task LigarAsync()
    {
        try
        {
            var alvo = Environment.ProcessPath ?? throw new InvalidOperationException("caminho do app desconhecido");
            if (ArquivoUnico)
            {
                PrepararPasta();
                if (!alvo.Equals(Copia, StringComparison.OrdinalIgnoreCase)) File.Copy(alvo, Copia, overwrite: true);
                alvo = Copia;
            }

            var sid = WindowsIdentity.GetCurrent().User?.Value ?? throw new InvalidOperationException("usuário sem SID");
            var xml =
                "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
                $"<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>{sid}</UserId></LogonTrigger></Triggers>" +
                $"<Principals><Principal id=\"Author\"><UserId>{sid}</UserId><LogonType>InteractiveToken</LogonType>" +
                "<RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
                "<Settings><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
                "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit>" +
                "<MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><Priority>5</Priority></Settings>" +
                $"<Actions Context=\"Author\"><Exec><Command>{SecurityElement.Escape(alvo)}</Command>" +
                $"<Arguments>{Argumento}</Arguments></Exec></Actions></Task>";
            var arquivoXml = Path.Combine(Path.GetTempPath(), $"powertuning-tarefa-{Guid.NewGuid():N}.xml");
            await File.WriteAllTextAsync(arquivoXml, xml, Encoding.Unicode); // UTF-16 com BOM, como o schtasks espera
            try
            {
                var r = await ComandoRunner.ExecutarAsync("schtasks.exe", $"/Create /F /TN \"{NomeTarefa}\" /XML \"{arquivoXml}\"");
                if (!r.Sucesso) throw new InvalidOperationException(r.Tudo);
            }
            finally { File.Delete(arquivoXml); }
            Log.Info($"Monitor: iniciar com o Windows ligado ({alvo}).");
        }
        catch (Exception ex)
        {
            Log.Erro($"Monitor: não ligou o início com o Windows: {ex.Message}");
            Nativo.MessageBox(IntPtr.Zero, $"Não foi possível ligar o início com o Windows:\n\n{ex.Message}", "Power Tuning", 0x30 | 0x40000);
        }
    }

    public static async Task DesligarAsync()
    {
        await ComandoRunner.ExecutarAsync("schtasks.exe", $"/Delete /F /TN \"{NomeTarefa}\"");
        try
        {
            if (File.Exists(Copia) && !Copia.Equals(Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                File.Delete(Copia);
        }
        catch (Exception ex) { Log.Erro($"Monitor: não apagou a cópia {Copia}: {ex.Message}"); }
        Log.Info("Monitor: iniciar com o Windows desligado.");
    }

    /// <summary>
    /// Ao abrir uma versão nova do app (de outra pasta), atualiza a cópia que a tarefa usa,
    /// para o próximo logon já abrir a versão nova.
    /// </summary>
    public static void AtualizarCopia()
    {
        try
        {
            var atual = Environment.ProcessPath;
            if (!Ligado || !ArquivoUnico || atual == null || atual.Equals(Copia, StringComparison.OrdinalIgnoreCase) || !File.Exists(Copia)) return;
            var a = new FileInfo(atual);
            var c = new FileInfo(Copia);
            if (a.Length == c.Length && a.LastWriteTimeUtc == c.LastWriteTimeUtc) return;
            PrepararPasta();
            File.Copy(atual, Copia, overwrite: true);
            Log.Info("Monitor: cópia do início automático atualizada para esta versão.");
        }
        catch (Exception ex) { Log.Erro($"Monitor: não atualizou a cópia do início automático: {ex.Message}"); }
    }

    private static void PrepararPasta()
    {
        var info = Directory.CreateDirectory(PastaCopia);
        if (info.Attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidOperationException("a pasta do Power Tuning em Arquivos de Programas é um atalho (reparse point)");
    }
}
