using System.Management;

namespace PowerTuning.Core;

/// <summary>Um aviso do painel "Pontos de atenção" do Início.</summary>
/// <param name="Destino">Tela que resolve o problema: Hardware, Limpeza, Inicializacao... Vazio = só informa.</param>
public record PontoAtencao(string Titulo, string Detalhe, Situacao Situacao, string Destino)
{
    public bool TemDestino => Destino.Length > 0;
}

/// <summary>
/// Verificações rápidas (menos de 1 segundo, só leitura) que o Início mostra assim que o app abre:
/// o técnico bate o olho e já sabe por onde começar. As verificações demoradas (discos, eventos,
/// antivírus) continuam nas telas Hardware e Segurança.
/// </summary>
public static class PontosDeAtencao
{
    public const int LimiteInicializacao = 10;

    public static List<PontoAtencao> Verificar()
    {
        var pontos = new List<PontoAtencao>();

        Tentar("conta", () =>
        {
            if (ContaDiferente() is { } conta) pontos.Add(conta);
        });

        Tentar("saúde do sistema", () => pontos.AddRange(SaudeSistema.Verificar()
            .Where(d => d.Situacao >= Situacao.Atencao)
            .Select(d => new PontoAtencao(d.Titulo, d.Detalhe, d.Situacao, d.Area switch
            {
                "Espaço em disco" => "Limpeza",
                "Otimização de unidades" => "Reparo",
                _ => "Hardware",
            }))));

        Tentar("inicialização", () =>
        {
            var ativos = Inicializacao.Listar().Count(i => i.Ativo);
            if (ativos >= LimiteInicializacao)
                pontos.Add(new($"{ativos} programas abrem junto com o Windows",
                    "Cada um atrasa o boot e ocupa memória o dia todo. Desative os que o cliente não precisa ter sempre abertos.",
                    Situacao.Atencao, "Inicializacao"));
        });

        return pontos.OrderByDescending(p => p.Situacao).ToList();
    }

    private static void Tentar(string nome, Action verificacao)
    {
        try { verificacao(); }
        catch (Exception ex) { Log.Erro($"Pontos de atenção ({nome}): {ex.Message}"); }
    }

    /// <summary>
    /// O app roda como administrador. Se a conta do cliente é "padrão" e alguém digitou a senha de
    /// OUTRA conta na janela do UAC, o app abre com essa outra conta: os ajustes "do usuário" (HKCU)
    /// e a lista de inicialização passam a ser os dela, não os do cliente. Aqui comparamos quem
    /// está logado na tela com a conta do processo.
    /// </summary>
    public static PontoAtencao? ContaDiferente()
    {
        using var busca = new ManagementObjectSearcher("SELECT UserName FROM Win32_ComputerSystem");
        var logado = busca.Get().Cast<ManagementBaseObject>().Select(c => c["UserName"]?.ToString()).FirstOrDefault();
        var doApp = $"{Environment.UserDomainName}\\{Environment.UserName}";

        // Vazio = sessão por Área de Trabalho Remota: não dá para comparar
        if (string.IsNullOrWhiteSpace(logado) || logado.Equals(doApp, StringComparison.OrdinalIgnoreCase)) return null;

        var cliente = logado.Split('\\').Last();
        return new($"O app está aberto com a conta \"{Environment.UserName}\"",
            $"Quem está logado no Windows é \"{cliente}\". Os ajustes do usuário (aparência, privacidade da conta, inicialização) " +
            $"vão para a conta \"{Environment.UserName}\", não para a do cliente. Entre no Windows com uma conta de administrador, " +
            "ou torne a conta do cliente administradora durante o atendimento.",
            Situacao.Atencao, "");
    }
}
