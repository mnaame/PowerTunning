using System.Globalization;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace PowerTuning.Core;

/// <summary>Resultado da conferência dos requisitos de hardware do Windows 11.</summary>
/// <param name="Faltando">O que impede a atualização, já em texto para o técnico (vazio = nada).</param>
/// <param name="Processador">True = compatível, false = não, null = não deu para saber pelo nome.</param>
/// <param name="ProcessadorConfirmado">True quando o veredito veio do próprio Windows; false = regra pelo nome (provável).</param>
public record CompatibilidadeWindows11(List<string> Faltando, bool? Processador, bool ProcessadorConfirmado)
{
    public bool Compativel => Faltando.Count == 0 && Processador != false;
}

/// <summary>
/// Verificações do Windows em si (não de uma peça): reinício pendente, versão sem suporte e
/// compatibilidade com o Windows 11, tempo sem reiniciar, memória virtual desligada, TRIM e discos cheios.
/// Tudo aqui é só leitura (registro, WMI e funções do Windows): nada é alterado.
/// Os resultados aparecem na tela Hardware, no painel "Pontos de atenção" do Início e, os de
/// atenção, nas recomendações do relatório do atendimento.
/// </summary>
public static class SaudeSistema
{
    private const string VersaoAtual = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
    private static readonly CultureInfo Portugues = new("pt-BR");

    public static List<Diagnostico> Verificar()
    {
        var lista = new List<Diagnostico>();
        Tentar(lista, "reinício pendente", ReinicioPendente);
        Tentar(lista, "suporte do Windows", SuporteDoWindows);
        Tentar(lista, "tempo sem reiniciar", TempoSemReiniciar);
        Tentar(lista, "memória virtual", MemoriaVirtual);
        Tentar(lista, "TRIM", Trim);
        Tentar(lista, "otimização agendada", OtimizacaoAgendada);
        Tentar(lista, "espaço em disco", EspacoEmDisco);
        return lista;
    }

    private static void Tentar(List<Diagnostico> lista, string nome, Func<IEnumerable<Diagnostico>> verificacao)
    {
        try { lista.AddRange(verificacao()); }
        catch (Exception ex) { Log.Erro($"Saúde do sistema ({nome}): {ex.Message}"); }
    }

    // ---------- Reinício pendente ----------

    /// <summary>
    /// Por que o Windows está esperando um reinício (lista vazia = não está). São as duas chaves que o
    /// próprio Windows cria: a do Windows Update e a do instalador de componentes (CBS).
    /// A lista "PendingFileRenameOperations" ficou de fora de propósito: navegadores e antivírus
    /// escrevem nela o tempo todo, e ela daria alarme falso em quase todo PC.
    /// </summary>
    public static List<string> MotivosDeReinicio()
    {
        var motivos = new List<string>();
        if (Registro.ChaveExiste(Raiz.HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired"))
            motivos.Add("o Windows Update instalou atualizações");
        if (Registro.ChaveExiste(Raiz.HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending"))
            motivos.Add("há componentes do Windows para terminar de instalar");
        return motivos;
    }

    private static IEnumerable<Diagnostico> ReinicioPendente()
    {
        var motivos = MotivosDeReinicio();
        if (motivos.Count == 0) yield break;

        yield return new("Windows", "Reinício pendente", Situacao.Atencao,
            $"O Windows espera um reinício porque {string.Join(" e ", motivos)}. Enquanto isso, o SFC e o DISM podem falhar, " +
            "instaladores podem recusar e o PC pode ficar mais lento. Salve o que estiver aberto e reinicie antes de medir ou reparar.");
    }

    // ---------- Suporte do Windows ----------

    /// <summary>Uma versão do Windows 11 e as datas em que ela sai de suporte (calendário publicado pela Microsoft).</summary>
    /// <param name="FimComum">Edições Home e Pro: 24 meses.</param>
    /// <param name="FimEmpresa">Edições Enterprise e Education: 36 meses.</param>
    private record VersaoDoWindows11(int Build, string Nome, DateTime FimComum, DateTime FimEmpresa);

    // Versões conhecidas até a v0.9 do app. Uma versão nova entra aqui com uma linha;
    // build que não está na tabela simplesmente não gera aviso.
    private static readonly VersaoDoWindows11[] VersoesDoWindows11 =
    [
        new(22000, "21H2", new(2023, 10, 10), new(2024, 10, 8)),
        new(22621, "22H2", new(2024, 10, 8), new(2025, 10, 14)),
        new(22631, "23H2", new(2025, 11, 11), new(2026, 11, 10)),
        new(26100, "24H2", new(2026, 10, 13), new(2027, 10, 12)),
        new(26200, "25H2", new(2027, 10, 12), new(2028, 10, 10)),
    ];

    private static readonly DateTime FimDoWindows10 = new(2025, 10, 14);

    private static IEnumerable<Diagnostico> SuporteDoWindows()
    {
        var build = int.TryParse(Registro.Ler(Raiz.HKLM, VersaoAtual, "CurrentBuild").Valor?.ToString(), out var b) ? b : 0;
        var edicao = Registro.Ler(Raiz.HKLM, VersaoAtual, "EditionID").Valor?.ToString() ?? "";
        if (AvaliarSuporte(build, edicao, DateTime.Today) is { } diagnostico) yield return diagnostico;
    }

    /// <summary>
    /// Diz se esta versão do Windows ainda recebe correções. Recebe o build, a edição e a data de hoje
    /// por parâmetro (em vez de ler do PC) para poder ser testada com qualquer combinação.
    /// </summary>
    public static Diagnostico? AvaliarSuporte(int build, string edicao, DateTime hoje)
    {
        if (build <= 0) return null;

        // ----- Windows 10 -----
        if (build < 22000)
        {
            // LTSC ("EnterpriseS", "IoTEnterpriseS"): edição de longo prazo, com calendário próprio
            if (Regex.IsMatch(edicao, "EnterpriseS", RegexOptions.IgnoreCase))
                return new("Windows", "Windows 10 LTSC", Situacao.Info,
                    "As edições LTSC seguem um calendário de suporte próprio, diferente do Windows 10 comum. Confira a data da versão instalada no site da Microsoft.");

            if (hoje.Date <= FimDoWindows10) return null;

            var c = ConferirWindows11();
            var faltas = new List<string>(c.Faltando);
            if (c.Processador == false)
                faltas.Add(c.ProcessadorConfirmado
                    ? "processador da lista de compatíveis da Microsoft"
                    : "processador mais novo (este parece anterior ao mínimo: Intel de 8ª geração ou AMD Ryzen 2000)");

            string veredito;
            if (faltas.Count == 0)
            {
                veredito = "Este PC atende aos requisitos do Windows 11 (TPM 2.0, UEFI, memória e disco): a atualização é gratuita, " +
                           "pelo Windows Update ou pelo Assistente de Instalação do Windows 11, e mantém arquivos e programas." +
                           (c.ProcessadorConfirmado ? ""
                               : c.Processador == true
                                   ? " O processador parece estar na lista de compatíveis; confirme no app Verificação de Integridade do PC, da Microsoft."
                                   : " Só falta confirmar o processador no app Verificação de Integridade do PC, da Microsoft.");
            }
            else
            {
                var soBios = c.Processador != false && c.Faltando.All(f => f.StartsWith("TPM") || f.StartsWith("inicialização UEFI"));
                veredito = $"Para o Windows 11 falta: {string.Join("; ", faltas)}." +
                           (soBios
                               ? " São itens que normalmente se resolvem na BIOS, sem trocar peça."
                               : " Como é limite do equipamento, as saídas são trocar o PC ou seguir no Windows 10 com antivírus em dia, navegador atualizado e backup.");
            }

            return new("Windows", $"Windows 10 sem suporte desde {MesEAno(FimDoWindows10)}", Situacao.Atencao,
                "O Windows 10 não recebe mais correções de segurança (só com o programa pago de atualizações estendidas, o ESU). " + veredito,
                Link: faltas.Count == 0 ? "ms-settings:windowsupdate" : "https://www.microsoft.com/pt-br/windows/windows-11-specifications",
                TextoLink: faltas.Count == 0 ? "Windows Update" : "Requisitos do Windows 11");
        }

        // ----- Windows 11 -----
        var versao = VersoesDoWindows11.FirstOrDefault(v => v.Build == build);
        if (versao == null) return null;

        var empresa = edicao.StartsWith("Enterprise", StringComparison.OrdinalIgnoreCase) ||
                      edicao.Equals("Education", StringComparison.OrdinalIgnoreCase) ||
                      edicao.StartsWith("IoTEnterprise", StringComparison.OrdinalIgnoreCase);
        var fim = empresa ? versao.FimEmpresa : versao.FimComum;

        if (hoje.Date > fim)
            return new("Windows", $"Windows 11 {versao.Nome} sem suporte desde {MesEAno(fim)}", Situacao.Atencao,
                "Esta versão não recebe mais correções de segurança. Atualize para a versão atual em Configurações > Windows Update: " +
                "é gratuito e mantém arquivos e programas.",
                Link: "ms-settings:windowsupdate", TextoLink: "Windows Update");

        if ((fim - hoje.Date).TotalDays <= 90)
            return new("Windows", $"Windows 11 {versao.Nome}: o suporte acaba em {MesEAno(fim)}", Situacao.Info,
                "Programe a atualização para a versão seguinte pelo Windows Update antes dessa data.",
                Link: "ms-settings:windowsupdate", TextoLink: "Windows Update");

        return new("Windows", $"Windows 11 {versao.Nome}", Situacao.Ok, $"Versão com suporte da Microsoft até {MesEAno(fim)}.");
    }

    private static string MesEAno(DateTime data) => data.ToString("MMMM 'de' yyyy", Portugues);

    // ---------- Compatibilidade com o Windows 11 ----------

    /// <summary>
    /// Confere os requisitos do Windows 11 neste PC. TPM, UEFI, memória e disco são medidos na hora.
    /// O processador não dá para medir (é uma lista da Microsoft): usamos o veredito que o próprio
    /// Windows grava no registro e, se ele não existir, uma regra pelo nome do processador.
    /// </summary>
    public static CompatibilidadeWindows11 ConferirWindows11()
    {
        var faltando = new List<string>();
        if (!TemTpm2()) faltando.Add("TPM 2.0 (pode estar só desligado na BIOS: procure por fTPM, PTT ou Security Device)");
        if (!FirmwareUefi()) faltando.Add("inicialização UEFI com Secure Boot (o Windows está instalado em modo BIOS/legado)");

        var ramGb = SistemaInfo.Memoria().Total / 1024.0 / 1024 / 1024;
        if (ramGb < 3.7) faltando.Add($"4 GB de memória RAM (tem {ramGb:0.#} GB)"); // 3,7: parte da RAM fica reservada para o vídeo integrado

        var disco = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
        if (disco.TotalSize < 60L * 1024 * 1024 * 1024) faltando.Add($"disco de 64 GB (o do Windows tem {Formato.Bytes(disco.TotalSize)})");

        if (MotivosDoAvaliador() is { } motivos)
            return new(faltando, !motivos.Any(m => m.Contains("cpu", StringComparison.OrdinalIgnoreCase)), true);

        return new(faltando, ProcessadorCompativelPeloNome(SistemaInfo.NomeProcessador()), false);
    }

    /// <summary>
    /// O que o avaliador de compatibilidade do Windows gravou como impedimento ("RedReason") para a
    /// versão mais nova que ele avaliou. "None" = nada impede. Devolve null quando a chave não existe
    /// (o avaliador nunca rodou, ou a telemetria está desligada).
    /// </summary>
    private static List<string>? MotivosDoAvaliador()
    {
        using var raiz = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var chave = raiz.OpenSubKey(VersaoAtual + @"\AppCompatFlags\TargetVersionUpgradeExperienceIndicators");
        if (chave == null) return null;

        // Subchaves como CO21H2, NI22H2, GE24H2: vale a mais nova (ordena pelo ano e semestre)
        var maisNova = chave.GetSubKeyNames()
            .Where(n => Regex.IsMatch(n, @"^[A-Z]{2}\d{2}H\d$"))
            .OrderByDescending(n => n[2..])
            .FirstOrDefault();
        if (maisNova == null) return null;

        using var sub = chave.OpenSubKey(maisNova);
        var texto = sub?.GetValue("RedReason") switch
        {
            string s => s,
            string[] linhas => string.Join(" ", linhas),
            _ => null,
        };
        return string.IsNullOrWhiteSpace(texto)
            ? null
            : texto.Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    /// <summary>
    /// Regra pelo nome: Intel a partir da 8ª geração e AMD a partir do Ryzen 2000 (fora os 2000 com
    /// vídeo integrado e os de notebook, que ainda são da 1ª geração). É uma aproximação da lista da
    /// Microsoft, não a lista: por isso a tela fala em "parece" e manda confirmar.
    /// Devolve null quando o nome não permite concluir (Xeon, EPYC, processadores raros).
    /// </summary>
    public static bool? ProcessadorCompativelPeloNome(string nome)
    {
        // ----- Intel -----
        if (nome.Contains("Intel", StringComparison.OrdinalIgnoreCase))
        {
            if (Regex.IsMatch(nome, @"Core\(TM\)\s+Ultra|Core\(TM\)\s+[3579]\s+\d{3}", RegexOptions.IgnoreCase)) return true; // nomes novos (2023+)
            if (Regex.IsMatch(nome, @"\bN\d{2,3}\b")) return true;                                                           // N95, N100, N200

            var core = Regex.Match(nome, @"i[3579]-(\d{3,5})([A-Z]*)", RegexOptions.IgnoreCase);
            if (core.Success)
            {
                var numero = core.Groups[1].Value;
                if (numero.Length == 3) return false;                       // 1ª geração: i5-750, i7-920
                if (numero.Length == 5) return true;                        // 10ª em diante: i5-10400, i7-12700
                if (numero[0] == '1') return true;                          // notebooks da 10ª à 13ª: i5-1035G1, i7-1165G7, i5-1235U
                if (numero[0] == '7')                                       // 7ª geração: só as exceções da lista (i7-7820HQ e a linha X)
                {
                    var sufixo = core.Groups[2].Value.ToUpperInvariant();
                    return (numero == "7820" && sufixo.StartsWith("HQ")) || sufixo == "X";
                }
                return numero[0] is '8' or '9';
            }

            // Celeron e Pentium: N/J 4000 em diante (Gemini Lake) e G4900 em diante
            var economico = Regex.Match(nome, @"(?:Celeron|Pentium).*?\b([NJG])(\d{4})", RegexOptions.IgnoreCase);
            if (economico.Success)
            {
                var numero = int.Parse(economico.Groups[2].Value);
                return economico.Groups[1].Value.ToUpperInvariant() == "G" ? numero >= 4900 : numero >= 4000;
            }
            if (Regex.IsMatch(nome, @"Core\(TM\)2|Pentium\(R\) (?:4|D|Dual)|Atom", RegexOptions.IgnoreCase)) return false;
            return null;
        }

        // ----- AMD -----
        if (nome.Contains("AMD", StringComparison.OrdinalIgnoreCase))
        {
            if (nome.Contains("Ryzen AI", StringComparison.OrdinalIgnoreCase)) return true;

            var ryzen = Regex.Match(nome, @"Ryzen.*?\b(\d{4})([A-Z]*)", RegexOptions.IgnoreCase);
            if (ryzen.Success)
            {
                var numero = int.Parse(ryzen.Groups[1].Value);
                if (numero >= 3000) return true;
                if (numero < 2000) return false;
                // Série 2000: os de mesa sem vídeo (2600, 2700X, 2300X) entram; 2200G/2400G e os de notebook (U/H) não
                var sufixo = ryzen.Groups[2].Value.ToUpperInvariant();
                return sufixo is "" or "X" or "E";
            }

            var athlon = Regex.Match(nome, @"Athlon.*?\b(\d{3,4})", RegexOptions.IgnoreCase);
            if (athlon.Success)
            {
                var numero = int.Parse(athlon.Groups[1].Value);
                return numero is >= 300 and <= 399 or >= 3000;             // 300GE, 3000G, Gold 3150U...
            }
            if (Regex.IsMatch(nome, @"\b(?:FX|Phenom|Sempron|A\d{1,2}-|E[12]-)", RegexOptions.IgnoreCase)) return false;
            return null;
        }

        return null;
    }

    private static bool TemTpm2()
    {
        try
        {
            using var busca = new ManagementObjectSearcher(@"root\cimv2\Security\MicrosoftTpm", "SELECT SpecVersion FROM Win32_Tpm");
            // SpecVersion vem como "2.0, 0, 1.38": o primeiro número é a versão do TPM
            return busca.Get().Cast<ManagementBaseObject>()
                .Any(t => (t["SpecVersion"]?.ToString() ?? "").TrimStart().StartsWith("2.", StringComparison.Ordinal));
        }
        catch (Exception ex)
        {
            Log.Info($"TPM pelo WMI indisponível: {ex.Message}");
            return false;
        }
    }

    // Função nativa do Windows que diz como o PC deu boot: 1 = BIOS (legado), 2 = UEFI
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFirmwareType(out uint tipo);

    private static bool FirmwareUefi() => GetFirmwareType(out var tipo) && tipo == 2;

    // ---------- Tempo sem reiniciar ----------

    private static IEnumerable<Diagnostico> TempoSemReiniciar()
    {
        var dias = TimeSpan.FromMilliseconds(Environment.TickCount64).TotalDays;
        if (dias < 7) yield break;

        var hiberboot = Registro.Ler(Raiz.HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled");
        var inicioRapido = hiberboot.Existe && Registro.Formatar(hiberboot.Valor) == "1";

        yield return new("Windows", $"Windows sem reiniciar há {dias:0} dias", dias >= 14 ? Situacao.Atencao : Situacao.Info,
            (inicioRapido
                ? "Com a inicialização rápida ligada, \"Desligar\" só hiberna o núcleo do Windows: drivers e atualizações não recarregam de verdade. "
                : "") +
            "Reiniciar de vez em quando limpa lentidão e travadinhas acumuladas. Use \"Reiniciar\" em vez de \"Desligar\"" +
            (inicioRapido ? ", ou ligue o ajuste \"Desligar a inicialização rápida\" em Otimizar > Energia." : "."));
    }

    // ---------- Memória virtual ----------

    private static IEnumerable<Diagnostico> MemoriaVirtual()
    {
        // Desligada à mão = a lista de arquivos de paginação está vazia E nenhum está em uso agora
        var configurados = Registro.Ler(Raiz.HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "PagingFiles").Valor as string[];
        if (configurados != null && configurados.Any(l => !string.IsNullOrWhiteSpace(l))) yield break;

        using var busca = new ManagementObjectSearcher("SELECT AllocatedBaseSize FROM Win32_PageFileUsage");
        if (busca.Get().Count > 0) yield break;

        yield return new("Memória virtual", "Memória virtual desligada", Situacao.Atencao,
            "Não há arquivo de paginação. Quando a memória RAM acaba, os programas fecham sozinhos (\"memória insuficiente\") e o Windows não consegue " +
            "gravar o despejo de uma tela azul. Volte para \"Gerenciar automaticamente\" em Opções de desempenho > Avançado > Memória virtual.",
            Link: "SystemPropertiesPerformance.exe", TextoLink: "Opções de desempenho");
    }

    // ---------- TRIM ----------

    private static IEnumerable<Diagnostico> Trim()
    {
        // O mesmo valor que o comando "fsutil behavior query DisableDeleteNotify" mostra: 1 = TRIM desligado
        var valor = Registro.Ler(Raiz.HKLM, @"SYSTEM\CurrentControlSet\Control\FileSystem", "DisableDeleteNotification");
        if (!valor.Existe || Registro.Formatar(valor.Valor) != "1" || !TemSsd()) yield break;

        yield return new("Disco", "TRIM desligado", Situacao.Atencao,
            "O TRIM avisa o SSD quais blocos ficaram livres. Com ele desligado, o SSD vai perdendo velocidade de gravação. " +
            "Para religar, rode num Prompt de Comando como administrador: fsutil behavior set DisableDeleteNotify 0");
    }

    private static bool TemSsd()
    {
        using var busca = new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage", "SELECT MediaType FROM MSFT_PhysicalDisk");
        return busca.Get().Cast<ManagementBaseObject>().Any(d => Convert.ToInt32(d["MediaType"]) == 4); // 4 = SSD
    }

    // ---------- Otimização agendada das unidades ----------

    /// <summary>
    /// A tarefa "ScheduledDefrag" do Agendador é quem faz, toda semana, o TRIM do SSD e a desfragmentação
    /// do HD. "Otimizadores" costumam desativá-la, e o SSD vai perdendo velocidade de gravação sem ninguém notar.
    /// </summary>
    private static IEnumerable<Diagnostico> OtimizacaoAgendada()
    {
        if (!TarefaDesativada(@"\Microsoft\Windows\Defrag", "ScheduledDefrag")) yield break;

        yield return new("Otimização de unidades", "Otimização automática das unidades desligada", Situacao.Atencao,
            "A tarefa do Windows que faz o TRIM do SSD (e desfragmenta o HD) toda semana está desativada, coisa comum depois de " +
            "programas \"otimizadores\". Rode \"Otimizar unidade C: agora\" na tela Reparo e religue o agendamento em " +
            "Otimizar unidades > Alterar configurações > Executar de acordo com um agendamento.",
            Link: "dfrgui.exe", TextoLink: "Otimizar unidades");
    }

    /// <summary>
    /// Lê se uma tarefa agendada está desativada pela API COM do Agendador (a mesma do taskschd.msc).
    /// O "schtasks /query" serviria, mas a saída dele muda com o idioma ("Desabilitado"/"Disabled").
    /// "dynamic" deixa chamar os métodos do objeto COM pelo nome, sem gerar uma biblioteca de tipos.
    /// </summary>
    private static bool TarefaDesativada(string pasta, string nome)
    {
        var tipo = Type.GetTypeFromProgID("Schedule.Service");
        if (tipo == null) return false;

        dynamic? servico = null;
        try
        {
            servico = Activator.CreateInstance(tipo)!;
            servico.Connect();
            dynamic tarefa = servico.GetFolder(pasta).GetTask(nome);
            return !(bool)tarefa.Enabled;
        }
        // Tarefa que não existe (Windows modificado ou versão sem ela): nada a apontar
        catch (Exception ex) when (ex is COMException or FileNotFoundException or DirectoryNotFoundException)
        {
            return false;
        }
        finally
        {
            if (servico != null) Marshal.FinalReleaseComObject(servico);
        }
    }

    // ---------- Espaço em disco ----------

    private static List<Diagnostico> EspacoEmDisco()
    {
        var lista = new List<Diagnostico>();
        var doSistema = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";

        foreach (var unidade in DriveInfo.GetDrives())
        {
            try
            {
                // Partições pequenas com letra (recuperação, EFI) vivem cheias e não são problema
                if (!unidade.IsReady || unidade.DriveType != DriveType.Fixed || unidade.TotalSize < 8L * 1024 * 1024 * 1024) continue;

                var livre = 100.0 * unidade.AvailableFreeSpace / unidade.TotalSize;
                var ehDoSistema = unidade.Name.Equals(doSistema, StringComparison.OrdinalIgnoreCase);
                if (livre >= (ehDoSistema ? 15 : 10)) continue;

                var letra = unidade.Name.TrimEnd('\\');
                lista.Add(new("Espaço em disco", $"Disco {letra} quase cheio: {livre:0}% livre", livre < 5 ? Situacao.Problema : Situacao.Atencao,
                    $"{Formato.Bytes(unidade.AvailableFreeSpace)} livres de {Formato.Bytes(unidade.TotalSize)}. " +
                    (ehDoSistema
                        ? "Com pouco espaço o Windows não consegue se atualizar e fica lento. Use a tela Limpeza e \"O que ocupa o disco\" para achar o que pesa."
                        : "Mova arquivos para outro disco, ou use \"O que ocupa o disco\" na tela Limpeza para achar o que pesa."),
                    // O relatório já tem uma recomendação própria para o disco do Windows: não repete
                    ForaDoRelatorio: ehDoSistema));
            }
            catch (Exception ex)
            {
                Log.Erro($"Espaço em {unidade.Name}: {ex.Message}");
            }
        }
        return lista;
    }
}
