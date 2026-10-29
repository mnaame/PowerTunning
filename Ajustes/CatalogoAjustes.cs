using IgorTune.Core;
using Microsoft.Win32;

namespace IgorTune.Ajustes;

/// <summary>
/// TODOS os ajustes de registro do app ficam aqui.
///
/// COMO ADICIONAR UM AJUSTE NOVO:
///  1. Copie um bloco "new Ajuste { ... }" inteiro
///  2. Troque Id (único!), Nome, Descricao e Categoria
///  3. Em Valores, use Dword(...) para números ou Texto(...) para textos:
///       Dword(Raiz, "caminho\da\chave", "NomeDoValor", valorAoLigar, valorPadraoDoWindows)
///     Use null no último parâmetro se o valor NÃO existe numa instalação limpa.
///  4. Compile. A tela de Ajustes monta o botão sozinha.
///
/// Dica: antes de adicionar, teste o ajuste manualmente no regedit de uma máquina virtual.
/// </summary>
public static class CatalogoAjustes
{
    private static ValorRegistro Dword(Raiz raiz, string caminho, string nome, int aplicado, int? padrao) =>
        new(raiz, caminho, nome, RegistryValueKind.DWord, aplicado, padrao);

    private static ValorRegistro Texto(Raiz raiz, string caminho, string nome, string aplicado, string? padrao) =>
        new(raiz, caminho, nome, RegistryValueKind.String, aplicado, padrao);

    private const string ExplorerAvancado = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private const string ContentDelivery = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";

    public static List<Ajuste> Todos { get; } =
    [
        // ===================== DESEMPENHO =====================
        new Ajuste
        {
            Id = "apps-segundo-plano",
            Categoria = "Desempenho",
            Nome = "Bloquear apps em segundo plano",
            Descricao = "Impede que apps da Microsoft Store fiquem rodando escondidos quando você não está usando.",
            Valores =
            [
                Dword(Raiz.HKCU, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1, null),
            ],
        },
        new Ajuste
        {
            Id = "game-dvr",
            Categoria = "Desempenho",
            Nome = "Desativar gravação do Xbox Game Bar (Game DVR)",
            Descricao = "Desliga a gravação de jogos em segundo plano, que consome CPU/GPU durante os jogos.",
            Valores =
            [
                Dword(Raiz.HKCU, @"System\GameConfigStore", "GameDVR_Enabled", 0, 1),
                Dword(Raiz.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0, null),
            ],
        },
        new Ajuste
        {
            Id = "prioridade-primeiro-plano",
            Categoria = "Desempenho",
            Nome = "Priorizar o programa em primeiro plano",
            Descricao = "Dá mais fatias de CPU para a janela que você está usando (Win32PrioritySeparation = 38).",
            Aviso = "Efeito completo após reiniciar o PC.",
            Valores =
            [
                Dword(Raiz.HKLM, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38, 2),
            ],
        },
        new Ajuste
        {
            Id = "menu-sem-atraso",
            Categoria = "Desempenho",
            Nome = "Menus sem atraso",
            Descricao = "Remove a espera de 400 ms para abrir submenus.",
            Aviso = "Vale depois de sair e entrar na conta.",
            Valores =
            [
                Texto(Raiz.HKCU, @"Control Panel\Desktop", "MenuShowDelay", "0", "400"),
            ],
        },
        new Ajuste
        {
            Id = "mouse-sem-aceleracao",
            Categoria = "Desempenho",
            Nome = "Desativar aceleração do mouse",
            Descricao = "Movimento do cursor 1:1 com o mouse (\"Aumentar a precisão do ponteiro\" desligado).",
            Aviso = "Vale depois de sair e entrar na conta.",
            Valores =
            [
                Texto(Raiz.HKCU, @"Control Panel\Mouse", "MouseSpeed", "0", "1"),
                Texto(Raiz.HKCU, @"Control Panel\Mouse", "MouseThreshold1", "0", "6"),
                Texto(Raiz.HKCU, @"Control Panel\Mouse", "MouseThreshold2", "0", "10"),
            ],
        },

        // ===================== PRIVACIDADE =====================
        new Ajuste
        {
            Id = "telemetria",
            Categoria = "Privacidade",
            Nome = "Reduzir telemetria do Windows",
            Descricao = "Define a política de coleta de dados de diagnóstico no nível mínimo permitido.",
            Aviso = "No Windows Home/Pro o mínimo efetivo é o nível \"Obrigatório\".",
            Valores =
            [
                Dword(Raiz.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0, null),
            ],
        },
        new Ajuste
        {
            Id = "id-publicidade",
            Categoria = "Privacidade",
            Nome = "Desativar ID de publicidade",
            Descricao = "Impede que apps usem um identificador seu para anúncios personalizados.",
            Valores =
            [
                Dword(Raiz.HKCU, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0, 1),
            ],
        },
        new Ajuste
        {
            Id = "sugestoes-iniciar",
            Categoria = "Privacidade",
            Nome = "Sem sugestões e apps instalados sozinhos",
            Descricao = "Remove sugestões no menu Iniciar e a instalação silenciosa de apps patrocinados.",
            Valores =
            [
                Dword(Raiz.HKCU, ContentDelivery, "SystemPaneSuggestionsEnabled", 0, 1),
                Dword(Raiz.HKCU, ContentDelivery, "SubscribedContent-338388Enabled", 0, 1),
                Dword(Raiz.HKCU, ContentDelivery, "SilentInstalledAppsEnabled", 0, 1),
            ],
        },
        new Ajuste
        {
            Id = "bing-pesquisa",
            Categoria = "Privacidade",
            Nome = "Tirar resultados do Bing da pesquisa do Iniciar",
            Descricao = "A pesquisa do Iniciar passa a mostrar só arquivos e programas do PC.",
            Aviso = "Requer reiniciar o Explorer (botão acima).",
            Valores =
            [
                Dword(Raiz.HKCU, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1, null),
            ],
        },
        new Ajuste
        {
            Id = "historico-atividades",
            Categoria = "Privacidade",
            Nome = "Desativar histórico de atividades",
            Descricao = "Impede que o Windows registre os programas e arquivos que você abre.",
            Valores =
            [
                Dword(Raiz.HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 0, null),
            ],
        },

        // ===================== EXPLORER =====================
        new Ajuste
        {
            Id = "mostrar-extensoes",
            Categoria = "Explorador de Arquivos",
            Nome = "Mostrar extensões de arquivo",
            Descricao = "Exibe .exe, .pdf, .txt... Ajuda a identificar arquivos suspeitos (ex.: foto.jpg.exe).",
            Aviso = "Pressione F5 no Explorer ou reinicie o Explorer.",
            Valores =
            [
                Dword(Raiz.HKCU, ExplorerAvancado, "HideFileExt", 0, 1),
            ],
        },
        new Ajuste
        {
            Id = "mostrar-ocultos",
            Categoria = "Explorador de Arquivos",
            Nome = "Mostrar arquivos ocultos",
            Descricao = "Exibe pastas como AppData, essenciais para suporte técnico.",
            Aviso = "Pressione F5 no Explorer ou reinicie o Explorer.",
            Valores =
            [
                Dword(Raiz.HKCU, ExplorerAvancado, "Hidden", 1, 2),
            ],
        },
        new Ajuste
        {
            Id = "abrir-este-computador",
            Categoria = "Explorador de Arquivos",
            Nome = "Abrir o Explorer em \"Este Computador\"",
            Descricao = "O Explorer abre mostrando os discos, em vez do Início/Acesso rápido.",
            Valores =
            [
                Dword(Raiz.HKCU, ExplorerAvancado, "LaunchTo", 1, null),
            ],
        },
    ];
}
