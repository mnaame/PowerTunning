using System.Reflection;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using PowerTuning.Core;

namespace PowerTuning.Views;

public partial class ConfiguracoesView : UserControl
{
    public ConfiguracoesView()
    {
        InitializeComponent();

        var versao = Assembly.GetExecutingAssembly().GetName().Version;
        TxtVersao.Text = $"Versão {versao?.ToString(3)}";

        var ehAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        TxtAdmin.Text = ehAdmin ? "Executando como administrador." : "ATENÇÃO: sem permissão de administrador.";

        TxtRenderizacao.Text = App.MaquinaVirtualDetectada is { } vm
            ? $"Máquina virtual detectada ({vm}): desenho pelo processador, sem aceleração de vídeo."
            : "PC físico: desenho com aceleração da placa de vídeo.";

        TxtPasta.Text = $"Dados e log: {Log.Pasta}";
    }

    private void AbrirPasta_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(Log.Pasta);
        Sistema.Abrir(Log.Pasta);
    }
}
