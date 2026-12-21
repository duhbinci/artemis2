using Artemis.Plugins.Colorful.Ajazz;
using Artemis.Plugins.Colorful.Hardware;
using Artemis.Plugins.Colorful.RGB;
using Serilog;

namespace Artemis.Plugins.Colorful.Tests;

public sealed class MiscTests
{
    [Fact]
    public void ColorfulControllerIdentity_MatchesDocumentedController()
    {
        Assert.Equal(0x2F4C, ColorfulControllerIdentity.VendorId);
        Assert.Equal(0x1018, ColorfulControllerIdentity.ProductId);
        Assert.Equal(0xFF01u, ColorfulControllerIdentity.UsagePage);
        Assert.Equal(0x0001u, ColorfulControllerIdentity.Usage);
        Assert.Contains(0x1018, ColorfulControllerIdentity.KnownProductIds);
        Assert.Equal(6, ColorfulControllerIdentity.KnownProductIds.Length);
        Assert.Equal(ColorfulControllerIdentity.KnownProductIds.Length, ColorfulControllerIdentity.KnownProductIds.Distinct().Count());
    }

    [Fact]
    public void ColorfulControllerCandidate_IsValueRecord()
    {
        ColorfulControllerCandidate candidate = new("path", "maker", "product", 65, 65);
        ColorfulControllerCandidate same = new("path", "maker", "product", 65, 65);
        ColorfulControllerCandidate different = candidate with { OutputReportLength = 64 };

        Assert.Equal(candidate, same);
        Assert.NotEqual(candidate, different);
        Assert.Equal("path", candidate.DevicePath);
        Assert.Equal("maker", candidate.Manufacturer);
        Assert.Equal("product", candidate.ProductName);
        Assert.Equal(65, candidate.InputReportLength);
        Assert.Equal(65, candidate.OutputReportLength);
    }

    [Fact]
    public void ControllerDiscovery_ReturnsReadOnlyList()
    {
        ColorfulControllerDiscovery discovery = new();

        IReadOnlyList<ColorfulControllerCandidate> candidates = discovery.FindCandidates();

        Assert.NotNull(candidates);
        Assert.All(candidates, c =>
        {
            Assert.NotNull(c.DevicePath);
            Assert.True(c.InputReportLength >= 0);
            Assert.True(c.OutputReportLength >= 0);
        });
    }

    [Fact]
    public void Bootstrapper_LifecycleHooks_DoNotThrow()
    {
        Bootstrapper bootstrapper = new();

        bootstrapper.OnPluginLoaded(null!);
        bootstrapper.OnPluginEnabled(null!);
        bootstrapper.OnPluginDisabled(null!);
    }

    [Fact]
    public void DeviceProviders_CanBeConstructedAndDisposedWithoutHardwareAccess()
    {
        ILogger logger = Log.Logger;
        ColorfulDeviceProvider colorful = new(logger, null!, null!);
        Assert.NotNull(colorful.RgbDeviceProvider);
        Assert.Same(colorful.RgbDeviceProvider, colorful.RgbDeviceProvider);
        colorful.RgbDeviceProvider.Dispose();

        AjazzAk820DeviceProvider ajazz = new(logger, null!, null!);
        Assert.NotNull(ajazz);

        using AjazzAk820RgbDeviceProvider ajazzRgb = new(new AjazzAk820Options());
        Assert.NotNull(ajazzRgb.Devices);

        using ColorfulRgbDeviceProvider colorfulRgb = new(ColorfulDeviceConfiguration.Default);
        Assert.NotNull(colorfulRgb.Devices);
    }
}
