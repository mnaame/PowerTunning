# Power Tuning

Ferramenta de otimização para Windows 10/11, usada no atendimento a PCs de clientes. Feita em **C# + WPF (.NET 10)** com visual Fluent do Windows 11 (biblioteca WPF-UI), em azul e preto. Versão 0.3: traz as funções do RyTuneX, reescritas no formato do Power Tuning, e mais algumas próprias.

## O que ele faz

São **125 ajustes**, com busca, etiqueta de risco, "ver o que faz", desfazer e ponto de restauração. Cada página mostra a sua pontuação e aplica em lote pelos presets **Rec.** (só Seguros), **Seguro** (Seguros e Visuais) e **Avanç.** (Seguros e Moderados); ajustes de Cuidado nunca entram em preset. Eles ficam divididos entre Otimizar, Privacidade, Recursos e Rede.

| Tela | Função |
|---|---|
| Início | Pontuação de otimização (anel e notas de Desempenho, Privacidade e Usabilidade), gráficos ao vivo de CPU, RAM, disco e rede, contagens, ações rápidas e hardware |
| Otimizar | Ajustes de Meus ajustes, Desempenho, Jogos, Resposta e uso e Sistema, mais os 4 modos do Windows Update |
| Serviços | Busca, mudar inicialização, iniciar e parar |
| Processos | Lista com memória e threads, finalizar e abrir local do arquivo |
| Inicialização | Ativa/desativa programas que abrem com o Windows (mesmo mecanismo do Gerenciador de Tarefas) |
| Reparo | DISM, SFC, CHKDSK, reset do Windows Update, relatório de bateria e atalhos de diagnóstico |
| Limpeza | Temporários, cache do Windows Update, navegadores, shaders de GPU, dumps, logs do Windows e de fabricantes, miniaturas e lixeira |
| Apps (debloat) | Remove apps pré-instalados da Store (com lista de "sugeridos") e desinstala programas |
| Pacotes | winget: atualizações, instalados, buscar e instalar, atualizar todos |
| Privacidade | Ajustes de Privacidade, Telemetria de programas e IA e Copilot |
| Recursos | Ajustes de Interface, Notificações, Menu de contexto e Segurança e acesso remoto |
| Rede | Aba Ferramentas (adaptadores, ping, flush DNS, renovar IP, reset Winsock e TCP/IP, troca de DNS) e aba Otimizações (ajustes de rede) |
| Segurança | Checklist: Defender, firewall, UAC, SmartScreen, Secure Boot, TPM, BitLocker |
| Políticas | Lista e remove políticas de grupo do registro, com backup .reg automático |
| Atendimento | Em construção: relatório antes/depois para o cliente |
| Configurações | Versão, modo de desenho (VM ou PC físico), pasta de dados e créditos |

Em máquina virtual (VMware, VirtualBox, Hyper-V, QEMU/KVM, Parallels) o app detecta sozinho e desliga a aceleração de vídeo, para não abrir com tela preta.

## Como rodar

1. Instale o **.NET 10 SDK**: <https://dotnet.microsoft.com/download>.
2. Abra o **Terminal como administrador** (o app exige admin; sem isso o `dotnet run` dá erro 740).
3. Na pasta do projeto: `dotnet run`

### Gerar o .exe

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish
```

O executável fica em `publish\PowerTuning.exe` (~62 MB). Ele já leva o .NET dentro, então roda em qualquer PC com Windows 10/11 x64 sem instalar nada: é só copiar para um pendrive. Por estar compactado, leva alguns segundos para abrir.

## Estrutura

```
PowerTuning/
├─ App.xaml / MainWindow.xaml   Entrada do app (tema, detecção de VM) e janela com menu lateral
├─ Controles/                   Peças reutilizáveis: anel de pontuação e minigráfico
├─ Themes/Cores.xaml            A paleta azul e preta: o único lugar com cores
├─ Themes/Estilos.xaml          Estilos próprios (o "CSS" do app)
├─ Views/                       As telas (AjustesPagina = Otimizar, Privacidade, Recursos e aba da Rede)
├─ Core/                        Lógica sem interface (registro, comandos, limpeza, apps, winget, segurança...)
└─ Ajustes/
   ├─ Acao.cs, Acoes.cs         Tipos de passo: valor de registro, serviço, comando, PowerShell
   ├─ Ajuste.cs                 Um ajuste = lista "Ligar" + lista "Desligar"
   ├─ MotorAjustes.cs           Executa, verifica estado, faz backup e desfaz
   ├─ CatalogoAjustes.cs        Junta os catálogos abaixo
   └─ Catalogo/
      ├─ MeusAjustes.cs         ← SEUS ajustes. Comece por aqui.
      ├─ CatalogoRyTuneX.cs     105 ajustes gerados a partir do RyTuneX
      ├─ CatalogoAvancado.cs    Ajustes complexos e de rede, escritos à mão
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

## Segurança e arquivos do app

Tudo fica em `%LocalAppData%\PowerTuning\`:

- `log.txt`: cada comando e cada valor de registro alterado
- `backup-ajustes.json`: valores originais antes de ligar cada ajuste (o desligar restaura daqui)
- `estado-ajustes.json`: ajustes feitos só com comandos (sem como ler do registro)
- `backups-politicas\`: arquivos .reg exportados antes de remover políticas

Antes de mudanças grandes, use **Ajustes > Ponto de restauração**. Teste em máquina virtual antes de usar em PCs de clientes.

## Fora desta versão

O teste de estresse (CPU/RAM/GPU) e a remoção completa do Edge do RyTuneX não foram trazidos. Podem entrar numa versão futura.

## Créditos e licença

A lista de ajustes de registro, os modos do Windows Update e os alvos de limpeza foram extraídos do **RyTuneX** (<https://github.com/rayenghanmi/RyTuneX>, de Rayen Ghanmi), licenciado sob **AGPL-3.0**, e convertidos para o formato do Power Tuning. Para uso pessoal não há obrigação nenhuma. **Se um dia você publicar ou distribuir o Power Tuning**, ele precisa ser distribuído também sob a AGPL-3.0, com o código-fonte disponível e este crédito mantido. Deixar o .exe instalado no PC de um cliente já conta como distribuição.

O visual usa o **WPF-UI** (<https://github.com/lepoco/wpfui>), licença **MIT**: uso comercial livre, mantendo o aviso de copyright (está na tela Configurações).
