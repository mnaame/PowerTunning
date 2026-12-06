namespace PowerTuning.Core;

/// <summary>
/// Como o Power Tuning e o monitor leve conversam (são dois programas). São objetos do Windows com nome,
/// que os dois enxergam:
/// - a trava (Mutex) "Instancia" existe enquanto o monitor leve está aberto: serve para saber se ele está
///   rodando e para não abrir dois;
/// - a campainha (EventWaitHandle) "Recarregar": o Power Tuning gravou opções novas no monitor.json;
/// - a campainha "Sair": o Power Tuning pede para o monitor fechar (desligar ou trocar de versão).
/// "Local\" = só nesta sessão do Windows (o usuário logado).
/// </summary>
internal static class SinaisMonitor
{
    public const string Instancia = @"Local\PowerTuning.MonitorLeve";
    public const string Recarregar = @"Local\PowerTuning.MonitorLeve.Recarregar";
    public const string Sair = @"Local\PowerTuning.MonitorLeve.Sair";

    /// <summary>O monitor leve está aberto agora.</summary>
    public static bool Rodando
    {
        get
        {
            if (!Mutex.TryOpenExisting(Instancia, out var m)) return false;
            m.Dispose();
            return true;
        }
    }

    /// <summary>Toca a campainha, se o monitor estiver escutando (fechado = não faz nada).</summary>
    public static void Tocar(string nome)
    {
        if (!EventWaitHandle.TryOpenExisting(nome, out var e)) return;
        using (e) e.Set();
    }
}
