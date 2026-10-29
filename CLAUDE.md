# CLAUDE.md — contexto do projeto Power Tunning

Este arquivo é lido automaticamente pelo Claude Code ao abrir esta pasta.

## Sobre o dono do projeto

Igor trabalha com suporte de TI e é iniciante em programação. Este é o primeiro app desktop dele. Responda sempre em português do Brasil, explique cada mudança de forma didática (o que mudou, por que, e qual conceito de C#/WPF está por trás) e prefira soluções usadas no mercado.

## O projeto

Ferramenta de otimização para Windows 10/11, usada para prestar serviço de ajuste em PCs de clientes. Não tem relação com CFTV ou segurança eletrônica; não use exemplos desse ramo nos textos do app. Feita em C# 12+ / WPF / .NET 10 (`net10.0-windows`, x64), rodando como administrador (`app.manifest`). Pacotes NuGet: System.Management (WMI) e System.ServiceProcess.ServiceController.

- Rodar: `dotnet run` em terminal de administrador.
- Publicar: `dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish`.

O catálogo de ajustes, os modos do Windows Update e os alvos de limpeza são derivados do RyTuneX (AGPL-3.0). Mantenha o crédito no README. Se o projeto for distribuído, precisa ser sob AGPL-3.0.

## Arquitetura

- `Core/`: lógica sem interface. `Registro` (API Microsoft.Win32, visão 64 bits, raízes HKCU/HKLM/HKCR/HKU), `ComandoRunner` (executa programas escondidos; `ExecutarAoVivoAsync` para saída linha a linha), `Sistema` (PowerShell via -EncodedCommand, reiniciar Explorer, ponto de restauração, abrir atalhos), `Log`, `Backup`/`EstadosSalvos`/`ArquivoJson`/`Configuracoes` (JSON em %LocalAppData%\PowerTunning), `SistemaInfo`, `Limpeza`, `ServicosWindows`, `Rede`, `Apps`, `Inicializacao` (StartupApproved), `Winget` (parser de tabela), `Politicas`, `Seguranca`, `Observavel` (INotifyPropertyChanged), `Formato`.
- `Ajustes/`: `Acao` (record) + `Acoes` (fábrica: Dword, Texto, ApagarValor, ApagarChave, Servico, Cmd, PS...), `Ajuste` (listas Ligar/Desligar, Risco, Categoria), `MotorAjustes` (fotografa valores originais, executa passos, detecta estado pelo registro ou pelo estado salvo, restaura no desligar), `CatalogoAjustes` (junta e ordena; valida Id único).
- `Ajustes/Catalogo/`: `MeusAjustes.cs` (ajustes do Igor), `CatalogoRyTuneX.cs` (gerado automaticamente; editar com cuidado), `CatalogoAvancado.cs` (complexos e rede), `ModosWindowsUpdate.cs`.
- `Views/`: 12 telas `UserControl` com code-behind simples. `MainWindow` troca as telas pelo menu e guarda cada uma em cache.
- `Themes/Estilos.xaml`: cores e estilos (Botao, BotaoSecundario, BotaoPerigo, Interruptor, Chip, Console, Cartao, Dica, Expander, DataGrid). Recurso precisa ser declarado antes de ser usado com StaticResource.

## Regras do projeto

1. Lógica nova vai em `Core/` ou `Ajustes/`; a View só chama e mostra o resultado.
2. Toda alteração no sistema deve ser reversível ou pedir confirmação (MessageBox), e ser registrada com `Log.Info`.
3. Ajuste novo de registro/serviço/comando entra como `new Ajuste` em `MeusAjustes.cs`, usando as funções de `Acoes`. Nunca escrever no registro direto da View.
4. Operações demoradas rodam em `Task.Run` ou são async; a janela nunca congela; botões ficam desabilitados enquanto algo roda.
5. Comandos externos via `ComandoRunner` ou `Sistema.PowerShellAsync`, nunca montando strings com dados digitados pelo usuário sem escapar aspas.
6. Nomes de classes, métodos e comentários em português, no estilo dos arquivos existentes.
7. Antes de terminar uma tarefa, rode `dotnet build` e corrija todos os erros e avisos.
