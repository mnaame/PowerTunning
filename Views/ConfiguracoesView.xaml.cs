using System.Reflection;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using PowerTuning.Ajustes;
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

        TxtEmpresa.Text = Configuracoes.Obter(Relatorio.ChaveEmpresa) ?? "";
        TxtContato.Text = Configuracoes.Obter(Relatorio.ChaveContato) ?? "";
        TxtTecnico.Text = Configuracoes.Obter(Relatorio.ChaveTecnico) ?? "";
        TxtGarantia.Text = Configuracoes.Obter(Relatorio.ChaveGarantia) ?? "";
        MostrarLogo();
        Loaded += async (_, _) =>
        {
            AtualizarDesinstalacoes();   // a cada vez que a tela aparece (pode ter limpado sobras na tela Apps)
            await AtualizarAntigosAsync();
        };
    }

    private void AtualizarDesinstalacoes()
    {
        var lista = Desinstalacoes.Listar();
        GradeDesinstalacoes.ItemsSource = lista;
        var tem = lista.Count > 0;
        GradeDesinstalacoes.Visibility = tem ? Visibility.Visible : Visibility.Collapsed;
        AcoesDesinstalacoes.Visibility = tem ? Visibility.Visible : Visibility.Collapsed;
        TxtDesinstalacoes.Text = tem
            ? $"{lista.Count} limpeza(s) de sobras. Selecione uma para restaurar."
            : "Nenhuma limpeza de sobras feita neste PC.";
    }

    private async void RestaurarDesinstalacao_Click(object sender, RoutedEventArgs e)
    {
        if (GradeDesinstalacoes.SelectedItem is not Desinstalacao d)
        {
            TxtDesinstalacoes.Text = "Selecione uma limpeza na lista.";
            return;
        }
        if (d.Restaurado && MessageBox.Show("Esta limpeza já foi restaurada. Restaurar de novo?", "Desinstalações",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        if (!d.Restaurado && MessageBox.Show($"Devolver o registro, a inicialização e as tarefas apagadas de \"{d.Programa}\"?\n\n" +
                                             "Pastas e atalhos ficam na Lixeira: restaure por lá, se precisar.",
                "Desinstalações", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        BtnRestaurarDesinstalacao.IsEnabled = false;
        TxtDesinstalacoes.Text = "Restaurando...";
        try
        {
            var mensagem = await Desinstalacoes.RestaurarAsync(d);
            AtualizarDesinstalacoes();
            TxtDesinstalacoes.Text = mensagem;
        }
        catch (Exception ex)
        {
            TxtDesinstalacoes.Text = $"Erro: {ex.Message}";
            Log.Erro($"Restaurar desinstalação: {ex}");
        }
        finally
        {
            BtnRestaurarDesinstalacao.IsEnabled = true;
        }
    }

    private void AbrirLixeira_Click(object sender, RoutedEventArgs e) => Sistema.Abrir("shell:RecycleBinFolder");

    private void AbrirBackups_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(Desinstalacoes.PastaBase);
        Sistema.Abrir(Desinstalacoes.PastaBase);
    }

    private async Task AtualizarAntigosAsync()
    {
        var pendentes = await Task.Run(AjustesAntigos.Pendentes);
        TxtAntigos.Text = pendentes.Count == 0
            ? "Nada a desfazer neste PC."
            : $"{pendentes.Count} ajuste(s) antigo(s) aplicado(s) aqui: {string.Join(", ", pendentes)}.";
        BtnDesfazerAntigos.IsEnabled = pendentes.Count > 0;
    }

    private async void DesfazerAntigos_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Devolver os valores originais dos ajustes de versões antigas listados?\n\n" +
                            "Alguns só valem depois de reiniciar o PC.",
                "Ajustes de versões antigas", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        BtnDesfazerAntigos.IsEnabled = false;
        TxtAntigos.Text = "Desfazendo...";
        try
        {
            var avisos = await Task.Run(AjustesAntigos.DesfazerTudoAsync);
            await AtualizarAntigosAsync();
            if (avisos > 0) TxtAntigos.Text += $" ({avisos} aviso(s); detalhes no log.)";
        }
        catch (Exception ex)
        {
            TxtAntigos.Text = $"Erro: {ex.Message}";
            Log.Erro($"Ajustes antigos: {ex}");
        }
    }

    private void SalvarEmpresa_Click(object sender, RoutedEventArgs e)
    {
        Configuracoes.Definir(Relatorio.ChaveEmpresa, TxtEmpresa.Text.Trim());
        Configuracoes.Definir(Relatorio.ChaveContato, TxtContato.Text.Trim());
        Configuracoes.Definir(Relatorio.ChaveTecnico, TxtTecnico.Text.Trim());
        Configuracoes.Definir(Relatorio.ChaveGarantia, TxtGarantia.Text.Trim());
        TxtEmpresaSalva.Text = "Salvo. Vale para os próximos relatórios (e ao reabrir os antigos).";
    }

    // ---------- Logo do relatório ----------

    private void EscolherLogo_Click(object sender, RoutedEventArgs e)
    {
        // OpenFileDialog é a janela padrão do Windows de "Abrir arquivo"
        var janela = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Escolha a logo da empresa",
            Filter = "Imagens (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg",
        };
        if (janela.ShowDialog() != true) return;

        try
        {
            Relatorio.DefinirLogo(janela.FileName);
            MostrarLogo();
            TxtEmpresaSalva.Text = "Logo salva. Aparece nos próximos relatórios (e ao reabrir os antigos).";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Logo", MessageBoxButton.OK, MessageBoxImage.Warning);
            Log.Erro($"Logo: {ex.Message}");
        }
    }

    private void RemoverLogo_Click(object sender, RoutedEventArgs e)
    {
        Relatorio.RemoverLogo();
        MostrarLogo();
        TxtEmpresaSalva.Text = "Logo removida.";
    }

    private void MostrarLogo()
    {
        var caminho = Relatorio.CaminhoLogo();
        BtnRemoverLogo.IsEnabled = caminho != null;
        if (caminho == null)
        {
            ImgLogo.Source = null;
            return;
        }
        // OnLoad lê a imagem inteira para a memória e solta o arquivo: assim dá para trocar a logo depois
        var imagem = new System.Windows.Media.Imaging.BitmapImage();
        imagem.BeginInit();
        imagem.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
        imagem.CreateOptions = System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreImageCache;
        imagem.UriSource = new Uri(caminho);
        imagem.EndInit();
        ImgLogo.Source = imagem;
    }

    private void AbrirPasta_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(Log.Pasta);
        Sistema.Abrir(Log.Pasta);
    }
}
