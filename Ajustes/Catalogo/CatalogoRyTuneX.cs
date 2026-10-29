// ===========================================================================
//  ARQUIVO GERADO AUTOMATICAMENTE a partir das listas de ajustes do RyTuneX
//  (github.com/rayenghanmi/RyTuneX, licença AGPL-3.0), convertidas para o
//  formato do Power Tuning. Nomes e descrições foram escritos em português.
//
//  Pode editar à vontade (ex.: corrigir um valor). Para ajustes NOVOS seus,
//  prefira o arquivo MeusAjustes.cs, que fica separado e organizado.
// ===========================================================================
using static PowerTuning.Core.Raiz;
using static PowerTuning.Ajustes.Acoes;

namespace PowerTuning.Ajustes.Catalogo;

public static class CatalogoRyTuneX
{
    public static List<Ajuste> Todos() =>
    [
        new Ajuste
        {
            Id = "CrashDump",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Tela azul gera minidump pequeno",
            Descricao = @"Configura o Windows para gravar apenas um minidump (alguns KB) quando der tela azul, em vez do despejo completo.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\CrashControl", @"CrashDumpEnabled", 3),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SYSTEM\CurrentControlSet\Control\CrashControl", @"CrashDumpEnabled"),
            ],
        },
        new Ajuste
        {
            Id = "LegacyBootMenu",
            Categoria = "Sistema",
            Risco = Risco.Moderado,
            Nome = @"Menu de inicialização clássico (F8)",
            Descricao = @"Troca o menu azul de recuperação pelo menu de texto clássico, acessível com F8 antes do Windows carregar.",
            Aviso = @"Altera o BCD (bcdedit).",
            Ligar =
            [
                Cmd(@"bcdedit /set bootmenupolicy legacy"),
            ],
            Desligar =
            [
                Cmd(@"bcdedit /set bootmenupolicy standard"),
            ],
        },
        new Ajuste
        {
            Id = "SystemRestore",
            Categoria = "Sistema",
            Risco = Risco.Cuidado,
            Nome = @"Desativar a Restauração do Sistema",
            Descricao = @"Para de criar pontos de restauração automaticamente.",
            Aviso = @"Você perde a rede de segurança para desfazer instalações e drivers.",
            Ligar =
            [
                Cmd(@"sc stop VSS"),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore", @"DisableSR", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore", @"DisableConfig", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore", @"DisableSR"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore", @"DisableConfig"),
                Cmd(@"sc start VSS"),
            ],
        },
        new Ajuste
        {
            Id = "StoreUpdates",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Bloquear apps patrocinados e download automático da Store",
            Descricao = @"Impede a instalação silenciosa de apps sugeridos (jogos, redes sociais) e o download automático de atualizações da Microsoft Store.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SilentInstalledAppsEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", @"DisableSoftLanding", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"PreInstalledAppsEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsConsumerFeatures", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"OemPreInstalledAppsEnabled", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\WindowsStore", @"AutoDownload", 2),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"ContentDeliveryAllowed", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContentEnabled", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"FeatureManagementEnabled", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"RemediationRequired", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"PreInstalledAppsEverEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-280815Enabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-314563Enabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-202914Enabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-280810Enabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-280811Enabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SilentInstalledAppsEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", @"DisableSoftLanding"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"PreInstalledAppsEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsConsumerFeatures"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"OemPreInstalledAppsEnabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\WindowsStore", @"AutoDownload"),
                ApagarValor(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"ContentDeliveryAllowed"),
                ApagarValor(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContentEnabled"),
                ApagarValor(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"FeatureManagementEnabled"),
                ApagarValor(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"RemediationRequired"),
                ApagarValor(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"PreInstalledAppsEverEnabled"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-280815Enabled"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-314563Enabled"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-202914Enabled"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-280810Enabled"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"SubscribedContent-280811Enabled"),
            ],
        },
        new Ajuste
        {
            Id = "OneDrive",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Bloquear o OneDrive",
            Descricao = @"Ativa a política que impede o OneDrive de sincronizar arquivos.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\OneDrive", @"DisableFileSyncNGSC", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\OneDrive", @"DisableFileSyncNGSC"),
            ],
        },
        new Ajuste
        {
            Id = "Drivers",
            Categoria = "Sistema",
            Risco = Risco.Cuidado,
            Nome = @"Não instalar drivers pelo Windows Update",
            Descricao = @"Impede o Windows Update de trocar seus drivers sozinho.",
            Aviso = @"Você passa a ser responsável por atualizar drivers (útil quando o Windows instala versão errada).",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", @"ExcludeWUDriversInQualityUpdate", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", @"ExcludeWUDriversInQualityUpdate", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\Update\ExcludeWUDriversInQualityUpdate", @"value", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\Update", @"ExcludeWUDriversInQualityUpdate", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Update", @"ExcludeWUDriversInQualityUpdate", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Device Metadata", @"PreventDeviceMetadataFromNetwork", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching", @"SearchOrderConfig", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching", @"DontSearchWindowsUpdate", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", @"ExcludeWUDriversInQualityUpdate", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", @"ExcludeWUDriversInQualityUpdate", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\Update\ExcludeWUDriversInQualityUpdate", @"value", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\default\Update", @"ExcludeWUDriversInQualityUpdate", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Update", @"ExcludeWUDriversInQualityUpdate", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Device Metadata", @"PreventDeviceMetadataFromNetwork", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching", @"SearchOrderConfig", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\DriverSearching", @"DontSearchWindowsUpdate", 0),
            ],
        },
        new Ajuste
        {
            Id = "VerboseLogon",
            Categoria = "Sistema",
            Risco = Risco.Visual,
            Nome = @"Mensagens detalhadas ao ligar/desligar",
            Descricao = @"Mostra o que o Windows está fazendo ('Aplicando política de grupo...') nas telas de entrada e saída. Ótimo para diagnosticar lentidão.",
            Ligar =
            [
                Dword(HKLM, @"Software\Microsoft\Windows\CurrentVersion\Policies\System", @"VerboseStatus", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"Software\Microsoft\Windows\CurrentVersion\Policies\System", @"VerboseStatus", 0),
            ],
        },
        new Ajuste
        {
            Id = "CompatibilityAssistant",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Desativar o Assistente de Compatibilidade",
            Descricao = @"Para o serviço que monitora programas antigos e sugere modos de compatibilidade.",
            Ligar =
            [
                Cmd(@"sc stop PcaSvc"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\PcaSvc", @"Start", 4),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisableEngine", 1),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"AITEnable", 0),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisablePCA", 1),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisableUAR", 1),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisableInventory", 1),
                Dword(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"SbEnable", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\ScheduledDiagnostics", @"EnabledExecution", 0),
            ],
            Desligar =
            [
                Servico("PcaSvc", Automatico),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisableEngine"),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"AITEnable"),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisablePCA"),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisableUAR"),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"DisableInventory"),
                ApagarValor(HKLM, @"Software\Policies\Microsoft\Windows\AppCompat", @"SbEnable"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\ScheduledDiagnostics", @"EnabledExecution"),
            ],
        },
        new Ajuste
        {
            Id = "InsiderService",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Desativar o programa Windows Insider",
            Descricao = @"Desliga o serviço Insider e esconde a página de builds de teste.",
            Ligar =
            [
                Cmd(@"sc stop wisvc"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\wisvc", @"Start", 4),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", @"AllowBuildPreview", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", @"EnableConfigFlighting", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", @"EnableExperimentation", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\WindowsSelfHost\UI\Visibility", @"HideInsiderPage", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\wisvc", @"Start", 3),
                Cmd(@"sc start wisvc"),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", @"AllowBuildPreview", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", @"EnableConfigFlighting", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\PreviewBuilds", @"EnableExperimentation", 1),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\WindowsSelfHost\UI\Visibility", @"HideInsiderPage"),
            ],
        },
        new Ajuste
        {
            Id = "FaxService",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Desativar o serviço de Fax",
            Descricao = @"Desliga o serviço de fax do Windows.",
            Ligar =
            [
                Cmd(@"sc stop Fax"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\Fax", @"Start", 4),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\Fax", @"Start", 3),
            ],
        },
        new Ajuste
        {
            Id = "PrintService",
            Categoria = "Sistema",
            Risco = Risco.Cuidado,
            Nome = @"Desativar o spooler de impressão",
            Descricao = @"Desliga o serviço de impressão. Fecha a brecha 'PrintNightmare' em PCs que não imprimem.",
            Aviso = @"Nenhuma impressora vai funcionar, nem 'Imprimir em PDF'.",
            Ligar =
            [
                Servico("Spooler", Desativado),
            ],
            Desligar =
            [
                Servico("Spooler", Automatico),
            ],
        },
        new Ajuste
        {
            Id = "HomeGroup",
            Categoria = "Sistema",
            Risco = Risco.Seguro,
            Nome = @"Desativar o Grupo Doméstico",
            Descricao = @"Desliga os serviços de Grupo Doméstico (recurso removido do Windows atual).",
            Ligar =
            [
                Cmd(@"sc stop HomeGroupListener"),
                Cmd(@"sc stop HomeGroupProvider"),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\HomeGroup", @"DisableHomeGroup", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\HomeGroupListener", @"Start", 4),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\HomeGroupProvider", @"Start", 4),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\HomeGroupListener", @"Start", 2),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\HomeGroupProvider", @"Start", 2),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\HomeGroup", @"DisableHomeGroup"),
                Cmd(@"sc start HomeGroupListener"),
                Cmd(@"sc start HomeGroupProvider"),
            ],
        },
        new Ajuste
        {
            Id = "Search",
            Categoria = "Sistema",
            Risco = Risco.Moderado,
            Nome = @"Desativar o serviço de indexação (Windows Search)",
            Descricao = @"Para o indexador de arquivos. Economiza disco e CPU, mas a busca do Iniciar e do Outlook fica lenta.",
            Ligar =
            [
                Cmd(@"sc stop WSearch"),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\WSearch", @"Start", 4),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\WSearch", @"Start", 2),
                Cmd(@"sc start WSearch"),
            ],
        },
        new Ajuste
        {
            Id = "Biometrics",
            Categoria = "Sistema",
            Risco = Risco.Cuidado,
            Nome = @"Desativar biometria",
            Descricao = @"Desliga o serviço de biometria (impressão digital, reconhecimento facial).",
            Aviso = @"O Windows Hello por digital ou rosto para de funcionar.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Biometrics", @"Enabled", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Biometrics", @"Enabled"),
            ],
        },
        new Ajuste
        {
            Id = "WPBT",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Nome = @"Bloquear programas do firmware (WPBT)",
            Descricao = @"Impede que a BIOS/UEFI injete programas do fabricante no Windows a cada inicialização.",
            Aviso = @"Requer reiniciar o PC.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager", @"DisableWpbtExecution", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager", @"DisableWpbtExecution", 0),
            ],
        },
        new Ajuste
        {
            Id = "RemoteAssistance",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Nome = @"Desativar Assistência Remota",
            Descricao = @"Desliga o recurso que permite alguém se conectar para te ajudar via convite do Windows. Não afeta AnyDesk/TeamViewer.",
            Ligar =
            [
                Dword(HKLM, @"System\CurrentControlSet\Control\Remote Assistance", @"fAllowToGetHelp", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"System\CurrentControlSet\Control\Remote Assistance", @"fAllowToGetHelp"),
            ],
        },
        new Ajuste
        {
            Id = "RemoteRegistry",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Nome = @"Desativar Registro Remoto",
            Descricao = @"Impede que outros computadores da rede leiam ou alterem o registro deste PC.",
            Aviso = @"Algumas ferramentas de inventário corporativo usam esse serviço.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\RemoteRegistry", @"Start", 4),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\RemoteRegistry", @"Start", 3),
            ],
        },
        new Ajuste
        {
            Id = "SmartScreen",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Cuidado,
            Nome = @"Desativar o SmartScreen",
            Descricao = @"Desliga o filtro que avisa sobre programas e downloads desconhecidos.",
            Aviso = @"Reduz a proteção contra malware. Não recomendado.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Attachments", @"SaveZoneInformation", 1),
                Dword(HKLM, @"Software\Microsoft\Windows\CurrentVersion\Policies\Attachments", @"ScanWithAntiVirus", 1),
                Texto(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"ShellSmartScreenLevel", @"Warn"),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"EnableSmartScreen", 0),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer", @"SmartScreenEnabled", @"Off"),
                Dword(HKLM, @"SOFTWARE\Microsoft\Internet Explorer\PhishingFilter", @"EnabledV9", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\AppHost", @"PreventOverride", 0),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance", @"Enabled", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Attachments", @"SaveZoneInformation", 2),
                Dword(HKLM, @"Software\Microsoft\Windows\CurrentVersion\Policies\Attachments", @"ScanWithAntiVirus", 2),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"EnableSmartScreen", 1),
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer", @"SmartScreenEnabled", @"On"),
                Dword(HKLM, @"SOFTWARE\Microsoft\Internet Explorer\PhishingFilter", @"EnabledV9", 1),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\AppHost", @"PreventOverride"),
            ],
        },
        new Ajuste
        {
            Id = "VBS",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Cuidado,
            Nome = @"Desativar segurança baseada em virtualização (VBS)",
            Descricao = @"Desliga VBS, integridade de memória (HVCI) e Credential Guard. Pode ganhar desempenho em jogos.",
            Aviso = @"Requer reiniciar o PC. Reduz a proteção do kernel e quebra WSL2/Hyper-V/Sandbox.",
            Ligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", @"EnableVirtualizationBasedSecurity", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", @"Enabled", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\KernelShadowStacks", @"Enabled", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\CredentialGuard", @"Enabled", 0),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Lsa", @"RunAsPPL", 0),
                Cmd(@"bcdedit /set hypervisorlaunchtype off"),
            ],
            Desligar =
            [
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard", @"EnableVirtualizationBasedSecurity", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", @"Enabled", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\KernelShadowStacks", @"Enabled", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\CredentialGuard", @"Enabled", 1),
                Dword(HKLM, @"SYSTEM\CurrentControlSet\Control\Lsa", @"RunAsPPL", 1),
                Cmd(@"bcdedit /set hypervisorlaunchtype on"),
            ],
        },
        new Ajuste
        {
            Id = "AutomaticRestartSignOn",
            Categoria = "Segurança e acesso remoto",
            Risco = Risco.Seguro,
            Nome = @"Não entrar sozinho após atualização",
            Descricao = @"Impede o Windows de usar sua senha para entrar automaticamente depois de reiniciar por atualização.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", @"DisableAutomaticRestartSignOn", 1),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", @"DisableAutomaticRestartSignOn", 0),
            ],
        },
        new Ajuste
        {
            Id = "RecommendedSectionStartMenu",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Ocultar a seção Recomendado do Iniciar",
            Descricao = @"Remove a lista de arquivos e apps recomendados do menu Iniciar do Windows 11.",
            Aviso = @"Usa a política de 'ambiente educacional' do Windows para esconder a seção.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Start", @"HideRecommendedSection", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Education", @"IsEducationEnvironment", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", @"HideRecommendedSection", 1),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Start", @"HideRecommendedSection"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Education", @"IsEducationEnvironment"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Explorer", @"HideRecommendedSection"),
            ],
        },
        new Ajuste
        {
            Id = "WindowsTransparency",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Desativar transparência",
            Descricao = @"Remove o efeito de vidro da barra de tarefas e menus. Alivia um pouco a GPU integrada.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"EnableTransparency", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"EnableTransparency", 1),
            ],
        },
        new Ajuste
        {
            Id = "WindowsDarkMode",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Modo escuro do Windows",
            Descricao = @"Ativa o tema escuro para apps e para o sistema, mesmo sem o Windows ativado.",
            ReiniciaExplorer = true,
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"AppsUseLightTheme", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"SystemUsesLightTheme", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"AppsUseLightTheme", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"SystemUsesLightTheme", 1),
            ],
        },
        new Ajuste
        {
            Id = "ClassicContextMenu",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Menu de contexto clássico (Windows 11)",
            Descricao = @"Volta o menu do botão direito completo do Windows 10, sem precisar clicar em 'Mostrar mais opções'.",
            ReiniciaExplorer = true,
            Ligar =
            [
                Texto(HKCU, @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32", "", ""),
            ],
            Desligar =
            [
                ApagarChave(HKCU, @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}"),
            ],
        },
        new Ajuste
        {
            Id = "TaskbarToLeft",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Ícones da barra de tarefas à esquerda",
            Descricao = @"Alinha o botão Iniciar e os ícones à esquerda, como no Windows 10.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"TaskbarAl", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"TaskbarAl", 1),
            ],
        },
        new Ajuste
        {
            Id = "SnapAssist",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Desativar Snap Assist",
            Descricao = @"Desliga as sugestões de layout ao arrastar janelas para os cantos.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"EnableSnapAssistFlyout", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"EnableSnapBar", 0),
                Texto(HKCU, @"Control Panel\Desktop", @"DockMoving", @"0"),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"EnableSnapAssistFlyout", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"EnableSnapBar", 1),
                Texto(HKCU, @"Control Panel\Desktop", @"DockMoving", @"1"),
            ],
        },
        new Ajuste
        {
            Id = "Widgets",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Desativar Widgets",
            Descricao = @"Remove o painel de Widgets (notícias e clima) da barra de tarefas.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"TaskbarDa", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds", @"EnableFeeds", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Dsh", @"AllowNewsAndInterests", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"TaskbarDa"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds", @"EnableFeeds"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Dsh", @"AllowNewsAndInterests"),
            ],
        },
        new Ajuste
        {
            Id = "NewsAndInterests",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Desativar Notícias e Interesses",
            Descricao = @"Desliga o feed de notícias e clima da barra de tarefas.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Dsh", @"AllowNewsAndInterests", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds", @"EnableFeeds", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Dsh", @"AllowNewsAndInterests", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\Windows Feeds", @"EnableFeeds", 1),
            ],
        },
        new Ajuste
        {
            Id = "Chat",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Remover o botão Chat (Teams)",
            Descricao = @"Tira o ícone de Chat do Teams da barra de tarefas do Windows 11.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"TaskbarMn", 0),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"TaskbarMn"),
            ],
        },
        new Ajuste
        {
            Id = "FilesCompactMode",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Explorer em modo compacto",
            Descricao = @"Reduz o espaçamento entre itens nas pastas.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"UseCompactMode", 1),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"UseCompactMode", 0),
            ],
        },
        new Ajuste
        {
            Id = "EndTask",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"'Finalizar tarefa' na barra de tarefas",
            Descricao = @"Adiciona 'Finalizar tarefa' ao clicar com o botão direito num app da barra de tarefas (Windows 11).",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings", @"TaskbarEndTask", 1),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings", @"TaskbarEndTask", 0),
            ],
        },
        new Ajuste
        {
            Id = "Stickers",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Desativar adesivos na área de trabalho",
            Descricao = @"Remove o recurso de adesivos do papel de parede do Windows 11.",
            Ligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Stickers", @"EnableStickers"),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Microsoft\PolicyManager\current\device\Stickers", @"EnableStickers", 1),
            ],
        },
        new Ajuste
        {
            Id = "SpotlightFeatures",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Desativar Windows Spotlight e dicas",
            Descricao = @"Desliga imagens e dicas rotativas da tela de bloqueio e sugestões da Microsoft.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"RotatingLockScreenOverlayEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"RotatingLockScreenEnabled", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"DisableWindowsSpotlightFeatures", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"ConfigureWindowsSpotlight", 2),
                Dword(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"ConfigureWindowsSpotlight", 2),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableThirdPartySuggestions", 1),
                Dword(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"DisableThirdPartySuggestions", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightWindowsWelcomeExperience", 1),
                Dword(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightWindowsWelcomeExperience", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightOnActionCenter", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightOnSettings", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightFeatures", 1),
                Dword(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightFeatures", 1),
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"IncludeEnterpriseSpotlight", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"RotatingLockScreenOverlayEnabled", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"RotatingLockScreenEnabled", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"DisableWindowsSpotlightFeatures", 0),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"ConfigureWindowsSpotlight"),
                ApagarValor(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"ConfigureWindowsSpotlight"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableThirdPartySuggestions"),
                ApagarValor(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"DisableThirdPartySuggestions"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightWindowsWelcomeExperience"),
                ApagarValor(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightWindowsWelcomeExperience"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightOnActionCenter"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightOnSettings"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightFeatures"),
                ApagarValor(HKU, @".DEFAULT\Software\Policies\Microsoft\Windows\CloudContent", @"DisableWindowsSpotlightFeatures"),
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CloudContent", @"IncludeEnterpriseSpotlight"),
            ],
        },
        new Ajuste
        {
            Id = "QuickAccessHistory",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"Explorer sem histórico de recentes",
            Descricao = @"Não mostra arquivos recentes e pastas frequentes, abre em 'Este Computador' e mostra detalhes ao copiar.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\OperationStatusManager", @"EnthusiastMode", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"ShowSyncProviderNotifications", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer", @"ShowFrequent", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer", @"ShowRecent", 0),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"LaunchTo", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"HideSCAMeetNow", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"HideSCAMeetNow", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\FileHistory", @"Disabled", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\File History", @"Disabled", 1),
                Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\LogonUI\TestHooks", @"DisablePreLaunch", 1),
            ],
            Desligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\OperationStatusManager", @"EnthusiastMode", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"ShowSyncProviderNotifications", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer", @"ShowFrequent", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer", @"ShowRecent", 1),
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"LaunchTo", 2),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"ShowTaskViewButton"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\FileHistory", @"Disabled"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\File History", @"Disabled"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"HideSCAMeetNow"),
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", @"HideSCAMeetNow"),
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\LogonUI\TestHooks", @"DisablePreLaunch"),
            ],
        },
        new Ajuste
        {
            Id = "MyPeople",
            Categoria = "Interface",
            Risco = Risco.Visual,
            Nome = @"Remover 'Pessoas' da barra de tarefas",
            Descricao = @"Remove o botão Pessoas (Windows 10).",
            Ligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced\People", @"PeopleBand", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced\People", @"PeopleBand", 1),
            ],
        },
        new Ajuste
        {
            Id = "FileExtensionsAndHiddenFiles",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"Mostrar extensões e arquivos ocultos",
            Descricao = @"Exibe .exe, .pdf etc. e pastas como AppData. Ajuda a identificar arquivos suspeitos (foto.jpg.exe).",
            Ligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"HideFileExt", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"Hidden", 1),
            ],
            Desligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"HideFileExt", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced", @"Hidden", 2),
            ],
        },
        new Ajuste
        {
            Id = "WindowsInk",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"Desativar Windows Ink",
            Descricao = @"Desliga a área de trabalho de caneta e escrita por toque.",
            Aviso = @"Não use em notebooks com caneta.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\WindowsInkWorkspace", @"AllowWindowsInkWorkspace", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\WindowsInkWorkspace", @"AllowSuggestedAppsInWindowsInkWorkspace", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableInkingWithTouch", 0),
            ],
            Desligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\WindowsInkWorkspace", @"AllowWindowsInkWorkspace", 1),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\WindowsInkWorkspace", @"AllowSuggestedAppsInWindowsInkWorkspace", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableInkingWithTouch", 1),
            ],
        },
        new Ajuste
        {
            Id = "SpellingAndTypingFeatures",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"Desativar correção e previsão de texto",
            Descricao = @"Desliga autocorreção, sublinhado de erros e previsão de texto do teclado do Windows.",
            Ligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableAutocorrection", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableSpellchecking", 0),
                Dword(HKCU, @"Software\Microsoft\Input\Settings", @"InsightsEnabled", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableDoubleTapSpace", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnablePredictionSpaceInsertion", 0),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableTextPrediction", 0),
            ],
            Desligar =
            [
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableAutocorrection", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableSpellchecking", 1),
                Dword(HKCU, @"Software\Microsoft\Input\Settings", @"InsightsEnabled", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableDoubleTapSpace", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnablePredictionSpaceInsertion", 1),
                Dword(HKCU, @"SOFTWARE\Microsoft\TabletTip\1.7", @"EnableTextPrediction", 1),
            ],
        },
        new Ajuste
        {
            Id = "CloudClipboard",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"Desativar histórico da área de transferência",
            Descricao = @"Desliga o Win + V e a sincronização da área de transferência.",
            Ligar =
            [
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"AllowClipboardHistory", 0),
                Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"AllowCrossDeviceClipboard", 0),
                Dword(HKCU, @"Software\Microsoft\Clipboard", @"EnableClipboardHistory", 0),
                Dword(HKLM, @"Software\Microsoft\Clipboard", @"EnableClipboardHistory", 0),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"AllowClipboardHistory"),
                ApagarValor(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\System", @"AllowCrossDeviceClipboard"),
                ApagarValor(HKCU, @"Software\Microsoft\Clipboard", @"EnableClipboardHistory"),
                ApagarValor(HKLM, @"Software\Microsoft\Clipboard", @"EnableClipboardHistory"),
            ],
        },
        new Ajuste
        {
            Id = "SuggestedActions",
            Categoria = "Interface",
            Risco = Risco.Seguro,
            Nome = @"Desativar ações sugeridas ao copiar",
            Descricao = @"Para os pop-ups que aparecem ao copiar telefones ou datas.",
            Ligar =
            [
                Dword(HKCU, @"Software\Microsoft\Windows\CurrentVersion\SmartActionPlatform\SmartClipboard", @"Disabled", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Microsoft\Windows\CurrentVersion\SmartActionPlatform\SmartClipboard", @"Disabled"),
            ],
        },
        new Ajuste
        {
            Id = "LockScreenNotifications",
            Categoria = "Notificações",
            Risco = Risco.Seguro,
            Nome = @"Sem notificações na tela de bloqueio",
            Descricao = @"Esconde notificações enquanto o PC está bloqueado.",
            Ligar =
            [
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CurrentVersion\PushNotifications", @"NoToastApplicationNotificationOnLockScreen", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CurrentVersion\PushNotifications", @"NoToastApplicationNotificationOnLockScreen"),
            ],
        },
        new Ajuste
        {
            Id = "ToastNotifications",
            Categoria = "Notificações",
            Risco = Risco.Moderado,
            Nome = @"Desativar todas as notificações pop-up",
            Descricao = @"Bloqueia os balões de notificação de todos os apps e do sistema.",
            Aviso = @"Você pode perder avisos importantes (antivírus, backup).",
            Ligar =
            [
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\CurrentVersion\PushNotifications", @"NoToastApplicationNotification", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\CurrentVersion\PushNotifications", @"NoToastApplicationNotification"),
            ],
        },
        new Ajuste
        {
            Id = "NotificationCenter",
            Categoria = "Notificações",
            Risco = Risco.Moderado,
            Nome = @"Desativar a Central de Notificações",
            Descricao = @"Remove a central de notificações/ações da barra de tarefas.",
            ReiniciaExplorer = true,
            Ligar =
            [
                Dword(HKCU, @"Software\Policies\Microsoft\Windows\Explorer", @"DisableNotificationCenter", 1),
            ],
            Desligar =
            [
                ApagarValor(HKCU, @"Software\Policies\Microsoft\Windows\Explorer", @"DisableNotificationCenter"),
            ],
        },
        new Ajuste
        {
            Id = "CopyMoveContextMenu",
            Categoria = "Menu de contexto",
            Risco = Risco.Seguro,
            Nome = @"Adicionar 'Copiar para' e 'Mover para'",
            Descricao = @"Adiciona ao botão direito opções para copiar ou mover arquivos escolhendo a pasta de destino.",
            Ligar =
            [
                Texto(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Copy To", @"", @"{C2FBB630-2971-11D1-A18C-00C04FD75D13}"),
                Texto(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Move To", @"", @"{C2FBB631-2971-11D1-A18C-00C04FD75D13}"),
            ],
            Desligar =
            [
                ApagarChave(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Copy To"),
                ApagarChave(HKLM, @"SOFTWARE\Classes\AllFilesystemObjects\shellex\ContextMenuHandlers\Move To"),
            ],
        },
        new Ajuste
        {
            Id = "TakeOwnership",
            Categoria = "Menu de contexto",
            Risco = Risco.Moderado,
            Nome = @"Adicionar 'Tomar posse'",
            Descricao = @"Adiciona ao botão direito um comando que torna os Administradores donos do arquivo/pasta (takeown + icacls). Útil para pastas 'acesso negado'.",
            Aviso = @"Usar em pastas do sistema pode quebrar permissões do Windows.",
            Ligar =
            [
                Texto(HKCR, @"*\shell\runas", @"", @"Tomar posse"),
                Texto(HKCR, @"*\shell\runas", @"NoWorkingDirectory", @""),
                Texto(HKCR, @"*\shell\runas", @"HasLUAShield", @""),
                Texto(HKCR, @"*\shell\runas\command", @"", @"cmd.exe /c takeown /f ""%1"" && icacls ""%1"" /grant administrators:F"),
                Texto(HKCR, @"*\shell\runas\command", @"IsolatedCommand", @"cmd.exe /c takeown /f ""%1"" && icacls ""%1"" /grant administrators:F"),
                Texto(HKCR, @"Directory\shell\runas", @"", @"Tomar posse"),
                Texto(HKCR, @"Directory\shell\runas", @"NoWorkingDirectory", @""),
                Texto(HKCR, @"Directory\shell\runas", @"HasLUAShield", @""),
                Texto(HKCR, @"Directory\shell\runas\command", @"", @"cmd.exe /c takeown /f ""%1"" /r /d y && icacls ""%1"" /grant administrators:F /t"),
                Texto(HKCR, @"Directory\shell\runas\command", @"IsolatedCommand", @"cmd.exe /c takeown /f ""%1"" /r /d y && icacls ""%1"" /grant administrators:F /t"),
            ],
            Desligar =
            [
                ApagarChave(HKCR, @"*\shell\runas"),
                ApagarChave(HKCR, @"Directory\shell\runas"),
            ],
        },
        new Ajuste
        {
            Id = "OpenCmdHere",
            Categoria = "Menu de contexto",
            Risco = Risco.Seguro,
            Nome = @"Adicionar 'Abrir Prompt aqui'",
            Descricao = @"Adiciona ao clicar com o botão direito no fundo de uma pasta a opção de abrir o Prompt de Comando nela.",
            Ligar =
            [
                Texto(HKCR, @"Directory\Background\shell\OpenCmdHere", @"", @"Abrir Prompt aqui"),
                Texto(HKCR, @"Directory\Background\shell\OpenCmdHere", @"Icon", @"cmd.exe"),
                Texto(HKCR, @"Directory\Background\shell\OpenCmdHere\command", @"", @"cmd.exe /s /k pushd ""%V"""),
            ],
            Desligar =
            [
                ApagarChave(HKCR, @"Directory\Background\shell\OpenCmdHere"),
            ],
        },
        new Ajuste
        {
            Id = "CopyFilePath",
            Categoria = "Menu de contexto",
            Risco = Risco.Seguro,
            Nome = @"Adicionar 'Copiar caminho'",
            Descricao = @"Adiciona ao botão direito uma opção que copia o caminho completo do arquivo.",
            Ligar =
            [
                Texto(HKCR, @"*\shell\CopyFilePath", @"", @"Copiar caminho"),
                Texto(HKCR, @"*\shell\CopyFilePath", @"Icon", @"shell32.dll,134"),
                Texto(HKCR, @"*\shell\CopyFilePath\command", @"", @"cmd.exe /c echo ""%1"" | clip"),
            ],
            Desligar =
            [
                ApagarChave(HKCR, @"*\shell\CopyFilePath"),
            ],
        },
        new Ajuste
        {
            Id = "CastToDevice",
            Categoria = "Menu de contexto",
            Risco = Risco.Seguro,
            Nome = @"Remover 'Transmitir para dispositivo'",
            Descricao = @"Tira a opção de transmitir mídia do botão direito.",
            Ligar =
            [
                Texto(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", @"{7AD84985-87B4-4a16-BE58-8B72A5B390F7}", @"Play to Menu"),
            ],
            Desligar =
            [
                ApagarValor(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", @"{7AD84985-87B4-4a16-BE58-8B72A5B390F7}"),
            ],
        },
    ];
}
