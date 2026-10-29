using System.Windows;
using System.Windows.Controls;
using PowerTunning.Core;

namespace PowerTunning.Views;

public partial class SegurancaView : UserControl
{
    private bool _carregado;

    public SegurancaView()
    {
        InitializeComponent();
    }

    private async void Tela_Loaded(object sender, RoutedEventArgs e)
    {
        if (_carregado) return;
        _carregado = true;
        await VerificarAsync();
    }

    private async void Atualizar_Click(object sender, RoutedEventArgs e) => await VerificarAsync();

    private async Task VerificarAsync()
    {
        PainelAcoes.IsEnabled = false;
        Escrever("Verificando proteções do sistema...");
        try
        {
            var itens = await Seguranca.VerificarAsync();
            ListaItens.ItemsSource = itens;
            var atencao = itens.Count(i => !i.Ok);
            Escrever(atencao == 0 ? "Tudo certo." : $"{atencao} item(ns) merecem atenção.");
        }
        catch (Exception ex)
        {
            Escrever($"Erro na verificação: {ex.Message}");
            Log.Erro($"Segurança: {ex}");
        }
        finally
        {
            PainelAcoes.IsEnabled = true;
        }
    }

    private async void VerificacaoRapida_Click(object sender, RoutedEventArgs e) =>
        await RodarAsync("Verificação rápida do Defender (alguns minutos)...", "Start-MpScan -ScanType QuickScan; Write-Output 'Verificação concluída.'");

    private async void AtualizarDefinicoes_Click(object sender, RoutedEventArgs e) =>
        await RodarAsync("Atualizando definições de vírus...", "Update-MpSignature; Write-Output 'Definições atualizadas.'");

    private async Task RodarAsync(string mensagem, string script)
    {
        PainelAcoes.IsEnabled = false;
        Escrever(mensagem);
        try
        {
            var r = await Sistema.PowerShellAsync(script);
            Escrever(r.Tudo.Length > 0 ? r.Tudo : (r.Sucesso ? "Concluído." : $"Falhou (código {r.CodigoSaida})."));
        }
        finally
        {
            PainelAcoes.IsEnabled = true;
        }
        await VerificarAsync();
    }

    private void Abrir_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string alvo }) Sistema.Abrir(alvo);
    }

    private void Escrever(string texto)
    {
        TxtConsole.AppendText(texto + Environment.NewLine);
        TxtConsole.ScrollToEnd();
    }
}
