using PowerTuning.Core;
using Microsoft.Win32;

namespace PowerTuning.Ajustes;

/// <summary>Os tipos de passo que um ajuste pode executar.</summary>
public enum TipoAcao
{
    DefinirValor, // grava um valor no registro (reg add ... /v)
    CriarChave,   // cria uma chave vazia (reg add chave)
    ApagarValor,  // apaga um valor (reg delete ... /v)
    ApagarChave,  // apaga uma chave inteira (reg delete chave)
    Servico,      // muda o tipo de inicialização de um serviço (sc config)
    Comando,      // roda um comando de prompt (schtasks, powercfg, bcdedit...)
    PowerShell,   // roda um script PowerShell
    Conferir,     // NÃO grava nada: só diz qual valor do registro indica que o ajuste está ligado
}

/// <summary>Quão arriscado é ligar o ajuste. Aparece como etiqueta colorida na tela.</summary>
public enum Risco
{
    Seguro,   // pode ligar sem medo
    Visual,   // só muda aparência / preferência pessoal
    Moderado, // tem efeito colateral em alguns cenários
    Cuidado,  // mexe em segurança, rede ou recursos que você pode precisar
}

/// <summary>
/// Um passo de um ajuste. É um "record": um objeto só de dados, imutável,
/// que o C# compara por conteúdo. Ótimo para representar configurações.
/// </summary>
public record Acao
{
    public TipoAcao Tipo { get; init; }
    public Raiz Raiz { get; init; }
    public string Caminho { get; init; } = "";
    public string Nome { get; init; } = "";             // nome do valor ("" = Padrão) ou nome do serviço
    public RegistryValueKind TipoValor { get; init; }
    public object? Valor { get; init; }                 // valor do registro ou modo do serviço (2/3/4)
    public string Texto { get; init; } = "";            // comando ou script

    /// <summary>Descrição curta em português, mostrada em "Ver o que este ajuste faz".</summary>
    public string Descrever() => Tipo switch
    {
        TipoAcao.DefinirValor => $"Registro  {Raiz}\\{Caminho}\n          {Registro.NomeLegivel(Nome)} = {Registro.Formatar(Valor)} ({TipoValor})",
        TipoAcao.CriarChave => $"Criar chave  {Raiz}\\{Caminho}",
        TipoAcao.ApagarValor => $"Apagar valor  {Raiz}\\{Caminho}\n          {Registro.NomeLegivel(Nome)}",
        TipoAcao.ApagarChave => $"Apagar chave  {Raiz}\\{Caminho}",
        TipoAcao.Servico => $"Serviço  {Nome} -> {Acoes.NomeInicio((int)(Valor ?? 3))}",
        TipoAcao.Comando => $"Comando  {Texto}",
        TipoAcao.PowerShell => $"PowerShell  {Texto.Trim()}",
        TipoAcao.Conferir => $"Conferir (só leitura)  {Raiz}\\{Caminho}\n          {Registro.NomeLegivel(Nome)} = {Registro.Formatar(Valor)}",
        _ => Tipo.ToString(),
    };
}
