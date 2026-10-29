using System.Diagnostics;
using Microsoft.Win32;

namespace PowerTuning.Core;

/// <summary>Um programa que abre junto com o Windows.</summary>
public class ItemInicializacao : Observavel
{
    public string Nome { get; init; } = "";
    public string Comando { get; init; } = "";     // o que é executado
    public string Local { get; init; } = "";       // onde está cadastrado (texto para a tela)
    public string Editor { get; init; } = "";      // empresa do .exe, se der para descobrir

    // Dados internos para ativar/desativar/remover
    public RegistryHive Hive { get; init; }
    public string ChaveRun { get; init; } = "";    // vazio = item da pasta Inicializar
    public string ArquivoAtalho { get; init; } = "";
    public string ChaveAprovacao { get; init; } = "";

    private bool _ativo;
    public bool Ativo { get => _ativo; set => Definir(ref _ativo, value); }
}

/// <summary>
/// Programas de inicialização. Ativar/desativar usa o MESMO mecanismo do Gerenciador de
/// Tarefas: a chave "StartupApproved", que guarda um valor binário por item.
/// Primeiro byte par (02) = ativado, ímpar (03) = desativado. Assim nada é apagado.
/// </summary>
public static class Inicializacao
{
    private const string Run = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string Run32 = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
    private const string Aprovado = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

    public static List<ItemInicializacao> Listar()
    {
        var lista = new List<ItemInicializacao>();

        LerRun(lista, RegistryHive.CurrentUser, Run, Aprovado + "Run", "Registro do usuário (HKCU\\Run)");
        LerRun(lista, RegistryHive.LocalMachine, Run, Aprovado + "Run", "Registro do computador (HKLM\\Run)");
        LerRun(lista, RegistryHive.LocalMachine, Run32, Aprovado + "Run32", "Registro 32 bits (WOW6432Node\\Run)");

        LerPasta(lista, Environment.GetFolderPath(Environment.SpecialFolder.Startup), RegistryHive.CurrentUser, "Pasta Inicializar do usuário");
        LerPasta(lista, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), RegistryHive.LocalMachine, "Pasta Inicializar de todos");

        return lista.OrderBy(i => i.Nome).ToList();
    }

    private static void LerRun(List<ItemInicializacao> lista, RegistryHive hive, string chaveRun, string chaveAprovacao, string local)
    {
        using var raiz = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        using var chave = raiz.OpenSubKey(chaveRun);
        if (chave == null) return;

        foreach (var nome in chave.GetValueNames().Where(n => n.Length > 0))
        {
            var comando = chave.GetValue(nome)?.ToString() ?? "";
            lista.Add(new ItemInicializacao
            {
                Nome = nome,
                Comando = comando,
                Local = local,
                Editor = EditorDoComando(comando),
                Hive = hive,
                ChaveRun = chaveRun,
                ChaveAprovacao = chaveAprovacao,
                Ativo = EstaAprovado(hive, chaveAprovacao, nome),
            });
        }
    }

    private static void LerPasta(List<ItemInicializacao> lista, string pasta, RegistryHive hive, string local)
    {
        if (!Directory.Exists(pasta)) return;
        foreach (var arquivo in Directory.EnumerateFiles(pasta).Where(a => !a.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)))
        {
            var nomeArquivo = Path.GetFileName(arquivo);
            lista.Add(new ItemInicializacao
            {
                Nome = Path.GetFileNameWithoutExtension(arquivo),
                Comando = arquivo,
                Local = local,
                Hive = hive,
                ArquivoAtalho = arquivo,
                ChaveAprovacao = Aprovado + "StartupFolder",
                Ativo = EstaAprovado(hive, Aprovado + "StartupFolder", nomeArquivo),
            });
        }
    }

    private static string NomeAprovacao(ItemInicializacao item) =>
        item.ArquivoAtalho.Length > 0 ? Path.GetFileName(item.ArquivoAtalho) : item.Nome;

    private static bool EstaAprovado(RegistryHive hive, string chaveAprovacao, string nome)
    {
        using var raiz = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        using var chave = raiz.OpenSubKey(chaveAprovacao);
        // Sem registro = nunca foi desativado = ativo
        return chave?.GetValue(nome) is not byte[] dados || dados.Length == 0 || dados[0] % 2 == 0;
    }

    public static void DefinirAtivo(ItemInicializacao item, bool ativo)
    {
        // 12 bytes: 4 de estado + 8 com a data em que foi desativado (formato FILETIME)
        var dados = new byte[12];
        dados[0] = (byte)(ativo ? 0x02 : 0x03);
        if (!ativo) BitConverter.GetBytes(DateTime.Now.ToFileTime()).CopyTo(dados, 4);

        using var raiz = RegistryKey.OpenBaseKey(item.Hive, RegistryView.Registry64);
        using var chave = raiz.CreateSubKey(item.ChaveAprovacao, writable: true);
        chave.SetValue(NomeAprovacao(item), dados, RegistryValueKind.Binary);
        Log.Info($"Inicialização: {item.Nome} {(ativo ? "ativado" : "desativado")}");
        Atendimento.Registrar($"Inicialização: {(ativo ? "reativou" : "desativou")} \"{item.Nome}\"");
    }

    /// <summary>Remove de vez o item (valor do Run ou o atalho da pasta). O comando vai para o log.</summary>
    public static void Remover(ItemInicializacao item)
    {
        Log.Info($"Inicialização REMOVIDA: {item.Nome} | {item.Local} | {item.Comando}");
        Atendimento.Registrar($"Inicialização: removeu \"{item.Nome}\"");
        if (item.ArquivoAtalho.Length > 0)
        {
            File.Delete(item.ArquivoAtalho);
            return;
        }

        using var raiz = RegistryKey.OpenBaseKey(item.Hive, RegistryView.Registry64);
        using var chave = raiz.OpenSubKey(item.ChaveRun, writable: true);
        chave?.DeleteValue(item.Nome, throwOnMissingValue: false);
    }

    /// <summary>Abre o Explorer com o arquivo do programa já selecionado.</summary>
    public static void AbrirLocal(ItemInicializacao item)
    {
        var caminho = item.ArquivoAtalho.Length > 0 ? item.ArquivoAtalho : ExtrairExecutavel(item.Comando);
        if (File.Exists(caminho)) Sistema.Abrir("explorer.exe", $"/select,\"{caminho}\"");
    }

    /// <summary>Tira o caminho do .exe de um comando como: "C:\Program Files\App\app.exe" --minimized</summary>
    public static string ExtrairExecutavel(string comando)
    {
        comando = Environment.ExpandEnvironmentVariables(comando.Trim());
        if (comando.StartsWith('"'))
        {
            var fim = comando.IndexOf('"', 1);
            return fim > 0 ? comando[1..fim] : comando.Trim('"');
        }
        var exe = comando.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        return exe > 0 ? comando[..(exe + 4)] : comando.Split(' ')[0];
    }

    private static string EditorDoComando(string comando)
    {
        try
        {
            var exe = ExtrairExecutavel(comando);
            return File.Exists(exe) ? FileVersionInfo.GetVersionInfo(exe).CompanyName ?? "" : "";
        }
        catch
        {
            return "";
        }
    }
}
