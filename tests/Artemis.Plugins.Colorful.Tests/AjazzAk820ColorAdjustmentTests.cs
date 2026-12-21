using Artemis.Plugins.Colorful.Ajazz;

namespace Artemis.Plugins.Colorful.Tests;

public sealed class AjazzAk820ColorAdjustmentTests
{
    private static AjazzAk820Options Options(byte floor = 0, float gamma = 1f, float redGain = 1f) => new()
    {
        BrightnessFloor = floor,
        Gamma = gamma,
        RedGain = redGain
    };

    [Fact]
    public void DefaultOptions_AreIdentity()
    {
        (byte r, byte g, byte b) color = (10, 128, 255);

        Assert.Equal(color, AjazzAk820ColorAdjustment.Apply(color, Options()));
        Assert.Equal(color, AjazzAk820ColorAdjustment.Apply(color, new AjazzAk820Options()));
    }

    [Fact]
    public void BrightnessFloor_RaisesDarkColorsOnly()
    {
        Assert.Equal(((byte)16, (byte)16, (byte)16), AjazzAk820ColorAdjustment.Apply((0, 0, 0), Options(floor: 16)));
        Assert.Equal(((byte)20, (byte)30, (byte)40), AjazzAk820ColorAdjustment.Apply((20, 30, 40), Options(floor: 16)));
        Assert.Equal(((byte)255, (byte)255, (byte)255), AjazzAk820ColorAdjustment.Apply((255, 255, 255), Options(floor: 16)));
    }

    [Fact]
    public void Gamma_BelowOne_BrightensMidtones()
    {
        // 64/255 = 0.251; 0.251^0.5 = 0.501 -> ~128.
        Assert.Equal(((byte)128, (byte)128, (byte)128), AjazzAk820ColorAdjustment.Apply((64, 64, 64), Options(gamma: 0.5f)));
        Assert.Equal(((byte)0, (byte)0, (byte)0), AjazzAk820ColorAdjustment.Apply((0, 0, 0), Options(gamma: 0.5f)));
        Assert.Equal(((byte)255, (byte)255, (byte)255), AjazzAk820ColorAdjustment.Apply((255, 255, 255), Options(gamma: 0.5f)));
    }

    [Fact]
    public void Gamma_AboveOne_DarkensMidtones()
    {
        // 128/255 = 0.502; 0.502^2 = 0.252 -> ~64.
        Assert.Equal(((byte)64, (byte)64, (byte)64), AjazzAk820ColorAdjustment.Apply((128, 128, 128), Options(gamma: 2f)));
    }

    [Fact]
    public void RedGain_ScalesRedOnlyAndClips()
    {
        Assert.Equal(((byte)150, (byte)100, (byte)100), AjazzAk820ColorAdjustment.Apply((100, 100, 100), Options(redGain: 1.5f)));
        Assert.Equal(((byte)255, (byte)200, (byte)0), AjazzAk820ColorAdjustment.Apply((200, 200, 0), Options(redGain: 1.5f)));
        Assert.Equal(((byte)0, (byte)100, (byte)100), AjazzAk820ColorAdjustment.Apply((0, 100, 100), Options(redGain: 1.5f)));
    }

    [Fact]
    public void CombinedAdjustments_AreAppliedInOrderGainGammaFloor()
    {
        // Red: 100/255*1.5 = 0.588; ^0.5 = 0.767 -> 196. Green/blue: 100/255 = 0.392; ^0.5 = 0.626 -> 160.
        Assert.Equal(((byte)196, (byte)160, (byte)160), AjazzAk820ColorAdjustment.Apply((100, 100, 100), Options(floor: 8, gamma: 0.5f, redGain: 1.5f)));
        // Floor wins when the adjusted value would be darker.
        Assert.Equal(((byte)16, (byte)16, (byte)16), AjazzAk820ColorAdjustment.Apply((1, 1, 1), Options(floor: 16, gamma: 2f, redGain: 1f)));
    }
}
