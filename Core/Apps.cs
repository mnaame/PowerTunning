using System.Diagnostics;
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

    /// <summary>
    /// O app não está instalado em nenhuma conta, mas está "provisionado" na imagem do Windows:
    /// ele se instala sozinho quando alguém cria uma conta nova no PC.
    /// </summary>
    public bool SoNaImagem { get; init; }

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

    /// <summary>Comando sem janelas que o próprio programa registrou (QuietUninstallString), se houver.</summary>
    public string ComandoSilencioso { get; init; } = "";

    /// <summary>Código do produto MSI ({GUID}) quando o programa foi instalado pelo Windows Installer.</summary>
    public string CodigoMsi { get; init; } = "";

    /// <summary>Pasta onde o programa está instalado (InstallLocation ou deduzida do ícone/desinstalador).</summary>
    public string LocalInstalacao { get; init; } = "";

    /// <summary>Onde fica a chave "Uninstall" dele: serve para conferir se a desinstalação aconteceu mesmo.</summary>
    public RegistryHive Hive { get; init; }
    public string ChaveRegistro { get; init; } = "";

    public bool TemSilencioso => ComandoSilencioso.Length > 0 || CodigoMsi.Length > 0;
}

/// <summary>Como terminou uma desinstalação de programa.</summary>
/// <param name="Removido">A chave "Uninstall" sumiu do registro, ou seja, o programa saiu da lista do Windows.</param>
/// <param name="PrecisaReiniciar">O desinstalador pediu para reiniciar o PC (códigos 3010/1641 do Windows Installer).</param>
public record ResultadoDesinstalacao(bool Removido, bool PrecisaReiniciar, int Codigo, string Mensagem);

/// <summary>Como terminou a remoção de um app da Store.</summary>
/// <param name="FalhouNaImagem">Saiu das contas, mas não da imagem do Windows (pode voltar em contas novas).</param>
public record ResultadoRemocaoApp(bool Removido, bool FalhouNaImagem, string Detalhe);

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

    private static bool Protegido(string nome) => Protegidos.Any(p => nome.StartsWith(p, StringComparison.OrdinalIgnoreCase));

    // Aspas simples dentro de texto PowerShell entre '...' são escritas dobradas ('')
    private static string Ps(string texto) => texto.Replace("'", "''");

    public static async Task<List<AppStore>> ListarAppsStoreAsync()
    {
        // Duas listas numa resposta só: os apps instalados em alguma conta e os provisionados na imagem.
        // ConvertTo-Json -InputObject @(...) garante que cada uma é sempre uma lista JSON.
        var r = await Sistema.PowerShellAsync(
            "$i = Get-AppxPackage -AllUsers | Where-Object { -not $_.IsFramework -and -not $_.NonRemovable -and $_.SignatureKind -ne 'System' } | " +
            "Select-Object Name, PackageFullName, Version | Sort-Object Name -Unique; " +
            "$p = @(); try { $p = Get-AppxProvisionedPackage -Online -ErrorAction Stop | Select-Object DisplayName, PackageName, Version } catch { }; " +
            "ConvertTo-Json -InputObject @{ Instalados = @($i); Imagem = @($p) } -Compress -Depth 3");

        if (!r.Sucesso) throw new InvalidOperationException(r.Tudo);

        using var json = JsonDocument.Parse(r.Saida.Trim());
        var lista = new List<AppStore>();
        var instalados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in json.RootElement.GetProperty("Instalados").EnumerateArray())
        {
            var nome = Texto(item, "Name");
            instalados.Add(nome);
            if (Protegido(nome)) continue;
            lista.Add(CriarApp(nome, Texto(item, "PackageFullName"), Texto(item, "Version"), soNaImagem: false));
        }

        foreach (var item in json.RootElement.GetProperty("Imagem").EnumerateArray())
        {
            var nome = Texto(item, "DisplayName");
            if (nome.Length == 0 || instalados.Contains(nome) || Protegido(nome)) continue;
            lista.Add(CriarApp(nome, Texto(item, "PackageName"), Texto(item, "Version"), soNaImagem: true));
        }

        return lista.OrderByDescending(a => a.Sugerido).ThenBy(a => a.NomeAmigavel).ToList();
    }

    private static string Texto(JsonElement item, string campo) =>
        item.TryGetProperty(campo, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static AppStore CriarApp(string nome, string pacote, string versao, bool soNaImagem)
    {
        var sugerido = Sugeridos.TryGetValue(nome, out var amigavel);
        return new AppStore
        {
            Nome = nome,
            NomeAmigavel = amigavel ?? nome,
            PacoteCompleto = pacote,
            Versao = versao,
            Sugerido = sugerido,
            SoNaImagem = soNaImagem,
        };
    }

    /// <summary>
    /// Remove o app de todas as contas e, opcionalmente, também da imagem do Windows
    /// (assim ele não volta quando alguém cria uma conta nova).
    /// </summary>
    public static async Task<ResultadoRemocaoApp> RemoverAppStoreAsync(AppStore app, bool tambemDaImagem)
    {
        Log.Info($"Removendo app da Store: {app.Nome}{(app.SoNaImagem ? " (só na imagem)" : "")}");

        // 1) Das contas (pula quando o app só existe na imagem)
        if (!app.SoNaImagem)
        {
            var contas = await Sistema.PowerShellAsync(
                $"Get-AppxPackage -AllUsers -Name '{Ps(app.Nome)}' | Remove-AppxPackage -AllUsers -ErrorAction Stop");
            if (!contas.Sucesso) return new ResultadoRemocaoApp(false, false, contas.Tudo);
        }

        // 2) Da imagem. Antes o erro aqui era ignorado; agora ele aparece para o técnico.
        var falhouNaImagem = false;
        var detalhe = "";
        if (tambemDaImagem || app.SoNaImagem)
        {
            var imagem = await Sistema.PowerShellAsync(
                $"Get-AppxProvisionedPackage -Online | Where-Object {{ $_.DisplayName -eq '{Ps(app.Nome)}' }} | " +
                "Remove-AppxProvisionedPackage -Online -ErrorAction Stop | Out-Null");
            if (!imagem.Sucesso)
            {
                falhouNaImagem = true;
                detalhe = imagem.Tudo;
                Log.Erro($"Não saiu da imagem do Windows: {app.Nome}");
                // Se ele só existia na imagem, falhar aqui é falhar tudo
                if (app.SoNaImagem) return new ResultadoRemocaoApp(false, true, detalhe);
            }
        }

        Atendimento.Registrar(falhouNaImagem
            ? $"Removeu o app \"{app.NomeAmigavel}\" ({app.Nome}) das contas (não saiu da imagem do Windows)"
            : $"Removeu o app \"{app.NomeAmigavel}\" ({app.Nome})");
        return new ResultadoRemocaoApp(true, falhouNaImagem, detalhe);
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
                var msi = p.GetValue("WindowsInstaller") is int wi && wi == 1 && Guid.TryParse(sub, out _) ? sub : "";
                lista[nome] = new ProgramaInstalado
                {
                    Nome = nome,
                    Editor = p.GetValue("Publisher") as string ?? "",
                    Versao = p.GetValue("DisplayVersion") as string ?? "",
                    Tamanho = kb > 0 ? Formato.Bytes(kb * 1024.0) : "",
                    ComandoDesinstalar = desinstalar,
                    ComandoSilencioso = (p.GetValue("QuietUninstallString") as string ?? "").Trim(),
                    CodigoMsi = msi,
                    LocalInstalacao = DescobrirPasta(p, desinstalar),
                    Hive = hive,
                    ChaveRegistro = $@"{caminho}\{sub}",
                };
            }
        }
        return lista.Values.OrderBy(p => p.Nome).ToList();
    }

    /// <summary>
    /// A pasta do programa: InstallLocation quando ele informa; senão, a pasta do ícone
    /// ou do desinstalador. Pastas do sistema (Windows, Program Files...) nunca valem.
    /// </summary>
    private static string DescobrirPasta(RegistryKey chave, string comandoDesinstalar)
    {
        var candidatos = new List<string?>
        {
            chave.GetValue("InstallLocation") as string,
            Path.GetDirectoryName(ExecutavelDoComando((chave.GetValue("DisplayIcon") as string ?? "").Split(',')[0])),
        };
        if (!comandoDesinstalar.Contains("msiexec", StringComparison.OrdinalIgnoreCase))
            candidatos.Add(Path.GetDirectoryName(ExecutavelDoComando(comandoDesinstalar)));

        foreach (var c in candidatos)
        {
            if (string.IsNullOrWhiteSpace(c)) continue;
            try
            {
                var pasta = Path.GetFullPath(Environment.ExpandEnvironmentVariables(c.Trim().Trim('"'))).TrimEnd('\\');
                if (PastaDeProgramaValida(pasta)) return pasta;
            }
            catch { /* caminho inválido no registro: ignora */ }
        }
        return "";
    }

    /// <summary>
    /// A pasta para abrir no Explorador: a que o programa registrou; se ele não informou nenhuma,
    /// procura em Program Files (x64 e x86) uma pasta com o nome do programa ou "Editor\Programa".
    /// Devolve "" quando não acha.
    /// </summary>
    public static string PastaParaAbrir(ProgramaInstalado programa)
    {
        if (programa.LocalInstalacao.Length > 0 && Directory.Exists(programa.LocalInstalacao))
            return programa.LocalInstalacao;

        var nome = Sobras.Compactar(programa.Nome);
        var editores = Sobras.VariantesEditor(programa.Editor);
        if (nome.Length < 3) return "";

        // Dentro da pasta do editor, o programa pode estar sem o nome do editor na frente:
        // "Epic Games Launcher" fica em "Epic Games\Launcher"
        var nomesDentro = new HashSet<string> { nome };
        foreach (var e in editores)
            if (nome.StartsWith(e) && nome.Length > e.Length) nomesDentro.Add(nome[e.Length..]);

        foreach (var raiz in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }
                     .Select(Environment.GetFolderPath).Where(Directory.Exists))
        {
            try
            {
                foreach (var pasta in Directory.EnumerateDirectories(raiz))
                {
                    var atual = Sobras.Compactar(Path.GetFileName(pasta));
                    if (atual == nome) return pasta;
                    if (editores.Contains(atual))
                    {
                        var dentro = Directory.EnumerateDirectories(pasta).FirstOrDefault(f => nomesDentro.Contains(Sobras.Compactar(Path.GetFileName(f))));
                        if (dentro != null) return dentro;
                    }
                }
            }
            catch { /* pasta sem permissão: segue para a próxima */ }
        }
        return "";
    }

    /// <summary>Separa o executável dos argumentos: "\"C:\x\unins000.exe\" /SILENT" -> C:\x\unins000.exe.</summary>
    public static string ExecutavelDoComando(string comando)
    {
        comando = comando.Trim();
        if (comando.Length == 0) return "";
        if (comando[0] == '"')
        {
            var fim = comando.IndexOf('"', 1);
            return fim > 1 ? comando[1..fim] : comando.Trim('"');
        }
        var exe = comando.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        return exe > 0 ? comando[..(exe + 4)] : comando.Split(' ')[0];
    }

    /// <summary>
    /// Pasta que pode ser "do programa". Recusa a raiz do disco e as pastas do sistema
    /// (Windows, Program Files, ProgramData, AppData, Temp, perfis), que pertencem a todos.
    /// </summary>
    public static bool PastaDeProgramaValida(string pasta)
    {
        if (pasta.Length < 4 || Path.GetPathRoot(pasta)?.TrimEnd('\\').Equals(pasta, StringComparison.OrdinalIgnoreCase) == true)
            return false;

        string[] sistema =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)) ?? "",
            Path.GetTempPath().TrimEnd('\\'),
        ];
        if (sistema.Any(s => s.Length > 0 && pasta.Equals(s.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
            return false;

        // Nada dentro do Windows (ex.: C:\Windows\System32, C:\Windows\Installer)
        var windows = sistema[0].TrimEnd('\\') + "\\";
        return !pasta.StartsWith(windows, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Roda o desinstalador do programa e espera ele terminar DE VERDADE.
    /// Muitos desinstaladores (NSIS, Inno Setup) se copiam para a pasta Temp e fecham na hora;
    /// por isso esperamos os processos que eles abrem e, no fim, conferimos se a chave "Uninstall" sumiu.
    /// </summary>
    public static async Task<ResultadoDesinstalacao> DesinstalarProgramaAsync(
        ProgramaInstalado programa, bool silencioso, CancellationToken cancelamento = default)
    {
        var comando = EscolherComando(programa, silencioso);
        Log.Info($"Desinstalando: {programa.Nome} -> {comando}");

        // "Foto" dos processos que já existiam: qualquer um fora dela foi aberto pelo desinstalador
        var antes = Process.GetProcesses().Select(p => { using (p) return p.Id; }).ToHashSet();
        var exeDesinstalador = Path.GetFileNameWithoutExtension(ExecutavelDoComando(comando));
        if (exeDesinstalador.Equals("msiexec", StringComparison.OrdinalIgnoreCase)) exeDesinstalador = "";

        var r = await ComandoRunner.ExecutarAsync("cmd.exe", $"/d /s /c \"{comando}\"");
        var codigo = r.CodigoSaida;

        try
        {
            await EsperarProcessosFilhosAsync(antes, programa.LocalInstalacao, exeDesinstalador, cancelamento);
        }
        catch (OperationCanceledException)
        {
            Log.Info($"Parou de esperar o desinstalador de {programa.Nome}");
        }

        // Alguns desinstaladores apagam a chave alguns segundos depois de fechar
        var removido = false;
        for (var i = 0; i < 3 && !(removido = !ChaveUninstallExiste(programa)); i++)
            await Task.Delay(1000, CancellationToken.None);

        var reiniciar = codigo is 3010 or 1641;
        var mensagem = removido
            ? reiniciar ? $"{programa.Nome} foi removido. Reinicie o PC para terminar." : $"{programa.Nome} foi removido."
            : codigo is 1602 or 1223
                ? $"A desinstalação de {programa.Nome} foi cancelada."
                : $"{programa.Nome} não foi desinstalado (cancelado na janela do programa?). Código {codigo}.";

        Log.Info($"Desinstalação de {programa.Nome}: removido={removido}, código={codigo}");
        if (removido) Atendimento.Registrar($"Desinstalou o programa \"{programa.Nome}\"");
        return new ResultadoDesinstalacao(removido, reiniciar, codigo, mensagem);
    }

    private static string EscolherComando(ProgramaInstalado programa, bool silencioso)
    {
        if (silencioso)
        {
            if (programa.ComandoSilencioso.Length > 0) return programa.ComandoSilencioso;
            if (programa.CodigoMsi.Length > 0) return $"msiexec.exe /X{programa.CodigoMsi} /qn /norestart";
        }

        var comando = programa.ComandoDesinstalar;
        // Programas MSI às vezes registram "/I" (instalar/reparar); "/X" é o correto para remover
        if (comando.Contains("msiexec", StringComparison.OrdinalIgnoreCase))
            comando = comando.Replace("/I{", "/X{", StringComparison.OrdinalIgnoreCase);
        return comando;
    }

    public static bool ChaveUninstallExiste(ProgramaInstalado programa)
    {
        if (programa.ChaveRegistro.Length == 0) return false;
        using var raiz = RegistryKey.OpenBaseKey(programa.Hive, RegistryView.Registry64);
        using var chave = raiz.OpenSubKey(programa.ChaveRegistro);
        return chave != null;
    }

    /// <summary>Espera (até 10 min) enquanto houver processo novo que pareça parte da desinstalação.</summary>
    private static async Task EsperarProcessosFilhosAsync(HashSet<int> antes, string pastaPrograma, string exeDesinstalador,
        CancellationToken cancelamento)
    {
        var temp = new[] { Path.GetTempPath(), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp") }
            .Select(t => t.TrimEnd('\\') + "\\").ToArray();
        var limite = DateTime.Now.AddMinutes(10);

        while (DateTime.Now < limite)
        {
            var algum = false;
            foreach (var p in Process.GetProcesses())
            {
                using (p)
                {
                    if (algum || antes.Contains(p.Id)) continue;
                    algum = PareceDesinstalador(p, temp, pastaPrograma, exeDesinstalador);
                }
            }
            if (!algum) return;
            await Task.Delay(2000, cancelamento);
        }
        Log.Info("Desinstalador ainda aberto após 10 minutos; seguindo mesmo assim.");
    }

    private static bool PareceDesinstalador(Process p, string[] temp, string pastaPrograma, string exeDesinstalador)
    {
        // O msiexec fica de fora de propósito: o serviço do Windows Installer continua aberto
        // vários minutos depois de terminar, e o "cmd /c" já espera o msiexec que ele abriu.
        var nome = p.ProcessName;
        if (nome.Equals(exeDesinstalador, StringComparison.OrdinalIgnoreCase) ||
            nome.StartsWith("unins", StringComparison.OrdinalIgnoreCase) || nome.StartsWith("uninst", StringComparison.OrdinalIgnoreCase) ||
            nome.StartsWith("Au_", StringComparison.OrdinalIgnoreCase) || nome.StartsWith("Un_", StringComparison.OrdinalIgnoreCase))
            return true;

        string caminho;
        try { caminho = p.MainModule?.FileName ?? ""; }
        catch { return false; } // processo protegido do sistema: não é o desinstalador

        return temp.Any(t => caminho.StartsWith(t, StringComparison.OrdinalIgnoreCase)) ||
               (pastaPrograma.Length > 0 && caminho.StartsWith(pastaPrograma + "\\", StringComparison.OrdinalIgnoreCase));
    }
}
