namespace Artemis.Plugins.Colorful.Hardware;

/// <summary>
/// USB identity for the Colorful onboard lighting controller found on the
/// COLORFIRE B850M-MEOW WIFI7.
/// </summary>
public static class ColorfulControllerIdentity
{
    public const int VendorId = 0x2F4C;
    public const int ProductId = 0x1018;

    /// <summary>
    /// Product IDs covered by the reference SignalRGB driver. The plugin targets the
    /// B850M-MEOW WIFI7 (0x1018) but the HID interface check tolerates the family.
    /// </summary>
    public static readonly int[] KnownProductIds = [0x1020, 0x1018, 0x1017, 0x1013, 0x1006, 0x1000];

    /// <summary>Vendor-specific HID usage page of the lighting control interface.</summary>
    public const uint UsagePage = 0xFF01;

    /// <summary>Usage of the lighting control interface within <see cref="UsagePage"/>.</summary>
    public const uint Usage = 0x0001;
}
