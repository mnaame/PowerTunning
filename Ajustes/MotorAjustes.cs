using System.Globalization;
using IgorTune.Core;
using Microsoft.Win32;

namespace IgorTune.Ajustes;

/// <summary>
/// Aplica, verifica e desfaz ajustes.
/// Fluxo ao LIGAR:    1) salva o valor original no backup  2) grava o novo valor
/// Fluxo ao DESLIGAR: 1) restaura o backup (se houver)      2) senão, volta ao padrão do Windows
/// </summary>
public static class MotorAjustes
{
    /// <summary>O ajuste está ligado se TODOS os seus valores estão iguais ao "aplicado".</summary>
    public static bool EstaAplicado(Ajuste ajuste) =>
        ajuste.Valores.All(v =>
        {
            var atual = Registro.Ler(v.Raiz, v.Caminho, v.Nome);
            return atual.Existe && Igual(atual.Valor, v.ValorAplicado);
        });

    public static void Aplicar(Ajuste ajuste)
    {
        // Só guarda o backup na PRIMEIRA vez, para preservar o estado realmente original
        if (!Backup.Existe(ajuste.Id))
        {
            var originais = ajuste.Valores.Select(v =>
            {
                var atual = Registro.Ler(v.Raiz, v.Caminho, v.Nome);
                return new ValorSalvo
                {
                    Raiz = v.Raiz,
                    Caminho = v.Caminho,
                    Nome = v.Nome,
                    Existia = atual.Existe,
                    Valor = atual.Existe ? Convert.ToString(atual.Valor, CultureInfo.InvariantCulture) : null,
                    Tipo = atual.Existe ? atual.Tipo : v.Tipo,
                };
            }).ToList();
            Backup.Guardar(ajuste.Id, originais);
        }

        foreach (var v in ajuste.Valores)
            Registro.Escrever(v.Raiz, v.Caminho, v.Nome, v.ValorAplicado, v.Tipo);

        Log.Info($"Ajuste LIGADO: {ajuste.Id}");
    }

    public static void Reverter(Ajuste ajuste)
    {
        var salvos = Backup.Obter(ajuste.Id);
        if (salvos != null)
        {
            foreach (var s in salvos)
            {
                if (!s.Existia)
                {
                    Registro.Apagar(s.Raiz, s.Caminho, s.Nome);
                    continue;
                }

                var valor = ConverterSalvo(s);
                if (valor != null) Registro.Escrever(s.Raiz, s.Caminho, s.Nome, valor, s.Tipo);
            }
            Backup.Remover(ajuste.Id);
        }

        // Se não havia backup, ou se o "original" já era igual ao ajuste,
        // voltamos para o padrão de fábrica do Windows.
        if (salvos == null || EstaAplicado(ajuste))
        {
            foreach (var v in ajuste.Valores)
            {
                if (v.ValorPadrao is null) Registro.Apagar(v.Raiz, v.Caminho, v.Nome);
                else Registro.Escrever(v.Raiz, v.Caminho, v.Nome, v.ValorPadrao, v.Tipo);
            }
        }

        Log.Info($"Ajuste DESLIGADO: {ajuste.Id}");
    }

    private static bool Igual(object? atual, object esperado) =>
        string.Equals(
            Convert.ToString(atual, CultureInfo.InvariantCulture),
            Convert.ToString(esperado, CultureInfo.InvariantCulture),
            StringComparison.OrdinalIgnoreCase);

    /// <summary>O backup guarda tudo como texto; aqui convertemos de volta para o tipo certo.</summary>
    private static object? ConverterSalvo(ValorSalvo s)
    {
        if (s.Valor == null) return null;
        return s.Tipo switch
        {
            RegistryValueKind.DWord => int.Parse(s.Valor, CultureInfo.InvariantCulture),
            RegistryValueKind.QWord => long.Parse(s.Valor, CultureInfo.InvariantCulture),
            RegistryValueKind.String or RegistryValueKind.ExpandString => s.Valor,
            _ => null, // tipos que este app não altera
        };
    }
}
