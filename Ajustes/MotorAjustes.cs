using PowerTuning.Core;
using Microsoft.Win32;

namespace PowerTuning.Ajustes;

/// <summary>Resumo de uma execução: quantos passos rodaram e quantos deram aviso.</summary>
public record ResultadoAjuste(int Passos, int Avisos);

/// <summary>
/// Aplica, verifica e desfaz ajustes.
///
/// LIGAR:    1) fotografa os valores originais (backup)  2) executa a lista "Ligar"
/// DESLIGAR: 1) executa a lista "Desligar"  2) restaura a foto original, se houver
///
/// Um ajuste é considerado LIGADO quando todos os valores de registro e serviços
/// da lista "Ligar" estão como o ajuste deixou. Se o ajuste só tem comandos
/// (ex.: "powercfg -h off"), usamos o estado salvo da última vez que você mexeu.
/// </summary>
public static class MotorAjustes
{
    // Garante que só um ajuste roda por vez (SemaphoreSlim = "catraca" para tarefas assíncronas)
    private static readonly SemaphoreSlim Fila = new(1, 1);

    // ---------- Verificação ----------

    public static bool EstaAplicado(Ajuste ajuste)
    {
        var verificaveis = ajuste.Ligar
            .Where(a => a.Tipo is TipoAcao.DefinirValor or TipoAcao.Conferir || (a.Tipo == TipoAcao.Servico && ServicoExiste(a.Nome)))
            .ToList();

        if (verificaveis.Count == 0)
            return EstadosSalvos.Obter(ajuste.Id) ?? false;

        return verificaveis.All(Confere);
    }

    private static bool Confere(Acao acao)
    {
        if (acao.Tipo == TipoAcao.Servico)
        {
            var inicio = Registro.Ler(Raiz.HKLM, CaminhoServico(acao.Nome), "Start");
            return inicio.Existe && Igual(inicio.Valor, acao.Valor);
        }

        var atual = Registro.Ler(acao.Raiz, acao.Caminho, acao.Nome);
        return atual.Existe && Igual(atual.Valor, acao.Valor);
    }

    private static bool Igual(object? a, object? b) =>
        string.Equals(Registro.Formatar(a), Registro.Formatar(b), StringComparison.OrdinalIgnoreCase);

    // ---------- Ligar / Desligar ----------

    public static async Task<ResultadoAjuste> AplicarAsync(Ajuste ajuste)
    {
        await Fila.WaitAsync();
        try
        {
            Log.Info($"===== LIGANDO: {ajuste.Id} ({ajuste.Nome})");

            // Valores já fotografados nunca são trocados (guardam o estado realmente original).
            // Só entram na foto os valores que ainda não estavam lá: isso cobre um ajuste
            // que ganhou passos novos numa versão nova do app.
            Backup.Complementar(ajuste.Id, Fotografar(ajuste));

            var avisos = await ExecutarAsync(ajuste.Ligar);
            EstadosSalvos.Definir(ajuste.Id, true);
            Atendimento.Registrar($"Ligou o ajuste \"{ajuste.Nome}\"");
            return new ResultadoAjuste(ajuste.Ligar.Count, avisos);
        }
        finally
        {
            Fila.Release();
        }
    }

    public static async Task<ResultadoAjuste> ReverterAsync(Ajuste ajuste)
    {
        await Fila.WaitAsync();
        try
        {
            Log.Info($"===== DESLIGANDO: {ajuste.Id} ({ajuste.Nome})");
            var avisos = await ExecutarAsync(ajuste.Desligar);

            var originais = Backup.Obter(ajuste.Id);
            if (originais != null)
            {
                avisos += await RestaurarAsync(originais);
                Backup.Remover(ajuste.Id);

                // Se o "original" já era igual ao ajuste ligado, aplicamos o Desligar de novo
                if (EstaAplicado(ajuste)) avisos += await ExecutarAsync(ajuste.Desligar);
            }

            EstadosSalvos.Definir(ajuste.Id, false);
            Atendimento.Registrar($"Desligou o ajuste \"{ajuste.Nome}\" (valores originais restaurados)");
            return new ResultadoAjuste(ajuste.Desligar.Count, avisos);
        }
        finally
        {
            Fila.Release();
        }
    }

    // ---------- Execução de cada passo ----------

    /// <summary>Executa a lista de passos. Um passo com erro não interrompe os outros; vira "aviso".</summary>
    public static async Task<int> ExecutarAsync(IEnumerable<Acao> acoes)
    {
        var avisos = 0;
        foreach (var acao in acoes)
        {
            try
            {
                switch (acao.Tipo)
                {
                    case TipoAcao.DefinirValor:
                        Registro.Escrever(acao.Raiz, acao.Caminho, acao.Nome, acao.Valor!, acao.TipoValor);
                        break;
                    case TipoAcao.CriarChave:
                        Registro.CriarChave(acao.Raiz, acao.Caminho);
                        break;
                    case TipoAcao.ApagarValor:
                        Registro.Apagar(acao.Raiz, acao.Caminho, acao.Nome);
                        break;
                    case TipoAcao.ApagarChave:
                        Registro.ApagarChave(acao.Raiz, acao.Caminho);
                        break;
                    case TipoAcao.Servico:
                        await DefinirServicoAsync(acao.Nome, (int)acao.Valor!);
                        break;
                    case TipoAcao.Comando:
                        // /d ignora scripts de AutoRun; /s + aspas externas preservam as aspas internas do comando
                        var r = await ComandoRunner.ExecutarAsync("cmd.exe", $"/d /s /c \"{acao.Texto}\"");
                        if (!r.Sucesso) avisos++;
                        break;
                    case TipoAcao.Conferir:
                        break;   // só leitura: nada a executar
                    case TipoAcao.PowerShell:
                        var ps = await Sistema.PowerShellAsync(acao.Texto);
                        if (!ps.Sucesso) avisos++;
                        break;
                }
            }
            catch (Exception ex)
            {
                // Comum: chave protegida pelo sistema ou serviço inexistente nesta versão do Windows
                avisos++;
                Log.Erro($"Passo falhou ({acao.Descrever().Replace("\n", " ")}): {ex.Message}");
            }
        }
        return avisos;
    }

    private static string CaminhoServico(string nome) => $@"SYSTEM\CurrentControlSet\Services\{nome}";

    private static bool ServicoExiste(string nome) => Registro.ChaveExiste(Raiz.HKLM, CaminhoServico(nome));

    /// <summary>Usa o "sc config" oficial; se ele for negado, grava direto no registro.</summary>
    private static async Task DefinirServicoAsync(string nome, int modo)
    {
        if (!ServicoExiste(nome))
        {
            Log.Info($"Serviço {nome} não existe neste Windows; ignorado");
            return;
        }

        var texto = modo switch { Acoes.Automatico => "auto", Acoes.Manual => "demand", Acoes.Desativado => "disabled", _ => modo.ToString() };
        var r = await ComandoRunner.ExecutarAsync("sc.exe", $"config \"{nome}\" start= {texto}");
        if (!r.Sucesso)
            Registro.Escrever(Raiz.HKLM, CaminhoServico(nome), "Start", modo, RegistryValueKind.DWord);
    }

    // ---------- Backup ----------

    /// <summary>Anota como estavam os valores e serviços que a lista "Ligar" vai alterar.</summary>
    private static List<ValorSalvo> Fotografar(Ajuste ajuste)
    {
        var fotos = new List<ValorSalvo>();
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var acao in ajuste.Ligar)
        {
            (Raiz raiz, string caminho, string nome) alvo;
            if (acao.Tipo is TipoAcao.DefinirValor or TipoAcao.ApagarValor)
                alvo = (acao.Raiz, acao.Caminho, acao.Nome);
            else if (acao.Tipo == TipoAcao.Servico && ServicoExiste(acao.Nome))
                alvo = (Raiz.HKLM, CaminhoServico(acao.Nome), "Start");
            else
                continue;

            if (!vistos.Add($"{alvo.raiz}\\{alvo.caminho}\\{alvo.nome}")) continue;

            try
            {
                var atual = Registro.Ler(alvo.raiz, alvo.caminho, alvo.nome);
                fotos.Add(new ValorSalvo
                {
                    Raiz = alvo.raiz,
                    Caminho = alvo.caminho,
                    Nome = alvo.nome,
                    Existia = atual.Existe,
                    Valor = atual.Existe ? Registro.Formatar(atual.Valor) : null,
                    Tipo = atual.Existe ? atual.Tipo : acao.TipoValor,
                });
            }
            catch (Exception ex)
            {
                Log.Erro($"Backup de {alvo.caminho}\\{alvo.nome}: {ex.Message}");
            }
        }
        return fotos;
    }

    /// <summary>
    /// Restaura a foto guardada de um Id e apaga o backup. Serve para ajustes que saíram do
    /// catálogo, mas cujos valores originais ficaram guardados (ver AjustesAntigos).
    /// </summary>
    public static async Task<int> RestaurarBackupAsync(string idAjuste)
    {
        await Fila.WaitAsync();
        try
        {
            var originais = Backup.Obter(idAjuste);
            if (originais == null) return 0;
            Log.Info($"===== RESTAURANDO BACKUP ANTIGO: {idAjuste}");
            var avisos = await RestaurarAsync(originais);
            Backup.Remover(idAjuste);
            Atendimento.Registrar($"Desfez um ajuste de versão antiga do app ({idAjuste})");
            return avisos;
        }
        finally
        {
            Fila.Release();
        }
    }

    private static async Task<int> RestaurarAsync(List<ValorSalvo> originais)
    {
        var avisos = 0;
        foreach (var s in originais)
        {
            try
            {
                var ehServico = s.Raiz == Raiz.HKLM && s.Nome == "Start"
                    && s.Caminho.StartsWith(@"SYSTEM\CurrentControlSet\Services\", StringComparison.OrdinalIgnoreCase);

                if (ehServico && s.Existia && int.TryParse(s.Valor, out var modo))
                {
                    await DefinirServicoAsync(s.Caminho[@"SYSTEM\CurrentControlSet\Services\".Length..], modo);
                }
                else if (!s.Existia)
                {
                    Registro.Apagar(s.Raiz, s.Caminho, s.Nome);
                }
                else if (Registro.Interpretar(s.Valor, s.Tipo) is { } valor)
                {
                    Registro.Escrever(s.Raiz, s.Caminho, s.Nome, valor, s.Tipo);
                }
            }
            catch (Exception ex)
            {
                avisos++;
                Log.Erro($"Restaurar {s.Caminho}\\{s.Nome}: {ex.Message}");
            }
        }
        return avisos;
    }
}
