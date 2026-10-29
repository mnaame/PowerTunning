// ===========================================================================
//  ARQUIVO GERADO a partir dos modos de Windows Update do RyTuneX (AGPL-3.0).
//  Cada método é a lista de passos de um modo; a tela Ajustes mostra os 4 botões.
// ===========================================================================
using static PowerTunning.Core.Raiz;
using static PowerTunning.Ajustes.Acoes;

namespace PowerTunning.Ajustes.Catalogo;

public static class ModosWindowsUpdate
{
    public static List<Acao> Padrao() =>
    [
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'DoNotConnectToWindowsUpdateInternetLocations' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'DisableWindowsUpdateAccess' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' -Name 'AUOptions' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' -Name 'NoAutoUpdate' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' -Name 'NoAutoRebootWithLoggedOnUsers' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'DeferFeatureUpdates' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'DeferFeatureUpdatesPeriodInDays' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'DeferQualityUpdates' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'DeferQualityUpdatesPeriodInDays' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'AllowOptionalContent' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'SetAllowOptionalContent' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Config' -Name 'DODownloadMode' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Speech' -Name 'AllowSpeechModelUpdate' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\Maintenance' -Name 'MaintenanceDisabled' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings' -Name 'AllowMUUpdateService' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings' -Name 'RestartNotificationsAllowed2' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings' -Name 'AllowOptionalContent' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings' -Name 'DeferFeatureUpdatesPeriodInDays' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings' -Name 'DeferQualityUpdatesPeriodInDays' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings' -Name 'IsContinuousInnovationOptedIn' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings' -Name 'IsExpedited' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'SetPolicyDrivenUpdateSourceForDriverUpdates' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'SetPolicyDrivenUpdateSourceForFeatureUpdates' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'SetPolicyDrivenUpdateSourceForQualityUpdates' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'SetPolicyDrivenUpdateSourceForOtherUpdates' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'ManagePreviewBuildsPolicyValue' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'BranchReadinessLevel' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'PauseFeatureUpdatesStartTime' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'PauseQualityUpdatesStartTime' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-Item 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' -Recurse -Force -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-Item 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Recurse -Force -ErrorAction SilentlyContinue"""),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\DoSvc", @"Start", 2),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\DoSvc", @"DelayedAutostart", 1),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\wuauserv", @"Start", 3),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\UsoSvc", @"Start", 3),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\BITS", @"Start", 2),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\BITS", @"DelayedAutostart", 1),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\WaaSMedicSvc", @"Start", 3),
        Cmd(@"PowerShell -Command ""$acl = Get-Acl 'HKLM:\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc'; $acl.SetAccessRuleProtection($false,$true); Set-Acl 'HKLM:\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc' $acl"""),
        Cmd(@"PowerShell -Command ""Get-ScheduledTask -TaskPath '\Microsoft\Windows\WaaSMedic\*' -ErrorAction SilentlyContinue | Enable-ScheduledTask -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Get-ScheduledTask -TaskPath '\Microsoft\Windows\UpdateOrchestrator\*' -ErrorAction SilentlyContinue | Enable-ScheduledTask -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Get-ScheduledTask -TaskPath '\Microsoft\Windows\WindowsUpdate\*' -ErrorAction SilentlyContinue | Enable-ScheduledTask -ErrorAction SilentlyContinue"""),
        Cmd(@"net stop wuauserv"),
        Cmd(@"net stop bits"),
        Cmd(@"net stop cryptsvc"),
        Cmd(@"net start cryptsvc"),
        Cmd(@"net start bits"),
        Cmd(@"net start wuauserv"),
    ];

    public static List<Acao> SoSeguranca() =>
    [
        CriarChave(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate"),
        CriarChave(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU"),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", @"AUOptions", 3),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", @"NoAutoUpdate", 0),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", @"NoAutoRebootWithLoggedOnUsers", 1),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", @"DeferFeatureUpdates", 1),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", @"DeferFeatureUpdatesPeriodInDays", 365),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", @"DeferQualityUpdates", 1),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", @"DeferQualityUpdatesPeriodInDays", 0),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'DoNotConnectToWindowsUpdateInternetLocations' -ErrorAction SilentlyContinue"""),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\wuauserv", @"Start", 3),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\UsoSvc", @"Start", 3),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\BITS", @"Start", 3),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\DoSvc", @"Start", 3),
    ];

    public static List<Acao> Manual() =>
    [
        CriarChave(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate"),
        CriarChave(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU"),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", @"AUOptions", 2),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", @"NoAutoUpdate", 0),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", @"NoAutoRebootWithLoggedOnUsers", 1),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'DeferFeatureUpdates' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'DeferFeatureUpdatesPeriodInDays' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'DeferQualityUpdates' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'DeferQualityUpdatesPeriodInDays' -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Remove-ItemProperty -Path 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -Name 'DoNotConnectToWindowsUpdateInternetLocations' -ErrorAction SilentlyContinue"""),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\wuauserv", @"Start", 3),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\UsoSvc", @"Start", 3),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\BITS", @"Start", 3),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\DoSvc", @"Start", 3),
    ];

    public static List<Acao> Desativado() =>
    [
        CriarChave(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate"),
        CriarChave(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU"),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", @"NoAutoUpdate", 1),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", @"DoNotConnectToWindowsUpdateInternetLocations", 1),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", @"AUOptions", 1),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", @"NoAutoRebootWithLoggedOnUsers", 1),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", @"DisableWindowsUpdateAccess", 1),
        Dword(HKLM, @"SOFTWARE\Microsoft\Windows\CurrentVersion\DeliveryOptimization\Config", @"DODownloadMode", 0),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\DoSvc", @"Start", 4),
        Dword(HKLM, @"SOFTWARE\Policies\Microsoft\Speech", @"AllowSpeechModelUpdate", 0),
        Dword(HKLM, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\Maintenance", @"MaintenanceDisabled", 1),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\wuauserv", @"Start", 4),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\UsoSvc", @"Start", 4),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\BITS", @"Start", 4),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\DoSvc", @"Start", 3),
        Cmd(@"PowerShell -Command ""Get-ScheduledTask -TaskPath '\Microsoft\Windows\WaaSMedic\*' -ErrorAction SilentlyContinue | Disable-ScheduledTask -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""$acl = Get-Acl 'HKLM:\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc' -ErrorAction SilentlyContinue; if($acl) { $rule = New-Object System.Security.AccessControl.RegistryAccessRule('Administrators','FullControl','ContainerInherit,ObjectInherit','None','Allow'); $acl.SetAccessRule($rule); Set-Acl 'HKLM:\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc' $acl -ErrorAction SilentlyContinue }"""),
        Dword(HKLM, @"SYSTEM\CurrentControlSet\Services\WaaSMedicSvc", @"Start", 4),
        Cmd(@"PowerShell -Command ""Get-ScheduledTask -TaskPath '\Microsoft\Windows\UpdateOrchestrator\*' -ErrorAction SilentlyContinue | Disable-ScheduledTask -ErrorAction SilentlyContinue"""),
        Cmd(@"PowerShell -Command ""Get-ScheduledTask -TaskPath '\Microsoft\Windows\WindowsUpdate\*' -ErrorAction SilentlyContinue | Disable-ScheduledTask -ErrorAction SilentlyContinue"""),
    ];
}
