using System.Diagnostics;
using System.Security;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace PowerTuning.Core;

/// <summary>
/// Liga e desliga o monitor leve (PowerTuningMonitor.exe), o programa pequeno que desenha a barra.
/// Só o Power Tuning usa esta classe (o monitor leve não compila este arquivo).
///
/// Ligar a barra faz três coisas:
/// 1. tira o PowerTuningMonitor.exe de dentro do PowerTuning.exe (ele vai embutido, como recurso) e grava em
///    Arquivos de Programas\PowerTuning, junto com uma cópia do Power Tuning (para o "Abrir o Power Tuning" do menu);
/// 2. cria a tarefa agendada "PowerTuning-Monitor", que abre o monitor a cada logon, já como administrador;
/// 3. abre o monitor agora.
///
/// Por que tarefa e não a chave Run: o Windows ignora, sem avisar, programas que pedem administrador nas chaves
/// Run. Por que Arquivos de Programas: a tarefa roda como administrador; se apontasse para a Área de Trabalho,
/// qualquer programa do usuário poderia trocar o arquivo e ganhar administrador no próximo logon.
/// </summary>
public static class MonitorLeve
{
    /// <summary>Argumento da tarefa da v0.10/0.11, que abria o Power Tuning inteiro sem janela. Hoje só migra.</summary>
    public const string ArgumentoAntigo = "--segundo-plano";

    private const string NomeTarefa = "PowerTuning-Monitor";
    private const string Recurso = "PowerTuning.MonitorLeve.exe";

    private static string Pasta => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PowerTuning");
    private static string ExeMonitor => Path.Combine(Pasta, "PowerTuningMonitor.exe");
    private static string CopiaApp => Path.Combine(Pasta, "PowerTuning.exe");
    private static string ArquivoTarefa => Path.Combine(Environment.SystemDirectory, "Tasks", NomeTarefa);

    /// <summary>
    /// O .exe publicado é um arquivo só (single-file). Rodando pelo dotnet run, o app tem várias DLLs ao lado,
    /// e copiar só o .exe não funcionaria: aí não há cópia, e o "Abrir o Power Tuning" do menu pede o atalho.
    /// </summary>
    private static bool ArquivoUnico => !File.Exists(Path.Combine(AppContext.BaseDirectory, "PowerTuning.dll"));

    // Um ligar/desligar/conferir por vez (a tela e a abertura do app podem pedir juntos)
    private static readonly SemaphoreSlim Fila = new(1, 1);

    /// <summary>O monitor leve está aberto agora.</summary>
    public static bool Rodando => SinaisMonitor.Rodando;

    /// <summary>Avisa o monitor leve que o monitor.json mudou (ele relê na hora). Fechado = não faz nada.</summary>
    public static void AvisarMudanca() => SinaisMonitor.Tocar(SinaisMonitor.Recarregar);

    /// <summary>Liga: arquivos, tarefa do logon e o monitor aberto. Devolve null se deu certo, ou o erro.</summary>
    public static async Task<string?> LigarAsync()
    {
        await Fila.WaitAsync();
        try
        {
            await AtualizarArquivosAsync();
            await CriarTarefaAsync();
            await AbrirAsync();
            Log.Info($"Monitor leve: ligado ({ExeMonitor}, abre a cada logon).");
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Log.Erro($"Monitor leve: não ligou: {ex.Message}");
            return ex.Message;
        }
        finally { Fila.Release(); }
    }

    /// <summary>Desliga: fecha o monitor e apaga a tarefa e os arquivos de Arquivos de Programas.</summary>
    public static async Task DesligarAsync()
    {
        await Fila.WaitAsync();
        try
        {
            await FecharAsync();
            await ApagarTarefaEArquivosAsync();
            Log.Info("Monitor leve: desligado (tarefa e arquivos apagados).");
        }
        finally { Fila.Release(); }
    }

    /// <summary>
    /// Chamado quando o Power Tuning abre: deixa tudo de acordo com a opção "Ligado" do monitor.json.
    /// - Ligado: atualiza o monitor para a versão deste Power Tuning e, se a tarefa não existe ou é a antiga
    ///   (v0.10/0.11, que abria o Power Tuning inteiro), cria a nova. Se trocou algo, abre o monitor.
    ///   Se o usuário só fechou o monitor pelo menu ("até o próximo logon"), não abre de novo.
    /// - Desligado: tira a tarefa e os arquivos (sobram quando se desliga pelo menu da barra).
    /// </summary>
    public static async Task ConferirAsync()
    {
        await Fila.WaitAsync();
        try
        {
            if (ConfigMonitor.Carregar().Ligado)
            {
                var mudou = await AtualizarArquivosAsync();
                if (!TarefaCerta())
                {
                    await CriarTarefaAsync();
                    mudou = true;
                    Log.Info("Monitor leve: tarefa do logon criada ou trocada pela do monitor leve.");
                }
                if (mudou) await AbrirAsync();
            }
            else if (File.Exists(ArquivoTarefa) || File.Exists(ExeMonitor))
            {
                await FecharAsync();
                await ApagarTarefaEArquivosAsync();
                Log.Info("Monitor leve: estava desligado; tarefa e arquivos que sobraram foram apagados.");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Log.Erro($"Monitor leve: conferência na abertura: {ex.Message}");
        }
        finally { Fila.Release(); }
    }

    // ---------- arquivos ----------

    /// <summary>
    /// Grava o monitor leve (se o de lá for de outra versão) e a cópia do Power Tuning. True = trocou o monitor.
    /// Se o monitor antigo estiver aberto, ele é fechado antes (o Windows não deixa trocar um .exe em uso).
    /// </summary>
    private static async Task<bool> AtualizarArquivosAsync()
    {
        PrepararPasta();
        var trocou = false;
        if (!await Task.Run(MonitorIgualAoEmbutido))
        {
            await FecharAsync();
            await Task.Run(GravarMonitor);
            trocou = true;
            Log.Info($"Monitor leve: {ExeMonitor} gravado (versão deste Power Tuning).");
        }
        await Task.Run(AtualizarCopiaApp);
        return trocou;
    }

    private static Stream AbrirEmbutido() =>
        typeof(MonitorLeve).Assembly.GetManifestResourceStream(Recurso)
        ?? throw new InvalidOperationException("o monitor leve não está dentro deste PowerTuning.exe (compile de novo).");

    /// <summary>Compara pelo tamanho e, se for igual, pelo SHA-256 (uns 12 MB: alguns milissegundos).</summary>
    private static bool MonitorIgualAoEmbutido()
    {
        if (!File.Exists(ExeMonitor)) return false;
        using var embutido = AbrirEmbutido();
        if (new FileInfo(ExeMonitor).Length != embutido.Length) return false;
        using var arquivo = File.OpenRead(ExeMonitor);
        return SHA256.HashData(arquivo).AsSpan().SequenceEqual(SHA256.HashData(embutido));
    }

    /// <summary>Grava num temporário e troca de uma vez (um .exe pela metade nunca fica no lugar).</summary>
    private static void GravarMonitor()
    {
        var temporario = ExeMonitor + ".novo";
        using (var embutido = AbrirEmbutido())
        using (var destino = File.Create(temporario))
            embutido.CopyTo(destino);
        File.Move(temporario, ExeMonitor, overwrite: true);
    }

    /// <summary>
    /// A cópia do Power Tuning que o menu da barra abre. Atualizada quando esta versão é outra (tamanho ou data).
    /// Se a cópia estiver aberta (o usuário abriu pelo menu), fica para a próxima vez.
    /// </summary>
    private static void AtualizarCopiaApp()
    {
        var atual = Environment.ProcessPath;
        if (!ArquivoUnico || atual == null || atual.Equals(CopiaApp, StringComparison.OrdinalIgnoreCase)) return;
        try
        {
            if (File.Exists(CopiaApp))
            {
                FileInfo a = new(atual), c = new(CopiaApp);
                if (a.Length == c.Length && a.LastWriteTimeUtc == c.LastWriteTimeUtc) return;
            }
            File.Copy(atual, CopiaApp, overwrite: true);
            Log.Info("Monitor leve: cópia do Power Tuning em Arquivos de Programas atualizada.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Erro($"Monitor leve: não atualizou a cópia do Power Tuning: {ex.Message}");
        }
    }

    private static void PrepararPasta()
    {
        var info = Directory.CreateDirectory(Pasta);
        if (info.Attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidOperationException("a pasta do Power Tuning em Arquivos de Programas é um atalho (reparse point)");
    }

    private static async Task ApagarTarefaEArquivosAsync()
    {
        await ComandoRunner.ExecutarAsync("schtasks.exe", $"/Delete /F /TN \"{NomeTarefa}\"");
        foreach (var arquivo in new[] { ExeMonitor, CopiaApp })
        {
            // A cópia do Power Tuning pode ser este próprio processo (aberto pelo menu): aí fica
            if (!File.Exists(arquivo) || arquivo.Equals(Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) continue;
            // O monitor acabou de fechar: o Windows pode levar um instante para soltar o .exe
            for (var tentativa = 1; ; tentativa++)
            {
                try { File.Delete(arquivo); break; }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    if (tentativa == 10) { Log.Erro($"Monitor leve: não apagou {arquivo}: {ex.Message}"); break; }
                    await Task.Delay(200);
                }
            }
        }
    }

    /// <summary>Texto para a tela Monitor: se o monitor leve está aberto e quanta memória ele usa.</summary>
    public static string Situacao()
    {
        var processos = Process.GetProcessesByName("PowerTuningMonitor");
        try
        {
            if (processos.Length == 0)
                return File.Exists(ArquivoTarefa) ? "Monitor leve fechado agora: abre de novo no próximo logon." : "Monitor leve desligado.";
            var mb = processos.Sum(p => p.PrivateMemorySize64) / 1048576.0;
            return $"Monitor leve aberto, usando {mb:F0} MB de memória. Abre sozinho ao entrar no Windows.";
        }
        finally { foreach (var p in processos) p.Dispose(); }
    }

    // ---------- tarefa do logon ----------

    /// <summary>A tarefa existe e abre o monitor leve (a da v0.11 abria o PowerTuning.exe --segundo-plano).</summary>
    private static bool TarefaCerta()
    {
        try
        {
            return File.Exists(ArquivoTarefa) &&
                   File.ReadAllText(ArquivoTarefa).Contains(ExeMonitor, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static async Task CriarTarefaAsync()
    {
        var sid = WindowsIdentity.GetCurrent().User?.Value ?? throw new InvalidOperationException("usuário sem SID");
        var xml =
            "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
            "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
            "<RegistrationInfo><Description>Power Tuning: monitor da barra de tarefas (CPU, RAM, GPU, temperaturas).</Description></RegistrationInfo>" +
            $"<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>{sid}</UserId></LogonTrigger></Triggers>" +
            $"<Principals><Principal id=\"Author\"><UserId>{sid}</UserId><LogonType>InteractiveToken</LogonType>" +
            "<RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
            "<Settings><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
            "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit>" +
            "<MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><Priority>5</Priority></Settings>" +
            $"<Actions Context=\"Author\"><Exec><Command>{SecurityElement.Escape(ExeMonitor)}</Command></Exec></Actions></Task>";
        var arquivoXml = Path.Combine(Path.GetTempPath(), $"powertuning-tarefa-{Guid.NewGuid():N}.xml");
        await File.WriteAllTextAsync(arquivoXml, xml, Encoding.Unicode); // UTF-16 com BOM, como o schtasks espera
        try
        {
            var r = await ComandoRunner.ExecutarAsync("schtasks.exe", $"/Create /F /TN \"{NomeTarefa}\" /XML \"{arquivoXml}\"");
            if (!r.Sucesso) throw new InvalidOperationException(r.Tudo);
        }
        finally { File.Delete(arquivoXml); }
    }

    // ---------- abrir e fechar o monitor ----------

    /// <summary>
    /// Abre pela própria tarefa (do mesmo jeito que no logon). Se já estiver aberto, só pede para reler as opções.
    /// </summary>
    private static async Task AbrirAsync()
    {
        if (Rodando) { AvisarMudanca(); return; }
        await ComandoRunner.ExecutarAsync("schtasks.exe", $"/Run /TN \"{NomeTarefa}\"");
        if (await EsperarAsync(rodando: true)) return;

        // A tarefa não abriu (Agendador desligado?): abre direto. Como o Power Tuning é administrador, o monitor também é.
        Log.Erro("Monitor leve: a tarefa não abriu o monitor; abrindo direto.");
        Process.Start(new ProcessStartInfo(ExeMonitor) { UseShellExecute = true, WorkingDirectory = Pasta })?.Dispose();
        await EsperarAsync(rodando: true);
    }

    /// <summary>Pede para o monitor fechar e espera. Se em 5 s ele não fechar, encerra o processo.</summary>
    private static async Task FecharAsync()
    {
        if (!Rodando) return;
        SinaisMonitor.Tocar(SinaisMonitor.Sair);
        if (await EsperarAsync(rodando: false)) return;
        foreach (var p in Process.GetProcessesByName("PowerTuningMonitor"))
        {
            using (p)
            {
                try { p.Kill(); p.WaitForExit(3000); Log.Erro($"Monitor leve: não fechou sozinho; processo {p.Id} encerrado."); }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            }
        }
    }

    private static async Task<bool> EsperarAsync(bool rodando)
    {
        for (var i = 0; i < 50; i++)
        {
            if (Rodando == rodando) return true;
            await Task.Delay(100);
        }
        return Rodando == rodando;
    }
}
