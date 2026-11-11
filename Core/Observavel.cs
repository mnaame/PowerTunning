using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PowerTuning.Core;

/// <summary>
/// Classe base que "avisa" a tela quando um valor muda.
/// Exemplo: quando Tamanho muda de "—" para "120 MB", a tela atualiza sozinha.
/// Esse padrão (INotifyPropertyChanged) é a base do MVVM, muito usado em WPF no mercado.
/// </summary>
public abstract class Observavel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Grava o valor e avisa a tela. Devolve true quando o valor mudou de fato.</summary>
    protected bool Definir<T>(ref T campo, T valor, [CallerMemberName] string? nomePropriedade = null)
    {
        if (EqualityComparer<T>.Default.Equals(campo, valor)) return false;
        campo = valor;
        Avisar(nomePropriedade);
        return true;
    }

    /// <summary>Avisa a tela que uma propriedade "calculada" (que depende de outra) mudou.</summary>
    protected void Avisar(string? nomePropriedade) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nomePropriedade));
}
