using System.Globalization;
using System.Management;
using System.ServiceProcess;
using System.Text.Json;
using System.Text.RegularExpressions;
using PowerTuning.Ajustes;

namespace PowerTuning.Core;

/// <summary>Um driver que o Windows Update oferece para este PC, já comparado com o driver instalado.</summary>
public class DriverDisponivel : Observavel
{
    public required string Id { get; init; }            // UpdateID do Windows Update (um GUID)
    public required string Titulo { get; init; }
    public required string Aparelho { get; init; }      // nome do aparelho no Gerenciador de Dispositivos (ou o modelo do driver)
    public required string Tipo { get; init; }          // "Vídeo", "Rede", "Áudio"...
    public string Fornecedor { get; init; } = "";        // quem publicou o driver novo
    public string VersaoNova { get; init; } = "";
    public DateTime? DataNova { get; init; }
    public long Tamanho { get; init; }
    public string? VersaoAtual { get; init; }            // null = aparelho sem driver (ou não achado)
    public DateTime? DataAtual { get; init; }
    public string ProvedorAtual { get; init; } = "";
    public bool Firmware { get; init; }                  // firmware/BIOS: falha de energia no meio pode inutilizar a placa

    /// <summary>O Windows Update oferece o que "serve" no aparelho, não só o mais novo: às vezes é um driver mais velho.</summary>
    public bool MaisAntigo => DataNova is { } nova && DataAtual is { } atual && nova.Date < atual.Date;

    private bool _marcado;
    public bool Marcado { get => _marcado; set => Definir(ref _marcado, value); }

    private string _estado = "";
    /// <summary>"Baixando...", "Instalado", "Falhou": preenchido durante a instalação.</summary>
    public string Estado { get => _estado; set => Definir(ref _estado, value); }

    // Textos curtos para a tabela ("1.0.0.14 · 08/10/2017") e completos, com o fornecedor, para a dica e a confirmação
    public string AtualTexto => VersaoAtual == null ? "sem driver" : $"{VersaoAtual}{(DataAtual is { } d ? $" · {d:dd/MM/yyyy}" : "")}";
    public string AtualCompleto => VersaoAtual == null
        ? "sem driver"
        : $"{VersaoAtual}{(DataAtual is { } d ? $" de {d:dd/MM/yyyy}" : "")}{(ProvedorAtual.Length > 0 ? $" ({ProvedorAtual})" : "")}";

    public string NovoTexto => $"{(VersaoNova.Length > 0 ? VersaoNova : "?")}{(DataNova is { } d ? $" · {d:dd/MM/yyyy}" : "")}";
    public string NovoCompleto =>
        $"{(VersaoNova.Length > 0 ? VersaoNova : "versão não informada")}{(DataNova is { } d ? $" de {d:dd/MM/yyyy}" : "")}" +
        $"{(Fornecedor.Length > 0 ? $" ({Fornecedor})" : "")}";

    public string TamanhoTexto => Tamanho > 0 ? Formato.Bytes(Tamanho) : "";

    /// <summary>Por que o driver veio desmarcado, curto para a tabela (vazio quando está tudo certo).</summary>
    public string Aviso => Firmware ? "Firmware/BIOS" : MaisAntigo ? "Mais antigo" : "";

    /// <summary>A explicação completa do aviso (dica da tabela e confirmação antes de instalar).</summary>
    public string AvisoDetalhe => Firmware
        ? "Firmware/BIOS: não desligue o PC durante a instalação. Em notebook, só na tomada."
        : MaisAntigo
            ? "Mais antigo que o instalado. Só instale se o driver atual estiver com problema."
            : "";
}

/// <summary>Coisas que impedem o Windows Update de oferecer drivers neste PC.</summary>
/// <param name="AjusteSemDrivers">O ajuste "Windows Update não troca drivers" (SisSemDriversWU) está ligado.</param>
/// <param name="ServicoDesativado">O serviço Windows Update (wuauserv) está desativado (modo "Desativado" em Otimizar).</param>
public record BloqueiosDrivers(bool AjusteSemDrivers, bool ServicoDesativado)
{
    public bool Algum => AjusteSemDrivers || ServicoDesativado;
}

public record ResultadoBuscaDrivers(List<DriverDisponivel> Drivers, string? Erro);

public record ResultadoInstalacaoDrivers(int Instalados, int Falhas, bool PrecisaReiniciar, bool Cancelado);

/// <summary>Em que ponto está a instalação: a tela usa para travar o "Cancelar" durante a instalação.</summary>
public enum EtapaDrivers { Conferindo, Baixando, Instalando }

/// <summary>Um aparelho do Gerenciador de Dispositivos, com todos os IDs de hardware dele e o driver em uso.</summary>
internal record DispositivoPnp(string DeviceId, string Nome, string[] Ids, string? Versao, DateTime? Data, string Provedor);

/// <summary>
/// Atualizador de drivers pelo Windows Update: a mesma fonte que Configurações > Windows Update >
/// Atualizações opcionais, mas com a versão instalada ao lado da oferecida.
///
/// Como funciona: um script PowerShell usa a API COM do Windows Update (Microsoft.Update.Session),
/// a API oficial do Windows para buscar, baixar e instalar atualizações. Ele roda como um processo
/// à parte, por isso a tela mostra o andamento linha a linha e o "Cancelar" pode encerrá-lo.
/// As linhas que começam com "PT|" são o nosso "protocolo" (dados para o C#); as outras vão para o log.
/// </summary>
public static class Drivers
{
    private const string IdAjusteSemDrivers = "SisSemDriversWU";

    // ---------- Bloqueios ----------

    public static BloqueiosDrivers ConferirBloqueios()
    {
        var ajuste = CatalogoAjustes.Todos.FirstOrDefault(a => a.Id == IdAjusteSemDrivers);
        var ajusteLigado = ajuste != null && MotorAjustes.EstaAplicado(ajuste);

        var desativado = false;
        try
        {
            using var servico = new ServiceController("wuauserv");
            desativado = servico.StartType == ServiceStartMode.Disabled;
        }
        catch (Exception ex) { Log.Erro($"Drivers: não foi possível ler o serviço wuauserv: {ex.Message}"); }

        return new BloqueiosDrivers(ajusteLigado, desativado);
    }

    /// <summary>Desliga o ajuste "Windows Update não troca drivers" pelo motor de ajustes (com o backup dele).</summary>
    public static async Task LiberarDriversNoWindowsUpdateAsync()
    {
        var ajuste = CatalogoAjustes.Todos.First(a => a.Id == IdAjusteSemDrivers);
        await MotorAjustes.ReverterAsync(ajuste);
        Log.Info("Drivers: ajuste \"Windows Update não troca drivers\" desligado para buscar drivers.");
    }

    // ---------- Busca ----------

    private const string ScriptBusca = """
        $ErrorActionPreference = 'Stop'
        try {
            $s = New-Object -ComObject Microsoft.Update.Session
            $s.ClientApplicationID = 'Power Tuning'
            'Procurando drivers no Windows Update (pode levar 1 ou 2 minutos)...'
            $r = $s.CreateUpdateSearcher().Search("IsInstalled=0 and IsHidden=0 and Type='Driver'")
            'O Windows Update respondeu: ' + $r.Updates.Count + ' driver(s) para este PC.'
            foreach ($u in $r.Updates) {
                $d = [ordered]@{
                    Id = [string]$u.Identity.UpdateID; Titulo = [string]$u.Title; Classe = [string]$u.DriverClass
                    HardwareId = [string]$u.DriverHardwareID; Modelo = [string]$u.DriverModel
                    Provedor = [string]$u.DriverProvider; Fabricante = [string]$u.DriverManufacturer
                    Data = $(if ($u.DriverVerDate) { $u.DriverVerDate.ToString('yyyy-MM-dd') } else { '' })
                    Tamanho = [int64]$u.MaxDownloadSize
                }
                'PT|DRIVER|' + (ConvertTo-Json -Compress -InputObject $d)
            }
        } catch {
            $e = $_.Exception; while ($e.InnerException) { $e = $e.InnerException }
            'PT|ERRO|' + ('0x{0:X8}' -f $e.HResult) + '|' + $e.Message
            exit 1
        }
        """;

    /// <summary>O que o script de busca devolve de cada driver (os nomes batem com o JSON do PowerShell).</summary>
    internal record DadosWu(string Id, string Titulo, string Classe, string HardwareId, string Modelo,
        string Provedor, string Fabricante, string Data, long Tamanho);

    public static async Task<ResultadoBuscaDrivers> BuscarAsync(Action<string> linha, CancellationToken cancelamento)
    {
        var dados = new List<DadosWu>();
        string? erro = null;
        var trava = new object();   // saída e erro do processo chegam em threads diferentes

        var codigo = await ComandoRunner.ExecutarAoVivoAsync("powershell.exe", Sistema.ArgumentosPowerShell(ScriptBusca), l =>
        {
            lock (trava)
            {
                if (l.StartsWith("PT|DRIVER|", StringComparison.Ordinal))
                {
                    try { if (JsonSerializer.Deserialize<DadosWu>(l["PT|DRIVER|".Length..]) is { } d) dados.Add(d); }
                    catch (JsonException ex) { Log.Erro($"Drivers: linha da busca ilegível: {ex.Message}"); }
                }
                else if (l.StartsWith("PT|ERRO|", StringComparison.Ordinal))
                    erro = ExplicarErro(l["PT|ERRO|".Length..]);
                else
                    linha(l);
            }
        }, System.Text.Encoding.UTF8, cancelamento);

        if (codigo == -1 && cancelamento.IsCancellationRequested) return new([], "Busca cancelada.");
        if (erro != null)
        {
            Log.Erro($"Drivers: busca falhou: {erro}");
            return new([], erro);
        }

        linha("Comparando com os drivers instalados...");
        var dispositivos = await Task.Run(LerDispositivos);
        var lista = dados.Select(d => Montar(d, Encontrar(d.HardwareId, dispositivos)))
                         .OrderBy(d => d.Firmware || d.MaisAntigo).ThenBy(d => d.Tipo).ThenBy(d => d.Aparelho)
                         .ToList();
        Log.Info($"Drivers: {lista.Count} oferecido(s) pelo Windows Update, {lista.Count(d => d.MaisAntigo)} mais antigo(s) que o instalado, " +
                 $"{lista.Count(d => d.Firmware)} de firmware.");
        return new(lista, null);
    }

    // ---------- Instalação ----------

    private static string ScriptInstalar(IEnumerable<string> ids) => $$"""
        $ErrorActionPreference = 'Stop'
        $ids = @({{string.Join(",", ids.Select(i => $"'{i}'"))}})
        try {
            $s = New-Object -ComObject Microsoft.Update.Session
            $s.ClientApplicationID = 'Power Tuning'
            'Conferindo os drivers escolhidos no Windows Update...'
            $r = $s.CreateUpdateSearcher().Search("IsInstalled=0 and Type='Driver'")
            $escolhidos = @($r.Updates | Where-Object { $ids -contains $_.Identity.UpdateID })
            foreach ($id in $ids) { if (-not ($escolhidos | Where-Object { $_.Identity.UpdateID -eq $id })) { "PT|SUMIU|$id" } }
        } catch {
            $e = $_.Exception; while ($e.InnerException) { $e = $e.InnerException }
            'PT|ERRO|' + ('0x{0:X8}' -f $e.HResult) + '|' + $e.Message
            exit 1
        }
        foreach ($u in $escolhidos) {
            $id = $u.Identity.UpdateID
            try {
                if (-not $u.EulaAccepted) { $u.AcceptEula() }
                $um = New-Object -ComObject Microsoft.Update.UpdateColl
                [void]$um.Add($u)
                if (-not $u.IsDownloaded) {
                    "PT|BAIXANDO|$id"
                    $dl = $s.CreateUpdateDownloader(); $dl.Updates = $um
                    $rd = $dl.Download()
                    if ($rd.ResultCode -ne 2 -and $rd.ResultCode -ne 3) { "PT|FALHOU|$id|" + ('0x{0:X8}' -f $rd.HResult); continue }
                }
                "PT|INSTALANDO|$id"
                $in = $s.CreateUpdateInstaller(); $in.Updates = $um
                try { $in.ForceQuiet = $true } catch { }
                $ri = $in.Install()
                if ($ri.ResultCode -eq 2 -or $ri.ResultCode -eq 3) { "PT|INSTALOU|$id|$($ri.RebootRequired)" }
                else { "PT|FALHOU|$id|" + ('0x{0:X8}' -f $ri.HResult) }
            } catch {
                $e = $_.Exception; while ($e.InnerException) { $e = $e.InnerException }
                "PT|FALHOU|$id|" + ('0x{0:X8}' -f $e.HResult)
            }
        }
        """;

    /// <summary>
    /// Baixa e instala os drivers escolhidos, um de cada vez. O ponto de restauração é criado pela tela
    /// antes (ela pergunta se continua quando ele falha). Cada driver instalado vai para o atendimento.
    /// </summary>
    public static async Task<ResultadoInstalacaoDrivers> InstalarAsync(IReadOnlyList<DriverDisponivel> escolhidos,
        Action<string> linha, Action<EtapaDrivers> etapa, CancellationToken cancelamento)
    {
        // Os IDs vão para dentro do script: só GUIDs válidos passam (nada de texto solto num comando)
        var porId = escolhidos.Where(d => Guid.TryParse(d.Id, out _)).ToDictionary(d => d.Id, StringComparer.OrdinalIgnoreCase);
        if (porId.Count == 0) return new(0, 0, false, false);

        int instalados = 0, falhas = 0;
        var reiniciar = false;
        var trava = new object();
        etapa(EtapaDrivers.Conferindo);

        var codigo = await ComandoRunner.ExecutarAoVivoAsync("powershell.exe", Sistema.ArgumentosPowerShell(ScriptInstalar(porId.Keys)), l =>
        {
            lock (trava)
            {
                if (!l.StartsWith("PT|", StringComparison.Ordinal)) { linha(l); return; }

                var partes = l.Split('|');
                var d = partes.Length > 2 && porId.TryGetValue(partes[2], out var achado) ? achado : null;
                switch (partes[1])
                {
                    case "BAIXANDO" when d != null:
                        etapa(EtapaDrivers.Baixando);
                        d.Estado = "Baixando...";
                        linha($"Baixando: {d.Aparelho} ({d.TamanhoTexto})");
                        break;
                    case "INSTALANDO" when d != null:
                        etapa(EtapaDrivers.Instalando);
                        d.Estado = "Instalando...";
                        linha($"Instalando: {d.Aparelho} {d.VersaoNova}");
                        break;
                    case "INSTALOU" when d != null:
                        instalados++;
                        var pedeReinicio = partes.Length > 3 && partes[3].Equals("True", StringComparison.OrdinalIgnoreCase);
                        reiniciar |= pedeReinicio;
                        d.Estado = pedeReinicio ? "Instalado (reiniciar)" : "Instalado";
                        linha($"Instalado: {d.Aparelho} {d.VersaoNova}");
                        Log.Info($"Driver instalado pelo Windows Update: {d.Titulo} (antes: {d.AtualCompleto}).");
                        Atendimento.Registrar($"Instalou o driver {d.Aparelho} {d.VersaoNova}".TrimEnd() + " (Windows Update)");
                        break;
                    case "FALHOU" when d != null:
                        falhas++;
                        var motivo = partes.Length > 3 ? ExplicarErro(partes[3]) : "erro desconhecido";
                        d.Estado = "Falhou";
                        linha($"Falhou: {d.Aparelho}: {motivo}");
                        Log.Erro($"Driver não instalado: {d.Titulo}: {motivo}");
                        break;
                    case "SUMIU" when d != null:
                        falhas++;
                        d.Estado = "Não oferecido mais";
                        linha($"{d.Aparelho}: o Windows Update não oferece mais este driver (já instalado ou trocado por outro). Procure de novo.");
                        break;
                    case "ERRO":
                        falhas = porId.Count - instalados;
                        linha($"Erro: {ExplicarErro(string.Join("|", partes.Skip(2)))}");
                        break;
                }
            }
        }, System.Text.Encoding.UTF8, cancelamento);

        var cancelado = codigo == -1 && cancelamento.IsCancellationRequested;
        Log.Info($"Drivers: {instalados} instalado(s), {falhas} com falha{(cancelado ? ", cancelado" : "")}{(reiniciar ? ", precisa reiniciar" : "")}.");
        return new(instalados, falhas, reiniciar, cancelado);
    }

    // ---------- Comparação com o que está instalado ----------

    /// <summary>Todos os aparelhos com os IDs de hardware e o driver em uso (duas consultas WMI).</summary>
    private static List<DispositivoPnp> LerDispositivos()
    {
        var drivers = new Dictionary<string, (string Versao, DateTime? Data, string Provedor)>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var busca = new ManagementObjectSearcher("SELECT DeviceID, DriverVersion, DriverDate, DriverProviderName FROM Win32_PnPSignedDriver");
            foreach (var d in busca.Get())
            {
                if (d["DeviceID"] is not string id) continue;
                // "20171008000000.******+000": a data do driver é só o dia, em UTC. O ManagementDateTimeConverter
                // passaria para o fuso local (21h do dia ANTERIOR no Brasil), por isso lemos os 8 primeiros dígitos.
                DateTime? data = d["DriverDate"] is string s && s.Length >= 8 &&
                                 DateTime.TryParseExact(s[..8], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia)
                    ? dia : null;
                drivers[id] = (d["DriverVersion"]?.ToString() ?? "", data, d["DriverProviderName"]?.ToString() ?? "");
            }
        }
        catch (Exception ex) { Log.Erro($"Drivers: leitura dos drivers instalados: {ex.Message}"); }

        var lista = new List<DispositivoPnp>();
        try
        {
            using var busca = new ManagementObjectSearcher("SELECT DeviceID, Name, HardwareID, CompatibleID FROM Win32_PnPEntity");
            foreach (var e in busca.Get())
            {
                if (e["DeviceID"] is not string id) continue;
                var ids = ((e["HardwareID"] as string[]) ?? []).Concat((e["CompatibleID"] as string[]) ?? []).ToArray();
                var temDriver = drivers.TryGetValue(id, out var drv) && drv.Versao.Length > 0;
                lista.Add(new DispositivoPnp(id, e["Name"]?.ToString() ?? "", ids,
                    temDriver ? drv.Versao : null, temDriver ? drv.Data : null, temDriver ? drv.Provedor : ""));
            }
        }
        catch (Exception ex) { Log.Erro($"Drivers: leitura dos aparelhos: {ex.Message}"); }
        return lista;
    }

    /// <summary>
    /// O aparelho a que o driver se destina: o primeiro cujo HardwareID ou CompatibleID é igual ao
    /// DriverHardwareID do Windows Update (sem diferença de maiúsculas). Prefere quem já tem driver.
    /// </summary>
    internal static DispositivoPnp? Encontrar(string hardwareId, IEnumerable<DispositivoPnp> dispositivos)
    {
        if (string.IsNullOrWhiteSpace(hardwareId)) return null;
        return dispositivos.Where(d => d.Ids.Any(i => i.Equals(hardwareId, StringComparison.OrdinalIgnoreCase)))
                           .OrderByDescending(d => d.Versao != null)
                           .FirstOrDefault();
    }

    internal static DriverDisponivel Montar(DadosWu d, DispositivoPnp? aparelho)
    {
        DateTime? dataNova = DateTime.TryParseExact(d.Data, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) ? dt : null;
        var firmware = d.Classe.Equals("Firmware", StringComparison.OrdinalIgnoreCase) ||
                       Regex.IsMatch(d.Titulo, @"\b(firmware|bios|uefi)\b", RegexOptions.IgnoreCase);
        var nome = aparelho?.Nome is { Length: > 0 } n ? n : d.Modelo.Length > 0 ? d.Modelo : d.Titulo;

        var item = new DriverDisponivel
        {
            Id = d.Id,
            Titulo = d.Titulo,
            Aparelho = nome,
            Tipo = firmware ? "Firmware" : TraduzirClasse(d.Classe),
            Fornecedor = d.Provedor.Length > 0 ? d.Provedor : d.Fabricante,
            VersaoNova = VersaoDoTitulo(d.Titulo),
            DataNova = dataNova,
            Tamanho = d.Tamanho,
            VersaoAtual = aparelho?.Versao,
            DataAtual = aparelho?.Data,
            ProvedorAtual = aparelho?.Provedor ?? "",
            Firmware = firmware,
        };
        // Vem marcado só o que é seguro por padrão: nem firmware, nem driver mais velho que o instalado
        item.Marcado = !item.Firmware && !item.MaisAntigo;
        return item;
    }

    /// <summary>
    /// A API não informa a versão do driver novo, mas o título quase sempre termina com ela:
    /// "Realtek - Net - 9.1.409.2015" ou "... Driver Update (1.0.4.55794)". Pega o último número com 4 partes.
    /// </summary>
    internal static string VersaoDoTitulo(string titulo)
    {
        var achados = Regex.Matches(titulo, @"\d+\.\d+\.\d+\.\d+");
        return achados.Count > 0 ? achados[^1].Value : "";
    }

    internal static string TraduzirClasse(string classe) => classe.ToLowerInvariant() switch
    {
        "display" => "Vídeo",
        "net" or "networking" => "Rede",
        "media" or "audioendpoint" or "audioprocessingobject" => "Áudio",
        "bluetooth" => "Bluetooth",
        "system" => "Sistema e chipset",
        "usb" => "USB",
        "hidclass" or "keyboard" or "mouse" => "Teclado, mouse e controles",
        "printer" or "printers" => "Impressora",
        "image" or "camera" => "Câmera",
        "scsiadapter" or "hdc" or "diskdrive" => "Armazenamento",
        "biometric" => "Biometria",
        "firmware" => "Firmware",
        "softwarecomponent" or "extension" or "otherhardware" or "" => "Outros",
        _ => classe,
    };

    /// <summary>Traduz os erros mais comuns do Windows Update ("0x80070422|mensagem").</summary>
    internal static string ExplicarErro(string erro)
    {
        var partes = erro.Split('|', 2);
        var codigo = partes[0].Trim().ToUpperInvariant();
        var texto = codigo switch
        {
            "0X80070422" => "o serviço Windows Update está desativado (veja o modo do Windows Update em Otimizar > Sistema)",
            "0X8024402C" or "0X80072EE7" or "0X80072EFD" or "0X80072EE2" or "0X8024401C" or "0X80244022" =>
                "sem conexão com o Windows Update (confira a internet, o DNS ou um proxy)",
            "0X80240016" => "outra instalação do Windows Update está em andamento; tente de novo em alguns minutos",
            "0X8024001E" => "o Windows Update foi interrompido (desligamento ou serviço parado)",
            "0X80070005" => "acesso negado (o app precisa estar como administrador)",
            "0X80240438" or "0X8024500C" => "o acesso ao Windows Update está bloqueado por política ou pelo modo do Windows Update",
            "0X80246007" => "o download não terminou; tente de novo",
            "0X800F0247" or "0X800F020B" => "o driver não serve para este aparelho (ou o aparelho foi removido)",
            _ => partes.Length > 1 && partes[1].Trim().Length > 0 ? partes[1].Trim() : "erro desconhecido",
        };
        return $"{texto} ({partes[0].Trim()})";
    }
}
