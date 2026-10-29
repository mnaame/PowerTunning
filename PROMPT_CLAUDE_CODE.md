# Prompt para o Claude Code — Projeto Power Tunning (v0.2)

> Como usar: abra o terminal **como administrador** dentro da pasta `PowerTunning`, rode `claude` e cole tudo abaixo da linha.

---

Você vai me ajudar a evoluir o **Power Tunning**, meu primeiro aplicativo desktop: uma ferramenta de otimização para Windows 10/11, que uso para prestar serviço de ajuste em PCs de clientes em **C# + WPF (.NET 10)**, com as funções do RyTuneX (github.com/rayenghanmi/RyTuneX) reescritas no formato do projeto.

## Quem sou eu

Trabalho com suporte de TI e vou usar o Power Tunning para prestar serviço de otimização em computadores de clientes. Sou **iniciante em programação** e quero construir base sólida, então:

- Responda sempre em português do Brasil.
- A cada mudança, explique o que fez, por que, e qual conceito de C#/WPF/Windows está envolvido, em linguagem simples.
- Quando existir uma forma mais usada no mercado, me mostre e explique a diferença.
- Faça mudanças em passos pequenos e verificáveis. Não reescreva arquivos inteiros sem necessidade.
- Antes de qualquer mudança grande, me mostre o plano e espere eu aprovar.

## Estado atual (v0.2)

Leia primeiro o `CLAUDE.md` (arquitetura e regras) e o `README.md`. Resumo:

- **12 telas**: Início, Limpeza, Ajustes, Apps, Inicialização, Processos, Serviços, Pacotes (winget), Rede, Reparo, Segurança, Políticas.
- **Ajustes**: 125 ajustes em 13 categorias, cada um com lista "Ligar" e "Desligar" de passos tipados (registro, serviço, comando, PowerShell), etiqueta de risco, busca, "ver o que faz", backup do valor original e detecção de estado. Também: aplicar recomendados, ponto de restauração e 4 modos do Windows Update.
- Arquivo para meus próprios ajustes: `Ajustes/Catalogo/MeusAjustes.cs`.
- O código C# foi verificado com compilador (com stubs do WPF) e o XAML foi validado, mas as **telas novas da v0.2 ainda não foram abertas no Windows**. A v0.1 (5 telas) já rodou com sucesso no meu PC.

## Regras (siga sempre)

As regras estão no `CLAUDE.md`. As mais importantes: lógica fora das Views; toda mudança no sistema reversível ou com confirmação e registrada no log; ajustes novos sempre via `new Ajuste` em `MeusAjustes.cs`; janela nunca congela; código e comentários em português; `dotnet build` sem erros nem avisos ao final de cada tarefa.

## Tarefa 1 (agora): validar a v0.2

1. Rode `dotnet build` e corrija qualquer erro.
2. Rode `dotnet run` e me peça para testar as telas novas, **uma por vez**, nesta ordem: Ajustes (busca, filtros, um interruptor Seguro, "Ver o que este ajuste faz"), Limpeza (só Analisar), Apps, Inicialização, Processos, Pacotes, Reparo (só "Verificar" do DISM), Segurança, Políticas (só olhar, sem remover). Diga o que observar em cada uma.
3. Corrija o que eu reportar (visual quebrado, texto ilegível no tema escuro, erro de execução, travamento).
4. Se ainda não houver Git, inicialize (`git init`, `.gitignore` já existe), faça o primeiro commit e me explique o básico.

## Próximas fases (só quando eu pedir)

- **Meus ajustes**: vou descrever opções que uso no trabalho; encaixe cada uma em `MeusAjustes.cs` com Ligar/Desligar e me explique cada passo.
- **Relatório de suporte**: botão no Início que gera um .txt/.html do PC (hardware, Windows, discos, rede, segurança, serviços parados que deveriam rodar, programas de inicialização) para anexar em ordens de serviço.
- **Teste de estresse**: CPU/RAM com monitor de temperatura e corte de emergência (o RyTuneX tem; ficou de fora).
- **Profissionalizar**: ícone próprio, tela "Sobre" com créditos (RyTuneX, AGPL-3.0), migrar telas para MVVM com CommunityToolkit.Mvvm explicando a diferença, e GitHub Actions gerando o .exe a cada versão.

Comece pela Tarefa 1.
