<img src="Assets/icone-256.png" width="96" alt="Ícone do Power Tuning">

# Power Tuning

Ferramenta de otimização para Windows 10/11, usada no atendimento a PCs de clientes. Feita em **C# + WPF (.NET 10)** com visual Fluent do Windows 11 (biblioteca WPF-UI), em azul e preto. Versão 0.9: catálogo de ajustes próprio (escrito a partir da documentação da Microsoft), diagnóstico do PC, soluções rápidas e atendimento com relatório em PDF e resumo para WhatsApp.

## O que ele faz

São **115 ajustes**, com busca, etiqueta de risco, "ver o que faz", desfazer e ponto de restauração. Cada página mostra a sua pontuação e aplica em lote pelos presets **Rec.** (só Seguros), **Seguro** (Seguros e Visuais) e **Avanç.** (Seguros e Moderados); ajustes de Cuidado nunca entram em preset. Eles ficam divididos entre Otimizar, Privacidade, Recursos e Rede.

| Tela | Função |
|---|---|
| Monitor | **Barra na barra de tarefas** (ao lado do relógio) com uso e temperatura da CPU, RAM, uso e temperatura da GPU, VRAM e temperatura do SSD, a cada 1, 2 ou 5 s, e a **bateria dos aparelhos sem fio** (mouse, fone, teclado, controle: vermelho com 15% ou menos, ⚡ carregando, ✓ cheio na tomada, aviso de bateria fraca, histórico de 30 dias com gráfico e estimativa de duração). Também pode virar ícones na bandeja. Quem desenha a barra é o **monitor leve** (`PowerTuningMonitor.exe`, uns 15 MB de memória, sem a interface): ligar a barra já faz ele abrir sozinho a cada vez que o Windows inicia, e ele continua com o Power Tuning fechado. Botão direito na barra = opções; esquerdo = Gerenciador de Tarefas. A temperatura da CPU usa o driver PawnIO (instalado só com confirmação) e as baterias usam o BatteryHub (baixado só quando você liga) |
| Início | Pontuação de otimização (anel e notas de Desempenho, Privacidade e Usabilidade), **Pontos de atenção** (reinício pendente, Windows sem suporte, disco cheio, inicialização pesada, app aberto com outra conta; cada aviso leva à tela que resolve), gráficos ao vivo de CPU (com o clock atual, como a "Velocidade" do Gerenciador de Tarefas), RAM, disco e rede, contagens, ações rápidas e hardware |
| Hardware | Histórico de 30 dias (telas azuis com o código traduzido, desligamentos inesperados, erros de hardware e de disco, programas travando), aparelhos com erro no Gerenciador de Dispositivos, saúde da bateria, teste de velocidade dos discos, memória abaixo da velocidade (XMP/EXPO) ou em canal único, monitor abaixo do Hz máximo (com troca e volta automática em 15 s), saúde/temperatura/desgaste dos discos, driver de vídeo velho, Windows sem suporte (e o que falta para o Windows 11), reinício pendente, dias sem reiniciar, memória virtual desligada, TRIM desligado, otimização automática das unidades desativada e discos quase cheios; o que precisa de atenção entra no relatório |
| Otimizar | Ajustes de Meus ajustes, Desempenho, Jogos, Resposta e uso, Energia (com o plano próprio "Power Tuning - Desempenho máximo") e Sistema, mais os 4 modos do Windows Update |
| Jogos | **Placa de vídeo por jogo**: acha os jogos da Steam, Epic e GOG (ou o .exe escolhido) e grava "Alto desempenho", "Economia" ou "O Windows decide", igual à tela Gráficos do Windows, para vários de uma vez; avisa quando o PC tem uma placa só (aí não muda nada). **Sobreposições**: overlays instalados (Discord, Steam, NVIDIA, AMD, RivaTuner, Overwolf, Medal, Game Bar) e onde desligar cada um |
| Serviços | Busca, mudar inicialização, iniciar e parar |
| Processos | Lista com CPU, memória, descrição do programa e threads; busca por nome ou descrição, finalizar e abrir local do arquivo |
| Inicialização | Ativa/desativa programas que abrem com o Windows (mesmo mecanismo do Gerenciador de Tarefas) |
| Reparo | **Soluções rápidas** (destravar fila de impressão, reiniciar o áudio, acertar o relógio, reparar a Loja, CHKDSK completo no reinício), DISM, SFC, CHKDSK, **otimizar a unidade C:** (TRIM no SSD, desfragmentação no HD, com andamento), reset do Windows Update, relatório de bateria, atalhos de diagnóstico e "Antes de formatar" (backup de drivers, Wi-Fi com senha, lista de programas com o arquivo do `winget import` e chave da BIOS, com LEIA-ME de como restaurar) |
| Limpeza | "O que ocupa o disco" (pastas e 20 maiores arquivos, só leitura) e a limpeza de temporários, downloads do Windows Update, navegadores, Discord/Spotify/Steam, shaders, relatórios de erro, miniaturas, minidumps, MEMORY.DMP, logs e lixeira |
| Apps (debloat) | Remove apps pré-instalados da Store (com lista de "sugeridos" e os "só na imagem") e desinstala programas no estilo Revo: ponto de restauração, desinstalador, busca de sobras (pastas, registro, serviços, tarefas, inicialização, atalhos) e limpeza com backup e Restaurar |
| Pacotes | winget: atualizações, instalados, buscar e instalar, atualizar todos e o Kit pós-formatação (listas Básico, Escritório e Jogos, editáveis, instaladas sem janelas e pulando o que já existe) |
| Privacidade | Ajustes de Privacidade, Telemetria de programas e IA e Copilot |
| Recursos | Ajustes de Interface, Notificações, Menu de contexto e Segurança e acesso remoto |
| Rede | Aba Ferramentas (**Diagnosticar a conexão**: placa, roteador, internet, DNS e navegação com veredito em português; adaptadores, ping, flush DNS, renovar IP, reset Winsock e TCP/IP, troca de DNS), aba **Wi-Fi salvo** (redes e senhas, escondidas até pedir) e aba Otimizações (ajustes de rede) |
| Segurança | Checklist: Defender (com bloqueio de PUA), firewall, UAC, SmartScreen, Secure Boot, TPM, BitLocker, ativação, atualizações do Windows, Área de Trabalho Remota, programas de acesso remoto, arquivo hosts, proxy, conta Administrador de fábrica e entrada automática com senha exposta |
| Políticas | Lista e remove políticas de grupo do registro, com backup .reg automático |
| Atendimento | Inicia o atendimento, fotografa o PC antes e depois (boot, RAM, inicialização, disco, lixo, segurança, pontuação e o clock do processador sob carga com o plano de energia, que mostra o efeito do plano), anota cada ação com horário (e o serviço feito fora do app, como pasta térmica ou troca de SSD), mostra o **roteiro sugerido** com a contagem de cada etapa, reinicia para medir o boot, gera o relatório (HTML e **PDF em um clique**), copia o **resumo para o WhatsApp** e guarda o histórico |
| Configurações | Dados da sua empresa para o relatório (nome, contato, técnico, texto de garantia e logo), versão, modo de desenho (VM ou PC físico), pasta de dados, desfazer ajustes de versões antigas e créditos |

Em máquina virtual (VMware, VirtualBox, Hyper-V, QEMU/KVM, Parallels) o app detecta sozinho e desliga a aceleração de vídeo, para não abrir com tela preta.

## Como rodar

1. Instale o **.NET 10 SDK**: <https://dotnet.microsoft.com/download>.
2. Abra o **Terminal como administrador** (o app exige admin; sem isso o `dotnet run` dá erro 740).
3. Na pasta do projeto: `dotnet run`

### Gerar o .exe

**Jeito fácil:** dê dois cliques em `Gerar-exe.cmd`, na pasta do projeto. Ele gera o `publish\PowerTuning.exe` atualizado e cria o atalho **Power Tuning** na área de trabalho. Rode de novo sempre que o código mudar.

Ou, no terminal:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish
```

O executável fica em `publish\PowerTuning.exe` (~62 MB). Ele já leva o .NET dentro, então roda em qualquer PC com Windows 10/11 x64 sem instalar nada: é só copiar para um pendrive. Por estar compactado, leva alguns segundos para abrir.

## Estrutura

```
PowerTuning/
├─ App.xaml / MainWindow.xaml   Entrada do app (tema, detecção de VM) e janela com menu lateral
├─ Controles/                   Peças reutilizáveis: anel de pontuação, minigráfico e painel de colunas
├─ Assets/                    Ícone: icone-arte.png (arte original), icone.ico e PNGs; gerar_icone.py refaz tudo
├─ Themes/Cores.xaml            A paleta azul e preta: o único lugar com cores
├─ Themes/Estilos.xaml          Estilos próprios (o "CSS" do app)
├─ Views/                       As telas (AjustesPagina = Otimizar, Privacidade, Recursos e aba da Rede)
├─ Core/                        Lógica sem interface (registro, comandos, limpeza, apps, winget, segurança...)
└─ Ajustes/
   ├─ Acao.cs, Acoes.cs         Tipos de passo: valor de registro, serviço, comando, PowerShell
   ├─ Ajuste.cs                 Um ajuste = lista "Ligar" + lista "Desligar"
   ├─ MotorAjustes.cs           Executa, verifica estado, faz backup e desfaz
   ├─ CatalogoAjustes.cs        Junta os catálogos abaixo
   ├─ MigracaoIds.cs            Converte backups quando um ajuste muda de Id
   ├─ AjustesAntigos.cs         Desfaz ajustes que saíram do catálogo
   └─ Catalogo/
      ├─ MeusAjustes.cs         ← SEUS ajustes. Comece por aqui.
      ├─ Privacidade.cs         Privacidade, telemetria de programas, IA e Copilot
      ├─ Desempenho.cs          Desempenho, jogos, resposta e uso, energia
      ├─ Usabilidade.cs         Interface, notificações, menu de contexto, sistema, segurança
      ├─ RedeOtimizacoes.cs     Ajustes de rede
      └─ ModosWindowsUpdate.cs  Os 4 modos do Windows Update
```

## Como adicionar um ajuste seu

Abra `Ajustes/Catalogo/MeusAjustes.cs`, copie o bloco de exemplo e troque os dados:

```csharp
new Ajuste
{
    Id = "MeuAjuste",
    Categoria = "Meus ajustes",
    Risco = Risco.Seguro,
    Nome = "Nome que aparece na tela",
    Descricao = "O que ele faz, em uma frase.",
    Ligar =
    [
        Dword(HKLM, @"SOFTWARE\Caminho\Da\Chave", "NomeDoValor", 1),
        Servico("NomeDoServico", Desativado),
        Cmd("powercfg /change monitor-timeout-ac 0"),
    ],
    Desligar =
    [
        ApagarValor(HKLM, @"SOFTWARE\Caminho\Da\Chave", "NomeDoValor"),
        Servico("NomeDoServico", Manual),
    ],
},
```

O interruptor aparece sozinho. Use "Ver o que este ajuste faz" na tela para conferir os passos.

## Relatório para o cliente

Ao finalizar um atendimento, o app gera `relatorio.html` na pasta do atendimento (`%LocalAppData%\PowerTuning\atendimentos\AAAA-MM-DD_Cliente_OS\`): destaques, tabela antes/depois, o que foi feito agrupado por assunto (com horário), recomendações automáticas, o equipamento e o texto de garantia. Na tela do resultado:

- **Salvar PDF** gera o `relatorio.pdf` com o Microsoft Edge, sem abrir janela, e mostra o arquivo no Explorer. Sem o Edge, abra o relatório e use **Ctrl + P → "Salvar como PDF"**.
- **Copiar resumo para WhatsApp** copia um texto curto (resultados, o que foi feito e as principais recomendações) para colar na conversa do cliente.

Preencha em Configurações o nome da empresa, o contato, o técnico, o texto de garantia e a logo (PNG ou JPG de até 1 MB, embutida no próprio relatório).

## Segurança e arquivos do app

Tudo fica em `%LocalAppData%\PowerTuning\`:

- `log.txt`: cada comando e cada valor de registro alterado
- `backup-ajustes.json`: valores originais antes de ligar cada ajuste (o desligar restaura daqui)
- `estado-ajustes.json`: ajustes feitos só com comandos (sem como ler do registro)
- `backups-politicas\`: arquivos .reg exportados antes de remover políticas
- `monitor.json`: opções da barra (importadas do TraySense na primeira vez, se ele já foi usado no PC)
- `baterias-historico.tsv`: histórico local das baterias (30 dias, até 2 MB)
- `instancia.json` / `pedido.json`: controle de "um Power Tuning só"

Em `Arquivos de Programas\PowerTuning\` (só administrador grava, por isso nada ali pode ser trocado por outro programa), quando a barra está ligada: o **monitor leve** `PowerTuningMonitor.exe` (aberto a cada logon pela tarefa agendada `PowerTuning-Monitor`), uma cópia do `PowerTuning.exe` (o "Abrir o Power Tuning" do menu da barra) e a pasta `BatteryHub\`. Desligar a barra na tela Monitor apaga a tarefa e os dois .exe.

Antes de mudanças grandes, use o botão **Ponto de restauração** das páginas de ajustes (o "Aplicar" em lote também oferece criar um). Teste em máquina virtual antes de usar em PCs de clientes.

## Fora desta versão

Ficaram de fora de propósito: limpador de registro (não traz ganho e pode quebrar programas), exclusões no Defender, teste de estresse e remoção completa do Edge.

## Créditos e licença

O catálogo de ajustes, os modos do Windows Update e os alvos de limpeza foram escritos para o Power Tuning a partir da documentação oficial da Microsoft (políticas de grupo e Policy CSP) e das políticas publicadas pelo Google, pela Mozilla e pelos fabricantes. Até a versão 0.3 eles vinham do RyTuneX (AGPL-3.0); a versão 0.4 substituiu todo esse conteúdo.

O visual usa o **WPF-UI** (<https://github.com/lepoco/wpfui>), licença **MIT**: uso comercial livre, mantendo o aviso de copyright (está na tela Configurações).

O **monitor da barra de tarefas** foi portado do TraySense (<https://github.com/DMTWEAKS/traysense>), do mesmo autor do Power Tuning. Ele embute os módulos **IntelMSR** e **AMDFamily17** do PawnIO.Modules 0.2.9 (namazso, licença **LGPL-2.1**, sem alteração, texto em `Assets\PawnIO\COPYING.txt`).

As **baterias** usam o **BatteryHub** 1.1.0 (<https://github.com/krisgfx9/Wireless-Device-Battery-Monitor>) e o **HeadsetControl** 4.3.0 (<https://github.com/Sapd/HeadsetControl>), ambos **GPL-3.0**. Eles NÃO fazem parte do código do Power Tuning: são programas separados, baixados sem alteração do GitHub oficial (SHA-256 conferido) quando o usuário liga as baterias, e o Power Tuning só lê a resposta de `BatteryHub.exe --json`. Não copie código do BatteryHub para este projeto: ele tem uns 150 autores e a GPL obrigaria o Power Tuning inteiro a virar GPL.
