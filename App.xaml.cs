using System.Windows;
using System.Windows.Threading;
using IgorTune.Core;

namespace IgorTune;

public partial class App : Application
{
    /// <summary>
    /// "Rede de segurança": qualquer erro não tratado na interface cai aqui,
    /// vai para o log e mostra uma mensagem, em vez de fechar o app sem explicação.
    /// </summary>
    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Erro($"Erro não tratado: {e.Exception}");
        MessageBox.Show(
            $"Ocorreu um erro inesperado:\n\n{e.Exception.Message}\n\nDetalhes em:\n{Log.Pasta}\\log.txt",
            "IgorTune", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
