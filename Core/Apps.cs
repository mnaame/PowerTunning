using System.Text.Json;
using Microsoft.Win32;

namespace PowerTuning.Core;

/// <summary>Um app da Microsoft Store (pacote Appx/MSIX) instalado.</summary>
public class AppStore : Observavel
{
    public string Nome { get; init; } = "";          // ex.: Microsoft.BingWeather
    public string NomeAmigavel { get; init; } = "";  // ex.: Clima (MSN)
    public string PacoteCompleto { get; init; } = "";
    public string Versao { get; init; } = "";
    public bool Sugerido { get; init; }              // está na lista de "bloatware" conhecido

    private bool _selecionado;
    public bool Selecionado { get => _selecionado; set => Definir(ref _selecionado, value); }
}

/// <summary>Um programa tradicional (Win32), como aparece em "Adicionar ou remover programas".</summary>
public class ProgramaInstalado
{
    public string Nome { get; init; } = "";
    public string Editor { get; init; } = "";
    public string Versao { get; init; } = "";
    public string Tamanho { get; init; } = "";
    public string ComandoDesinstalar { get; init; } = "";
}

/// <summary>Remoção de apps pré-instalados ("debloat") e desinstalação de programas.</summary>
public static class Apps
{
    // Bloatware conhecido -> nome amigável. Aparecem marcados como "Sugerido".
    private static readonly Dictionary<string, string> Sugeridos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Microsoft.BingNews"] = "Notícias (MSN)",
        ["Microsoft.BingWeather"] = "Clima (MSN)",
        ["Microsoft.BingSearch"] = "Pesquisa do Bing",
        ["Microsoft.GetHelp"] = "Obter Ajuda",
        ["Microsoft.Getstarted"] = "Dicas",
        ["Microsoft.MicrosoftSolitaireCollection"] = "Paciência (Solitaire)",
        ["Microsoft.MicrosoftOfficeHub"] = "Microsoft 365 (Office)",
        ["Microsoft.People"] = "Pessoas",
        ["Microsoft.WindowsFeedbackHub"] = "Hub de Comentários",
        ["Microsoft.ZuneMusic"] = "Media Player / Groove",
        ["Microsoft.ZuneVideo"] = "Filmes e TV",
        ["Microsoft.WindowsMaps"] = "Mapas",
        ["Microsoft.MixedReality.Portal"] = "Portal de Realidade Misturada",
        ["Microsoft.SkypeApp"] = "Skype",
        ["Microsoft.549981C3F5F10"] = "Cortana",
        ["Microsoft.PowerAutomateDesktop"] = "Power Automate",
        ["Microsoft.Todos"] = "Microsoft To Do",
        ["Microsoft.YourPhone"] = "Vincular ao Celular",
        ["MicrosoftCorporationII.MicrosoftFamily"] = "Microsoft Family",
        ["MicrosoftCorporationII.QuickAssist"] = "Assistência Rápida",
        ["Clipchamp.Clipchamp"] = "Clipchamp",
        ["MicrosoftTeams"] = "Teams (pessoal)",
        ["MSTeams"] = "Teams",
        ["Microsoft.OutlookForWindows"] = "Outlook (novo)",
        ["Microsoft.Windows.DevHome"] = "Dev Home",
        ["Microsoft.Copilot"] = "Copilot",
        ["Microsoft.Microsoft3DViewer"] = "Visualizador 3D",
        ["Microsoft.Wallet"] = "Carteira",
        ["SpotifyAB.SpotifyMusic"] = "Spotify",
        ["Disney.37853FC22B2CE"] = "Disney+",
        ["BytedancePte.Ltd.TikTok"] = "TikTok",
        ["Facebook.Facebook"] = "Facebook",
        ["Facebook.InstagramBeta"] = "Instagram",
        ["king.com.CandyCrushSaga"] = "Candy Crush Saga",
        ["king.com.CandyCrushSodaSaga"] = "Candy Crush Soda",
    };

    // Nunca listados: remover quebra a Store, o winget, a segurança ou a interface
    private static readonly string[] Protegidos =
    [
        "Microsoft.WindowsStore", "Microsoft.DesktopAppInstaller", "Microsoft.SecHealthUI", "Microsoft.StorePurchaseApp",
        "Microsoft.VCLibs", "Microsoft.UI.Xaml", "Microsoft.NET", "Microsoft.WindowsAppRuntime", "MicrosoftCorporationII.WinAppRuntime", "Microsoft.Services.Store",
        "Microsoft.Windows.ShellExperienceHost", "Microsoft.Windows.StartMenuExperienceHost", "Microsoft.AAD.BrokerPlugin",
        "Microsoft.AccountsControl", "Microsoft.Windows.CloudExperienceHost", "Microsoft.LockApp", "Microsoft.Win32WebViewHost",
        "Microsoft.WebExperience", "Microsoft.Windows.Search", "MicrosoftWindows.Client.CBS", "Microsoft.WindowsTerminal",
        "Microsoft.HEIFImageExtension", "Microsoft.WebpImageExtension", "Microsoft.VP9VideoExtensions", "Microsoft.HEVCVideoExtension",
    ];

    public static async Task<List<AppStore>> ListarAppsStoreAsync()
    {
        // ConvertTo-Json -InputObject @(...) garante que a resposta é sempre uma lista JSON
        var r = await Sistema.PowerShellAsync(
            "$l = Get-AppxPackage -AllUsers | Where-Object { -not $_.IsFramework -and -not $_.NonRemovable -and $_.SignatureKind -ne 'System' } | " +
            "Select-Object Name, PackageFullName, Version | Sort-Object Name -Unique; ConvertTo-Json -InputObject @($l) -Compress");

        if (!r.Sucesso) throw new InvalidOperationException(r.Tudo);

        using var json = JsonDocument.Parse(r.Saida.Trim());
        var lista = new List<AppStore>();
        foreach (var item in json.RootElement.EnumerateArray())
        {
            var nome = item.GetProperty("Name").GetString() ?? "";
            if (Protegidos.Any(p => nome.StartsWith(p, StringComparison.OrdinalIgnoreCase))) continue;

            var sugerido = Sugeridos.TryGetValue(nome, out var amigavel);
            lista.Add(new AppStore
            {
                Nome = nome,
                NomeAmigavel = amigavel ?? nome,
                PacoteCompleto = item.GetProperty("PackageFullName").GetString() ?? "",
                Versao = item.GetProperty("Version").GetString() ?? "",
                Sugerido = sugerido,
            });
        }
        return lista.OrderByDescending(a => a.Sugerido).ThenBy(a => a.NomeAmigavel).ToList();
    }

    /// <summary>Remove o app para todos os usuários e, opcionalmente, impede reinstalação em contas novas.</summary>
    public static async Task<ResultadoComando> RemoverAppStoreAsync(AppStore app, bool tambemProvisionado)
    {
        var script = $"Get-AppxPackage -AllUsers -Name '{app.Nome}' | Remove-AppxPackage -AllUsers -ErrorAction Stop";
        if (tambemProvisionado)
            script += $"; Get-AppxProvisionedPackage -Online | Where-Object {{ $_.DisplayName -eq '{app.Nome}' }} | Remove-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue | Out-Null";
        Log.Info($"Removendo app da Store: {app.Nome}");
        var resultado = await Sistema.PowerShellAsync(script);
        if (resultado.Sucesso) Atendimento.Registrar($"Removeu o app \"{app.NomeAmigavel}\" ({app.Nome})");
        return resultado;
    }

    /// <summary>Lê as chaves "Uninstall" do registro, que é de onde o Painel de Controle tira a lista.</summary>
    public static List<ProgramaInstalado> ListarProgramas()
    {
        var lista = new Dictionary<string, ProgramaInstalado>(StringComparer.OrdinalIgnoreCase);
        var fontes = new (RegistryHive Hive, string Caminho)[]
        {
            (RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
            (RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"),
            (RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
        };

        foreach (var (hive, caminho) in fontes)
        {
            using var raiz = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var chave = raiz.OpenSubKey(caminho);
            if (chave == null) continue;

            foreach (var sub in chave.GetSubKeyNames())
            {
                using var p = chave.OpenSubKey(sub);
                var nome = p?.GetValue("DisplayName") as string;
                var desinstalar = p?.GetValue("UninstallString") as string;
                if (p == null || string.IsNullOrWhiteSpace(nome) || string.IsNullOrWhiteSpace(desinstalar)) continue;
                if (p.GetValue("SystemComponent") is int sc && sc == 1) continue;   // componentes internos
                if (p.GetValue("ParentKeyName") != null) continue;                   // atualizações de outro programa

                var kb = p.GetValue("EstimatedSize") is int tamanho ? tamanho : 0;
                lista[nome] = new ProgramaInstalado
                {
                    Nome = nome,
                    Editor = p.GetValue("Publisher") as string ?? "",
                    Versao = p.GetValue("DisplayVersion") as string ?? "",
                    Tamanho = kb > 0 ? Formato.Bytes(kb * 1024.0) : "",
                    ComandoDesinstalar = desinstalar,
                };
            }
        }
        return lista.Values.OrderBy(p => p.Nome).ToList();
    }

    /// <summary>Roda o desinstalador do próprio programa (a janela dele vai aparecer).</summary>
    public static async Task<ResultadoComando> DesinstalarProgramaAsync(ProgramaInstalado programa)
    {
        var comando = programa.ComandoDesinstalar;
        // Programas MSI às vezes registram "/I" (instalar/reparar); "/X" é o correto para remover
        if (comando.Contains("msiexec", StringComparison.OrdinalIgnoreCase))
            comando = comando.Replace("/I{", "/X{", StringComparison.OrdinalIgnoreCase);

        Log.Info($"Desinstalando: {programa.Nome} -> {comando}");
        var resultado = await ComandoRunner.ExecutarAsync("cmd.exe", $"/d /s /c \"{comando}\"");
        // Código 0 = o desinstalador terminou sem erro (o usuário pode ter cancelado na janela dele)
        if (resultado.Sucesso) Atendimento.Registrar($"Desinstalou o programa \"{programa.Nome}\"");
        return resultado;
    }
}
