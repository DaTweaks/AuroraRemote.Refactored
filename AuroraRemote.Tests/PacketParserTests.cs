using AuroraRemote.Core;

namespace AuroraRemote.Tests;

public class PacketParserTests
{
    [Fact]
    public void EverySplitPreservesBothFramesAndEmbeddedMarkers()
    {
        byte[] bytes = [0xff, 89, 3, 0xff, 0xe7, 0x00, 0xff, 0xe7, 0xff];
        for (int i = 0; i <= bytes.Length; i++)
        {
            var parser = new PacketParser();
            List<RadioPacket> packets = [];
            parser.PacketReceived += packets.Add;
            parser.Feed(bytes.AsSpan(0, i));
            parser.Feed(bytes.AsSpan(i));
            Assert.Equal(2, packets.Count);
            var display = Assert.IsType<DisplayPacket>(packets[0]);
            Assert.Equal(89, display.Address);
            Assert.Equal(bytes[3..6], display.Data.ToArray());
            Assert.Equal(0xff, Assert.IsType<ControlPacket>(packets[1]).Status);
        }
    }

    [Fact]
    public void ResynchronizesAfterNoiseAndOversizedHeader()
    {
        var parser = new PacketParser();
        List<RadioPacket> packets = [];
        parser.PacketReceived += packets.Add;
        parser.Feed(new byte[4096]);
        parser.Feed([0xff, 5, 17, 0x01, 0xff, 4, 0xff, 0xe7, 0x92]);
        Assert.Equal(0x92, Assert.IsType<ControlPacket>(Assert.Single(packets)).Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(16)]
    public void AcceptsPayloadBoundariesOneByteAtATime(int length)
    {
        var parser = new PacketParser();
        List<RadioPacket> packets = [];
        parser.PacketReceived += packets.Add;
        parser.Feed([0xff, 1, (byte)length]);
        for (int i = 0; i < length; i++)
        {
            Assert.Empty(packets);
            parser.Feed([(byte)i]);
        }
        Assert.Equal(length, Assert.IsType<DisplayPacket>(Assert.Single(packets)).Data.Length);
    }
}
