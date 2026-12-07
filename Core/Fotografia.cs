using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Management;
using System.ServiceProcess;
using System.Xml.Linq;
using PowerTuning.Ajustes;

namespace PowerTuning.Core;

/// <summary>Um disco físico e a saúde que o próprio Windows informa (o mesmo do Get-PhysicalDisk).</summary>
public class SaudeDisco
{
    public string Nome { get; set; } = "";
    public string Tipo { get; set; } = "";   // SSD, HD ou vazio
    public string Saude { get; set; } = "";  // OK, Atenção, Falha ou Desconhecida
}

/// <summary>
/// "Raio-X" do PC num momento: o que o relatório compara entre ANTES e DEPOIS.
/// Propriedades com { get; set; } para virar JSON. Os campos "?" ficam vazios
/// quando não deu para medir (ex.: VM sem log de boot).
/// </summary>
public class Fotografia
{
    public DateTime Data { get; set; }

    // Identificação
    public string Windows { get; set; } = "";
    public string Processador { get; set; } = "";
    public string PlacaDeVideo { get; set; } = "";
    public long RamTotalBytes { get; set; }

    // Boot (do log de eventos do Windows)
    public double? BootSegundos { get; set; }
    public DateTime? BootData { get; set; }

    /// <summary>
    /// True se a medida é do boot atual. O Windows só grava o tempo de boot num boot COMPLETO;
    /// com a inicialização rápida ligada, "Desligar" não conta, e a última medida pode ter meses.
    /// </summary>
    public bool BootRecente { get; set; }

    // Uso no momento
    public uint RamUsoPercentual { get; set; }
    public long RamEmUsoBytes { get; set; }
    public int Processos { get; set; }
    public int Servicos { get; set; }
    public int ServicosRodando { get; set; }

    // Inicialização
    public int InicializacaoAtivos { get; set; }
    public int InicializacaoTotal { get; set; }

    // Disco
    public long DiscoLivreBytes { get; set; }
    public long DiscoTotalBytes { get; set; }
    public long LixoBytes { get; set; }
    public List<SaudeDisco> Discos { get; set; } = [];
    public string DiscoDoWindows { get; set; } = ""; // SSD, HD ou vazio (não informado)

    // Segurança
    public int SegurancaOk { get; set; }
    public int SegurancaTotal { get; set; }
    public List<string> SegurancaAtencao { get; set; } = [];

    // Velocidade do C: (teste de 256 MB). 0 = não medido (fotografias antigas ou pouco espaço livre)
    public double DiscoLeituraMBs { get; set; }
    public double DiscoGravacaoMBs { get; set; }

    // Processador sob carga (3 s com todos os núcleos ocupados) e o plano de energia na hora.
    // 0 / vazio = não medido (fotografias antigas). Mostra o efeito do plano de energia no clock.
    public double ClockCargaGhz { get; set; }
    public string PlanoEnergia { get; set; } = "";

    // Hardware (tela Hardware): só o que merece atenção, como "Título: detalhe com o conselho".
    // Fotografias antigas, sem este campo, leem como lista vazia.
    public List<string> HardwareAtencao { get; set; } = [];

    // Pontuação
    public int Pontuacao { get; set; }
    public string Classificacao { get; set; } = "";
    public Dictionary<string, int> Dominios { get; set; } = [];
    public int AjustesAtivos { get; set; }
    public int AjustesTotal { get; set; }

    /// <summary>
    /// Mede tudo. Cada parte tem o próprio try/catch: se uma medida falhar, as outras continuam
    /// (melhor um relatório com um "—" do que nenhum relatório).
    /// </summary>
    public static async Task<Fotografia> TirarAsync(IProgress<string>? progresso = null)
    {
        var f = new Fotografia { Data = DateTime.Now };

        await Medir(progresso, "Lendo o hardware...", () =>
        {
            f.Windows = $"{SistemaInfo.VersaoWindows()} ({SistemaInfo.BuildWindows()})";
            f.Processador = SistemaInfo.NomeProcessador();
            f.PlacaDeVideo = SistemaInfo.PlacasDeVideo();
            f.RamTotalBytes = (long)SistemaInfo.Memoria().Total;
        });

        await Medir(progresso, "Lendo o tempo do último boot...", () =>
        {
            (f.BootSegundos, f.BootData) = UltimoBoot();
            // Ligado há X ms = o Windows subiu em (agora - X). O evento é gravado minutos depois do boot.
            var ligouEm = DateTime.Now - TimeSpan.FromMilliseconds(Environment.TickCount64);
            f.BootRecente = f.BootData >= ligouEm.AddMinutes(-2);
        });

        await Medir(progresso, "Contando processos e serviços...", () =>
        {
            var (_, emUso, percentual) = SistemaInfo.Memoria();
            f.RamEmUsoBytes = (long)emUso;
            f.RamUsoPercentual = percentual;

            var processos = Process.GetProcesses();
            f.Processos = processos.Length;
            foreach (var p in processos) p.Dispose();

            var servicos = ServiceController.GetServices();
            f.Servicos = servicos.Length;
            f.ServicosRodando = servicos.Count(s => s.Status == ServiceControllerStatus.Running);
            foreach (var s in servicos) s.Dispose();
        });

        await Medir(progresso, "Lendo os programas de inicialização...", () =>
        {
            var itens = Inicializacao.Listar();
            f.InicializacaoTotal = itens.Count;
            f.InicializacaoAtivos = itens.Count(i => i.Ativo);
        });

        await Medir(progresso, "Medindo o disco e o lixo acumulado...", () =>
        {
            var sistema = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
            f.DiscoLivreBytes = sistema.TotalFreeSpace;
            f.DiscoTotalBytes = sistema.TotalSize;
            // Só os itens que a Limpeza marca por padrão: é o "lixo" que um atendimento normal limpa
            f.LixoBytes = Limpeza.CriarAlvos().Where(a => a.Selecionado).Sum(Limpeza.CalcularTamanho);
            f.Discos = SaudeDosDiscos();
            f.DiscoDoWindows = SistemaInfo.TipoDiscoDoWindows();
        });

        progresso?.Report("Conferindo a segurança...");
        try
        {
            var itens = await Seguranca.VerificarAsync();
            f.SegurancaTotal = itens.Count;
            f.SegurancaOk = itens.Count(i => i.Ok);
            f.SegurancaAtencao = itens.Where(i => !i.Ok).Select(i => $"{i.Nome}: {i.Estado}").ToList();
        }
        catch (Exception ex)
        {
            Log.Erro($"Fotografia (segurança): {ex.Message}");
        }

        progresso?.Report("Medindo o processador sob carga (3 segundos)...");
        try
        {
            f.PlanoEnergia = await ClockCpu.PlanoDeEnergiaAsync();
            f.ClockCargaGhz = await ClockCpu.MedirSobCargaAsync();
        }
        catch (Exception ex)
        {
            Log.Erro($"Fotografia (clock da CPU): {ex.Message}");
        }

        progresso?.Report("Medindo a velocidade do disco C: (256 MB)...");
        try
        {
            if (await TesteDisco.MedirAsync(Path.GetPathRoot(Environment.SystemDirectory)!, TesteDisco.TamanhoRapido) is { } v)
                (f.DiscoLeituraMBs, f.DiscoGravacaoMBs) = (v.LeituraMBs, v.GravacaoMBs);
        }
        catch (Exception ex)
        {
            Log.Erro($"Fotografia (velocidade do disco): {ex.Message}");
        }

        progresso?.Report("Conferindo memória, monitores, discos e placa de vídeo...");
        try
        {
            var discosRuins = f.Discos.Where(d => d.Saude != "OK").Select(d => d.Nome).ToHashSet(StringComparer.OrdinalIgnoreCase);
            f.HardwareAtencao = (await Hardware.VerificarAsync())
                .Where(d => d.Situacao >= Situacao.Atencao && !d.ForaDoRelatorio)
                // Disco que já informou saúde ruim tem recomendação própria no relatório; não repete
                .Where(d => !(d.Area == "Disco" && discosRuins.Any(n => d.Titulo.StartsWith(n, StringComparison.OrdinalIgnoreCase))))
                .Select(d => $"{d.Titulo}: {d.Detalhe}")
                .ToList();
        }
        catch (Exception ex)
        {
            Log.Erro($"Fotografia (hardware): {ex.Message}");
        }

        await Medir(progresso, "Calculando a pontuação de otimização...", () =>
        {
            var nota = Ajustes.Pontuacao.Calcular();
            f.Pontuacao = nota.Percentual;
            f.Classificacao = nota.Classificacao;
            f.AjustesAtivos = nota.Ativos;
            f.AjustesTotal = nota.Total;
            f.Dominios = nota.Dominios.ToDictionary(d => d.Dominio.ToString(), d => d.Percentual);
        });

        progresso?.Report("Pronto.");
        return f;
    }

    private static async Task Medir(IProgress<string>? progresso, string passo, Action medida)
    {
        progresso?.Report(passo);
        try { await Task.Run(medida); }
        catch (Exception ex) { Log.Erro($"Fotografia ({passo}) {ex.Message}"); }
    }

    /// <summary>
    /// Tempo do último boot, do jeito que o Windows mede: evento 100 do log
    /// "Diagnostics-Performance". O valor BootTime vem em milissegundos e vai do
    /// firmware entregar o controle ao Windows até a área de trabalho ficar utilizável.
    /// O Windows grava esse evento alguns minutos depois de ligar, então logo após
    /// um boot ele pode ainda não existir.
    /// </summary>
    public static (double? Segundos, DateTime? Data) UltimoBoot()
    {
        var consulta = new EventLogQuery("Microsoft-Windows-Diagnostics-Performance/Operational",
                                         PathType.LogName, "*[System[EventID=100]]")
        {
            ReverseDirection = true, // do mais novo para o mais antigo
        };

        using var leitor = new EventLogReader(consulta);
        using var evento = leitor.ReadEvent();
        if (evento == null) return (null, null);

        // Os dados do evento ficam num XML: <Data Name="BootTime">23456</Data>
        var xml = XDocument.Parse(evento.ToXml());
        var bootTime = xml.Descendants()
            .FirstOrDefault(e => e.Name.LocalName == "Data" && (string?)e.Attribute("Name") == "BootTime")?.Value;

        return double.TryParse(bootTime, out var ms) && ms > 0
            ? (Math.Round(ms / 1000, 1), evento.TimeCreated)
            : (null, evento.TimeCreated);
    }

    /// <summary>
    /// Espera o Windows gravar a medição de um boot que aconteceu DEPOIS de "depoisDe".
    /// Confere a cada 10 segundos. Devolve false se o tempo acabar ou se for cancelado
    /// (botão "Medir sem esperar").
    /// </summary>
    public static async Task<bool> AguardarBootAsync(DateTime depoisDe, TimeSpan limite, CancellationToken cancelar)
    {
        var fim = DateTime.Now + limite;
        while (DateTime.Now < fim && !cancelar.IsCancellationRequested)
        {
            try
            {
                var (segundos, data) = await Task.Run(UltimoBoot);
                if (segundos != null && data > depoisDe) return true;
            }
            catch (Exception ex)
            {
                Log.Erro($"Aguardar medição do boot: {ex.Message}");
            }

            try { await Task.Delay(TimeSpan.FromSeconds(10), cancelar); }
            catch (TaskCanceledException) { break; }
        }
        return false;
    }

    /// <summary>Saúde de cada disco físico, pela parte de armazenamento do WMI.</summary>
    private static List<SaudeDisco> SaudeDosDiscos()
    {
        using var busca = new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage",
            "SELECT FriendlyName, MediaType, HealthStatus FROM MSFT_PhysicalDisk");

        return busca.Get().Cast<ManagementBaseObject>().Select(d => new SaudeDisco
        {
            Nome = d["FriendlyName"]?.ToString()?.Trim() ?? "Disco",
            Tipo = Convert.ToInt32(d["MediaType"]) switch { 4 => "SSD", 3 => "HD", _ => "" },
            Saude = Convert.ToInt32(d["HealthStatus"]) switch { 0 => "OK", 1 => "Atenção", 2 => "Falha", _ => "Desconhecida" },
        }).ToList();
    }
}
