using Microsoft.Win32;

namespace IgorTune.Core;

/// <summary>As duas "raízes" do registro que usamos.</summary>
public enum Raiz
{
    HKCU, // HKEY_CURRENT_USER: configurações do usuário logado
    HKLM, // HKEY_LOCAL_MACHINE: configurações do computador inteiro (exige admin)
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
        RegistryKey.OpenBaseKey(
            raiz == Raiz.HKLM ? RegistryHive.LocalMachine : RegistryHive.CurrentUser,
            RegistryView.Registry64); // garante a visão 64 bits do registro

    public static (bool Existe, object? Valor, RegistryValueKind Tipo) Ler(Raiz raiz, string caminho, string nome)
    {
        using var baseChave = AbrirRaiz(raiz);
        using var chave = baseChave.OpenSubKey(caminho);
        if (chave == null) return (false, null, RegistryValueKind.Unknown);

        var valor = chave.GetValue(nome, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (valor == null) return (false, null, RegistryValueKind.Unknown);

        return (true, valor, chave.GetValueKind(nome));
    }

    public static void Escrever(Raiz raiz, string caminho, string nome, object valor, RegistryValueKind tipo)
    {
        using var baseChave = AbrirRaiz(raiz);
        // CreateSubKey abre a chave se existir ou cria se não existir (igual ao "reg add")
        using var chave = baseChave.CreateSubKey(caminho, writable: true);
        chave.SetValue(nome, valor, tipo);
        Log.Info($"Registro: {raiz}\\{caminho} -> {nome} = {valor}");
    }

    public static void Apagar(Raiz raiz, string caminho, string nome)
    {
        using var baseChave = AbrirRaiz(raiz);
        using var chave = baseChave.OpenSubKey(caminho, writable: true);
        chave?.DeleteValue(nome, throwOnMissingValue: false);
        Log.Info($"Registro: {raiz}\\{caminho} -> {nome} apagado");
    }
}
