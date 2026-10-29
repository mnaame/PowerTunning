# CLAUDE.md — contexto do projeto IgorTune

Este arquivo é lido automaticamente pelo Claude Code ao abrir esta pasta.

## Sobre o dono do projeto

Igor trabalha com suporte de TI (CFTV, redes, servidores) e é iniciante em programação. Este é o primeiro app desktop dele. Responda sempre em português do Brasil, explique cada mudança de forma didática (o que mudou, por que, e qual conceito de C#/WPF está por trás) e prefira soluções usadas no mercado.

## O projeto

Otimizador pessoal para Windows 10/11, inspirado no RyTuneX (rayenghanmi/RyTuneX), mas escrito do zero. Não copie código do RyTuneX (licença AGPL v3); use-o só como referência de ideias.

- Stack: C# 12+, WPF, .NET 10 (`net10.0-windows`), x64, roda como administrador (`app.manifest`).
- Pacotes NuGet: System.Management (WMI) e System.ServiceProcess.ServiceController.
- Rodar: `dotnet run` em terminal de administrador. Publicar: `dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish`.

## Arquitetura

- `Core/`: lógica sem interface. `Registro` (API Microsoft.Win32, visão 64 bits), `ComandoRunner` (executa programas escondidos capturando saída com página de código OEM), `Log`, `Backup` (JSON em %LocalAppData%\IgorTune), `SistemaInfo` (registro + WMI + P/Invoke kernel32), `Limpeza` (com trava `PastaSegura`), `ServicosWindows`, `Rede`, `Observavel` (base INotifyPropertyChanged), `Formato`.
- `Ajustes/`: `Ajuste` + `ValorRegistro` (modelo), `CatalogoAjustes` (lista declarativa de todos os ajustes), `MotorAjustes` (aplicar com backup, verificar, reverter para backup ou padrão do Windows).
- `Views/`: 5 telas `UserControl` (Inicio, Limpeza, Ajustes, Servicos, Rede) com code-behind simples. `MainWindow` troca as telas por um menu de RadioButtons e guarda cada tela em cache.
- `Themes/Estilos.xaml`: todas as cores e estilos. Recurso precisa ser declarado antes de ser usado com StaticResource.

## Regras do projeto

1. Lógica nova vai em `Core/` ou `Ajustes/`; a View só chama e mostra o resultado.
2. Toda alteração no sistema precisa ser reversível ou ter confirmação (MessageBox YesNo) e ser registrada com `Log.Info`.
3. Ajustes de registro sempre pelo catálogo (`CatalogoAjustes`), nunca escrevendo direto na View.
4. Operações demoradas (disco, WMI, rede, serviços) rodam em `Task.Run` e a View fica responsiva; botões ficam desabilitados enquanto algo roda.
5. Comandos externos sempre via `ComandoRunner.ExecutarAsync(programa, argumentos)`, chamando o .exe direto (sem `cmd /c`).
6. Nomes de classes, métodos e comentários em português, como o resto do código.
7. Antes de terminar uma tarefa, rode `dotnet build` e corrija todos os erros e avisos.
