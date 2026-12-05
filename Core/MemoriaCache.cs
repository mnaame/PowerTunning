using System.ComponentModel;
using System.Runtime.InteropServices;

namespace PowerTuning.Core;

/// <summary>Como a memória física está dividida, em bytes.</summary>
/// <param name="Total">RAM instalada que o Windows enxerga.</param>
/// <param name="Disponivel">Livre + em cache: o que um programa pode pegar agora.</param>
/// <param name="EmCache">Lista de espera (standby): arquivos e dados guardados caso sejam usados de novo.</param>
/// <param name="Modificada">Dados alterados que ainda vão ser gravados no disco antes de liberar.</param>
/// <param name="Livre">Páginas vazias (livres + zeradas).</param>
public record EstadoMemoria(long Total, long Disponivel, long EmCache, long Modificada, long Livre);

/// <summary>Resultado de "Liberar memória em cache".</summary>
public record LiberacaoMemoria(EstadoMemoria Antes, EstadoMemoria Depois)
{
    /// <summary>Quanto saiu do cache (nunca negativo: o Windows volta a encher o cache logo em seguida).</summary>
    public long Liberado => Math.Max(0, Antes.EmCache - Depois.EmCache);
}

/// <summary>
/// Memória em cache do Windows (a "lista de espera", ou standby list): é o mesmo que o
/// "Empty Standby List" do RAMMap, feito direto pela API do Windows, sem programa de terceiros.
///
/// Importante para explicar ao cliente: memória em cache NÃO é memória presa. O Windows guarda ali
/// o que foi lido do disco para abrir mais rápido da próxima vez e entrega esse espaço na hora a
/// quem pedir. Esvaziar o cache ajuda em casos específicos (pouca RAM, engasgos em jogos de mundo
/// aberto, alguns builds do Windows 10 que demoravam a devolver a memória), mas o efeito é
/// temporário e a próxima abertura de programas fica um pouco mais lenta, porque tudo volta do disco.
/// Por isso é uma ferramenta manual, e não um ajuste de preset.
/// </summary>
public static class MemoriaCache
{
    // ---------- Funções nativas ----------
    // NtQuerySystemInformation/NtSetSystemInformation com a classe 80 (SystemMemoryListInformation)
    // são as mesmas chamadas que o RAMMap usa. Não estão na documentação "oficial" do Win32, mas
    // existem desde o Windows Vista e são usadas por todas as ferramentas do gênero.
    private const int SystemMemoryListInformation = 80;
    private const int MemoryPurgeStandbyList = 4;   // esvazia a lista de espera inteira

    [DllImport("ntdll.dll")]
    private static extern int NtQuerySystemInformation(int classe, [Out] ulong[] dados, int tamanho, out int devolvido);

    [DllImport("ntdll.dll")]
    private static extern int NtSetSystemInformation(int classe, ref int comando, int tamanho);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(IntPtr processo, uint acesso, out IntPtr token);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool LookupPrivilegeValue(string? sistema, string nome, out long luid);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool AdjustTokenPrivileges(IntPtr token, bool desligarTodos, ref TOKEN_PRIVILEGES novo,
        int tamanho, IntPtr anterior, IntPtr devolvido);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);

    // Um privilégio só (o Windows aceita uma lista; aqui basta um). Pack = 4 como no cabeçalho do Windows.
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct TOKEN_PRIVILEGES
    {
        public uint Quantidade;
        public long Luid;
        public uint Atributos;
    }

    private const uint TOKEN_ADJUST_PRIVILEGES = 0x20, TOKEN_QUERY = 0x8, SE_PRIVILEGE_ENABLED = 0x2;
    private const int ERROR_NOT_ALL_ASSIGNED = 1300;

    // A estrutura SYSTEM_MEMORY_LIST_INFORMATION tem 22 números de 64 bits (o app é só x64):
    // 0 zeradas, 1 livres, 2 modificadas, 3 modificadas sem gravação, 4 defeituosas,
    // 5..12 lista de espera por prioridade (0 a 7), 13..20 reaproveitadas por prioridade, 21 modificadas do pagefile.
    private const int Campos = 22;

    /// <summary>
    /// Mede a memória agora. Precisa do privilégio "Perfil de um processo" (o administrador tem,
    /// mas desligado; ligamos aqui). Devolve null se o Windows recusar.
    /// </summary>
    public static EstadoMemoria? Ler()
    {
        try
        {
            LigarPrivilegio();
            var dados = new ulong[Campos];
            var status = NtQuerySystemInformation(SystemMemoryListInformation, dados, Campos * sizeof(ulong), out _);
            if (status != 0)
            {
                Log.Erro($"Memória em cache: o Windows recusou a leitura (NTSTATUS 0x{status:X8}).");
                return null;
            }

            long pagina = Environment.SystemPageSize;
            long Paginas(int de, int ate) { long soma = 0; for (var i = de; i <= ate; i++) soma += (long)dados[i]; return soma * pagina; }

            var livre = Paginas(0, 1);
            var cache = Paginas(5, 12);
            var (total, _, _) = SistemaInfo.Memoria();
            return new EstadoMemoria((long)total, livre + cache, cache, Paginas(2, 3), livre);
        }
        catch (Exception ex)
        {
            Log.Erro($"Memória em cache: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Esvazia a lista de espera (o "Empty Standby List" do RAMMap). Não fecha programas e não mexe
    /// na memória que eles estão usando. Lança exceção se o Windows recusar.
    /// </summary>
    public static LiberacaoMemoria Liberar()
    {
        var antes = Ler() ?? throw new InvalidOperationException("Não foi possível ler a memória antes de liberar.");

        var comando = MemoryPurgeStandbyList;
        var status = NtSetSystemInformation(SystemMemoryListInformation, ref comando, sizeof(int));
        if (status != 0)
            throw new InvalidOperationException($"O Windows recusou a liberação (NTSTATUS 0x{status:X8}).");

        var depois = Ler() ?? antes;
        var resultado = new LiberacaoMemoria(antes, depois);
        Log.Info($"Memória em cache liberada: {Formato.Bytes(resultado.Liberado)} " +
                 $"(cache {Formato.Bytes(antes.EmCache)} → {Formato.Bytes(depois.EmCache)}).");
        Atendimento.Registrar($"Limpeza: Memória em cache ({Formato.Bytes(resultado.Liberado)} liberados)");
        return resultado;
    }

    /// <summary>
    /// Liga o SeProfileSingleProcessPrivilege no processo do app. Ele vem com o administrador,
    /// mas todo privilégio começa desligado: o programa precisa pedir para usá-lo.
    /// </summary>
    private static void LigarPrivilegio()
    {
        if (!OpenProcessToken(GetCurrentProcess(), TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY, out var token))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        try
        {
            if (!LookupPrivilegeValue(null, "SeProfileSingleProcessPrivilege", out var luid))
                throw new Win32Exception(Marshal.GetLastWin32Error());

            var tp = new TOKEN_PRIVILEGES { Quantidade = 1, Luid = luid, Atributos = SE_PRIVILEGE_ENABLED };
            // AdjustTokenPrivileges devolve true mesmo quando não conseguiu: o erro real vem no GetLastError
            if (!AdjustTokenPrivileges(token, false, ref tp, Marshal.SizeOf<TOKEN_PRIVILEGES>(), IntPtr.Zero, IntPtr.Zero)
                || Marshal.GetLastWin32Error() == ERROR_NOT_ALL_ASSIGNED)
                throw new InvalidOperationException("O app precisa estar aberto como administrador para mexer na memória em cache.");
        }
        finally
        {
            CloseHandle(token);
        }
    }
}
