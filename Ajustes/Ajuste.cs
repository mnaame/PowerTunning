using IgorTune.Core;
using Microsoft.Win32;

namespace IgorTune.Ajustes;

/// <summary>
/// Um valor de registro que o ajuste altera.
/// ValorPadrao = como o Windows vem de fábrica. null = o valor não existe por padrão
/// (então "desfazer" significa apagar).
/// </summary>
public record ValorRegistro(
    Raiz Raiz,
    string Caminho,
    string Nome,
    RegistryValueKind Tipo,
    object ValorAplicado,
    object? ValorPadrao);

/// <summary>Uma otimização liga/desliga, formada por um ou mais valores de registro.</summary>
public class Ajuste
{
    public string Id { get; init; } = "";          // identificador único, sem espaços
    public string Nome { get; init; } = "";
    public string Descricao { get; init; } = "";
    public string Categoria { get; init; } = "";
    public string? Aviso { get; init; }             // ex.: "Requer reiniciar o Explorer"
    public List<ValorRegistro> Valores { get; init; } = [];

    public bool TemAviso => !string.IsNullOrWhiteSpace(Aviso);
}
