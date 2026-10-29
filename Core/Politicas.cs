using Microsoft.Win32;

namespace PowerTuning.Core;

/// <summary>Um valor de política encontrado no registro.</summary>
public class PoliticaRegistro
{
    public Raiz Raiz { get; init; }
    public string Caminho { get; init; } = "";
    public string Nome { get; init; } = "";
    public string Valor { get; init; } = "";
    public string Area { get; init; } = "";      // ex.: Microsoft\Windows\WindowsUpdate

    public string Local => $"{Raiz}\\{Caminho}";
}

/// <summary>
/// Políticas são configurações gravadas em pastas especiais do registro (…\Policies).
/// São elas que fazem aparecer "Algumas configurações são gerenciadas pela sua organização".
/// Esta classe lista e remove essas políticas, sempre exportando um backup .reg antes.
/// </summary>
public static class Politicas
{
    private static readonly (Raiz Raiz, string Caminho)[] Locais =
    [
        (Raiz.HKLM, @"SOFTWARE\Policies"),
        (Raiz.HKCU, @"SOFTWARE\Policies"),
        (Raiz.HKLM, @"SOFTWARE\WOW6432Node\Policies"),
        (Raiz.HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies"),
        (Raiz.HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies"),
    ];

    public static List<PoliticaRegistro> Listar()
    {
        var lista = new List<PoliticaRegistro>();
        foreach (var (raiz, caminho) in Locais)
        {
            using var baseChave = RegistryKey.OpenBaseKey(raiz == Raiz.HKLM ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, RegistryView.Registry64);
            using var chave = baseChave.OpenSubKey(caminho);
            if (chave != null) Percorrer(chave, raiz, caminho, caminho, lista);
        }
        return lista;
    }

    /// <summary>Recursão: visita a chave, depois cada subchave, e assim por diante.</summary>
    private static void Percorrer(RegistryKey chave, Raiz raiz, string caminho, string inicio, List<PoliticaRegistro> lista)
    {
        foreach (var nome in chave.GetValueNames())
        {
            lista.Add(new PoliticaRegistro
            {
                Raiz = raiz,
                Caminho = caminho,
                Nome = nome,
                Valor = Registro.Formatar(chave.GetValue(nome, null, RegistryValueOptions.DoNotExpandEnvironmentNames)),
                Area = caminho.Length > inicio.Length ? caminho[(inicio.Length + 1)..] : "(raiz)",
            });
        }

        foreach (var sub in chave.GetSubKeyNames())
        {
            try
            {
                using var filha = chave.OpenSubKey(sub);
                if (filha != null) Percorrer(filha, raiz, $@"{caminho}\{sub}", inicio, lista);
            }
            catch (System.Security.SecurityException)
            {
                // algumas chaves só o sistema pode ler: pula
            }
        }
    }

    /// <summary>Exporta todos os locais de política para arquivos .reg (dá para restaurar com duplo clique).</summary>
    public static async Task<string> ExportarBackupAsync()
    {
        var pasta = Path.Combine(Log.Pasta, "backups-politicas", DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
        Directory.CreateDirectory(pasta);
        var i = 0;
        foreach (var (raiz, caminho) in Locais)
        {
            if (!Registro.ChaveExiste(raiz, caminho)) continue;
            var arquivo = Path.Combine(pasta, $"{++i}-{raiz}-{caminho.Replace('\\', '_')}.reg");
            await ComandoRunner.ExecutarAsync("reg.exe", $"export \"{raiz}\\{caminho}\" \"{arquivo}\" /y");
        }
        Log.Info($"Backup de políticas em {pasta}");
        return pasta;
    }

    public static void Remover(PoliticaRegistro politica)
    {
        Log.Info($"Política removida: {politica.Local} -> {politica.Nome} = {politica.Valor}");
        Registro.Apagar(politica.Raiz, politica.Caminho, politica.Nome);
        Atendimento.Registrar($"Removeu a política {politica.Area} > {politica.Nome}");
    }
}
