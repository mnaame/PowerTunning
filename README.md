<img src="Assets/icone-256.png" width="96" alt="Ícone do Power Tuning">

# Power Tuning

Ferramenta de otimização para Windows 10/11, usada no atendimento a PCs de clientes. Feita em **C# + WPF (.NET 10)** com visual Fluent do Windows 11 (biblioteca WPF-UI), em azul e preto. Versão 0.4: catálogo de ajustes próprio, escrito a partir da documentação da Microsoft.

## O que ele faz

São **100 ajustes**, com busca, etiqueta de risco, "ver o que faz", desfazer e ponto de restauração. Cada página mostra a sua pontuação e aplica em lote pelos presets **Rec.** (só Seguros), **Seguro** (Seguros e Visuais) e **Avanç.** (Seguros e Moderados); ajustes de Cuidado nunca entram em preset. Eles ficam divididos entre Otimizar, Privacidade, Recursos e Rede.

| Tela | Função |
|---|---|
| Início | Pontuação de otimização (anel e notas de Desempenho, Privacidade e Usabilidade), gráficos ao vivo de CPU, RAM, disco e rede, contagens, ações rápidas e hardware |
| Hardware | Histórico de 30 dias (telas azuis com o código traduzido, desligamentos inesperados, erros de hardware e de disco, programas travando), aparelhos com erro no Gerenciador de Dispositivos, saúde da bateria, teste de velocidade dos discos, memória abaixo da velocidade (XMP/EXPO) ou em canal único, monitor abaixo do Hz máximo (com troca e volta automática em 15 s), saúde/temperatura/desgaste dos discos e driver de vídeo velho; o que precisa de atenção entra no relatório |
| Otimizar | Ajustes de Meus ajustes, Desempenho, Jogos, Resposta e uso, Energia (com o plano próprio "Power Tuning - Desempenho máximo") e Sistema, mais os 4 modos do Windows Update |
| Serviços | Busca, mudar inicialização, iniciar e parar |
| Processos | Lista com memória e threads, finalizar e abrir local do arquivo |
| Inicialização | Ativa/desativa programas que abrem com o Windows (mesmo mecanismo do Gerenciador de Tarefas) |
| Reparo | DISM, SFC, CHKDSK, reset do Windows Update, relatório de bateria, atalhos de diagnóstico e "Antes de formatar" (backup de drivers, Wi-Fi com senha, lista de programas e chave da BIOS, com LEIA-ME de como restaurar) |
| Limpeza | "O que ocupa o disco" (pastas e 20 maiores arquivos, só leitura) e a limpeza de temporários, downloads do Windows Update, navegadores, Discord/Spotify/Steam, shaders, relatórios de erro, miniaturas, minidumps, logs e lixeira |
| Apps (debloat) | Remove apps pré-instalados da Store (com lista de "sugeridos" e os "só na imagem") e desinstala programas no estilo Revo: ponto de restauração, desinstalador, busca de sobras (pastas, registro, serviços, tarefas, inicialização, atalhos) e limpeza com backup e Restaurar |
| Pacotes | winget: atualizações, instalados, buscar e instalar, atualizar todos e o Kit pós-formatação (listas Básico, Escritório e Jogos, editáveis, instaladas sem janelas e pulando o que já existe) |
| Privacidade | Ajustes de Privacidade, Telemetria de programas e IA e Copilot |
| Recursos | Ajustes de Interface, Notificações, Menu de contexto e Segurança e acesso remoto |
| Rede | Aba Ferramentas (adaptadores, ping, flush DNS, renovar IP, reset Winsock e TCP/IP, troca de DNS) e aba Otimizações (ajustes de rede) |
| Segurança | Checklist: Defender, firewall, UAC, SmartScreen, Secure Boot, TPM, BitLocker e ativação do Windows |
| Políticas | Lista e remove políticas de grupo do registro, com backup .reg automático |
| Atendimento | Inicia o atendimento, fotografa o PC antes e depois (boot, RAM, inicialização, disco, lixo, segurança, pontuação), anota cada ação com horário, reinicia para medir o boot, gera o relatório HTML para o cliente e guarda o histórico |
| Configurações | Dados da sua empresa para o relatório, versão, modo de desenho (VM ou PC físico), pasta de dados, desfazer ajustes de versões antigas e créditos |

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
├─ Controles/                   Peças reutilizáveis: anel de pontuação e minigráfico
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

Ao finalizar um atendimento, o app gera `relatorio.html` na pasta do atendimento (`%LocalAppData%\PowerTuning\atendimentos\AAAA-MM-DD_Cliente_OS\`): destaques, tabela antes/depois, o que foi feito com horário, recomendações automáticas e o equipamento. Para mandar em PDF, abra o relatório, aperte **Ctrl + P** e escolha **"Salvar como PDF"** (o visual já está preparado para A4). Preencha o nome da empresa, o contato e o técnico em Configurações.

## Segurança e arquivos do app

Tudo fica em `%LocalAppData%\PowerTuning\`:

- `log.txt`: cada comando e cada valor de registro alterado
- `backup-ajustes.json`: valores originais antes de ligar cada ajuste (o desligar restaura daqui)
- `estado-ajustes.json`: ajustes feitos só com comandos (sem como ler do registro)
- `backups-politicas\`: arquivos .reg exportados antes de remover políticas

Antes de mudanças grandes, use o botão **Ponto de restauração** das páginas de ajustes (o "Aplicar" em lote também oferece criar um). Teste em máquina virtual antes de usar em PCs de clientes.

## Fora desta versão

Ainda não existem um teste de estresse (CPU/RAM/GPU) nem a remoção completa do Edge. Podem entrar numa versão futura.

## Créditos e licença

O catálogo de ajustes, os modos do Windows Update e os alvos de limpeza foram escritos para o Power Tuning a partir da documentação oficial da Microsoft (políticas de grupo e Policy CSP) e das políticas publicadas pelo Google, pela Mozilla e pelos fabricantes. Até a versão 0.3 eles vinham do RyTuneX (AGPL-3.0); a versão 0.4 substituiu todo esse conteúdo.

O visual usa o **WPF-UI** (<https://github.com/lepoco/wpfui>), licença **MIT**: uso comercial livre, mantendo o aviso de copyright (está na tela Configurações).
