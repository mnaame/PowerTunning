using System.Globalization;
using System.Security.Principal;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PowerTuning.Core;

/// <summary>Uma linha do painel de segurança.</summary>
public class ItemSeguranca
{
    public string Nome { get; init; } = "";
    public string Estado { get; init; } = "";
    public string Detalhe { get; init; } = "";
    public bool Ok { get; init; }
}

/// <summary>
/// Painel de segurança: junta num só lugar o que normalmente fica espalhado
/// (Defender, firewall, UAC, BitLocker, TPM, Secure Boot, atualizações, acesso remoto,
/// arquivo hosts, proxy e contas). É um checklist de suporte que você pode usar em
/// qualquer máquina de cliente. Tudo aqui é só leitura.
/// </summary>
public static class Seguranca
{
    private const string Script = """
        $r = [ordered]@{}
        try {
            $m = Get-MpComputerStatus -ErrorAction Stop
            $r.Antivirus = [bool]$m.AntivirusEnabled
            $r.TempoReal = [bool]$m.RealTimeProtectionEnabled
            $r.Adulteracao = [bool]$m.IsTamperProtected
            $r.Assinaturas = $m.AntivirusSignatureLastUpdated.ToString('dd/MM/yyyy HH:mm')
            $r.IdadeAssinaturas = [int]$m.AntivirusSignatureAge
            $r.UltimaVerificacao = if ($m.QuickScanEndTime) { $m.QuickScanEndTime.ToString('dd/MM/yyyy HH:mm') } else { 'nunca' }
        } catch { $r.DefenderErro = $_.Exception.Message }
        try { $p = Get-MpPreference -ErrorAction Stop; $r.PastasControladas = [int]$p.EnableControlledFolderAccess; $r.Pua = [int]$p.PUAProtection } catch { }
        $r.Firewall = @(Get-NetFirewallProfile | ForEach-Object { "$($_.Name)=$($_.Enabled)" }) -join ';'
        try { $r.BitLocker = @(Get-BitLockerVolume -ErrorAction Stop | ForEach-Object { "$($_.MountPoint) $($_.ProtectionStatus)" }) -join ', ' } catch { $r.BitLocker = 'Indisponível nesta edição' }
        try { $r.SecureBoot = [bool](Confirm-SecureBootUEFI -ErrorAction Stop) } catch { $r.SecureBoot = $null }
        try { $t = Get-Tpm -ErrorAction Stop; $r.Tpm = [bool]$t.TpmReady } catch { $r.Tpm = $null }
        try {
            # Licença do próprio Windows (o ApplicationID é o do Windows; o filtro tira as licenças sem chave)
            $l = Get-CimInstance SoftwareLicensingProduct -Filter "ApplicationID='55c92734-d682-4d71-983e-d6ec3f16059f' AND PartialProductKey IS NOT NULL" -ErrorAction Stop | Select-Object -First 1
            if ($l) { $r.Ativacao = [int]$l.LicenseStatus; $r.Canal = [string]$l.ProductKeyChannel } else { $r.Ativacao = -1 }
        } catch { }
        $r.Antivirus3 = @(Get-CimInstance -Namespace root/SecurityCenter2 -ClassName AntiVirusProduct -ErrorAction SilentlyContinue | ForEach-Object { $_.displayName }) -join ', '
        try {
            # A atualização mais recente instalada pelo Windows Update (as definições do antivírus não entram nesta lista)
            $h = Get-HotFix -ErrorAction Stop | Where-Object { $_.InstalledOn } | Sort-Object InstalledOn -Descending | Select-Object -First 1
            if ($h) { $r.UltimaAtualizacao = $h.InstalledOn.ToString('yyyy-MM-dd'); $r.UltimaAtualizacaoKb = [string]$h.HotFixID }
        } catch { }
        try {
            # A conta "Administrador" de fábrica: o identificador (SID) dela sempre termina em -500, em qualquer idioma
            $a = Get-LocalUser -ErrorAction Stop | Where-Object { $_.SID.Value -like 'S-1-5-21-*-500' } | Select-Object -First 1
            if ($a) { $r.AdminEmbutido = [bool]$a.Enabled; $r.AdminEmbutidoNome = [string]$a.Name }
        } catch { }
        $r | ConvertTo-Json -Compress
        """;

    public static async Task<List<ItemSeguranca>> VerificarAsync()
    {
        var itens = new List<ItemSeguranca>();
        var r = await Sistema.PowerShellAsync(Script);
        using var json = JsonDocument.Parse(r.Saida.Trim().Length > 0 ? r.Saida.Trim() : "{}");
        var d = json.RootElement;

        string Texto(string nome) => d.TryGetProperty(nome, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : "";
        bool? Bool(string nome) => d.TryGetProperty(nome, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : null;

        var antivirusInstalados = Texto("Antivirus3");
        if (Texto("DefenderErro").Length > 0)
        {
            itens.Add(new() { Nome = "Microsoft Defender", Estado = "Indisponível", Detalhe = $"Antivírus registrados: {Vazio(antivirusInstalados)}", Ok = antivirusInstalados.Length > 0 });
        }
        else
        {
            var tempoReal = Bool("TempoReal") == true;
            itens.Add(new() { Nome = "Proteção em tempo real", Estado = tempoReal ? "Ligada" : "Desligada", Detalhe = $"Antivírus registrados: {Vazio(antivirusInstalados)}", Ok = tempoReal || !antivirusInstalados.Contains("Defender") });
            var idade = int.TryParse(Texto("IdadeAssinaturas"), out var dias) ? dias : 99;
            itens.Add(new() { Nome = "Definições de vírus", Estado = idade <= 3 ? "Atualizadas" : $"{idade} dias sem atualizar", Detalhe = $"Última atualização: {Texto("Assinaturas")}", Ok = idade <= 3 });
            itens.Add(new() { Nome = "Proteção contra adulteração", Estado = Bool("Adulteracao") == true ? "Ligada" : "Desligada", Detalhe = "Impede que malware desligue o Defender.", Ok = Bool("Adulteracao") == true });
            itens.Add(new() { Nome = "Última verificação rápida", Estado = Texto("UltimaVerificacao"), Detalhe = "Use 'Verificação rápida' abaixo para rodar agora.", Ok = Texto("UltimaVerificacao") != "nunca" });
            var pastas = Texto("PastasControladas") == "1";
            itens.Add(new() { Nome = "Acesso controlado a pastas", Estado = pastas ? "Ligado" : "Desligado", Detalhe = "Proteção contra ransomware em Documentos, Imagens etc. Opcional.", Ok = true });

            // Só quando o Defender é o antivírus ativo: com outro antivírus, quem barra os indesejados é ele
            if (tempoReal && int.TryParse(Texto("Pua"), out var pua))
                itens.Add(new()
                {
                    Nome = "Bloqueio de programas indesejados (PUA)",
                    Estado = pua switch { 1 => "Ligado", 2 => "Só registra (auditoria)", _ => "Desligado" },
                    Detalhe = "Barra adwares, barras de navegador e instaladores que trazem \"brindes\". Ligue pelo ajuste de mesmo nome em Recursos > Segurança e acesso remoto.",
                    Ok = pua == 1,
                });
        }

        var perfis = Texto("Firewall").Split(';', StringSplitOptions.RemoveEmptyEntries);
        var desligados = perfis.Where(p => p.EndsWith("=False", StringComparison.OrdinalIgnoreCase)).Select(p => p.Split('=')[0]).ToList();
        itens.Add(new() { Nome = "Firewall do Windows", Estado = desligados.Count == 0 ? "Ligado em todos os perfis" : $"Desligado em: {string.Join(", ", desligados)}", Detalhe = "Perfis: Domínio, Privado e Público.", Ok = desligados.Count == 0 });

        var uac = Registro.Ler(Raiz.HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "EnableLUA");
        var uacLigado = !uac.Existe || Registro.Formatar(uac.Valor) == "1";
        itens.Add(new() { Nome = "Controle de Conta de Usuário (UAC)", Estado = uacLigado ? "Ligado" : "Desligado", Detalhe = "Pede confirmação antes de mudanças de administrador.", Ok = uacLigado });

        var smart = Registro.Ler(Raiz.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", "EnableSmartScreen");
        var smartLigado = !smart.Existe || Registro.Formatar(smart.Valor) != "0";
        itens.Add(new() { Nome = "SmartScreen", Estado = smartLigado ? "Ligado" : "Desligado por política", Detalhe = "Avisa sobre downloads e programas desconhecidos.", Ok = smartLigado });

        var secure = Bool("SecureBoot");
        itens.Add(new() { Nome = "Secure Boot", Estado = secure switch { true => "Ligado", false => "Desligado", _ => "Não suportado / modo legado" }, Detalhe = "Impede que bootkits carreguem antes do Windows.", Ok = secure == true });

        var tpm = Bool("Tpm");
        itens.Add(new() { Nome = "TPM", Estado = tpm switch { true => "Pronto", false => "Não pronto", _ => "Não encontrado" }, Detalhe = "Chip de segurança exigido pelo Windows 11 e pelo BitLocker.", Ok = tpm == true });

        itens.Add(new() { Nome = "BitLocker", Estado = Vazio(Texto("BitLocker")), Detalhe = "Criptografia de disco. 'On' = protegido. Guarde a chave de recuperação!", Ok = true });

        // Ativação (LicenseStatus do SoftwareLicensingProduct). "Retail" = caixa/loja, "OEM" = veio no PC, "Volume" = empresa
        if (int.TryParse(Texto("Ativacao"), out var ativacao))
        {
            var canal = Texto("Canal") switch
            {
                var c when c.StartsWith("OEM", StringComparison.OrdinalIgnoreCase) => "OEM (veio com o PC)",
                var c when c.StartsWith("Retail", StringComparison.OrdinalIgnoreCase) => "Retail (licença de varejo)",
                var c when c.StartsWith("Volume", StringComparison.OrdinalIgnoreCase) => "Volume (licença de empresa)",
                var c => c,
            };
            var estado = ativacao switch
            {
                1 => "Ativado",
                0 or -1 => "Não ativado",
                5 => "Não ativado (avisos na tela)",
                _ => "Em período de carência",
            };
            itens.Add(new()
            {
                Nome = "Ativação do Windows",
                Estado = estado,
                Detalhe = ativacao == 1
                    ? $"Licença: {Vazio(canal)}."
                    : "Sem ativação, o Windows mostra marca d'água e bloqueia a personalização. Ative em Configurações > Sistema > Ativação.",
                Ok = ativacao == 1,
            });
        }

        // ---------- Atualizações do Windows ----------
        var reinicioPendente = SaudeSistema.MotivosDeReinicio().Count > 0;
        var sufixoReinicio = reinicioPendente ? " · reinício pendente" : "";
        if (DateTime.TryParseExact(Texto("UltimaAtualizacao"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var ultima))
        {
            // As correções saem uma vez por mês: mais de 45 dias sem nenhuma indica Windows Update parado
            var diasSemAtualizar = Math.Max(0, (int)(DateTime.Today - ultima).TotalDays);
            var emDia = diasSemAtualizar <= 45;
            itens.Add(new()
            {
                Nome = "Atualizações do Windows",
                Estado = (emDia ? $"Em dia (última há {diasSemAtualizar} dia(s))" : $"Sem atualizar há {diasSemAtualizar} dias") + sufixoReinicio,
                Detalhe = $"Última atualização instalada: {Texto("UltimaAtualizacaoKb")}, em {ultima:dd/MM/yyyy}. " +
                          (emDia
                              ? "A Microsoft publica as correções na segunda terça-feira de cada mês."
                              : "Abra o Windows Update; se der erro, use \"Resetar componentes do Update\" na tela Reparo. Num Windows sem suporte, não há mais atualizações para instalar."),
                Ok = emDia && !reinicioPendente,
            });
        }
        else
        {
            itens.Add(new()
            {
                Nome = "Atualizações do Windows",
                Estado = "Data da última atualização não informada" + sufixoReinicio,
                Detalhe = "O Windows não listou as atualizações instaladas. Confira em Configurações > Windows Update > Histórico de atualizações.",
                Ok = !reinicioPendente,
            });
        }

        // ---------- Acesso remoto ----------
        var rdp = Registro.Ler(Raiz.HKLM, @"SYSTEM\CurrentControlSet\Control\Terminal Server", "fDenyTSConnections");
        var rdpLigada = rdp.Existe && Registro.Formatar(rdp.Valor) == "0";
        itens.Add(new()
        {
            Nome = "Área de Trabalho Remota (RDP)",
            Estado = rdpLigada ? "Ligada" : "Desligada",
            Detalhe = rdpLigada
                ? "Permite controlar este PC pela rede. É alvo comum de invasão: se o cliente não usa, desligue em Configurações > Sistema > Área de Trabalho Remota."
                : "Ninguém entra neste PC pelo acesso remoto do próprio Windows.",
            Ok = !rdpLigada,
        });

        var remotos = ProgramasDeAcessoRemoto();
        itens.Add(new()
        {
            Nome = "Programas de acesso remoto",
            Estado = remotos.Count == 0 ? "Nenhum instalado" : string.Join(", ", remotos),
            Detalhe = remotos.Count switch
            {
                0 => "Nenhum programa de controle remoto instalado.",
                1 => "Confirme com o cliente se é ele (ou o suporte dele) quem usa. Golpes de \"falso suporte\" pedem para instalar esse tipo de programa.",
                _ => "Vários programas de controle remoto: confirme quais o cliente usa de verdade e desinstale os outros. Golpes de \"falso suporte\" costumam deixá-los instalados.",
            },
            Ok = remotos.Count <= 1,
        });

        // ---------- Desvios de navegação ----------
        var desviados = EntradasDoHosts();
        itens.Add(new()
        {
            Nome = "Arquivo hosts",
            Estado = desviados.Count == 0 ? "Padrão" : $"{desviados.Count} endereço(s) desviado(s)",
            Detalhe = desviados.Count == 0
                ? "Nenhum site é desviado pelo arquivo hosts."
                : $"Desviados: {string.Join(", ", desviados.Take(4))}{(desviados.Count > 4 ? "..." : "")}. Pode ser bloqueio feito de propósito " +
                  @"(bloqueador de propaganda, ativador) ou obra de vírus. O arquivo fica em C:\Windows\System32\drivers\etc\hosts.",
            Ok = desviados.Count == 0,
        });

        const string internet = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
        var servidorProxy = Registro.Formatar(Registro.Ler(Raiz.HKCU, internet, "ProxyEnable").Valor) == "1"
            ? Registro.Ler(Raiz.HKCU, internet, "ProxyServer").Valor?.ToString() ?? ""
            : "";
        var scriptProxy = Registro.Ler(Raiz.HKCU, internet, "AutoConfigURL").Valor?.ToString() ?? "";
        var proxy = scriptProxy.Length > 0 ? scriptProxy : servidorProxy;
        itens.Add(new()
        {
            Nome = "Proxy do Windows",
            Estado = proxy.Length > 0 ? $"Ativo: {proxy}" : "Sem proxy",
            Detalhe = proxy.Length > 0
                ? "Toda a navegação passa por esse servidor. É normal em rede de empresa; em PC de casa costuma ser resto de vírus ou de programa de propaganda. Confira em Configurações > Rede e Internet > Proxy."
                : "A navegação sai direto para a internet.",
            Ok = proxy.Length == 0,
        });

        // ---------- Contas ----------
        if (Bool("AdminEmbutido") is { } adminAtivo)
        {
            var nomeAdmin = Texto("AdminEmbutidoNome");
            var usandoAgora = WindowsIdentity.GetCurrent().User?.IsWellKnown(WellKnownSidType.AccountAdministratorSid) == true;
            itens.Add(new()
            {
                Nome = "Conta Administrador de fábrica",
                Estado = adminAtivo ? "Ativada" : "Desativada",
                Detalhe = !adminAtivo
                    ? "A conta de fábrica está desativada, como deve ser."
                    : usandoAgora
                        ? $"Você está usando a conta \"{nomeAdmin}\" de fábrica, que não passa pelo UAC. Crie uma conta de administrador comum para o cliente antes de desativá-la."
                        : $"A conta \"{nomeAdmin}\" de fábrica está ativa. Ela não passa pelo UAC e costuma ficar sem senha. Com outra conta de administrador garantida, desative: net user \"{nomeAdmin}\" /active:no",
                Ok = !adminAtivo,
            });
        }

        const string winlogon = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon";
        if (Registro.Formatar(Registro.Ler(Raiz.HKLM, winlogon, "AutoAdminLogon").Valor) == "1")
        {
            // Só interessa saber SE a senha está lá; o valor dela nunca é mostrado nem vai para o log
            var senhaExposta = Registro.Ler(Raiz.HKLM, winlogon, "DefaultPassword").Valor is string senha && senha.Length > 0;
            itens.Add(new()
            {
                Nome = "Entrada automática no Windows",
                Estado = senhaExposta ? "Ligada, com a senha exposta" : "Ligada",
                Detalhe = senhaExposta
                    ? @"A senha da conta está gravada em texto legível no registro (Winlogon\DefaultPassword): qualquer programa consegue ler. Refaça a entrada automática pelo netplwiz ou pelo Autologon (Sysinternals), que guardam a senha protegida."
                    : "O PC entra na conta sem pedir senha. É prático, mas quem liga o PC acessa tudo: evite em notebook.",
                Ok = !senhaExposta,
            });
        }

        return itens;
    }

    // Programas de controle remoto conhecidos: (trecho do nome em "Programas instalados", nome para mostrar)
    private static readonly (string Trecho, string Nome)[] AcessoRemoto =
    [
        ("AnyDesk", "AnyDesk"), ("TeamViewer", "TeamViewer"), ("RustDesk", "RustDesk"), ("UltraViewer", "UltraViewer"),
        ("Supremo", "Supremo"), ("Splashtop", "Splashtop"), ("Chrome Remote Desktop", "Chrome Remote Desktop"),
        ("HopToDesk", "HopToDesk"), ("AeroAdmin", "AeroAdmin"), ("Ammyy", "Ammyy Admin"), ("Zoho Assist", "Zoho Assist"),
        ("ScreenConnect", "ScreenConnect"), ("DWAgent", "DWService"), ("RemotePC", "RemotePC"), ("NoMachine", "NoMachine"),
        ("Getscreen", "Getscreen"), ("Iperius Remote", "Iperius Remote"), ("AnyViewer", "AnyViewer"), ("ToDesk", "ToDesk"),
        ("Remote Utilities", "Remote Utilities"), ("TightVNC", "TightVNC"), ("UltraVNC", "UltraVNC"), ("RealVNC", "RealVNC"),
        ("VNC Server", "RealVNC"), ("TigerVNC", "TigerVNC"), ("Parsec", "Parsec"),
    ];

    /// <summary>Programas de controle remoto instalados (pela lista de "Programas instalados" do Windows).</summary>
    public static List<string> ProgramasDeAcessoRemoto() => AcessoRemotoEntre(Apps.ListarProgramas().Select(p => p.Nome));

    /// <summary>
    /// Quais nomes da lista são de programas de controle remoto. O trecho precisa aparecer como
    /// palavra inteira (\b): assim "ToDesk" não dá alarme falso com "Autodesk".
    /// </summary>
    public static List<string> AcessoRemotoEntre(IEnumerable<string> programas)
    {
        var nomes = programas.ToList();
        return AcessoRemoto
            .Where(a => nomes.Any(n => Regex.IsMatch(n, $@"\b{Regex.Escape(a.Trecho)}\b", RegexOptions.IgnoreCase)))
            .Select(a => a.Nome)
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Nomes de site que o arquivo hosts desvia para outro endereço. Ficam de fora os padrões
    /// (localhost, o nome do próprio PC) e os que o Docker cria.
    /// </summary>
    public static List<string> EntradasDoHosts(string? arquivo = null)
    {
        arquivo ??= Path.Combine(Environment.SystemDirectory, @"drivers\etc\hosts");
        if (!File.Exists(arquivo)) return [];

        var nomes = new List<string>();
        foreach (var bruta in File.ReadLines(arquivo))
        {
            // Formato de cada linha: "endereço  nome [outros nomes]  # comentário"
            var partes = bruta.Split('#')[0].Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            nomes.AddRange(partes.Skip(1).Where(n => !HostPadrao(n)));
        }
        return nomes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static bool HostPadrao(string nome) =>
        nome.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
        nome.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase) ||
        nome.EndsWith(".docker.internal", StringComparison.OrdinalIgnoreCase);

    private static string Vazio(string texto) => string.IsNullOrWhiteSpace(texto) ? "nenhum" : texto;
}
