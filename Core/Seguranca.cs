using System.Text.Json;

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
/// (Defender, firewall, UAC, BitLocker, TPM, Secure Boot). É um checklist de
/// suporte que você pode usar em qualquer máquina de cliente.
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
        try { $r.PastasControladas = [int](Get-MpPreference -ErrorAction Stop).EnableControlledFolderAccess } catch { }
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

        return itens;
    }

    private static string Vazio(string texto) => string.IsNullOrWhiteSpace(texto) ? "nenhum" : texto;
}
