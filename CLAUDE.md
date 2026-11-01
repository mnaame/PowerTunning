# CLAUDE.md — contexto do projeto Power Tuning

Este arquivo é lido automaticamente pelo Claude Code ao abrir esta pasta.

## Sobre o dono do projeto

Igor trabalha com suporte de TI e é iniciante em programação. Este é o primeiro app desktop dele. Responda sempre em português do Brasil, explique cada mudança de forma didática (o que mudou, por que, e qual conceito de C#/WPF está por trás) e prefira soluções usadas no mercado.

## O projeto

Ferramenta de otimização para Windows 10/11, usada para prestar serviço de ajuste em PCs de clientes. Não tem relação com CFTV ou segurança eletrônica; não use exemplos desse ramo nos textos do app. Feita em C# 12+ / WPF / .NET 10 (`net10.0-windows`, x64), rodando como administrador (`app.manifest`). Pacotes NuGet: System.Management (WMI), System.ServiceProcess.ServiceController e WPF-UI 4.3 (visual Fluent, MIT). O nome é "Power Tuning" (um "n" só); até a v0.2 era "Power Tunning", e `Log.MigrarPastaAntiga` move a pasta de dados antiga.

- Rodar: `dotnet run` em terminal de administrador.
- Publicar: `dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish`.

O catálogo de ajustes, os modos do Windows Update e os alvos de limpeza foram reescritos do zero na v0.4 (Fase R), a partir da documentação da Microsoft e dos fabricantes. Até a v0.3 eles vinham do RyTuneX (AGPL-3.0); não copie nada de lá nem de outros otimizadores. A única dependência de terceiros com aviso de licença é o WPF-UI (MIT), creditado em Configurações.

## Arquitetura

- `Core/`: lógica sem interface. `Registro` (API Microsoft.Win32, visão 64 bits, raízes HKCU/HKLM/HKCR/HKU), `ComandoRunner` (executa programas escondidos; `ExecutarAoVivoAsync` para saída linha a linha), `Sistema` (PowerShell via -EncodedCommand, reiniciar Explorer, ponto de restauração, abrir atalhos), `Log`, `Backup`/`EstadosSalvos`/`ArquivoJson`/`Configuracoes` (JSON em %LocalAppData%\PowerTuning), `SistemaInfo`, `Limpeza`, `ServicosWindows`, `Rede`, `Apps` (Store com "Só na imagem"; desinstalação que espera os filhos e confere a chave Uninstall), `Sobras` (busca estilo Revo: nomes normalizados, proibidos/genéricos, nada de outro programa instalado; pastas grandes de AppData vêm desmarcadas), `Desinstalacoes` (apaga sobras com backup .reg/.xml em desinstalacoes\, pastas para a Lixeira via SHFileOperation, restaura em Configurações), `Inicializacao` (StartupApproved), `Winget` (parser de tabela), `Politicas`, `Seguranca`, `Observavel` (INotifyPropertyChanged), `Formato`, `MaquinaVirtual` (detecta VM pela chave BIOS; o `App.OnStartup` liga `RenderMode.SoftwareOnly`), `MonitorDesempenho` (CPU, RAM, disco por WMI e rede, para os gráficos do Início). `Atendimento` (sessão aberta, pasta em atendimentos\AAAA-MM-DD_Cliente_OS, retomada no OnStartup, evento `Mudou`) `Comparacao` (antes x depois, menor/maior é melhor), `Relatorio` (relatorio.html com CSS embutido, imprimível; todo texto do usuário passa por WebUtility.HtmlEncode; dados da empresa em config.json) e `Fotografia` (raio-X do PC: boot pelo evento 100 do Diagnostics-Performance, RAM, processos, inicialização, disco, lixo, segurança, pontuação). **Toda ação que altera o PC chama `Atendimento.Registrar("...")`** (no Core, ou na tela quando a ação só existe nela); fora de atendimento não faz nada. "Reiniciar e medir o boot" usa uma tarefa agendada ONLOGON /RL HIGHEST (não RunOnce: o Windows bloqueia apps que pedem admin nas chaves Run) que abre o app com `--continuar-atendimento`; o app apaga a tarefa ao abrir.
- `Ajustes/`: `Acao` (record) + `Acoes` (fábrica: Dword, Texto, ApagarValor, ApagarChave, Servico, Cmd, PS...), `Ajuste` (listas Ligar/Desligar, Risco, Categoria, `Icone` opcional com nome de ícone do WPF-UI; sem ele vale o ícone padrão da categoria), `MotorAjustes` (fotografa valores originais, executa passos, detecta estado pelo registro ou pelo estado salvo, restaura no desligar), `CatalogoAjustes` (junta e ordena; valida Id único), `Pontuacao` (Seguro 3 pts, Moderado 2; domínios Desempenho/Privacidade/Usabilidade; classificação, ganho possível; `Nota()` serve para qualquer grupo de ajustes; presets Rec./Seguro/Avanç., Cuidado nunca entra).
- `Ajustes/Catalogo/`: um arquivo por domínio: `Privacidade.cs` (Privacidade, Telemetria de programas, IA e Copilot), `Desempenho.cs` (Desempenho, Jogos, Resposta e uso, Energia), `Usabilidade.cs` (Interface, Notificações, Menu de contexto, Sistema, Segurança e acesso remoto), `RedeOtimizacoes.cs`, `MeusAjustes.cs` (ajustes do Igor) e `ModosWindowsUpdate.cs`. Critério: política ou chave documentada, efeito real, reversível; mitos e itens que só baixam a segurança ficam de fora. Cada ajuste tem `Icone` (nome do SymbolRegular do WPF-UI; nome errado aparece no log).
- Ids de ajuste não mudam à toa: os backups são guardados pelo Id. Se precisar trocar, registre "antigo → novo" em `Ajustes/MigracaoIds.cs`. Ajuste removido do catálogo que usava comando (bcdedit, netsh) precisa de um "desfazer" em `Ajustes/AjustesAntigos.cs` (cartão em Configurações).
- `Views/`: telas `UserControl` com code-behind simples. `MainWindow` é uma `FluentWindow` com `NavigationView`; cada item aponta para o tipo da tela (`TargetPageType`), e o `ProvedorDeTelas` cria cada tela uma vez, guarda em cache e define a cor do texto (o Frame do menu não a repassa). `AjustesPagina` recebe as categorias; `OtimizarPagina`, `PrivacidadePagina` e `RecursosPagina` são subclasses dela, e a `RedeView` usa uma na aba Otimizações.
- `Controles/`: `AnelPontuacao` (Path/ArcSegment, DependencyProperty Valor e Classificacao) e `MiniGrafico` (Canvas com Polyline e área, 60 pontos). Para trocar de tela a partir de outra, use `MainWindow.IrPara(typeof(...))`.
- `Themes/Cores.xaml`: a paleta (único lugar com cores) e a troca de cores do tema do WPF-UI. O azul de destaque do WPF-UI é aplicado em `App.AplicarCorDeDestaque`.
- `Themes/Estilos.xaml`: só o que o WPF-UI não tem (textos, Cartao, Chip, Etiqueta/EtiquetaRisco, LinhaClicavel, ItemCartao, Console, ExpanderLink) e o DataGrid com BasedOn no estilo do WPF-UI. Botões, buscas e interruptores são controles do WPF-UI (`ui:Button` com Appearance Primary/Danger, `ui:TextBox` com PlaceholderText, `ui:ToggleSwitch`, `ui:InfoBar`). Recurso precisa ser declarado antes de ser usado com StaticResource.

## Regras do projeto

1. Lógica nova vai em `Core/` ou `Ajustes/`; a View só chama e mostra o resultado.
2. Toda alteração no sistema deve ser reversível ou pedir confirmação (MessageBox), e ser registrada com `Log.Info`.
3. Ajuste novo de registro/serviço/comando entra como `new Ajuste` em `MeusAjustes.cs`, usando as funções de `Acoes`. Nunca escrever no registro direto da View.
4. Operações demoradas rodam em `Task.Run` ou são async; a janela nunca congela; botões ficam desabilitados enquanto algo roda.
5. Comandos externos via `ComandoRunner` ou `Sistema.PowerShellAsync`, nunca montando strings com dados digitados pelo usuário sem escapar aspas.
6. Nomes de classes, métodos e comentários em português, no estilo dos arquivos existentes.
7. Antes de terminar uma tarefa, rode `dotnet build` e corrija todos os erros e avisos.
