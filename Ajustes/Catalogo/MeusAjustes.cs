using static PowerTunning.Core.Raiz;
using static PowerTunning.Ajustes.Acoes;

namespace PowerTunning.Ajustes.Catalogo;

/// <summary>
/// SEUS AJUSTES. Este arquivo é seu: adicione aqui as opções que você conhece do trabalho.
///
/// Receita:
///  1. Copie o bloco de exemplo inteiro (de "new Ajuste" até "},").
///  2. Troque o Id (único, sem espaços), Nome, Descricao, Categoria e Risco.
///  3. Em Ligar, liste os passos. Em Desligar, como voltar ao padrão do Windows.
///     Passos disponíveis (veja Acoes.cs):
///       Dword(HKLM, @"caminho", "Nome", 1)        número
///       Texto(HKCU, @"caminho", "Nome", "valor")  texto
///       ApagarValor(HKLM, @"caminho", "Nome")
///       ApagarChave(HKCU, @"caminho")
///       Servico("NomeDoServico", Desativado)       Automatico / Manual / Desativado
///       Cmd("comando de prompt")
///       PS("script PowerShell")
///  4. Compile. A tela Ajustes cria o interruptor sozinha; uma Categoria nova vira um grupo novo.
///
/// Teste sempre numa máquina virtual antes. O "Ver o que este ajuste faz" na tela
/// mostra exatamente os passos, útil para conferir.
/// </summary>
public static class MeusAjustes
{
    public static List<Ajuste> Todos() =>
    [
        // ----- Exemplo: copie este bloco para criar o seu -----
        new Ajuste
        {
            Id = "RelogioComSegundos",
            Categoria = "Meus ajustes",
            Risco = Risco.Visual,
            Nome = "Mostrar segundos no relógio da barra de tarefas",
            Descricao = "Exibe hh:mm:ss no relógio. Prático para conferir horário de câmeras e gravações do DVR.",
            ReiniciaExplorer = true,
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSecondsInSystemClock", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSecondsInSystemClock"),
            ],
        },
    ];
}
