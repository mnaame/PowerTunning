# IgorTune

Otimizador pessoal para Windows 10/11, feito em **C# + WPF (.NET 10)**. Inspirado no RyTuneX, mas escrito do zero e pensado para aprender.

## O que ele faz (versão 0.1)

| Tela | Função |
|---|---|
| Início | Windows, build, CPU, RAM, GPU, placa-mãe, discos e IP, com uso de CPU/RAM ao vivo |
| Limpeza | Temporários do usuário e do Windows, relatórios de erro, cache de miniaturas e lixeira |
| Ajustes | 13 ajustes de registro (desempenho, privacidade, Explorer) com liga/desliga e desfazer |
| Serviços | Lista todos os serviços, com busca, mudança de inicialização, iniciar e parar |
| Rede | Adaptadores, ping, flush DNS, renovar IP, reset Winsock e troca de DNS |

## Como rodar pela primeira vez

1. Instale o **.NET 10 SDK**: <https://dotnet.microsoft.com/download> (escolha "SDK", Windows x64).
2. Abra o **Terminal como administrador** (botão direito no Iniciar > Terminal (Admin)). O app exige admin; sem isso o `dotnet run` falha com o erro 740.
3. Entre na pasta do projeto e rode:

```powershell
cd C:\caminho\para\IgorTune
dotnet run
```

Na primeira vez o .NET baixa os pacotes do NuGet; demora um pouco.

### Gerar o seu .exe

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

O executável fica em `publish\IgorTune.exe`. Ele precisa do **.NET 10 Desktop Runtime** instalado na máquina. Para um .exe que roda em qualquer PC sem instalar nada (fica com ~70 MB), troque `--self-contained false` por `--self-contained true` e adicione `-p:IncludeNativeLibrariesForSelfExtract=true`.

### Editor recomendado

**Visual Studio Community** (grátis) com a carga de trabalho "Desenvolvimento para desktop com .NET": tem o designer visual do XAML e o depurador. Abra o `IgorTune.csproj`. Como o app pede admin, abra o Visual Studio como administrador para depurar.

## Estrutura do projeto

```
IgorTune/
├─ IgorTune.csproj        Configuração do projeto (versão do .NET, pacotes)
├─ app.manifest           Pede permissão de administrador ao abrir
├─ App.xaml(.cs)          Ponto de entrada; carrega o tema e trata erros globais
├─ MainWindow.xaml(.cs)   Janela com menu lateral; troca as telas
├─ Themes/Estilos.xaml    Cores e visual de botões, interruptores, tabelas (o "CSS")
├─ Views/                 As 5 telas (XAML = visual, .xaml.cs = comportamento)
├─ Core/                  Lógica sem interface: registro, comandos, limpeza, serviços, rede, log
└─ Ajustes/               Catálogo de ajustes de registro e o motor de aplicar/desfazer
```

A regra de organização: **Views só cuidam da tela; a lógica fica em Core/Ajustes**. Isso permite, no futuro, reaproveitar a lógica numa versão de linha de comando ou num serviço.

## Como adicionar um ajuste novo

Abra `Ajustes/CatalogoAjustes.cs`, copie um bloco `new Ajuste { ... }` e troque os dados. Exemplo:

```csharp
new Ajuste
{
    Id = "meu-ajuste",                 // único, sem espaços
    Categoria = "Desempenho",          // categoria nova cria um grupo novo na tela
    Nome = "Nome que aparece na tela",
    Descricao = "O que ele faz, em uma frase.",
    Aviso = "Requer reiniciar o PC.",  // opcional
    Valores =
    [
        // Dword(raiz, caminho, nome, valor ao ligar, valor padrão do Windows ou null se não existir)
        Dword(Raiz.HKLM, @"SOFTWARE\Caminho\Da\Chave", "NomeDoValor", 1, null),
    ],
},
```

A tela monta o interruptor sozinha. Teste antes no regedit de uma máquina virtual.

## Segurança

- Ao ligar um ajuste, o valor original é salvo em `%LocalAppData%\IgorTune\backup-ajustes.json`; ao desligar, ele é restaurado.
- Tudo que o app executa fica em `%LocalAppData%\IgorTune\log.txt`.
- A limpeza recusa pastas perigosas (raiz do disco, Windows, perfil do usuário etc.), mesmo que uma variável de ambiente esteja errada.
- Teste em máquina virtual antes de usar em máquinas de trabalho ou de clientes.
