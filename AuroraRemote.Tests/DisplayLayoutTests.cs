using AuroraRemote.Core;

namespace AuroraRemote.Tests;

public class DisplayLayoutTests
{
    [Fact]
    public void OnlyIconColumnsReserveTheHighBit()
    {
        var layout = DisplayLayout.Decode(new DisplayUpdate(89, new byte[] { 0x81, 0x90 }));
        Assert.Equal(new DisplayColumn(89, 0x81, 7), layout.Columns[0]);
        Assert.Equal(new DisplayColumn(90, 0x90, 8), layout.Columns[1]);
        Assert.Equal(new DisplayIcon(0, 60, true), Assert.Single(layout.Icons));
    }

    [Fact]
    public void LastIconCanBeSwitchedOff()
    {
        var layout = DisplayLayout.Decode(new DisplayUpdate(166, new byte[] { 0xff, 0x7f }));
        Assert.Equal(new DisplayIcon(875, 920, false), Assert.Single(layout.Icons));
    }
}
