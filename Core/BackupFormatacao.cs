using System.Text;

namespace PowerTuning.Core;

/// <summary>O que entra no backup antes de formatar.</summary>
public record OpcoesBackup(bool Drivers, bool Wifi, bool Programas, bool Chave);

public record ResultadoBackup(string Pasta, List<string> Feitos, List<string> Falhas);

/// <summary>
/// Backup antes de formatar, numa pasta escolhida pelo técnico (de preferência no pendrive):
/// drivers instalados (pnputil), redes Wi-Fi com senha (netsh), lista de programas e a chave
/// do Windows gravada na BIOS. Cria também um LEIA-ME com o passo a passo para restaurar.
/// Senhas e chave vão SÓ para essa pasta: nada disso é escrito no log nem no atendimento.
/// </summary>
public static class BackupFormatacao
{
    public static async Task<ResultadoBackup> FazerAsync(string destino, OpcoesBackup opcoes, Action<string> linha, CancellationToken cancelamento)
    {
        var pasta = Path.Combine(destino, $"PowerTuning-Backup_{Environment.MachineName}_{DateTime.Now:yyyy-MM-dd_HHmm}");
        Directory.CreateDirectory(pasta);
        Log.Info($"Backup antes de formatar em {pasta}");
        var feitos = new List<string>();
        var falhas = new List<string>();

        if (opcoes.Drivers && !cancelamento.IsCancellationRequested)
        {
            // Exporta os drivers instalados por fabricantes (os oemNN.inf). Os que vêm com o Windows ele reinstala sozinho.
            linha("> pnputil /export-driver * (copiando os drivers; pode levar alguns minutos)");
            var destinoDrivers = Path.Combine(pasta, "drivers");
            Directory.CreateDirectory(destinoDrivers);
            var codigo = await ComandoRunner.ExecutarAoVivoAsync("pnputil.exe", $"/export-driver * \"{destinoDrivers}\"", linha, null, cancelamento);
            var quantos = Directory.Exists(destinoDrivers) ? Directory.GetFiles(destinoDrivers, "*.inf", SearchOption.AllDirectories).Length : 0;
            if (codigo == 0 || quantos > 0) feitos.Add($"drivers ({quantos} pacote(s), {Formato.Bytes(TamanhoPasta(destinoDrivers))})");
            else falhas.Add($"drivers (código {codigo})");
        }

        if (opcoes.Wifi && !cancelamento.IsCancellationRequested)
        {
            linha("> netsh wlan export profile key=clear (redes Wi-Fi salvas)");
            var destinoWifi = Path.Combine(pasta, "wifi");
            Directory.CreateDirectory(destinoWifi);
            var r = await ComandoRunner.ExecutarAsync("netsh.exe", $"wlan export profile key=clear folder=\"{destinoWifi}\"");
            var redes = Directory.GetFiles(destinoWifi, "*.xml").Length;
            if (redes > 0) feitos.Add($"{redes} rede(s) Wi-Fi com senha");
            else
            {
                // PC só com cabo (sem o serviço de Wi-Fi) ou sem redes salvas: não é erro
                linha(r.Sucesso ? "Nenhuma rede Wi-Fi salva neste PC." : "Este PC não tem Wi-Fi ativo (serviço WLAN desligado ou sem placa).");
                Directory.Delete(destinoWifi);
            }
        }

        if (opcoes.Programas && !cancelamento.IsCancellationRequested)
        {
            linha("> lista de programas instalados");
            var programas = Apps.ListarProgramas();
            var texto = new StringBuilder($"Programas instalados em {Environment.MachineName} ({DateTime.Now:dd/MM/yyyy HH:mm}) - {programas.Count} itens{Environment.NewLine}{Environment.NewLine}");
            foreach (var p in programas)
                texto.AppendLine($"{p.Nome}{(p.Versao.Length > 0 ? $"  [{p.Versao}]" : "")}{(p.Editor.Length > 0 ? $"  - {p.Editor}" : "")}");
            await File.WriteAllTextAsync(Path.Combine(pasta, "programas.txt"), texto.ToString(), Encoding.UTF8, CancellationToken.None);
            feitos.Add($"lista de {programas.Count} programas");

            // A lista do winget: no Windows novo, "winget import" reinstala de uma vez os que existem no catálogo
            linha("> winget export (lista para reinstalar com winget import)");
            var arquivoWinget = Path.Combine(pasta, "programas-winget.json");
            try
            {
                await ComandoRunner.ExecutarAsync("winget.exe",
                    $"export -o \"{arquivoWinget}\" --accept-source-agreements --disable-interactivity", Encoding.UTF8);
                var quantos = PacotesNoExport(arquivoWinget);
                if (quantos > 0) feitos.Add($"lista do winget ({quantos} programas reinstaláveis)");
                else linha("O winget não exportou nenhum programa (nenhum dos instalados está no catálogo dele).");
            }
            catch (Exception ex)
            {
                // PC sem o winget (Windows 10 antigo, sem o Instalador de Aplicativo): fica só o programas.txt
                linha("Winget indisponível neste PC: ficou só a lista em texto.");
                Log.Erro($"winget export: {ex.Message}");
            }
        }

        if (opcoes.Chave && !cancelamento.IsCancellationRequested)
        {
            linha("> chave do Windows gravada na BIOS");
            var r = await Sistema.PowerShellAsync("(Get-CimInstance SoftwareLicensingService).OA3xOriginalProductKey");
            var chave = r.Saida.Trim();
            var texto = chave.Length > 0
                ? $"Chave do Windows gravada na BIOS/UEFI deste PC (licença OEM):{Environment.NewLine}{chave}{Environment.NewLine}{Environment.NewLine}" +
                  "Normalmente o Windows reconhece sozinho ao reinstalar a mesma edição. Se pedir, digite esta chave."
                : "Este PC não tem chave do Windows gravada na BIOS." + Environment.NewLine + Environment.NewLine +
                  "A licença provavelmente é digital (vinculada ao hardware ou à conta Microsoft) ou de varejo (chave na caixa/e-mail). " +
                  "Reinstalando a mesma edição e conectando à internet, a ativação costuma voltar sozinha.";
            await File.WriteAllTextAsync(Path.Combine(pasta, "chave-windows.txt"), texto, Encoding.UTF8, CancellationToken.None);
            feitos.Add(chave.Length > 0 ? "chave do Windows (BIOS)" : "informação de licença (sem chave na BIOS)");
        }

        await File.WriteAllTextAsync(Path.Combine(pasta, "LEIA-ME.txt"), LeiaMe(opcoes), Encoding.UTF8, CancellationToken.None);

        if (cancelamento.IsCancellationRequested) falhas.Add("cancelado pelo técnico");
        Log.Info($"Backup antes de formatar: {string.Join(", ", feitos)}{(falhas.Count > 0 ? " | falhas: " + string.Join(", ", falhas) : "")}");
        if (feitos.Count > 0)
            Atendimento.Registrar($"Backup antes de formatar: {string.Join(", ", feitos)}");
        return new ResultadoBackup(pasta, feitos, falhas);
    }

    /// <summary>Quantos programas o "winget export" gravou (o arquivo tem Sources[].Packages[]). 0 se não existir ou estiver vazio.</summary>
    public static int PacotesNoExport(string arquivo)
    {
        if (!File.Exists(arquivo)) return 0;
        try
        {
            using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(arquivo));
            return json.RootElement.GetProperty("Sources").EnumerateArray()
                .Sum(s => s.TryGetProperty("Packages", out var p) ? p.GetArrayLength() : 0);
        }
        catch (Exception ex)
        {
            Log.Erro($"Ler {arquivo}: {ex.Message}");
            return 0;
        }
    }

    private static long TamanhoPasta(string pasta)
    {
        try { return Directory.EnumerateFiles(pasta, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length); }
        catch { return 0; }
    }

    private static string LeiaMe(OpcoesBackup o)
    {
        var t = new StringBuilder();
        t.AppendLine("BACKUP ANTES DE FORMATAR - feito pelo Power Tuning");
        t.AppendLine($"PC: {Environment.MachineName}    Data: {DateTime.Now:dd/MM/yyyy HH:mm}");
        t.AppendLine();
        t.AppendLine("ATENÇÃO: os arquivos da pasta \"wifi\" e o \"chave-windows.txt\" têm senhas e chave em texto legível.");
        t.AppendLine("Guarde este pendrive com cuidado e apague esta pasta depois de restaurar.");
        t.AppendLine();
        t.AppendLine("COMO RESTAURAR (no Windows novo, em um Prompt de Comando como administrador):");
        t.AppendLine();
        if (o.Drivers)
        {
            t.AppendLine("1) Drivers:");
            t.AppendLine("   pnputil /add-driver \"<letra do pendrive>:\\<esta pasta>\\drivers\\*.inf\" /subdirs /install");
            t.AppendLine("   (Depois confira o Gerenciador de Dispositivos. Drivers de vídeo: prefira baixar o mais novo no site do fabricante.)");
            t.AppendLine();
        }
        if (o.Wifi)
        {
            t.AppendLine("2) Redes Wi-Fi (um comando por arquivo .xml da pasta wifi):");
            t.AppendLine("   netsh wlan add profile filename=\"<letra do pendrive>:\\<esta pasta>\\wifi\\<arquivo>.xml\"");
            t.AppendLine();
        }
        if (o.Programas)
        {
            t.AppendLine("3) Programas: veja o programas.txt. Se existir o programas-winget.json, reinstale de uma vez os que estão no catálogo do winget:");
            t.AppendLine("   winget import -i \"<letra do pendrive>:\\<esta pasta>\\programas-winget.json\" --accept-package-agreements --accept-source-agreements");
            t.AppendLine("   (Programas que não estão no catálogo, ou pagos, precisam ser instalados à mão. No Power Tuning, Pacotes > Kit pós-formatação também ajuda.)");
            t.AppendLine();
        }
        if (o.Chave)
        {
            t.AppendLine("4) Ativação: veja o chave-windows.txt.");
            t.AppendLine();
        }
        t.AppendLine("NÃO ESTÃO neste backup: documentos, fotos, área de trabalho, favoritos e senhas do navegador.");
        t.AppendLine("Copie as pastas do usuário (C:\\Users\\<nome>) à parte e sincronize o navegador com a conta do cliente.");
        return t.ToString();
    }
}
