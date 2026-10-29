using Microsoft.Win32;

namespace PowerTunning.Core;

/// <summary>As "raízes" (hives) do registro.</summary>
public enum Raiz
{
    HKCU, // HKEY_CURRENT_USER: configurações do usuário logado
    HKLM, // HKEY_LOCAL_MACHINE: configurações do computador inteiro (exige admin)
    HKCR, // HKEY_CLASSES_ROOT: tipos de arquivo e menus de contexto
    HKU,  // HKEY_USERS: todos os perfis (ex.: .DEFAULT = tela de login)
}

/// <summary>
/// Leitura e escrita no registro usando a API do .NET (Microsoft.Win32.Registry).
/// Diferença para o RyTuneX: ele roda "reg add" via cmd.exe. Aqui falamos direto
/// com o Windows, o que é mais rápido, dá erros mais claros e permite LER o valor
/// atual (para saber se o ajuste já está ligado).
/// </summary>
public static class Registro
{
    private static RegistryKey AbrirRaiz(Raiz raiz) =>
        RegistryKey.OpenBaseKey(raiz switch
        {
            Raiz.HKLM => RegistryHive.LocalMachine,
            Raiz.HKCR => RegistryHive.ClassesRoot,
            Raiz.HKU => RegistryHive.Users,
            _ => RegistryHive.CurrentUser,
        }, RegistryView.Registry64); // garante a visão 64 bits do registro

    /// <summary>Lê um valor. Nome vazio ("") = o valor "(Padrão)" da chave.</summary>
    public static (bool Existe, object? Valor, RegistryValueKind Tipo) Ler(Raiz raiz, string caminho, string nome)
    {
        using var baseChave = AbrirRaiz(raiz);
        using var chave = baseChave.OpenSubKey(caminho);
        if (chave == null) return (false, null, RegistryValueKind.Unknown);

        var valor = chave.GetValue(nome, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (valor == null) return (false, null, RegistryValueKind.Unknown);

        return (true, valor, chave.GetValueKind(nome));
    }

    public static bool ChaveExiste(Raiz raiz, string caminho)
    {
        using var baseChave = AbrirRaiz(raiz);
        using var chave = baseChave.OpenSubKey(caminho);
        return chave != null;
    }

    public static void Escrever(Raiz raiz, string caminho, string nome, object valor, RegistryValueKind tipo)
    {
        using var baseChave = AbrirRaiz(raiz);
        // CreateSubKey abre a chave se existir ou cria se não existir (igual ao "reg add")
        using var chave = baseChave.CreateSubKey(caminho, writable: true);
        chave.SetValue(nome, valor, tipo);
        Log.Info($"Registro: {raiz}\\{caminho} -> {NomeLegivel(nome)} = {Formatar(valor)}");
    }

    public static void CriarChave(Raiz raiz, string caminho)
    {
        using var baseChave = AbrirRaiz(raiz);
        using var chave = baseChave.CreateSubKey(caminho, writable: true);
        Log.Info($"Registro: chave criada {raiz}\\{caminho}");
    }

    public static void Apagar(Raiz raiz, string caminho, string nome)
    {
        using var baseChave = AbrirRaiz(raiz);
        using var chave = baseChave.OpenSubKey(caminho, writable: true);
        chave?.DeleteValue(nome, throwOnMissingValue: false);
        Log.Info($"Registro: {raiz}\\{caminho} -> {NomeLegivel(nome)} apagado");
    }

    /// <summary>Apaga a chave inteira, com tudo que tem dentro (igual a "reg delete chave /f").</summary>
    public static void ApagarChave(Raiz raiz, string caminho)
    {
        using var baseChave = AbrirRaiz(raiz);
        baseChave.DeleteSubKeyTree(caminho, throwOnMissingSubKey: false);
        Log.Info($"Registro: chave apagada {raiz}\\{caminho}");
    }

    public static string NomeLegivel(string nome) => nome.Length == 0 ? "(Padrão)" : nome;

    /// <summary>Transforma qualquer valor do registro em texto (usado no backup e no log).</summary>
    public static string Formatar(object? valor) => valor switch
    {
        null => "",
        byte[] bytes => Convert.ToHexString(bytes),
        string[] linhas => string.Join("\n", linhas),
        IFormattable numero => numero.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => valor.ToString() ?? "",
    };

    /// <summary>O caminho inverso de Formatar: texto -> valor do tipo certo.</summary>
    public static object? Interpretar(string? texto, RegistryValueKind tipo)
    {
        if (texto == null) return null;
        var cultura = System.Globalization.CultureInfo.InvariantCulture;
        return tipo switch
        {
            RegistryValueKind.DWord => int.Parse(texto, cultura),
            RegistryValueKind.QWord => long.Parse(texto, cultura),
            RegistryValueKind.String or RegistryValueKind.ExpandString => texto,
            RegistryValueKind.Binary => Convert.FromHexString(texto),
            RegistryValueKind.MultiString => texto.Split('\n'),
            _ => null,
        };
    }
}
