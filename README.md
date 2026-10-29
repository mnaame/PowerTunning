# Power Tunning

Ferramenta de otimização para Windows 10/11, usada no atendimento a PCs de clientes. Feita em **C# + WPF (.NET 10)**. Versão 0.2: traz as funções do RyTuneX, reescritas no formato do Power Tunning, e mais algumas próprias.

## O que ele faz

| Tela | Função |
|---|---|
| Início | Windows, build, CPU, RAM, GPU, placa-mãe, BIOS, discos e IP, com CPU/RAM ao vivo |
| Limpeza | Temporários, cache do Windows Update, navegadores, shaders de GPU, dumps, logs do Windows e de fabricantes, miniaturas e lixeira |
| Ajustes | **125 ajustes** em 13 categorias, com busca, etiqueta de risco, "ver o que faz", desfazer, aplicar recomendados, ponto de restauração e 4 modos do Windows Update |
| Apps | Remove apps pré-instalados da Store (com lista de "sugeridos") e desinstala programas |
| Inicialização | Ativa/desativa programas que abrem com o Windows (mesmo mecanismo do Gerenciador de Tarefas) |
| Processos | Lista com memória e threads, finalizar e abrir local do arquivo |
| Serviços | Busca, mudar inicialização, iniciar e parar |
| Pacotes | winget: atualizações, instalados, buscar e instalar, atualizar todos |
| Rede | Adaptadores, ping, flush DNS, renovar IP, reset Winsock e TCP/IP, troca de DNS |
| Reparo | DISM, SFC, CHKDSK, reset do Windows Update, relatório de bateria e atalhos de diagnóstico |
| Segurança | Checklist: Defender, firewall, UAC, SmartScreen, Secure Boot, TPM, BitLocker |
| Políticas | Lista e remove políticas de grupo do registro, com backup .reg automático |

## Como rodar

1. Instale o **.NET 10 SDK**: <https://dotnet.microsoft.com/download>.
2. Abra o **Terminal como administrador** (o app exige admin; sem isso o `dotnet run` dá erro 740).
3. Na pasta do projeto: `dotnet run`

### Gerar o .exe

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish
```

O executável fica em `publish\PowerTunning.exe` (~62 MB). Ele já leva o .NET dentro, então roda em qualquer PC com Windows 10/11 x64 sem instalar nada: é só copiar para um pendrive. Por estar compactado, leva alguns segundos para abrir.

## Estrutura

```
PowerTunning/
├─ App.xaml / MainWindow.xaml   Entrada do app e janela com menu lateral
├─ Themes/Estilos.xaml          Cores e estilos (o "CSS" do app)
├─ Views/                       As 12 telas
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

Tudo fica em `%LocalAppData%\PowerTunning\`:

- `log.txt`: cada comando e cada valor de registro alterado
- `backup-ajustes.json`: valores originais antes de ligar cada ajuste (o desligar restaura daqui)
- `estado-ajustes.json`: ajustes feitos só com comandos (sem como ler do registro)
- `backups-politicas\`: arquivos .reg exportados antes de remover políticas

Antes de mudanças grandes, use **Ajustes > Ponto de restauração**. Teste em máquina virtual antes de usar em PCs de clientes.

## Fora desta versão

O teste de estresse (CPU/RAM/GPU) e a remoção completa do Edge do RyTuneX não foram trazidos. Podem entrar numa versão futura.

## Créditos e licença

A lista de ajustes de registro, os modos do Windows Update e os alvos de limpeza foram extraídos do **RyTuneX** (<https://github.com/rayenghanmi/RyTuneX>, de Rayen Ghanmi), licenciado sob **AGPL-3.0**, e convertidos para o formato do Power Tunning. Para uso pessoal não há obrigação nenhuma. **Se um dia você publicar ou distribuir o Power Tunning**, ele precisa ser distribuído também sob a AGPL-3.0, com o código-fonte disponível e este crédito mantido.
