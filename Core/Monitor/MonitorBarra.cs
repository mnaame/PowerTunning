using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using static PowerTuning.Core.Nativo;

namespace PowerTuning.Core;

/// <summary>
/// O monitor da barra de tarefas: CPU, RAM, GPU e temperaturas ao lado da bandeja (ou como ícones na
/// bandeja), atualizado a cada 1, 2 ou 5 segundos. Porte do TraySense para dentro do Power Tuning.
///
/// Como funciona:
/// - uma thread em prioridade baixa lê os sensores e, no Windows 11, varre a barra de tarefas (UI Automation);
/// - ao terminar cada leitura, ela avisa a thread da interface com uma mensagem (WM_SAMPLED);
/// - a thread da interface redesenha a barra só se algum número mudou;
/// - com a tela desligada, a leitura para (economia de energia), e volta quando a tela liga.
/// Tudo o que mexe em janela roda na thread da interface, que recebe as mensagens do Windows.
///
/// Desde a v0.12 este arquivo é compilado em DOIS programas:
/// - no monitor leve (PowerTuningMonitor.exe, símbolo MONITOR_LEVE): desenha a barra, os ícones e os avisos;
/// - no Power Tuning: só lê os sensores enquanto a tela Monitor está aberta. Quem desenha é o monitor leve.
/// </summary>
public static class MonitorBarra
{
#if MONITOR_LEVE
    /// <summary>Este processo é o monitor leve: desenha a barra, os ícones da bandeja e os avisos.</summary>
    private static readonly bool DesenhaBarra = true;
#else
    /// <summary>No Power Tuning a barra é do monitor leve: aqui só se lê para a tela Monitor.</summary>
    private static readonly bool DesenhaBarra = false;
#endif

    public static ConfigMonitor Config { get; private set; } = new();

    /// <summary>Leituras atuais (null antes de iniciar). Lidas pela tela Monitor.</summary>
    public static Sensores? Leituras { get; private set; }

    /// <summary>Depois de cada leitura (na thread da interface).</summary>
    public static event Action? Leu;

    /// <summary>Definidos pelo monitor leve: abrir o Power Tuning e fechar o monitor (itens do menu).</summary>
    public static Action? AbrirPowerTuning { get; set; }
    public static Action? SairDoApp { get; set; }

    private const string ClasseMensagens = "PowerTuningMonitor";
    private const int WmLeitura = WM_APP + 2, WmBandeja = WM_APP + 1, WmAviso = WM_APP + 3, WmTirarAviso = WM_APP + 4;
    private const uint IdAviso = 900, IdPrimeiraBateria = 200;
    private static readonly Guid EstadoDaTela = new("6fe69556-704a-47a0-8f24-c28d936fda47"); // GUID_CONSOLE_DISPLAY_STATE

    // Os delegates precisam ficar guardados: se o coletor de lixo apagar, o Windows chamaria um endereço inválido
    private static readonly WndProc ProcMensagens = TratarMensagem, ProcBarra = TratarMensagemBarra;
    private static IntPtr _janela;
    private static int _msgBarraCriada;
    private static Thread? _thread;
    private static readonly AutoResetEvent Acordar = new(false);
    private static volatile bool _sair, _pausado;
    private static int _visualizacoes;
    private static bool _temaClaro;
    private static int _tamanhoIcone = 16;

    private static readonly List<BarraTarefas> Barras = [];
    private static readonly bool[] IconeMostrado = new bool[Sensores.Quantidade];
    private static readonly string[] TextoIcone = new string[Sensores.Quantidade];
    private static readonly IntPtr[] Icone = new IntPtr[Sensores.Quantidade];

    // Bandeja das baterias: um ícone por aparelho (chave -> id, ícone, texto desenhado)
    private static readonly Dictionary<string, (uint Id, IntPtr Icone, string Assinatura)> IconesBateria = [];
    private static uint _proximoIdBateria = IdPrimeiraBateria;
    // Aviso de bateria fraca: balão do Windows, que precisa de um ícone na bandeja (temporário no modo barra)
    private static (string Titulo, string Texto)? _avisoPendente;
    private static bool _iconeAvisoMostrado;
    private static IntPtr _iconeApp;
    private static System.Threading.Timer? _timerAviso;

    /// <summary>Carrega as opções e, se a barra estiver ligada, começa. Chame na thread da interface.</summary>
    public static void Iniciar()
    {
        Config = ConfigMonitor.Carregar();
        AtualizarEstado();
    }

    /// <summary>A tela Monitor está aberta: lê os sensores mesmo com a barra desligada.</summary>
    public static void Visualizar(bool aberta)
    {
        _visualizacoes = Math.Max(0, _visualizacoes + (aberta ? 1 : -1));
        AtualizarEstado();
    }

    /// <summary>Grava as opções e aplica na hora (chamado pela tela e pelo menu).</summary>
    public static void Aplicar()
    {
        Config.Salvar();
        Leituras?.DefinirMascara(Config.Mascara);
        Acordar.Set();
        AtualizarEstado();
        Atualizar(true);
    }

    /// <summary>
    /// Relê as opções do monitor.json (o Power Tuning gravou outras). No monitor leve é chamado quando o
    /// Power Tuning toca o sinal "recarregar"; no Power Tuning, quando a tela Monitor abre (as opções
    /// podem ter mudado pelo menu da barra). Se o arquivo estiver no meio de uma gravação, fica com as atuais.
    /// </summary>
    public static void Recarregar()
    {
        if (ConfigMonitor.TentarCarregar() is not { } nova) return;
        Config = nova;
        // A temperatura da CPU pode ter sido ligada agora (o PawnIO foi instalado pelo Power Tuning)
        if (DesenhaBarra && PawnIO.Estado != EstadoPawnIO.Ok && (Config.Mascara & (1u << (int)Medida.CpuTemp)) != 0 && PawnIO.DriverInstalado())
        {
            PawnIO.Iniciar();
            Leituras?.Remontar();
        }
        Leituras?.DefinirMascara(Config.Mascara);
        foreach (var b in Barras) b.EsquecerPosicao();
        Acordar.Set();
        AtualizarEstado();
        Atualizar(true);
        if (DesenhaBarra && !Config.Ligado) SairDoApp?.Invoke(); // desligado pela tela Monitor
    }

    /// <summary>Liga ou desliga a leitura e a janela de mensagens conforme a barra e a tela Monitor.</summary>
    private static void AtualizarEstado()
    {
        var precisa = DesenhaBarra ? Config.Ligado : _visualizacoes > 0;
        if (precisa && _thread == null) Comecar();
        else if (!precisa && _thread != null) Parar();
        else Atualizar(true);

        // Baterias: junto com o monitor, quando ligadas e com o BatteryHub instalado
        if (_thread != null && Config.Baterias) Baterias.Iniciar();
        else if (Baterias.Rodando) Baterias.Parar();
    }

    private static void Comecar()
    {
        CriarJanelaDeMensagens();
        LerAmbiente();
        _sair = false;
        _thread = new Thread(LacoDeLeitura) { IsBackground = true, Name = "Monitor da barra", Priority = ThreadPriority.BelowNormal };
        _thread.Start();
        Log.Info("Monitor: iniciado.");
    }

    /// <summary>Para a leitura, tira a barra e os ícones. Chamado ao desligar e ao fechar o app.</summary>
    public static void Parar()
    {
        if (_thread == null) return;
        _sair = true;
        Acordar.Set();
        _thread.Join(2000);
        _thread = null;
        Baterias.Parar();
        RemoverTudo();
        Leituras?.Dispose();
        Leituras = null;
        Log.Info("Monitor: parado.");
    }

    // ---------- thread de leitura ----------

    private static void LacoDeLeitura()
    {
        var sensores = new Sensores();
        sensores.DefinirMascara(Config.Mascara);
        Leituras = sensores;
        var volta = 0u;
        var primeira = true;
        while (!_sair)
        {
            if (!_pausado)
            {
                try
                {
                    sensores.Ler();
                    if (DesenhaBarra && Config.Ligado && Config.Modo == ModoMonitor.Barra && volta++ % (Config.IntervaloMs < 2000 ? 2u : 1u) == 0)
                        VarreduraBarras.Varrer();
                }
                catch (Exception ex) { Log.Erro($"Monitor: leitura: {ex.Message}"); }
                PostMessage(_janela, WmLeitura, primeira ? 1 : 0, IntPtr.Zero);
                primeira = false;
            }
            Acordar.WaitOne(_pausado ? Timeout.Infinite : Config.IntervaloMs);
        }
        VarreduraBarras.Liberar();
    }

    // ---------- janela de mensagens ----------

    private static void CriarJanelaDeMensagens()
    {
        if (_janela != IntPtr.Zero) return;
        var instancia = GetModuleHandle(null);
        var classe = new WNDCLASSEX
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEX>(), lpfnWndProc = Marshal.GetFunctionPointerForDelegate(ProcMensagens),
            hInstance = instancia, lpszClassName = ClasseMensagens,
        };
        RegisterClassEx(ref classe);
        var classeBarra = new WNDCLASSEX
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEX>(), lpfnWndProc = Marshal.GetFunctionPointerForDelegate(ProcBarra),
            hInstance = instancia, lpszClassName = BarraTarefas.ClasseJanela, hCursor = LoadCursor(IntPtr.Zero, 32512), // IDC_ARROW
        };
        RegisterClassEx(ref classeBarra);

        _janela = CreateWindowEx(WS_EX_TOOLWINDOW, ClasseMensagens, "Power Tuning - monitor", WS_POPUP, 0, 0, 0, 0,
            IntPtr.Zero, IntPtr.Zero, instancia, IntPtr.Zero);
        _msgBarraCriada = RegisterWindowMessage("TaskbarCreated");
        // O app roda como administrador e o Explorer não: sem isto o Windows bloquearia as mensagens dele para nós
        ChangeWindowMessageFilterEx(_janela, _msgBarraCriada, MSGFLT_ALLOW, IntPtr.Zero);
        ChangeWindowMessageFilterEx(_janela, WmBandeja, MSGFLT_ALLOW, IntPtr.Zero);
        var guid = EstadoDaTela;
        RegisterPowerSettingNotification(_janela, ref guid, 0);

        // As baterias leem em outra thread: avisam a janela por mensagem, e a janela redesenha
        Baterias.Mudou += () => PostMessage(_janela, WmLeitura, 0, IntPtr.Zero);
        // O balão de bateria fraca é só do monitor leve (senão, com a tela Monitor aberta, apareceria duas vezes)
        if (DesenhaBarra)
            Baterias.Avisar = (titulo, texto) =>
            {
                _avisoPendente = (titulo, texto);
                PostMessage(_janela, WmAviso, 0, IntPtr.Zero);
            };
    }

    private static IntPtr TratarMensagem(IntPtr janela, int msg, IntPtr wp, IntPtr lp)
    {
        try
        {
            switch (msg)
            {
                case WmLeitura:
                    Atualizar(false);
                    Leu?.Invoke();
                    if (wp == 1) PrimeiraLeitura();
                    return IntPtr.Zero;
                case WmBandeja:
                    var evento = (int)(lp.ToInt64() & 0xFFFF);
                    if (evento is WM_RBUTTONUP or WM_LBUTTONUP or WM_CONTEXTMENU) Menu();
                    return IntPtr.Zero;
                case WM_SETTINGCHANGE or WM_DISPLAYCHANGE or WM_DPICHANGED:
                    LerAmbiente();
                    Atualizar(true);
                    return IntPtr.Zero;
                case WmAviso:
                    MostrarAviso();
                    return IntPtr.Zero;
                case WmTirarAviso:
                    TirarIconeAviso();
                    return IntPtr.Zero;
                case WM_DEVICECHANGE:
                    if (wp == 0x0007 && Baterias.Rodando) Baterias.AparelhoMudou(); // DBT_DEVNODES_CHANGED: algo entrou/saiu
                    return 1;
                case WM_POWERBROADCAST:
                    if (wp == PBT_APMRESUMEAUTOMATIC && Baterias.Rodando) Baterias.AparelhoMudou(); // voltou da suspensão
                    if (wp == PBT_POWERSETTINGCHANGE)
                    {
                        var s = Marshal.PtrToStructure<POWERBROADCAST_SETTING>(lp);
                        if (s.PowerSetting == EstadoDaTela)
                        {
                            _pausado = s.Data == 0; // 0 = tela desligada
                            Acordar.Set();
                        }
                    }
                    return 1;
            }
            if (msg == _msgBarraCriada && msg != 0)
            {
                // O Explorer reiniciou: a barra e os ícones antigos sumiram junto com ele
                Array.Clear(IconeMostrado);
                foreach (var (_, i) in IconesBateria) if (i.Icone != IntPtr.Zero) DestroyIcon(i.Icone);
                IconesBateria.Clear();
                _iconeAvisoMostrado = false;
                DestruirBarras();
                Atualizar(true);
                return IntPtr.Zero;
            }
        }
        catch (Exception ex) { Log.Erro($"Monitor: mensagem {msg}: {ex}"); }
        return DefWindowProc(janela, msg, wp, lp);
    }

    private static IntPtr TratarMensagemBarra(IntPtr janela, int msg, IntPtr wp, IntPtr lp)
    {
        switch (msg)
        {
            case WM_MOUSEACTIVATE: return MA_NOACTIVATE; // clicar na barra não rouba o foco do app em uso
            case WM_RBUTTONUP: Menu(); return IntPtr.Zero;
            case WM_LBUTTONUP:
                try { Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "taskmgr.exe")) { UseShellExecute = true }); }
                catch (Exception ex) { Log.Erro($"Monitor: Gerenciador de Tarefas: {ex.Message}"); }
                return IntPtr.Zero;
        }
        return DefWindowProc(janela, msg, wp, lp);
    }

    /// <summary>Como o TraySense: na primeira leitura, oferece ligar a temperatura da CPU uma vez e devolve memória.</summary>
    private static void PrimeiraLeitura()
    {
        if (!DesenhaBarra) return;
        if (Config.Ligado && Leituras is { } s && s.Ligada(Medida.CpuTemp) && !s.Ok(Medida.CpuTemp) &&
            PawnIO.Estado is not (EstadoPawnIO.Ok or EstadoPawnIO.NaoSuportado) && !Config.PerguntouTempCpu)
        {
            Config.PerguntouTempCpu = true;
            Config.Salvar();
            _ = LigarTemperaturaCpuAsync(perguntar: true);
        }
        // Devolve ao Windows a memória usada só na partida (o .NET carregando, a primeira leitura)
        SetProcessWorkingSetSize(GetCurrentProcess(), -1, -1);
    }

    private static void LerAmbiente()
    {
        _tamanhoIcone = Math.Clamp(GetSystemMetrics(SM_CXSMICON), 16, 64);
        using var tema = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        _temaClaro = tema?.GetValue("SystemUsesLightTheme") is int v && v != 0;
        DesenhoIcones.ApagarFontes();
    }

    // ---------- desenho ----------

    private static void Atualizar(bool forcar)
    {
        if (_janela == IntPtr.Zero || !DesenhaBarra) return;
        AtualizarIconesBandeja(forcar);
        if (!Config.Ligado || Config.Modo != ModoMonitor.Barra) { DestruirBarras(); return; }

        var todas = BarraTarefas.BarrasDoWindows();
        var principal = todas.FirstOrDefault();
        var haOutras = todas.Count > 1;
        bool Quer(IntPtr b) => Config.MostrarEm switch
        {
            MostrarEm.Todas => true,
            MostrarEm.Outras when haOutras => b != principal,
            _ => b == principal,
        };

        foreach (var b in Barras.ToList())
        {
            if (b.Viva && Quer(b.BarraWindows) && todas.Contains(b.BarraWindows)) continue;
            b.Dispose();
            Barras.Remove(b);
        }
        foreach (var tb in todas)
        {
            if (!Quer(tb) || Barras.Any(b => b.BarraWindows == tb)) continue;
            var nova = new BarraTarefas(tb, tb == principal);
            nova.PrecisaRedesenhar += () => PostMessage(_janela, WmLeitura, 0, IntPtr.Zero);
            Barras.Add(nova);
        }

        var sg = Segmentos();
        foreach (var b in Barras) b.Desenhar(sg, _temaClaro, forcar, Config.Deslocamento);
    }

    private static Segmento[] Segmentos()
    {
        var s = Leituras;
        var frente = _temaClaro ? RGB(0, 0, 0) : RGB(255, 255, 255);
        var lista = new List<Segmento>();
        if (s == null) return [Segmento.Icone(DesenhoBarra.IconeCpu, DesenhoIcones.FormaCpu), Segmento.DeTexto("--", frente)];

        Segmento Pct(Medida m) => Segmento.DeTexto(s.Ok(m) ? $"{(int)(s.Valor(m) + 0.5)}%" : "--", frente);
        Segmento Temp(Medida m)
        {
            if (!s.Ok(m)) return Segmento.DeTexto("--°", frente);
            double t = s.Valor(m), quente = m == Medida.SsdTemp ? 65 : 80, critica = m == Medida.SsdTemp ? 75 : 90;
            var cor = t >= critica ? (_temaClaro ? RGB(200, 25, 25) : RGB(255, 75, 65))
                : t >= quente ? (_temaClaro ? RGB(195, 95, 0) : RGB(255, 170, 55)) : frente;
            return Segmento.DeTexto($"{(int)(t + 0.5)}°", cor);
        }

        var tempCpu = s.Ligada(Medida.CpuTemp) && s.Ok(Medida.CpuTemp);
        if (s.Ligada(Medida.CpuUso) || tempCpu)
        {
            lista.Add(Segmento.Icone(DesenhoBarra.IconeCpu, DesenhoIcones.FormaCpu));
            if (s.Ligada(Medida.CpuUso)) lista.Add(Pct(Medida.CpuUso));
            if (tempCpu) lista.Add(Temp(Medida.CpuTemp));
        }
        if (s.Ligada(Medida.Ram))
        {
            lista.Add(Segmento.Icone(DesenhoBarra.IconeRam, DesenhoIcones.FormaRam));
            lista.Add(Pct(Medida.Ram));
        }
        var tempGpu = s.Ligada(Medida.GpuTemp) && s.Ok(Medida.GpuTemp);
        if (s.Ligada(Medida.GpuUso) || s.Ligada(Medida.Vram) || tempGpu)
        {
            lista.Add(Segmento.Icone('\0'));
            if (s.Ligada(Medida.GpuUso)) lista.Add(Pct(Medida.GpuUso));
            if (tempGpu) lista.Add(Temp(Medida.GpuTemp));
            if (s.Ligada(Medida.Vram))
            {
                lista.Add(Segmento.DeTexto("VRAM", frente, 150));
                lista.Add(Pct(Medida.Vram));
            }
        }
        if (s.Ligada(Medida.SsdTemp) && s.Ok(Medida.SsdTemp))
        {
            lista.Add(Segmento.Icone(DesenhoBarra.IconeDisco));
            lista.Add(Temp(Medida.SsdTemp));
        }
        lista.AddRange(SegmentosBaterias(frente));
        return [.. lista];
    }

    // Cores das baterias (tema escuro / claro): fraca = vermelho, carregando = azul, cheia na tomada = verde
    private static int CorFraca => _temaClaro ? RGB(200, 25, 25) : RGB(255, 75, 65);
    private static int CorCarregando => _temaClaro ? RGB(0, 100, 180) : RGB(60, 170, 255);
    private static int CorCheia => _temaClaro ? RGB(35, 135, 30) : RGB(70, 210, 110);

    /// <summary>"🎧 30%  🖱 93%⚡": ícone do tipo, porcentagem e, se for o caso, o raio (carregando) ou o ✓ (cheia).</summary>
    private static IEnumerable<Segmento> SegmentosBaterias(int frente)
    {
        if (!Config.Baterias) yield break;
        foreach (var a in Baterias.Aparelhos.Where(a => !a.Oculto && a.Leitura.Conectado))
        {
            var alfa = a.Apagado ? 110 : 255;
            yield return Segmento.IconeColorido(a.Icone, frente, alfa);
            yield return Segmento.DeTexto(a.Texto, a.Fraca ? CorFraca : frente, alfa);
            if (a.Cheia) yield return Segmento.IconeColorido('', CorCheia, alfa, anexo: true);           // CheckMark
            else if (a.Leitura.Carregando) yield return Segmento.IconeColorido('', CorCarregando, alfa, anexo: true); // LightningBolt
        }
    }

    private static void AtualizarIconesBandeja(bool forcar)
    {
        var s = Leituras;
        for (var m = 0; m < Sensores.Quantidade; m++)
        {
            var medida = (Medida)m;
            var ligado = Config.Ligado && Config.Modo == ModoMonitor.Bandeja && (Config.Mascara & (1u << m)) != 0 && s != null;
            if (!ligado)
            {
                if (IconeMostrado[m]) { Bandeja(m, NIM_DELETE); IconeMostrado[m] = false; }
                continue;
            }
            var texto = s!.Ok(medida) ? Math.Clamp((int)(s.Valor(medida) + 0.5), 0, 999).ToString() : "--";
            if (!forcar && IconeMostrado[m] && texto == TextoIcone[m]) continue;
            TextoIcone[m] = texto;
            var antigo = Icone[m];
            Icone[m] = DesenhoIcones.CriarIcone(
                DesenhoIcones.PixelsIcone(medida, texto, s.Ok(medida), s.Valor(medida), _temaClaro, _tamanhoIcone), _tamanhoIcone);
            if (!IconeMostrado[m]) { Bandeja(m, NIM_ADD); IconeMostrado[m] = true; }
            else Bandeja(m, NIM_MODIFY);
            if (antigo != IntPtr.Zero) DestroyIcon(antigo);
        }
        AtualizarIconesBaterias(forcar);
    }

    /// <summary>Modo bandeja: um ícone de pilha por aparelho, com a porcentagem dentro.</summary>
    private static void AtualizarIconesBaterias(bool forcar)
    {
        var quer = Config.Ligado && Config.Modo == ModoMonitor.Bandeja && Config.Baterias
            ? Baterias.Aparelhos.Where(a => !a.Oculto && a.Leitura.Conectado).ToList()
            : [];
        foreach (var chave in IconesBateria.Keys.ToList())
            if (quer.All(a => a.Chave != chave)) TirarIconeBateria(chave);

        foreach (var a in quer)
        {
            var texto = a.TemPorcentagem ? a.Porcentagem.ToString() : "--";
            var cor = a.Fraca ? CorFraca : a.Cheia ? CorCheia : a.Leitura.Carregando ? CorCarregando : CorCheia;
            var assinatura = $"{texto}|{cor}|{a.Apagado}|{_temaClaro}|{_tamanhoIcone}|{a.Nome}|{a.Situacao}";
            var existe = IconesBateria.TryGetValue(a.Chave, out var atual);
            if (existe && !forcar && atual.Assinatura == assinatura) continue;

            var px = DesenhoIcones.PixelsIconeBateria(a.TemPorcentagem ? a.Porcentagem : 0, texto, cor, _temaClaro, _tamanhoIcone);
            if (a.Apagado) for (var i = 0; i < px.Length; i++) px[i] = (int)((((uint)px[i] >> 24) * 110 / 255) << 24) | (px[i] & 0xFFFFFF);
            var icone = DesenhoIcones.CriarIcone(px, _tamanhoIcone);
            var id = existe ? atual.Id : _proximoIdBateria++;
            var dados = new NOTIFYICONDATA
            {
                cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(), hWnd = _janela, uID = id,
                uFlags = NIF_ICON | NIF_TIP | NIF_MESSAGE, uCallbackMessage = WmBandeja, hIcon = icone,
                szTip = Limitar($"{a.Nome}: {a.Texto} ({a.Situacao})", 127), szInfo = "", szInfoTitle = "",
            };
            Shell_NotifyIcon(existe ? NIM_MODIFY : NIM_ADD, ref dados);
            if (existe && atual.Icone != IntPtr.Zero) DestroyIcon(atual.Icone);
            IconesBateria[a.Chave] = (id, icone, assinatura);
        }
    }

    private static void TirarIconeBateria(string chave)
    {
        if (!IconesBateria.Remove(chave, out var atual)) return;
        var dados = new NOTIFYICONDATA { cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(), hWnd = _janela, uID = atual.Id, szTip = "", szInfo = "", szInfoTitle = "" };
        Shell_NotifyIcon(NIM_DELETE, ref dados);
        if (atual.Icone != IntPtr.Zero) DestroyIcon(atual.Icone);
    }

    private static string Limitar(string texto, int maximo) => texto.Length <= maximo ? texto : texto[..(maximo - 1)] + "…";

    /// <summary>
    /// Balão "Bateria fraca" do Windows. Ele precisa de um ícone na bandeja: no modo barra, o Power Tuning
    /// põe o próprio ícone por 1 minuto e depois tira (como o Wireless Battery faz).
    /// </summary>
    private static void MostrarAviso()
    {
        if (_avisoPendente is not { } aviso) return;
        _avisoPendente = null;
        if (_iconeApp == IntPtr.Zero && Environment.ProcessPath is { } exe) ExtractIconEx(exe, 0, IntPtr.Zero, out _iconeApp, 1);
        var dados = new NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(), hWnd = _janela, uID = IdAviso,
            uFlags = NIF_ICON | NIF_TIP | NIF_MESSAGE | NIF_INFO, uCallbackMessage = WmBandeja, hIcon = _iconeApp,
            szTip = "Power Tuning", szInfoTitle = Limitar(aviso.Titulo, 63), szInfo = Limitar(aviso.Texto, 255), dwInfoFlags = NIIF_WARNING,
        };
        Shell_NotifyIcon(_iconeAvisoMostrado ? NIM_MODIFY : NIM_ADD, ref dados);
        _iconeAvisoMostrado = true;
        _timerAviso?.Dispose();
        _timerAviso = new System.Threading.Timer(_ => PostMessage(_janela, WmTirarAviso, 0, IntPtr.Zero), null, 60_000, Timeout.Infinite);
    }

    private static void TirarIconeAviso()
    {
        if (!_iconeAvisoMostrado) return;
        var dados = new NOTIFYICONDATA { cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(), hWnd = _janela, uID = IdAviso, szTip = "", szInfo = "", szInfoTitle = "" };
        Shell_NotifyIcon(NIM_DELETE, ref dados);
        _iconeAvisoMostrado = false;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconEx(string arquivo, int indice, IntPtr grandes, out IntPtr pequeno, uint quantidade);

    private static void Bandeja(int m, int acao)
    {
        var dados = new NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(), hWnd = _janela, uID = (uint)(m + 1),
            uFlags = NIF_ICON | NIF_TIP | NIF_MESSAGE, uCallbackMessage = WmBandeja, hIcon = Icone[m],
            szTip = DicaDe((Medida)m), szInfo = "", szInfoTitle = "",
        };
        Shell_NotifyIcon(acao, ref dados);
    }

    /// <summary>Texto ao passar o mouse sobre o ícone da bandeja.</summary>
    public static string DicaDe(Medida m)
    {
        var s = Leituras;
        if (s == null || !s.Ok(m)) return $"{Sensores.Nomes[(int)m]}: sem leitura";
        var v = s.Valor(m);
        return m switch
        {
            Medida.Ram => $"RAM: {v:F0}%  ({s.RamUsadaGB:F1} / {s.RamTotalGB:F1} GB)",
            Medida.Vram => $"VRAM: {v:F0}%  ({s.VramUsadaGB:F1} / {s.VramTotalGB:F1} GB)",
            Medida.GpuUso => $"GPU: {v:F0}%  {s.NomeGpu}",
            Medida.CpuTemp => $"Temperatura da CPU: {v:F0} °C",
            Medida.GpuTemp => $"Temperatura da GPU: {v:F0} °C",
            Medida.SsdTemp => $"Temperatura do SSD: {v:F0} °C",
            _ => $"CPU: {v:F0}%",
        };
    }

    private static void DestruirBarras()
    {
        foreach (var b in Barras) b.Dispose();
        Barras.Clear();
    }

    private static void RemoverTudo()
    {
        for (var m = 0; m < Sensores.Quantidade; m++)
        {
            if (IconeMostrado[m]) Bandeja(m, NIM_DELETE);
            IconeMostrado[m] = false;
            if (Icone[m] != IntPtr.Zero) { DestroyIcon(Icone[m]); Icone[m] = IntPtr.Zero; }
        }
        foreach (var chave in IconesBateria.Keys.ToList()) TirarIconeBateria(chave);
        TirarIconeAviso();
        DestruirBarras();
    }

    // ---------- ações (menu e tela Monitor) ----------

    public static void AlternarMedida(Medida m)
    {
        var nova = Config.Mascara ^ (1u << (int)m);
        if (nova == 0) return; // pelo menos uma
        Config.Mascara = nova;
        Aplicar();
    }

    public static void Mover(int passo)
    {
        Config.Deslocamento = passo == 0 ? 0 : Config.Deslocamento + passo;
        foreach (var b in Barras) b.EsquecerPosicao();
        Aplicar();
    }

    /// <summary>Liga a temperatura da CPU: instala o PawnIO (com confirmação) se ainda não estiver instalado.</summary>
    private static List<AparelhoBateria> _aparelhosDoMenu = [];

    /// <summary>Esconde ou volta a mostrar um aparelho na barra (continua sendo lido e aparece na tela Monitor).</summary>
    public static void AlternarOculto(string chave)
    {
        if (!Config.AparelhosOcultos.Remove(chave)) Config.AparelhosOcultos.Add(chave);
        Aplicar();
    }

    /// <summary>
    /// Liga as baterias. Na primeira vez, baixa o BatteryHub (com confirmação): é um programa separado, de
    /// código aberto, que o Power Tuning usa como "motor" para conversar com os receptores sem fio.
    /// </summary>
    public static async Task<string> LigarBateriasAsync()
    {
        if (!MotorBatteryHub.Instalado)
        {
            var texto = "Mostrar a bateria dos aparelhos sem fio (mouse, fone, teclado, controle)?\n\n" +
                        $"O Power Tuning usa o BatteryHub {MotorBatteryHub.Versao} para isso: um programa pequeno (1,5 MB), gratuito e de código " +
                        "aberto (licença GPL-3.0), que conversa com mais de 100 marcas. Ele é baixado do GitHub oficial do projeto, conferido " +
                        "pela assinatura publicada e guardado em Arquivos de Programas\\PowerTuning.";
            if (MessageBox(IntPtr.Zero, texto, "Power Tuning - baterias", 0x4 | 0x20 | 0x40000) != 6) return "Cancelado.";
            var (ok, mensagem) = await MotorBatteryHub.InstalarAsync();
            if (!ok)
            {
                MessageBox(IntPtr.Zero, mensagem, "Power Tuning - baterias", 0x30 | 0x40000);
                return mensagem;
            }
        }
        Config.Baterias = true;
        Aplicar();
        Baterias.LerAgora();
        return "Baterias ligadas.";
    }

    public static async Task<string> LigarTemperaturaCpuAsync(bool perguntar)
    {
        PawnIO.Iniciar();
        Leituras?.Remontar();
        Acordar.Set();
        switch (PawnIO.Estado)
        {
            case EstadoPawnIO.Ok:
                return "A temperatura da CPU está ligada.";
            case EstadoPawnIO.NaoSuportado or EstadoPawnIO.Falhou or EstadoPawnIO.SemModulo:
                return "Este processador não tem suporte à temperatura (Intel Core e AMD Ryzen/EPYC têm).";
        }
        var texto = "Mostrar a temperatura da CPU?\n\n" +
                    "O Windows não deixa os programas lerem o sensor da CPU sozinhos, então o Power Tuning instala o PawnIO: " +
                    "um driver pequeno, assinado e de código aberto (o mesmo do LibreHardwareMonitor). O instalador é baixado do " +
                    "GitHub oficial e conferido antes de rodar. Dá para remover a qualquer hora em Configurações > Aplicativos.";
        if (MessageBox(IntPtr.Zero, texto, "Power Tuning - temperatura da CPU", 0x4 | 0x20 | 0x40000) != 6) // SIM/NÃO, pergunta, topo
            return "Instalação cancelada.";
        var (_, mensagem) = await PawnIO.InstalarAsync();
        Leituras?.Remontar();
        Acordar.Set();
        if (!perguntar || PawnIO.Estado != EstadoPawnIO.Ok)
            MessageBox(IntPtr.Zero, mensagem, "Power Tuning - temperatura da CPU", 0x40 | 0x40000);
        return mensagem;
    }

    private static void Menu()
    {
        var s = Leituras;
        var menu = CreatePopupMenu();
        var intervalos = CreatePopupMenu();
        var onde = CreatePopupMenu();
        var ondeNoMenu = false;
        try
        {
            AppendMenu(menu, MF_STRING, 500, "Abrir o Power Tuning");
            AppendMenu(menu, MF_SEPARATOR, 0, null);
            for (var m = 0; m < Sensores.Quantidade; m++)
            {
                var medida = (Medida)m;
                var rotulo = Sensores.Nomes[m];
                var ligada = (Config.Mascara & (1u << m)) != 0;
                if (medida == Medida.CpuTemp && PawnIO.Estado == EstadoPawnIO.Ok) rotulo += "  (sensor da CPU)";
                else if (Sensores.EhTemperatura(medida) && ligada && s != null && !s.Ok(medida)) rotulo += "  (sem sensor)";
                AppendMenu(menu, MF_STRING | (ligada ? MF_CHECKED : 0), 100 + m, rotulo);
            }
            if (PawnIO.Estado is not (EstadoPawnIO.Ok or EstadoPawnIO.NaoSuportado))
                AppendMenu(menu, MF_STRING, 320, "Ligar a temperatura da CPU...");
            AppendMenu(menu, MF_SEPARATOR, 0, null);

            // Baterias: cada aparelho marcado aparece na barra; clicar esconde ou mostra
            AppendMenu(menu, MF_STRING | (Config.Baterias ? MF_CHECKED : 0), 700, "Bateria dos aparelhos sem fio");
            _aparelhosDoMenu = Config.Baterias ? Baterias.Aparelhos.Take(20).ToList() : [];
            for (var i = 0; i < _aparelhosDoMenu.Count; i++)
            {
                var a = _aparelhosDoMenu[i];
                AppendMenu(menu, MF_STRING | (a.Oculto ? 0 : MF_CHECKED), 600 + i, $"      {a.Tipo}: {a.Nome}  ({a.Texto})");
            }
            if (Config.Baterias)
            {
                if (_aparelhosDoMenu.Count == 0)
                    AppendMenu(menu, MF_STRING | MF_GRAYED, 0, Baterias.UltimaLeitura == null ? "      Procurando aparelhos..." : "      Nenhum aparelho com bateria encontrado");
                AppendMenu(menu, MF_STRING, 701, "      Atualizar as baterias agora");
            }
            AppendMenu(menu, MF_SEPARATOR, 0, null);
            AppendMenu(menu, MF_STRING | (Config.Modo == ModoMonitor.Barra ? MF_CHECKED : 0), 310, "Números grandes na barra de tarefas");
            if (Config.Modo == ModoMonitor.Barra)
            {
                AppendMenu(onde, MF_STRING | (Config.MostrarEm == MostrarEm.Principal ? MF_CHECKED : 0), 330, "Barra de tarefas principal");
                AppendMenu(onde, MF_STRING | (Config.MostrarEm == MostrarEm.Todas ? MF_CHECKED : 0), 331, "Todas as barras de tarefas");
                AppendMenu(onde, MF_STRING | (Config.MostrarEm == MostrarEm.Outras ? MF_CHECKED : 0), 332, "Só nos outros monitores");
                AppendMenu(menu, MF_POPUP, onde, "Mostrar em");
                ondeNoMenu = true;
                AppendMenu(menu, MF_STRING, 311, "Mover para a esquerda");
                AppendMenu(menu, MF_STRING, 312, "Mover para a direita");
                AppendMenu(menu, MF_STRING, 313, "Voltar à posição original");
            }
            AppendMenu(intervalos, MF_STRING | (Config.IntervaloMs == 1000 ? MF_CHECKED : 0), 200, "1 segundo");
            AppendMenu(intervalos, MF_STRING | (Config.IntervaloMs == 2000 ? MF_CHECKED : 0), 201, "2 segundos");
            AppendMenu(intervalos, MF_STRING | (Config.IntervaloMs == 5000 ? MF_CHECKED : 0), 202, "5 segundos (menor consumo)");
            AppendMenu(menu, MF_POPUP, intervalos, "Atualizar a cada");
            AppendMenu(menu, MF_SEPARATOR, 0, null);
            AppendMenu(menu, MF_STRING, 399, "Fechar até o próximo logon");
            AppendMenu(menu, MF_STRING, 398, "Desligar o monitor (não abre mais com o Windows)");

            GetCursorPos(out var p);
            SetForegroundWindow(_janela);
            var cmd = TrackPopupMenu(menu, TPM_RIGHTBUTTON | TPM_RETURNCMD | TPM_NONOTIFY, p.X, p.Y, 0, _janela, IntPtr.Zero);
            PostMessage(_janela, WM_NULL, IntPtr.Zero, IntPtr.Zero);
            ExecutarComando(cmd);
        }
        finally
        {
            DestroyMenu(menu); // apaga junto os submenus que estão dentro dele
            if (!ondeNoMenu) DestroyMenu(onde);
        }
    }

    private static void ExecutarComando(int cmd)
    {
        switch (cmd)
        {
            case >= 100 and < 100 + Sensores.Quantidade: AlternarMedida((Medida)(cmd - 100)); break;
            case 200 or 201 or 202:
                Config.IntervaloMs = cmd switch { 200 => 1000, 201 => 2000, _ => 5000 };
                Aplicar();
                break;
            case 310:
                Config.Modo = Config.Modo == ModoMonitor.Barra ? ModoMonitor.Bandeja : ModoMonitor.Barra;
                Aplicar();
                break;
            case 311: Mover(-10); break;
            case 312: Mover(10); break;
            case 313: Mover(0); break;
            case 320: _ = LigarTemperaturaCpuAsync(perguntar: false); break;
            case 330 or 331 or 332:
                Config.MostrarEm = (MostrarEm)(cmd - 330);
                Aplicar();
                break;
            case 398:
                // A tarefa do logon continua, mas abre, vê "desligado" e fecha na hora; o Power Tuning apaga a tarefa
                // na próxima vez que abrir (MonitorLeve.ConferirAsync)
                Config.Ligado = false;
                Config.Salvar();
                Log.Info("Monitor: desligado pelo menu da barra.");
                SairDoApp?.Invoke();
                break;
            case 399: SairDoApp?.Invoke(); break;
            case 500: AbrirPowerTuning?.Invoke(); break;
            case >= 600 and < 620 when cmd - 600 < _aparelhosDoMenu.Count:
                AlternarOculto(_aparelhosDoMenu[cmd - 600].Chave);
                break;
            case 700:
                if (Config.Baterias) { Config.Baterias = false; Aplicar(); }
                else _ = LigarBateriasAsync();
                break;
            case 701: Baterias.LerAgora(); break;
        }
    }
}
