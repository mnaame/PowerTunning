namespace PowerTuning.Core;

/// <summary>Um aparelho sem fio na barra: a última leitura do BatteryHub mais as escolhas do usuário.</summary>
public sealed class AparelhoBateria
{
    public required LeituraBateria Leitura { get; init; }
    public DateTime VistoEm { get; init; }
    /// <summary>False = não apareceu na última leitura, mas o valor anterior ainda vale (carência do aparelho).</summary>
    public bool NaUltimaLeitura { get; init; }

    public string Chave => Leitura.Chave;
    public string Nome => MonitorBarra.Config.NomesAparelhos.TryGetValue(Chave, out var n) && n.Length > 0 ? n : Leitura.Nome;
    public bool Oculto => MonitorBarra.Config.AparelhosOcultos.Contains(Chave);
    /// <summary>Aviso de bateria fraca em %: 15 por padrão, 0 = sem aviso.</summary>
    public int LimiteAviso => MonitorBarra.Config.LimiteAviso.TryGetValue(Chave, out var l) ? l : Baterias.LimitePadrao;
    public int Porcentagem => Leitura.Porcentagem;
    public bool TemPorcentagem => Leitura.Porcentagem is >= 0 and <= 100;
    public bool Fraca => TemPorcentagem && Porcentagem <= Baterias.LimitePadrao && !Leitura.Carregando;
    public bool Cheia => Leitura.Carregando && Porcentagem >= 100;
    /// <summary>Dormindo ou sem leitura nova: a barra mostra o último valor apagado.</summary>
    public bool Apagado => Leitura.Dormindo || !NaUltimaLeitura || !Leitura.Conectado;

    /// <summary>"77%", ou o nível ("Alto", "Baixo") nos aparelhos que não informam porcentagem.</summary>
    public string Texto => TemPorcentagem ? $"{Porcentagem}%" : Leitura.Nivel.ToLowerInvariant() switch
    {
        "" => "--",
        "full" => "Cheia",
        "high" => "Alta",
        "medium" => "Média",
        "low" => "Baixa",
        "critical" => "Crítica",
        _ => Leitura.Nivel,
    };

    public string Situacao =>
        !Leitura.Conectado ? "desconectado" :
        Cheia ? "carregado, ainda na tomada" :
        Leitura.Carregando ? "carregando" :
        Leitura.Dormindo ? "dormindo (último valor)" :
        !NaUltimaLeitura ? $"sem resposta desde {VistoEm:HH:mm} (último valor)" : "em uso";

    public string Tipo => Leitura.Tipo switch
    {
        "mouse" => "Mouse",
        "headset" => "Fone",
        "keyboard" => "Teclado",
        "gamepad" => "Controle",
        "phone" => "Celular",
        _ => "Aparelho",
    };

    /// <summary>Ícone da fonte do Windows (Segoe Fluent Icons) para o tipo de aparelho.</summary>
    public char Icone => Leitura.Tipo switch
    {
        "mouse" => '',
        "headset" => '',
        "keyboard" => '',
        "gamepad" => '',
        "phone" => '',
        _ => '',
    };
}

/// <summary>
/// Acompanha a bateria dos aparelhos sem fio: lê pelo BatteryHub a cada minuto (ajustável), logo depois
/// de um aparelho ser ligado/desligado no USB e quando o PC volta da suspensão. Avisa a bateria fraca
/// como o Wireless Battery: uma vez, com leitura nova, aparelho acordado e fora da tomada; o aviso volta a
/// valer quando a carga sobe mais de 10 pontos acima do limite ou o aparelho vai para a tomada.
/// </summary>
public static class Baterias
{
    public const int LimitePadrao = 15;

    private static readonly object Trava = new();
    private static List<AparelhoBateria> _aparelhos = [];
    private static readonly Dictionary<string, bool> Armado = [];
    private static Thread? _thread;
    private static readonly AutoResetEvent Acordar = new(false);
    private static volatile bool _sair;
    private static DateTime _pedidoPorEvento = DateTime.MaxValue;

    /// <summary>Aparelhos da última leitura (cópia: pode ser lida de qualquer thread).</summary>
    public static List<AparelhoBateria> Aparelhos { get { lock (Trava) return [.. _aparelhos]; } }

    public static DateTime? UltimaLeitura { get; private set; }
    public static bool Lendo { get; private set; }
    public static bool Rodando => _thread != null;

    /// <summary>Depois de cada leitura (vem da thread das baterias).</summary>
    public static event Action? Mudou;

    /// <summary>Mostra o aviso de bateria fraca (o MonitorBarra liga num balão da bandeja).</summary>
    public static Action<string, string>? Avisar { get; set; }

    public static void Iniciar()
    {
        if (_thread != null || !MotorBatteryHub.Instalado) return;
        _sair = false;
        _thread = new Thread(Laco) { IsBackground = true, Name = "Baterias", Priority = ThreadPriority.BelowNormal };
        _thread.Start();
        Log.Info("Baterias: acompanhamento iniciado.");
    }

    public static void Parar()
    {
        if (_thread == null) return;
        _sair = true;
        Acordar.Set();
        _thread.Join(3000);
        _thread = null;
        lock (Trava) _aparelhos = [];
        Mudou?.Invoke();
    }

    public static void LerAgora() => Acordar.Set();

    /// <summary>Um aparelho USB entrou ou saiu: lê daqui a 3 s (o receptor demora um pouco para responder).</summary>
    public static void AparelhoMudou()
    {
        _pedidoPorEvento = DateTime.UtcNow.AddSeconds(3);
        Acordar.Set();
    }

    private static void Laco()
    {
        var proxima = DateTime.UtcNow;
        while (!_sair)
        {
            var agora = DateTime.UtcNow;
            if (agora >= proxima || agora >= _pedidoPorEvento)
            {
                _pedidoPorEvento = DateTime.MaxValue;
                Ler();
                proxima = DateTime.UtcNow.AddSeconds(Math.Clamp(MonitorBarra.Config.IntervaloBateriasSeg, 15, 3600));
            }
            var espera = (_pedidoPorEvento < proxima ? _pedidoPorEvento : proxima) - DateTime.UtcNow;
            // Acordar sem pedido de evento (botão "atualizar agora") = ler já
            if (Acordar.WaitOne(espera < TimeSpan.Zero ? TimeSpan.Zero : espera) && _pedidoPorEvento == DateTime.MaxValue)
                proxima = DateTime.UtcNow;
        }
    }

    private static void Ler()
    {
        Lendo = true;
        List<LeituraBateria>? leitura;
        try { leitura = MotorBatteryHub.LerAsync().GetAwaiter().GetResult(); }
        finally { Lendo = false; }
        if (leitura == null) return;

        var agora = DateTime.Now;
        var novos = leitura.Where(l => l.Chave.Length > 0)
            .Select(l => new AparelhoBateria { Leitura = l, VistoEm = agora, NaUltimaLeitura = true }).ToList();
        lock (Trava)
        {
            // Quem sumiu nesta leitura continua aparecendo pelo tempo de carência que o próprio aparelho informa
            foreach (var antigo in _aparelhos)
                if (novos.All(n => n.Chave != antigo.Chave) && (agora - antigo.VistoEm).TotalSeconds < antigo.Leitura.CarenciaSeg)
                    novos.Add(new AparelhoBateria { Leitura = antigo.Leitura, VistoEm = antigo.VistoEm, NaUltimaLeitura = false });
            _aparelhos = novos;
        }
        UltimaLeitura = agora;
        foreach (var a in novos.Where(a => a.NaUltimaLeitura)) ConferirAviso(a);
#if MONITOR_LEVE
        // Só o monitor leve grava o histórico (o Power Tuning lê para a tela Monitor; se os dois gravassem, dobraria)
        HistoricoBaterias.Registrar(novos);
#endif
        Mudou?.Invoke();
    }

    private static void ConferirAviso(AparelhoBateria a)
    {
        var armado = !Armado.TryGetValue(a.Chave, out var v) || v;
        var l = a.Leitura;
        if (l.Carregando) { Armado[a.Chave] = true; return; }
        if (!a.TemPorcentagem || !l.Conectado || l.Dormindo || a.Oculto || a.LimiteAviso <= 0) return;
        if (armado && a.Porcentagem <= a.LimiteAviso)
        {
            Armado[a.Chave] = false;
            Log.Info($"Baterias: {a.Nome} com {a.Porcentagem}% (aviso em {a.LimiteAviso}%).");
            Avisar?.Invoke("Bateria fraca", $"{a.Nome}: {a.Porcentagem}%");
        }
        else if (!armado && a.Porcentagem > a.LimiteAviso + 10) Armado[a.Chave] = true;
    }
}
