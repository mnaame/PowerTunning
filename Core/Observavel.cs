using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PowerTunning.Core;

/// <summary>
/// Classe base que "avisa" a tela quando um valor muda.
/// Exemplo: quando Tamanho muda de "—" para "120 MB", a tela atualiza sozinha.
/// Esse padrão (INotifyPropertyChanged) é a base do MVVM, muito usado em WPF no mercado.
/// </summary>
public abstract class Observavel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Definir<T>(ref T campo, T valor, [CallerMemberName] string? nomePropriedade = null)
    {
        if (EqualityComparer<T>.Default.Equals(campo, valor)) return;
        campo = valor;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nomePropriedade));
    }
}
