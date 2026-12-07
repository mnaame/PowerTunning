# Prompt para o Claude Code — Projeto Power Tuning (v0.13)

> Como usar: abra o Claude Code, cole tudo abaixo da linha e mande. Ele lê a pasta, entende o estado do projeto e continua de onde parou.

---

Continue o desenvolvimento do **Power Tuning** (pasta `C:\Users\snIper\Desktop\PowerTunning`; o nome da pasta tem dois "n" de propósito, o app tem um só). É uma ferramenta de otimização e diagnóstico para Windows 10/11 que eu uso para prestar serviço em PCs de clientes. Feita em **C# + WPF (.NET 10)** com o visual Fluent do WPF-UI, em azul e preto.

## Quem sou eu

Trabalho com suporte de TI e sou **iniciante em programação**; este é o meu primeiro app desktop. Por isso:

- Responda sempre em português do Brasil, de forma didática: o que mudou, por que e qual conceito de C#/WPF está por trás.
- Prefira as soluções mais usadas no mercado e me mostre a diferença quando houver mais de um jeito.
- Antes de cada fase, mostre o plano e espere a minha aprovação.
- `dotnet build` sem erros nem avisos no fim de cada fase; diga o que eu devo testar; faça commit ao fim de cada fase.
- Não clique nem abra janelas no meu PC sem perguntar: eu posso estar usando. Teste sem interface (projeto de teste fora da pasta, telas renderizadas em imagem).

## Leia antes

1. `CLAUDE.md`: arquitetura, regras do projeto e lições já aprendidas.
2. `README.md`: o que cada tela faz.
3. `git log --oneline -15`: o histórico recente.

## Estado atual (v0.13.0)

- **114 ajustes** próprios (escritos a partir da documentação da Microsoft; nada copiado de outros otimizadores), com risco, presets, backup e desfazer.
- **Diagnóstico**: Pontos de atenção no Início; telas Hardware (histórico de 30 dias, drivers, memória, monitor, discos, bateria, suporte do Windows e requisitos do Windows 11) e Segurança (Defender, PUA, firewall, atualizações, acesso remoto, hosts, proxy, contas).
- **Ferramentas**: soluções rápidas no Reparo (fila de impressão, áudio, relógio, Loja, CHKDSK no reinício), diagnóstico de conexão e Wi-Fi salvo na Rede, processos com CPU e descrição e "Liberar memória em cache" (lista de espera do Windows, v0.10.1), limpeza, apps estilo Revo, winget e kit pós-formatação, backup antes de formatar.
- **Monitor** (v0.10): barra na barra de tarefas com CPU, RAM, GPU, VRAM e temperaturas (porte do TraySense) e a bateria dos aparelhos sem fio (BatteryHub como programa separado). Desde a v0.12 quem desenha a barra é o **monitor leve** (`PowerTuningMonitor.exe`, projeto `MonitorLeve/` sem WPF, ~15 MB de memória contra ~230 MB do app em segundo plano), que abre sozinho a cada logon assim que a barra é ligada.
- **Drivers** (v0.11): tela própria com os drivers do Windows Update comparados com o instalado (o mais antigo e o de firmware vêm desmarcados; ponto de restauração antes) e as ferramentas oficiais dos fabricantes (NVIDIA App, AMD, Intel DSA, Dell, Lenovo, HP, sites de placa-mãe). Nada de bancos de drivers de terceiros.
- **Jogos** (v0.13): tela com a placa de vídeo por jogo (Steam, Epic, GOG ou .exe avulso, igual à tela Gráficos do Windows; só muda algo em PC com duas placas) e as sobreposições instaladas com o caminho para desligar. Na mesma versão: ajuste "Efeitos visuais no modo desempenho" (mantém fontes e miniaturas), "Otimizar unidade C: agora" no Reparo, aviso de otimização automática das unidades desativada, clock da CPU no Início e clock sob carga (com o plano de energia) no antes/depois do relatório.
- **Atendimento**: fotografia antes/depois, ações registradas e anotação manual, roteiro sugerido, relatório HTML e PDF (com logo e garantia), resumo para o WhatsApp.

## Ideias para as próximas versões (me pergunte antes de começar)

1. **Dados do técnico no pendrive**: hoje empresa, logo, kits e histórico ficam no PC de cada cliente. Um modo "portátil" (pasta de dados ao lado do .exe quando existir um arquivo `portatil.txt`) evitaria redigitar tudo a cada atendimento.
2. **Perfil de ajustes**: salvar o meu conjunto de ajustes preferido uma vez e aplicar em cada cliente com um clique.
3. **Backup dos arquivos do usuário** antes de formatar (robocopy de Documentos, Imagens, Área de Trabalho e favoritos dos navegadores), com estimativa de tamanho antes.
4. **Inicialização completa**: tarefas agendadas e serviços de terceiros que abrem com o Windows, além dos programas.
5. **Assinatura digital do .exe**: sem ela o SmartScreen avisa "aplicativo não reconhecido" no PC do cliente.
6. **Testes automáticos do Core** num projeto de testes permanente (xUnit), rodando a cada build.

Não entram (já decidido): exclusões no Defender, limpador de registro. (A temperatura da CPU entrou na v0.10, pelo PawnIO, só com confirmação.)

Comece lendo os arquivos acima e me dizendo, em poucas linhas, o que entendeu do projeto. Depois pergunte qual ideia eu quero fazer primeiro.
