using PowerTuning.Core;
using Microsoft.Win32;

namespace PowerTuning.Ajustes;

/// <summary>
/// "Fábrica" de ações: atalhos que deixam o catálogo curto e fácil de ler.
/// Com "using static PowerTuning.Ajustes.Acoes;" no topo do arquivo, você escreve
/// Dword(HKLM, @"caminho", "Nome", 1) em vez de new Acao { ... } inteiro.
/// </summary>
public static class Acoes
{
    // Modos de inicialização de serviço (os mesmos números do registro)
    public const int Automatico = 2, Manual = 3, Desativado = 4;

    public static string NomeInicio(int modo) => modo switch
    {
        Automatico => "Automático",
        Manual => "Manual",
        Desativado => "Desativado",
        _ => modo.ToString(),
    };

    // ---------- Registro: gravar valores ----------

    /// <summary>REG_DWORD (número de 32 bits). Aceita hexadecimal: Dword(..., 0xFFFFFFFF).</summary>
    public static Acao Dword(Raiz raiz, string caminho, string nome, uint valor) =>
        Valor(raiz, caminho, nome, RegistryValueKind.DWord, unchecked((int)valor));

    /// <summary>REG_QWORD (número de 64 bits).</summary>
    public static Acao Qword(Raiz raiz, string caminho, string nome, ulong valor) =>
        Valor(raiz, caminho, nome, RegistryValueKind.QWord, unchecked((long)valor));

    /// <summary>REG_SZ (texto).</summary>
    public static Acao Texto(Raiz raiz, string caminho, string nome, string valor) =>
        Valor(raiz, caminho, nome, RegistryValueKind.String, valor);

    /// <summary>REG_EXPAND_SZ (texto com variáveis como %SystemRoot%).</summary>
    public static Acao Expansivel(Raiz raiz, string caminho, string nome, string valor) =>
        Valor(raiz, caminho, nome, RegistryValueKind.ExpandString, valor);

    /// <summary>REG_BINARY, escrito em hexadecimal: "0100FF".</summary>
    public static Acao Binario(Raiz raiz, string caminho, string nome, string hex) =>
        Valor(raiz, caminho, nome, RegistryValueKind.Binary, Convert.FromHexString(hex));

    /// <summary>REG_MULTI_SZ (lista de textos).</summary>
    public static Acao Multi(Raiz raiz, string caminho, string nome, params string[] linhas) =>
        Valor(raiz, caminho, nome, RegistryValueKind.MultiString, linhas);

    private static Acao Valor(Raiz raiz, string caminho, string nome, RegistryValueKind tipo, object valor) => new()
    {
        Tipo = TipoAcao.DefinirValor, Raiz = raiz, Caminho = caminho, Nome = nome, TipoValor = tipo, Valor = valor,
    };

    // ---------- Registro: criar e apagar ----------

    public static Acao CriarChave(Raiz raiz, string caminho) =>
        new() { Tipo = TipoAcao.CriarChave, Raiz = raiz, Caminho = caminho };

    public static Acao ApagarValor(Raiz raiz, string caminho, string nome) =>
        new() { Tipo = TipoAcao.ApagarValor, Raiz = raiz, Caminho = caminho, Nome = nome };

    public static Acao ApagarChave(Raiz raiz, string caminho) =>
        new() { Tipo = TipoAcao.ApagarChave, Raiz = raiz, Caminho = caminho };

    // ---------- Serviços, comandos e scripts ----------

    /// <summary>Muda a inicialização de um serviço: Automatico, Manual ou Desativado.</summary>
    public static Acao Servico(string nome, int modo) =>
        new() { Tipo = TipoAcao.Servico, Nome = nome, Valor = modo };

    /// <summary>Comando de prompt (roda com cmd.exe /c, então %VARIAVEIS% funcionam).</summary>
    public static Acao Cmd(string comando) =>
        new() { Tipo = TipoAcao.Comando, Texto = comando };

    /// <summary>
    /// Só para saber se o ajuste está ligado: o app lê este valor, mas nunca grava nem faz backup dele.
    /// Serve quando quem grava é um comando (ex.: o powercfg) e a chave é protegida pelo Windows.
    /// </summary>
    public static Acao Conferir(Raiz raiz, string caminho, string nome, string valor) =>
        new() { Tipo = TipoAcao.Conferir, Raiz = raiz, Caminho = caminho, Nome = nome, Valor = valor, TipoValor = RegistryValueKind.String };

    /// <summary>Script PowerShell (pode ter várias linhas e aspas à vontade).</summary>
    public static Acao PS(string script) =>
        new() { Tipo = TipoAcao.PowerShell, Texto = script };
}
