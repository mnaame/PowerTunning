using System.Management;
using System.Net.NetworkInformation;

namespace PowerTuning.Core;

/// <summary>Uma leitura do monitor: CPU, RAM e disco em %, rede em bytes por segundo.</summary>
public record LeituraDesempenho(double Cpu, uint Ram, ulong RamEmUso, double Disco, double EnvioPorSegundo, double RecebidoPorSegundo,
    double ClockGhz);

/// <summary>
/// Lê o uso de CPU, RAM, disco e rede, para os gráficos ao vivo do Início.
/// Como CPU e rede são calculadas pela diferença entre duas leituras, este objeto
/// guarda a leitura anterior: crie um só e chame Ler() sempre no mesmo intervalo.
/// O Início cria um e o usa enquanto o app estiver aberto.
/// </summary>
public sealed class MonitorDesempenho
{
    // Classe de "contadores de desempenho" do WMI. O nome dela não muda com o idioma do
    // Windows (os contadores do PerfMon mudam: "PhysicalDisk" vira "Disco físico" em português).
    private readonly ManagementObjectSearcher _buscaDisco = new(
        "SELECT PercentIdleTime FROM Win32_PerfFormattedData_PerfDisk_PhysicalDisk WHERE Name = '_Total'");

    private readonly ManagementObjectSearcher _buscaClock = new(ClockCpu.Consulta);

    private long _enviadoAnterior, _recebidoAnterior;
    private DateTime _horaAnterior;

    /// <summary>Faz uma leitura. Usa WMI (pode levar alguns décimos de segundo): chame em Task.Run.</summary>
    public LeituraDesempenho Ler()
    {
        var (_, emUso, ram) = SistemaInfo.Memoria();
        var (envio, recebido) = LerRede();
        return new LeituraDesempenho(SistemaInfo.UsoCpu(), ram, emUso, LerDisco(), envio, recebido, ClockCpu.LerGhz(_buscaClock));
    }

    /// <summary>Tempo ativo do disco (o mesmo número do Gerenciador de Tarefas) = 100% - tempo ocioso.</summary>
    private double LerDisco()
    {
        try
        {
            foreach (var item in _buscaDisco.Get())
            {
                using (item)
                    return Math.Clamp(100 - Convert.ToDouble(item["PercentIdleTime"]), 0, 100);
            }
        }
        catch (Exception ex)
        {
            Log.Erro($"Monitor de disco: {ex.Message}");
        }
        return 0;
    }

    /// <summary>
    /// Soma os bytes enviados e recebidos de todas as placas de rede ligadas e divide
    /// pela diferença de tempo desde a leitura anterior.
    /// </summary>
    private (double Envio, double Recebido) LerRede()
    {
        long enviado = 0, recebido = 0;
        foreach (var placa in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (placa.OperationalStatus != OperationalStatus.Up ||
                placa.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                continue;

            var estatisticas = placa.GetIPStatistics();
            enviado += estatisticas.BytesSent;
            recebido += estatisticas.BytesReceived;
        }

        var agora = DateTime.UtcNow;
        var segundos = (agora - _horaAnterior).TotalSeconds;
        var primeiraLeitura = _horaAnterior == default;

        var resultado = primeiraLeitura || segundos <= 0
            ? (0.0, 0.0)
            // Math.Max: se uma placa desligar, a soma diminui e a diferença daria negativa
            : (Math.Max(0, enviado - _enviadoAnterior) / segundos, Math.Max(0, recebido - _recebidoAnterior) / segundos);

        _enviadoAnterior = enviado;
        _recebidoAnterior = recebido;
        _horaAnterior = agora;
        return resultado;
    }
}
