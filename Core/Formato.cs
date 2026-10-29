namespace PowerTunning.Core;

public static class Formato
{
    /// <summary>Converte bytes em texto legível: 1536 -> "1,5 KB".</summary>
    public static string Bytes(double bytes)
    {
        string[] unidades = ["B", "KB", "MB", "GB", "TB"];
        var indice = 0;
        while (bytes >= 1024 && indice < unidades.Length - 1)
        {
            bytes /= 1024;
            indice++;
        }
        return indice == 0 ? $"{bytes:0} {unidades[indice]}" : $"{bytes:0.#} {unidades[indice]}";
    }

    /// <summary>Converte um intervalo de tempo em "2d 3h 15min".</summary>
    public static string Duracao(TimeSpan tempo)
    {
        if (tempo.TotalDays >= 1) return $"{(int)tempo.TotalDays}d {tempo.Hours}h {tempo.Minutes}min";
        if (tempo.TotalHours >= 1) return $"{tempo.Hours}h {tempo.Minutes}min";
        return $"{tempo.Minutes}min";
    }
}
