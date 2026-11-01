using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace PowerTuning.Core;

/// <summary>Um item apagado, com o que é preciso para devolvê-lo.</summary>
public class ItemApagado
{
    public TipoSobra Tipo { get; set; }
    public string Caminho { get; set; } = "";
    public RegistryHive Hive { get; set; }
    public string Chave { get; set; } = "";
    public string NomeValor { get; set; } = "";
    public string Nome { get; set; } = "";
    public long Bytes { get; set; }

    /// <summary>Arquivo de backup dentro da pasta da desinstalação (.reg ou .xml).</summary>
    public string Backup { get; set; } = "";

    /// <summary>Valor de inicialização: o texto e o tipo, para escrever de volta.</summary>
    public string Dados { get; set; } = "";
    public RegistryValueKind TipoValor { get; set; }

    /// <summary>A entrada "ligado/desligado" do Gerenciador de Tarefas (StartupApproved), em Base64.</summary>
    public string ChaveAprovado { get; set; } = "";
    public string DadosAprovado { get; set; } = "";

    public bool Apagado { get; set; }
    public string Erro { get; set; } = "";
}

/// <summary>Uma limpeza de sobras guardada em desinstalacoes\AAAA-MM-DD_HHmm_Programa\manifesto.json.</summary>
public class Desinstalacao
{
    public DateTime Data { get; set; }
    public string Programa { get; set; } = "";
    public bool Restaurado { get; set; }
    public List<ItemApagado> Itens { get; set; } = [];

    [JsonIgnore] public string Pasta { get; set; } = "";

    // Para a lista em Configurações
    [JsonIgnore] public string DataTexto => Data.ToString("dd/MM/yyyy HH:mm");
    [JsonIgnore] public int QuantidadeApagados => Itens.Count(i => i.Apagado);
    [JsonIgnore] public string Tamanho => Formato.Bytes(Itens.Where(i => i.Apagado).Sum(i => i.Bytes));
    [JsonIgnore] public string Estado => Restaurado ? "Restaurado" : $"{QuantidadeApagados} item(ns), {Tamanho}";
}

public record ResultadoLimpezaSobras(int Apagados, int Falhas, long Bytes, List<string> Erros);

/// <summary>
/// Apaga as sobras escolhidas pelo técnico SEM perder nada: o registro, os serviços e as tarefas
/// ganham backup (.reg/.xml) antes de sair, e pastas, arquivos e atalhos vão para a Lixeira.
/// </summary>
public static class Desinstalacoes
{
    public static readonly string PastaBase = Path.Combine(Log.Pasta, "desinstalacoes");
    private const string Manifesto = "manifesto.json";

    // Ordem segura: primeiro o que pode estar segurando arquivos (serviços, tarefas),
    // depois inicialização e arquivos, e o registro por último.
    private static int Ordem(TipoSobra t) => t switch
    {
        TipoSobra.Servico => 0,
        TipoSobra.Tarefa => 1,
        TipoSobra.ValorRegistro => 2,
        TipoSobra.Atalho or TipoSobra.Arquivo => 3,
        TipoSobra.Pasta => 4,
        _ => 5,
    };

    public static Task<ResultadoLimpezaSobras> ApagarAsync(string programa, IReadOnlyList<Sobra> sobras) => Task.Run(async () =>
    {
        var registro = new Desinstalacao { Data = DateTime.Now, Programa = programa };
        registro.Pasta = CriarPasta(programa, registro.Data);
        Log.Info($"Limpando {sobras.Count} sobra(s) de {programa}. Backup em {registro.Pasta}");

        // Dentro de cada tipo, o mais "fundo" primeiro (filha antes da pasta/chave do editor)
        var fila = sobras.OrderBy(s => Ordem(s.Tipo)).ThenByDescending(s => s.Caminho.Length).ToList();
        var erros = new List<string>();
        var numero = 0;

        foreach (var s in fila)
        {
            var item = new ItemApagado
            {
                Tipo = s.Tipo, Caminho = s.Caminho, Hive = s.Hive, Chave = s.Chave,
                NomeValor = s.NomeValor, Nome = s.Nome, Bytes = s.Bytes,
            };
            numero++;
            try
            {
                var feito = s.Tipo switch
                {
                    TipoSobra.ChaveRegistro => await ApagarChaveAsync(item, registro.Pasta, numero),
                    TipoSobra.ValorRegistro => ApagarValor(item),
                    TipoSobra.Servico => await ApagarServicoAsync(item, registro.Pasta, numero),
                    TipoSobra.Tarefa => await ApagarTarefaAsync(item, registro.Pasta, numero),
                    _ => ParaLixeira(item),
                };
                item.Apagado = feito;
                if (feito) Log.Info($"Sobra apagada: {s.TipoTexto} {s.Caminho}");
            }
            catch (Exception ex)
            {
                item.Erro = ex.Message;
            }

            if (!item.Apagado && item.Erro.Length > 0)
            {
                erros.Add($"{s.Caminho}: {item.Erro}");
                Log.Erro($"Sobra não apagada: {s.Caminho}: {item.Erro}");
            }
            registro.Itens.Add(item);
            Gravar(registro);   // grava a cada item: se algo travar no meio, o backup do que já saiu está salvo
        }

        var apagados = registro.Itens.Where(i => i.Apagado).ToList();
        var bytes = apagados.Sum(i => i.Bytes);
        if (apagados.Count > 0)
            Atendimento.Registrar($"Limpou {apagados.Count} sobra(s) de \"{programa}\" ({Formato.Bytes(bytes)})");
        return new ResultadoLimpezaSobras(apagados.Count, erros.Count, bytes, erros);
    });

    private static string CriarPasta(string programa, DateTime data)
    {
        var limpo = string.Concat(programa.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)).Trim();
        if (limpo.Length > 40) limpo = limpo[..40].Trim();
        var pasta = Path.Combine(PastaBase, $"{data:yyyy-MM-dd_HHmmss}_{limpo}");
        Directory.CreateDirectory(pasta);
        return pasta;
    }

    private static void Gravar(Desinstalacao d) => ArquivoJson.Gravar(Path.Combine(d.Pasta, Manifesto), d);

    private static string RaizReg(RegistryHive hive) => hive switch
    {
        RegistryHive.LocalMachine => "HKLM",
        RegistryHive.Users => "HKU",
        _ => "HKCU",
    };

    // Aspas simples dentro de texto PowerShell entre '...' são escritas dobradas ('')
    private static string Ps(string texto) => texto.Replace("'", "''");

    // ---------- Registro ----------

    private static async Task<bool> ApagarChaveAsync(ItemApagado item, string pasta, int numero)
    {
        using (var raiz = RegistryKey.OpenBaseKey(item.Hive, RegistryView.Registry64))
        using (var k = raiz.OpenSubKey(item.Chave))
            if (k == null) return true;   // já saiu (estava dentro de outra chave apagada)

        // Sem backup, nada é apagado
        item.Backup = $"{numero:00}_chave.reg";
        await ExportarAsync($@"{RaizReg(item.Hive)}\{item.Chave}", Path.Combine(pasta, item.Backup));

        using var baseChave = RegistryKey.OpenBaseKey(item.Hive, RegistryView.Registry64);
        baseChave.DeleteSubKeyTree(item.Chave, throwOnMissingSubKey: false);
        return true;
    }

    private static async Task ExportarAsync(string chave, string arquivo)
    {
        var r = await ComandoRunner.ExecutarAsync("reg.exe", $"export \"{chave}\" \"{arquivo}\" /y /reg:64");
        if (!r.Sucesso || !File.Exists(arquivo))
            throw new InvalidOperationException($"não foi possível fazer o backup ({r.Tudo})");
    }

    /// <summary>Onde o Windows guarda se um item de inicialização está ligado (Gerenciador de Tarefas > Inicializar).</summary>
    private static string ChaveAprovado(string chaveRun) =>
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\" +
        (chaveRun.Contains("WOW6432Node", StringComparison.OrdinalIgnoreCase) ? "Run32" : "Run");

    private static bool ApagarValor(ItemApagado item)
    {
        using var raiz = RegistryKey.OpenBaseKey(item.Hive, RegistryView.Registry64);
        using var k = raiz.OpenSubKey(item.Chave, writable: true);
        var valor = k?.GetValue(item.NomeValor, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (k == null || valor == null) return true;

        item.Dados = valor.ToString() ?? "";
        item.TipoValor = k.GetValueKind(item.NomeValor);

        // A marcação de ligado/desligado vai junto (e também tem backup)
        var aprovado = item.Chave.Contains("RunOnce", StringComparison.OrdinalIgnoreCase) ? "" : ChaveAprovado(item.Chave);
        if (aprovado.Length > 0)
        {
            using var ka = raiz.OpenSubKey(aprovado, writable: true);
            if (ka?.GetValue(item.NomeValor) is byte[] bytes)
            {
                item.ChaveAprovado = aprovado;
                item.DadosAprovado = Convert.ToBase64String(bytes);
                ka.DeleteValue(item.NomeValor, throwOnMissingValue: false);
            }
        }

        k.DeleteValue(item.NomeValor, throwOnMissingValue: false);
        return true;
    }

    // ---------- Serviços ----------

    private static async Task<bool> ApagarServicoAsync(ItemApagado item, string pasta, int numero)
    {
        var chave = $@"SYSTEM\CurrentControlSet\Services\{item.Nome}";
        using (var raiz = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
        using (var k = raiz.OpenSubKey(chave))
            if (k == null) return true;

        item.Backup = $"{numero:00}_servico.reg";
        await ExportarAsync($@"HKLM\{chave}", Path.Combine(pasta, item.Backup));

        await ComandoRunner.ExecutarAsync("sc.exe", $"stop \"{item.Nome}\"");
        await Task.Delay(1500);   // dá tempo do serviço parar e soltar os arquivos
        var r = await ComandoRunner.ExecutarAsync("sc.exe", $"delete \"{item.Nome}\"");
        if (!r.Sucesso) item.Erro = r.Tudo;
        return r.Sucesso;
    }

    // ---------- Tarefas agendadas ----------

    private static (string Pasta, string Nome) SepararTarefa(string caminho)
    {
        var i = caminho.LastIndexOf('\\');
        return i < 0 ? ("\\", caminho) : (caminho[..(i + 1)], caminho[(i + 1)..]);
    }

    private static async Task<bool> ApagarTarefaAsync(ItemApagado item, string pasta, int numero)
    {
        var (caminhoTarefa, nome) = SepararTarefa(item.Nome);
        item.Backup = $"{numero:00}_tarefa.xml";
        var arquivo = Path.Combine(pasta, item.Backup);

        var r = await Sistema.PowerShellAsync(
            $"$t = Get-ScheduledTask -TaskPath '{Ps(caminhoTarefa)}' -TaskName '{Ps(nome)}' -ErrorAction SilentlyContinue; " +
            "if (-not $t) { 'SUMIU'; exit 0 }; " +
            $"$x = Export-ScheduledTask -TaskPath '{Ps(caminhoTarefa)}' -TaskName '{Ps(nome)}' -ErrorAction Stop; " +
            $"[IO.File]::WriteAllText('{Ps(arquivo)}', $x, [Text.Encoding]::Unicode); " +
            $"Unregister-ScheduledTask -TaskPath '{Ps(caminhoTarefa)}' -TaskName '{Ps(nome)}' -Confirm:$false -ErrorAction Stop");
        if (r.Saida.Contains("SUMIU")) { item.Backup = ""; return true; }
        if (!r.Sucesso) item.Erro = r.Tudo;
        return r.Sucesso;
    }

    // ---------- Lixeira ----------

    private static bool ParaLixeira(ItemApagado item)
    {
        if (!Directory.Exists(item.Caminho) && !File.Exists(item.Caminho)) return true;
        if (item.Tipo == TipoSobra.Pasta && Sobras.PastaIntocavel(item.Caminho))
            throw new InvalidOperationException("pasta protegida");   // última trava, mesmo que algo escape da busca

        var erro = Lixeira.Enviar(item.Caminho);
        if (erro != 0) item.Erro = $"não foi para a Lixeira (código {erro}; arquivo em uso?)";
        return erro == 0 && !Directory.Exists(item.Caminho) && !File.Exists(item.Caminho);
    }

    // ---------- Histórico e restauração ----------

    public static List<Desinstalacao> Listar()
    {
        if (!Directory.Exists(PastaBase)) return [];
        var lista = new List<Desinstalacao>();
        foreach (var pasta in Directory.EnumerateDirectories(PastaBase))
        {
            var arquivo = Path.Combine(pasta, Manifesto);
            if (!File.Exists(arquivo)) continue;
            var d = ArquivoJson.Ler<Desinstalacao>(arquivo);
            d.Pasta = pasta;
            if (d.Itens.Count > 0) lista.Add(d);
        }
        return lista.OrderByDescending(d => d.Data).ToList();
    }

    /// <summary>
    /// Devolve registro, valores de inicialização e tarefas. Serviços voltam depois de reiniciar.
    /// Pastas, arquivos e atalhos estão na Lixeira (o técnico restaura por lá).
    /// </summary>
    public static Task<string> RestaurarAsync(Desinstalacao d) => Task.Run(async () =>
    {
        int voltou = 0, naLixeira = 0, servicos = 0;
        var falhas = new List<string>();

        // Ordem inversa: o registro volta antes, os serviços e tarefas depois
        foreach (var item in Enumerable.Reverse(d.Itens).Where(i => i.Apagado))
        {
            try
            {
                switch (item.Tipo)
                {
                    case TipoSobra.ChaveRegistro or TipoSobra.Servico when item.Backup.Length > 0:
                        var r = await ComandoRunner.ExecutarAsync("reg.exe", $"import \"{Path.Combine(d.Pasta, item.Backup)}\" /reg:64");
                        if (!r.Sucesso) throw new InvalidOperationException(r.Tudo);
                        if (item.Tipo == TipoSobra.Servico) servicos++; else voltou++;
                        break;

                    case TipoSobra.ValorRegistro:
                        using (var raiz = RegistryKey.OpenBaseKey(item.Hive, RegistryView.Registry64))
                        {
                            using (var k = raiz.CreateSubKey(item.Chave, writable: true))
                                k.SetValue(item.NomeValor, item.Dados, item.TipoValor == RegistryValueKind.ExpandString ? RegistryValueKind.ExpandString : RegistryValueKind.String);
                            if (item.ChaveAprovado.Length > 0)
                            {
                                using var ka = raiz.CreateSubKey(item.ChaveAprovado, writable: true);
                                ka.SetValue(item.NomeValor, Convert.FromBase64String(item.DadosAprovado), RegistryValueKind.Binary);
                            }
                        }
                        voltou++;
                        break;

                    case TipoSobra.Tarefa when item.Backup.Length > 0:
                        var t = await ComandoRunner.ExecutarAsync("schtasks.exe",
                            $"/create /xml \"{Path.Combine(d.Pasta, item.Backup)}\" /tn \"{item.Nome}\" /f");
                        if (!t.Sucesso) throw new InvalidOperationException(t.Tudo);
                        voltou++;
                        break;

                    case TipoSobra.Pasta or TipoSobra.Arquivo or TipoSobra.Atalho:
                        naLixeira++;
                        break;
                }
            }
            catch (Exception ex)
            {
                falhas.Add($"{item.Caminho}: {ex.Message}");
                Log.Erro($"Restaurar {item.Caminho}: {ex.Message}");
            }
        }

        d.Restaurado = true;
        Gravar(d);
        Log.Info($"Restaurada a limpeza de {d.Programa} ({d.DataTexto}): {voltou} item(ns), {servicos} serviço(s), {falhas.Count} falha(s)");
        Atendimento.Registrar($"Restaurou as sobras apagadas de \"{d.Programa}\"");

        var partes = new List<string> { $"{voltou} item(ns) do registro e de tarefas voltaram." };
        if (servicos > 0) partes.Add($"{servicos} serviço(s) voltam depois de reiniciar o PC.");
        if (naLixeira > 0) partes.Add($"{naLixeira} pasta(s)/atalho(s) estão na Lixeira: restaure por lá.");
        if (falhas.Count > 0) partes.Add($"{falhas.Count} falha(s), detalhes no log.");
        return string.Join(" ", partes);
    });
}

/// <summary>
/// Manda arquivos e pastas para a Lixeira pela API do Windows (SHFileOperation),
/// a mesma que o Explorer usa. Se o item não couber na Lixeira, o Windows pergunta antes de apagar de vez.
/// </summary>
internal static class Lixeira
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public uint wFunc;
        public string pFrom;
        public string? pTo;
        public ushort fFlags;
        public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public string? lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref SHFILEOPSTRUCT operacao);

    private const uint FO_DELETE = 0x0003;
    private const ushort FOF_SILENT = 0x0004, FOF_NOCONFIRMATION = 0x0010, FOF_ALLOWUNDO = 0x0040,
                         FOF_NOERRORUI = 0x0400, FOF_WANTNUKEWARNING = 0x4000;

    /// <returns>0 = foi para a Lixeira; outro número = erro do Windows.</returns>
    public static int Enviar(string caminho)
    {
        var op = new SHFILEOPSTRUCT
        {
            wFunc = FO_DELETE,
            pFrom = caminho + "\0\0",   // a API exige a lista terminada em dois caracteres nulos
            fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI | FOF_WANTNUKEWARNING,
        };
        var r = SHFileOperation(ref op);
        return r != 0 ? r : op.fAnyOperationsAborted ? -1 : 0;
    }
}
