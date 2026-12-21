using Artemis.Plugins.Colorful.Ajazz;

namespace Artemis.Plugins.Colorful.Tests;

public sealed class AjazzAk820KeyMapTests
{
    private static (byte r, byte g, byte b)[] RampColors() =>
        Enumerable.Range(0, AjazzAk820KeyMap.KeyCount)
            .Select(i => ((byte)(i + 1), (byte)(255 - i), (byte)(i * 2 % 256)))
            .ToArray();

    [Fact]
    public void KeyCount_AndConstants_AreExpected()
    {
        Assert.Equal(82, AjazzAk820KeyMap.KeyCount);
        Assert.Equal(576, AjazzAk820KeyMap.BankLength);
        Assert.Equal(512, AjazzAk820KeyMap.LiveFrameLength);
        Assert.Equal(8, AjazzAk820KeyMap.LiveFrameChunkCount);
    }

    [Fact]
    public void BuildBank_WritesSparseEntriesAndDelimiter()
    {
        (byte r, byte g, byte b)[] colors = RampColors();
        byte[] bank = AjazzAk820KeyMap.BuildBank(colors);
        byte[] live = AjazzAk820KeyMap.BuildLiveFrame(colors);

        Assert.Equal(AjazzAk820KeyMap.BankLength, bank.Length);
        Assert.Equal(0xAA, bank[574]);
        Assert.Equal(0x55, bank[575]);

        HashSet<int> writtenIndices = [];
        for (int key = 0; key < AjazzAk820KeyMap.KeyCount; key++)
        {
            int lightIndex = live[key * 4];
            Assert.InRange(lightIndex, 1, 127);
            Assert.True(writtenIndices.Add(lightIndex));

            int offset = lightIndex * 4;
            Assert.Equal(lightIndex, bank[offset]);
            Assert.Equal(colors[key].r, bank[offset + 1]);
            Assert.Equal(colors[key].g, bank[offset + 2]);
            Assert.Equal(colors[key].b, bank[offset + 3]);
        }

        Assert.Equal(AjazzAk820KeyMap.KeyCount, writtenIndices.Count);

        // Spot-check vendor light indices: Esc = 1, W = 39, Del = 119, Right = 102.
        Assert.Equal(1, bank[1 * 4]);
        Assert.Equal(39, bank[39 * 4]);
        Assert.Equal(119, bank[119 * 4]);
        Assert.Equal(102, bank[102 * 4]);
    }

    [Fact]
    public void BuildBank_WrongColorCount_Throws()
    {
        Assert.Throws<ArgumentException>(() => AjazzAk820KeyMap.BuildBank(new (byte, byte, byte)[10]));
    }

    [Fact]
    public void BuildLiveFrame_PacksEntriesSequentiallyAndZeroPads()
    {
        (byte r, byte g, byte b)[] colors = RampColors();
        byte[] frame = AjazzAk820KeyMap.BuildLiveFrame(colors);

        Assert.Equal(AjazzAk820KeyMap.LiveFrameLength, frame.Length);
        for (int key = 0; key < AjazzAk820KeyMap.KeyCount; key++)
        {
            int offset = key * 4;
            Assert.NotEqual(0, frame[offset]);
            Assert.Equal(colors[key].r, frame[offset + 1]);
            Assert.Equal(colors[key].g, frame[offset + 2]);
            Assert.Equal(colors[key].b, frame[offset + 3]);
        }

        int used = AjazzAk820KeyMap.KeyCount * 4;
        Assert.All(frame.Skip(used), value => Assert.Equal(0, value));
    }

    [Fact]
    public void BuildLiveFrame_FirstAndLastLightIndicesMatchVendorLayout()
    {
        byte[] frame = AjazzAk820KeyMap.BuildLiveFrame(new (byte, byte, byte)[AjazzAk820KeyMap.KeyCount]);

        Assert.Equal(1, frame[0]); // Esc
        Assert.Equal(119, frame[13 * 4]); // Del
        Assert.Equal(91, frame[72 * 4]); // first key of last row
        Assert.Equal(102, frame[81 * 4]); // last key of last row
    }

    [Fact]
    public void BuildLiveFrame_WrongColorCount_Throws()
    {
        Assert.Throws<ArgumentException>(() => AjazzAk820KeyMap.BuildLiveFrame(new (byte, byte, byte)[0]));
    }
}
