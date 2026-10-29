using System.ServiceProcess;

namespace PowerTuning.Core;

public class ServicoItem
{
    public string Nome { get; init; } = "";        // nome interno, ex.: "wuauserv"
    public string NomeExibicao { get; init; } = ""; // ex.: "Windows Update"
    public string Status { get; init; } = "";
    public string Inicializacao { get; init; } = "";
}

/// <summary>
/// Faz o papel do services.msc: lista serviços, muda tipo de inicialização,
/// inicia e para. Muito parecido com o que você faz no dia a dia em servidores de cliente.
/// </summary>
public static class ServicosWindows
{
    public static List<ServicoItem> Listar()
    {
        var lista = new List<ServicoItem>();
        foreach (var servico in ServiceController.GetServices())
        {
            using (servico)
            {
                string status, inicio;
                try { status = TraduzirStatus(servico.Status); } catch { status = "?"; }
                try { inicio = TraduzirInicio(servico.StartType, servico.ServiceName); } catch { inicio = "?"; }

                lista.Add(new ServicoItem
                {
                    Nome = servico.ServiceName,
                    NomeExibicao = servico.DisplayName,
                    Status = status,
                    Inicializacao = inicio,
                });
            }
        }
        return lista.OrderBy(s => s.NomeExibicao).ToList();
    }

    /// <summary>modo: "auto", "demand" (manual) ou "disabled". Usa o comando oficial sc.exe.</summary>
    public static async Task<ResultadoComando> MudarInicializacaoAsync(string nome, string modo)
    {
        var resultado = await ComandoRunner.ExecutarAsync("sc.exe", $"config \"{nome}\" start= {modo}");
        var texto = modo switch { "auto" => "Automático", "demand" => "Manual", "disabled" => "Desativado", _ => modo };
        if (resultado.Sucesso) Atendimento.Registrar($"Serviço {nome}: inicialização mudou para {texto}");
        return resultado;
    }

    public static Task IniciarAsync(string nome) => Task.Run(() =>
    {
        using var servico = new ServiceController(nome);
        servico.Start();
        servico.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20));
        Log.Info($"Serviço iniciado: {nome}");
        Atendimento.Registrar($"Serviço {nome}: iniciado");
    });

    public static Task PararAsync(string nome) => Task.Run(() =>
    {
        using var servico = new ServiceController(nome);
        servico.Stop();
        servico.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
        Log.Info($"Serviço parado: {nome}");
        Atendimento.Registrar($"Serviço {nome}: parado");
    });

    private static string TraduzirStatus(ServiceControllerStatus status) => status switch
    {
        ServiceControllerStatus.Running => "Em execução",
        ServiceControllerStatus.Stopped => "Parado",
        ServiceControllerStatus.Paused => "Pausado",
        ServiceControllerStatus.StartPending => "Iniciando...",
        ServiceControllerStatus.StopPending => "Parando...",
        _ => status.ToString(),
    };

    private static string TraduzirInicio(ServiceStartMode modo, string nome)
    {
        if (modo == ServiceStartMode.Automatic)
        {
            // "Automático (atraso)" não vem na API; fica no registro do serviço
            var atraso = Registro.Ler(Raiz.HKLM, $@"SYSTEM\CurrentControlSet\Services\{nome}", "DelayedAutostart");
            return atraso.Existe && atraso.Valor?.ToString() == "1" ? "Automático (atraso)" : "Automático";
        }

        return modo switch
        {
            ServiceStartMode.Manual => "Manual",
            ServiceStartMode.Disabled => "Desativado",
            ServiceStartMode.Boot => "Boot (driver)",
            ServiceStartMode.System => "Sistema (driver)",
            _ => modo.ToString(),
        };
    }
}
