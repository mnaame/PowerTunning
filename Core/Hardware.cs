using System.Management;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PowerTuning.Core;

public enum Situacao { Ok, Info, Atencao, Problema }

/// <summary>O resultado de uma verificação de hardware, pronto para a tela e para o relatório.</summary>
/// <param name="Area">Memória, Monitor, Disco ou Placa de vídeo.</param>
/// <param name="Link">Site para resolver (ex.: driver do fabricante), quando houver.</param>
/// <param name="Acao">Texto do botão de correção (ex.: "Usar 144 Hz"), quando o app consegue corrigir.</param>
/// <param name="Alvo">O que a correção usa: o dispositivo do monitor.</param>
/// <param name="Valor">O valor da correção: o Hz.</param>
public record Diagnostico(string Area, string Titulo, Situacao Situacao, string Detalhe,
    string? Link = null, string? Acao = null, string? Alvo = null, int Valor = 0)
{
    public bool TemLink => Link != null;
    public bool TemAcao => Acao != null;
    public string SituacaoTexto => Situacao switch
    {
        Situacao.Ok => "OK",
        Situacao.Info => "Info",
        Situacao.Atencao => "Atenção",
        _ => "Problema",
    };
}

/// <summary>
/// Verificações de hardware que dão ganho real e que o Windows não avisa sozinho:
/// memória abaixo da velocidade ou em canal único, monitor abaixo do Hz máximo,
/// saúde e temperatura dos discos e driver de vídeo velho.
/// </summary>
public static class Hardware
{
    public static Task<List<Diagnostico>> VerificarAsync() => Task.Run(async () =>
    {
        var lista = new List<Diagnostico>();
        Tentar(lista, "Memória", Memoria);
        Tentar(lista, "Monitor", MonitoresDiag);
        try { lista.AddRange(await DiscosAsync()); }
        catch (Exception ex) { Log.Erro($"Hardware (discos): {ex.Message}"); }
        Tentar(lista, "Placa de vídeo", PlacaDeVideo);
        Log.Info($"Hardware: {lista.Count} verificações, {lista.Count(d => d.Situacao >= Situacao.Atencao)} para revisar.");
        return lista;
    });

    private static void Tentar(List<Diagnostico> lista, string area, Func<IEnumerable<Diagnostico>> verificacao)
    {
        try { lista.AddRange(verificacao()); }
        catch (Exception ex) { Log.Erro($"Hardware ({area}): {ex.Message}"); }
    }

    private static List<ManagementBaseObject> Wmi(string consulta, string escopo = @"root\cimv2")
    {
        using var busca = new ManagementObjectSearcher(escopo, consulta);
        return busca.Get().Cast<ManagementBaseObject>().ToList();
    }

    private static long Numero(object? valor) => valor == null ? 0 : Convert.ToInt64(valor);

    /// <summary>Notebook, tablet ou conversível (pelo tipo de gabinete ou por ter bateria).</summary>
    public static bool EhPortatil()
    {
        try
        {
            int[] portateis = [8, 9, 10, 11, 12, 14, 18, 21, 30, 31, 32];
            var gabinete = Wmi("SELECT ChassisTypes FROM Win32_SystemEnclosure")
                .SelectMany(g => g["ChassisTypes"] as ushort[] ?? []).Select(t => (int)t);
            return gabinete.Any(portateis.Contains) || Wmi("SELECT Name FROM Win32_Battery").Count > 0;
        }
        catch { return false; }
    }

    // ---------- Memória ----------

    private static IEnumerable<Diagnostico> Memoria()
    {
        var pentes = Wmi("SELECT Capacity, Speed, ConfiguredClockSpeed, SMBIOSMemoryType, BankLabel, DeviceLocator FROM Win32_PhysicalMemory");
        if (pentes.Count == 0) yield break;

        var totalGb = pentes.Sum(p => Numero(p["Capacity"])) / 1024.0 / 1024 / 1024;
        var tipoNum = (int)Numero(pentes[0]["SMBIOSMemoryType"]);
        var tipo = tipoNum switch { 24 => "DDR3", 26 => "DDR4", 34 => "DDR5", _ => "" };
        var configurada = (int)pentes.Min(p => Numero(p["ConfiguredClockSpeed"]));
        var nominal = (int)pentes.Max(p => Numero(p["Speed"]));
        var portatil = EhPortatil();
        var resumo = $"{totalGb:0} GB {tipo} a {configurada} MHz, {pentes.Count} pente(s)".Replace("  ", " ");

        // 1) Velocidade. O Windows não informa a velocidade do XMP, por isso a regra é:
        //    rodando abaixo do que o próprio pente informa = certeza; na velocidade padrão do DDR4/DDR5 = provável.
        if (nominal > configurada && configurada > 0)
        {
            yield return new("Memória", $"Memória rodando a {configurada} de {nominal} MHz", Situacao.Atencao,
                $"{resumo}. O pente informa {nominal} MHz, mas está configurado mais baixo. Na BIOS, ative o perfil XMP (Intel) ou DOCP/EXPO (AMD).");
        }
        else if ((tipo == "DDR4" && configurada is > 0 and <= 2666) || (tipo == "DDR5" && configurada is > 0 and <= 4800))
        {
            var xmp = tipo == "DDR4" ? "3000 a 3600" : "5600 a 6400";
            yield return portatil
                ? new("Memória", $"Memória na velocidade padrão ({configurada} MHz)", Situacao.Info,
                    $"{resumo}. Em notebook a velocidade costuma ser fixa pelo fabricante.")
                : new("Memória", $"Memória provavelmente sem XMP ({configurada} MHz)", Situacao.Atencao,
                    $"{resumo}. Pentes {tipo} de PC costumam aguentar {xmp} MHz com o perfil XMP (Intel) ou DOCP/EXPO (AMD) ligado na BIOS. " +
                    "Confira a etiqueta do pente: se ela mostrar mais que isso, ative o perfil na BIOS.");
        }

        // 2) Canais: um pente só, ou todos no mesmo canal, deixam a memória com metade da banda
        var canais = pentes.Select(p => Canal($"{p["BankLabel"]} {p["DeviceLocator"]}")).ToList();
        if (pentes.Count == 1)
        {
            yield return new("Memória", "Memória em canal único (um pente só)", Situacao.Atencao,
                $"{resumo}. Com dois pentes iguais (canal duplo) a memória ganha o dobro de banda: em jogos e com vídeo integrado o ganho é grande." +
                (portatil ? " Confira se o notebook tem um segundo slot livre." : ""));
        }
        else if (canais.All(c => c != null) && canais.Distinct().Count() == 1)
        {
            yield return new("Memória", "Pentes no mesmo canal", Situacao.Atencao,
                $"{resumo}, todos no canal {canais[0]}. Mude um dos pentes de slot conforme o manual da placa-mãe (normalmente A2 e B2) para ligar o canal duplo.");
        }
        else
        {
            yield return new("Memória", "Memória", Situacao.Ok, $"{resumo}, em canal duplo.");
        }

        // 3) Pentes de tamanhos diferentes funcionam, mas parte da memória pode ficar em canal único
        if (pentes.Select(p => Numero(p["Capacity"])).Distinct().Count() > 1)
            yield return new("Memória", "Pentes de tamanhos diferentes", Situacao.Info,
                "Funciona, mas a parte que sobra do pente maior trabalha em canal único. Para o máximo, use pentes iguais.");
    }

    /// <summary>Lê o canal do rótulo do slot: "P0 CHANNEL A", "ChannelB-DIMM0", "DIMM_A1"...</summary>
    private static string? Canal(string rotulo)
    {
        var m = Regex.Match(rotulo, @"CHANNEL\s*-?\s*([A-H])\b|Channel([A-H])", RegexOptions.IgnoreCase);
        if (!m.Success) m = Regex.Match(rotulo, @"DIMM[_\s]?([A-H])\d", RegexOptions.IgnoreCase);
        return m.Success ? (m.Groups[1].Value + m.Groups[2].Value).ToUpperInvariant() : null;
    }

    // ---------- Monitores ----------

    private static IEnumerable<Diagnostico> MonitoresDiag()
    {
        foreach (var m in Monitores.Listar())
        {
            // Diferença pequena (59 x 60 Hz) é arredondamento, não problema
            if (m.HzMaximo - m.HzAtual >= 5)
                yield return new("Monitor", $"{m.Nome} a {m.HzAtual} Hz, mas aceita {m.HzMaximo} Hz", Situacao.Atencao,
                    $"Resolução {m.Resolucao}. Com {m.HzMaximo} Hz a imagem fica bem mais fluida (mouse, rolagem e jogos). " +
                    "Se a troca falhar, o cabo pode ser o limite: HDMI antigo costuma travar em 60 Hz; prefira DisplayPort.",
                    Acao: $"Usar {m.HzMaximo} Hz", Alvo: m.Dispositivo, Valor: m.HzMaximo);
            else
                yield return new("Monitor", m.Nome, Situacao.Ok, $"{m.Resolucao} a {m.HzAtual} Hz (o máximo nesta resolução).");
        }
    }

    // ---------- Discos ----------

    private static async Task<List<Diagnostico>> DiscosAsync()
    {
        // Contadores de confiabilidade (SMART "traduzido" pelo Windows): temperatura, desgaste, horas, erros
        var r = await Sistema.PowerShellAsync(
            "$l = Get-PhysicalDisk | ForEach-Object { $c = $_ | Get-StorageReliabilityCounter -ErrorAction SilentlyContinue; " +
            "[pscustomobject]@{ Nome = $_.FriendlyName; Tipo = [string]$_.MediaType; Bus = [string]$_.BusType; Saude = [string]$_.HealthStatus; " +
            "Temp = $c.Temperature; Desgaste = $c.Wear; Horas = $c.PowerOnHours; Erros = $c.ReadErrorsUncorrected } }; " +
            "ConvertTo-Json -InputObject @($l) -Compress");
        var lista = new List<Diagnostico>();
        if (!r.Sucesso || r.Saida.Trim().Length == 0) return lista;

        using var json = JsonDocument.Parse(r.Saida.Trim());
        foreach (var d in json.RootElement.EnumerateArray())
        {
            string Txt(string campo) => d.TryGetProperty(campo, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            long? Num(string campo) => d.TryGetProperty(campo, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : null;

            var nome = Txt("Nome");
            var hd = Txt("Tipo") == "HDD";
            var tipo = hd ? "HD" : Txt("Bus") == "NVMe" ? "SSD NVMe" : Txt("Tipo") == "SSD" ? "SSD" : "Disco";
            long? temp = Num("Temp") is long t && t > 0 ? t : null;   // 0 = o disco não informa
            var desgaste = Num("Desgaste");
            var horas = Num("Horas");
            var erros = Num("Erros") ?? 0;

            var partes = new List<string> { tipo };
            if (temp != null) partes.Add($"{temp} °C");
            if (!hd && desgaste != null) partes.Add($"desgaste {desgaste}%");
            if (horas is > 0) partes.Add($"{horas:N0} h ligado");
            var resumo = string.Join(" · ", partes);

            var limiteTemp = hd ? 55 : 70;
            var problemas = new List<(Situacao S, string Texto)>();
            switch (Txt("Saude"))
            {
                case "Unhealthy": problemas.Add((Situacao.Problema, "o próprio disco informou falha")); break;
                case "Warning": problemas.Add((Situacao.Atencao, "o próprio disco informou alerta")); break;
            }
            if (erros > 0) problemas.Add((Situacao.Problema, $"{erros} erro(s) de leitura que não puderam ser corrigidos"));
            if (desgaste >= 95) problemas.Add((Situacao.Problema, $"vida útil quase no fim ({desgaste}% usada)"));
            else if (desgaste >= 80) problemas.Add((Situacao.Atencao, $"{desgaste}% da vida útil já usada"));
            if (temp > limiteTemp) problemas.Add((Situacao.Atencao, $"temperatura alta ({temp} °C; o normal é até {limiteTemp} °C)"));

            if (problemas.Count == 0)
            {
                lista.Add(new("Disco", nome, Situacao.Ok, resumo));
                continue;
            }

            var pior = problemas.Max(p => p.S);
            var conselho = pior == Situacao.Problema
                ? " Faça backup dos arquivos importantes agora e programe a troca do disco."
                : temp > limiteTemp && problemas.Count == 1
                    ? " Melhore a ventilação do gabinete (ou um dissipador no NVMe)."
                    : " Acompanhe e mantenha backup em dia.";
            var todos = string.Join("; ", problemas.Select(p => p.Texto));
            lista.Add(new("Disco", $"{nome}: {problemas[0].Texto}", pior,
                $"{resumo}. {char.ToUpper(todos[0])}{todos[1..]}.{conselho}"));
        }
        return lista;
    }

    // ---------- Placa de vídeo ----------

    private static IEnumerable<Diagnostico> PlacaDeVideo()
    {
        foreach (var p in Wmi("SELECT Name, DriverVersion, DriverDate FROM Win32_VideoController"))
        {
            var nome = p["Name"]?.ToString()?.Trim() ?? "";
            if (nome.Length == 0 || nome.Contains("Remote", StringComparison.OrdinalIgnoreCase) ||
                nome.Contains("Virtual", StringComparison.OrdinalIgnoreCase) || nome.Contains("Parsec", StringComparison.OrdinalIgnoreCase))
                continue;   // adaptadores de acesso remoto não têm "driver do fabricante"

            if (nome.Contains("Basic Display", StringComparison.OrdinalIgnoreCase) || nome.Contains("Vídeo Básico", StringComparison.OrdinalIgnoreCase))
            {
                yield return new("Placa de vídeo", "Placa de vídeo sem driver", Situacao.Problema,
                    $"O Windows está usando o \"{nome}\": sem aceleração, jogos e vídeos ficam lentos. Instale o driver do fabricante da placa.");
                continue;
            }

            DateTime? data = null;
            try { if (p["DriverDate"] is string d && d.Length > 0) data = ManagementDateTimeConverter.ToDateTime(d); } catch { }
            var versao = p["DriverVersion"]?.ToString() ?? "";
            var link = LinkDoFabricante(nome);

            if (data is { } quando && quando < DateTime.Now.AddMonths(-12))
            {
                var meses = (int)((DateTime.Now - quando).TotalDays / 30.4);
                yield return new("Placa de vídeo", $"Driver de vídeo com {meses / 12} ano(s)", Situacao.Atencao,
                    $"{nome}, driver {versao} de {quando:dd/MM/yyyy}. Drivers novos corrigem travamentos e melhoram o desempenho em jogos recentes.",
                    Link: link);
            }
            else
            {
                yield return new("Placa de vídeo", nome, Situacao.Ok,
                    data is { } d2 ? $"Driver {versao} de {d2:dd/MM/yyyy}." : $"Driver {versao}.", Link: link);
            }
        }
    }

    private static string? LinkDoFabricante(string placa)
    {
        if (placa.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase)) return "https://www.nvidia.com/pt-br/drivers/";
        if (placa.Contains("AMD", StringComparison.OrdinalIgnoreCase) || placa.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
            return "https://www.amd.com/pt/support/download/drivers.html";
        if (placa.Contains("Intel", StringComparison.OrdinalIgnoreCase)) return "https://www.intel.com.br/content/www/br/pt/support/detect.html";
        return null;
    }
}
