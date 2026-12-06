using System.Runtime.InteropServices;

namespace PowerTuning.Core;

/// <summary>
/// UI Automation (a API de acessibilidade do Windows) chamada direto pelo COM, sem a biblioteca do WPF.
/// Antes a barra usava System.Windows.Automation, que só existe junto com o WPF; o monitor leve (v0.12)
/// não carrega o WPF, então conversa com o UIAutomationCore.dll do Windows do mesmo jeito que o
/// Sensores conversa com o DXGI: pela tabela de métodos do objeto COM (vtable).
///
/// Só faz uma coisa: lista as caixas (classe, posição na tela, visível ou não) de tudo o que existe
/// dentro de uma janela. É o que a VarreduraBarras precisa para achar os botões dos apps e a bandeja.
/// Um objeto por thread (COM): é criado e usado só na thread de leitura do monitor.
/// </summary>
internal sealed class AutomacaoUia : IDisposable
{
    // Identificadores fixos da UI Automation (UIAutomationClient.h)
    private static readonly Guid ClsidCUIAutomation = new("ff48dba4-60ef-4201-aa87-54103eef594e");
    private static readonly Guid IidIUIAutomation = new("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee");
    private const int PropClassName = 30012, PropBoundingRectangle = 30001, PropIsOffscreen = 30022;
    private const int TreeScopeElement = 1, TreeScopeDescendants = 4, ModoElementoNenhum = 0;

    // Posição de cada método na vtable: 3 do IUnknown (QueryInterface, AddRef, Release) + a ordem no .h
    private const int UiaElementFromHandle = 3 + 3, UiaCreateCacheRequest = 3 + 17, UiaCreateTrueCondition = 3 + 18;
    private const int CacheAddProperty = 3 + 0, CachePutTreeScope = 3 + 4, CachePutElementMode = 3 + 8;
    private const int ElemFindAllBuildCache = 3 + 5, ElemCachedClassName = 3 + 59, ElemCachedIsOffscreen = 3 + 67,
        ElemCachedBoundingRectangle = 3 + 72;
    private const int ListaLength = 3 + 0, ListaGetElement = 3 + 1;

    private IntPtr _uia, _cache, _condicao;

    /// <summary>Uma caixa achada dentro da janela (coordenadas de tela, em pixels).</summary>
    public readonly record struct Caixa(string Classe, int Esquerda, int Topo, int Direita, int Baixo, bool ForaDaTela)
    {
        public int Largura => Direita - Esquerda;
        public int Altura => Baixo - Topo;
    }

    private AutomacaoUia() { }

    /// <summary>Cria o objeto da UI Automation nesta thread, ou null se o Windows não tiver (muito raro).</summary>
    public static AutomacaoUia? Criar()
    {
        // COM precisa ser iniciado em cada thread que o usa. MTA = "várias threads", o recomendado para clientes da UIA.
        // Se a thread já estava iniciada de outro jeito (RPC_E_CHANGED_MODE), segue assim mesmo.
        CoInitializeEx(IntPtr.Zero, 0);
        var clsid = ClsidCUIAutomation;
        var iid = IidIUIAutomation;
        if (CoCreateInstance(ref clsid, IntPtr.Zero, 1 /* CLSCTX_INPROC_SERVER */, ref iid, out var uia) < 0 || uia == IntPtr.Zero)
            return null;

        var a = new AutomacaoUia { _uia = uia };
        try
        {
            // Pedido de cache: busca as 3 propriedades de todos os itens numa ida só ao Explorer (bem mais rápido)
            Ok(Metodo<CriarObjetoFn>(uia, UiaCreateCacheRequest)(uia, out a._cache));
            Ok(Metodo<CriarObjetoFn>(uia, UiaCreateTrueCondition)(uia, out a._condicao));
            var add = Metodo<AddPropertyFn>(a._cache, CacheAddProperty);
            Ok(add(a._cache, PropClassName));
            Ok(add(a._cache, PropBoundingRectangle));
            Ok(add(a._cache, PropIsOffscreen));
            Ok(Metodo<PutIntFn>(a._cache, CachePutTreeScope)(a._cache, TreeScopeElement));
            Ok(Metodo<PutIntFn>(a._cache, CachePutElementMode)(a._cache, ModoElementoNenhum));
            return a;
        }
        catch (COMException ex)
        {
            Log.Erro($"Monitor: UI Automation: 0x{ex.HResult:X8}");
            a.Dispose();
            return null;
        }
    }

    /// <summary>
    /// Todas as caixas dentro da janela. Lança COMException se a janela mudar no meio (app abrindo ou fechando):
    /// quem chama tenta de novo na próxima volta.
    /// </summary>
    public List<Caixa> Descendentes(IntPtr janela)
    {
        var lista = new List<Caixa>();
        IntPtr raiz = IntPtr.Zero, itens = IntPtr.Zero;
        try
        {
            Ok(Metodo<ElementFromHandleFn>(_uia, UiaElementFromHandle)(_uia, janela, out raiz));
            Ok(Metodo<FindAllBuildCacheFn>(raiz, ElemFindAllBuildCache)(raiz, TreeScopeDescendants, _condicao, _cache, out itens));
            if (itens == IntPtr.Zero) return lista;
            Ok(Metodo<GetIntFn>(itens, ListaLength)(itens, out var total));
            var pegar = Metodo<GetElementFn>(itens, ListaGetElement);
            for (var i = 0; i < total; i++)
            {
                if (pegar(itens, i, out var e) < 0 || e == IntPtr.Zero) continue;
                try
                {
                    if (Metodo<GetBstrFn>(e, ElemCachedClassName)(e, out var bstr) < 0) continue;
                    var classe = bstr == IntPtr.Zero ? "" : Marshal.PtrToStringBSTR(bstr);
                    if (bstr != IntPtr.Zero) Marshal.FreeBSTR(bstr);
                    if (Metodo<GetIntFn>(e, ElemCachedIsOffscreen)(e, out var fora) < 0) continue;
                    if (Metodo<GetRectFn>(e, ElemCachedBoundingRectangle)(e, out var r) < 0) continue;
                    lista.Add(new Caixa(classe, r.Left, r.Top, r.Right, r.Bottom, fora != 0));
                }
                finally { Marshal.Release(e); }
            }
            return lista;
        }
        finally
        {
            if (itens != IntPtr.Zero) Marshal.Release(itens);
            if (raiz != IntPtr.Zero) Marshal.Release(raiz);
        }
    }

    public void Dispose()
    {
        foreach (var p in new[] { _condicao, _cache, _uia })
            if (p != IntPtr.Zero) Marshal.Release(p);
        _condicao = _cache = _uia = IntPtr.Zero;
    }

    private static void Ok(int hr)
    {
        if (hr < 0) throw new COMException("UI Automation", hr);
    }

    private static T Metodo<T>(IntPtr objetoCom, int indice) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(objetoCom), indice * IntPtr.Size));

    private delegate int CriarObjetoFn(IntPtr eu, out IntPtr objeto);
    private delegate int AddPropertyFn(IntPtr eu, int propriedade);
    private delegate int PutIntFn(IntPtr eu, int valor);
    private delegate int GetIntFn(IntPtr eu, out int valor);
    private delegate int ElementFromHandleFn(IntPtr eu, IntPtr janela, out IntPtr elemento);
    private delegate int FindAllBuildCacheFn(IntPtr eu, int escopo, IntPtr condicao, IntPtr cache, out IntPtr lista);
    private delegate int GetElementFn(IntPtr eu, int indice, out IntPtr elemento);
    private delegate int GetBstrFn(IntPtr eu, out IntPtr bstr);
    private delegate int GetRectFn(IntPtr eu, out Nativo.RECT r);

    [DllImport("ole32.dll")]
    private static extern int CoInitializeEx(IntPtr reservado, uint modelo);

    [DllImport("ole32.dll")]
    private static extern int CoCreateInstance(ref Guid clsid, IntPtr externo, uint contexto, ref Guid iid, out IntPtr objeto);
}
