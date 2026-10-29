namespace PowerTuning.Core;

/// <summary>
/// Descobre se o app está rodando numa máquina virtual (VMware, VirtualBox, Hyper-V...).
/// Em VM, a placa de vídeo "de mentira" costuma desenhar mal o WPF acelerado por hardware
/// (tela preta, janela piscando). Por isso, em VM o app desenha tudo pelo processador.
/// </summary>
public static class MaquinaVirtual
{
    private const string ChaveBios = @"HARDWARE\DESCRIPTION\System\BIOS";

    // Textos que os programas de virtualização gravam como fabricante/modelo do "PC".
    // "Virtual Machine" é o modelo que o Hyper-V informa.
    private static readonly string[] Marcas = ["VMware", "VirtualBox", "Virtual Machine", "QEMU", "KVM", "Parallels"];

    /// <summary>Retorna o fabricante/modelo da VM (ex.: "innotek GmbH VirtualBox") ou null se for um PC físico.</summary>
    public static string? Detectar()
    {
        try
        {
            var fabricante = Registro.Ler(Raiz.HKLM, ChaveBios, "SystemManufacturer").Valor as string ?? "";
            var modelo = Registro.Ler(Raiz.HKLM, ChaveBios, "SystemProductName").Valor as string ?? "";
            var texto = $"{fabricante} {modelo}".Trim();

            return Marcas.Any(m => texto.Contains(m, StringComparison.OrdinalIgnoreCase)) ? texto : null;
        }
        catch (Exception ex)
        {
            Log.Erro($"Falha ao verificar se é máquina virtual: {ex.Message}");
            return null;
        }
    }
}
