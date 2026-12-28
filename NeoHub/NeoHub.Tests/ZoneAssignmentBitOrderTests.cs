using DSC.TLink.ITv2.Messages;
using NeoHub.Services.PanelConfiguration;
using NeoHub.Services.PanelConfiguration.Sections;

namespace NeoHub.Tests;

/// <summary>
/// Bit order of the partition zone map (installer sections [201] and up), with the bytes a real panel with 32 zones
/// and 4 partitions sent for partition 1: FF FF 1F 03.
/// </summary>
public class ZoneAssignmentBitOrderTests
{
    private static readonly byte[] PanelBytes = { 0xFF, 0xFF, 0x1F, 0x03 };

    /// <summary>The zones NeoHub 0.5.1 marks on partition 1 on the Panel Config page.</summary>
    private static readonly int[] ZonesOnThePage = Zones((1, 16), (20, 24), (31, 32));

    /// <summary>The zones on partition 1 when the lowest zone of each byte is in bit 0.</summary>
    private static readonly int[] ZonesLowestBitFirst = Zones((1, 21), (25, 26));

    [Fact]
    public async Task Reproduction_the_unchanged_code_reads_the_zones_the_page_shows()
    {
        var section = await ReadFromPanel();

        var (partition, zones) = Assert.Single(section.Items);
        Assert.Equal(1, partition);
        Assert.Equal(ZonesOnThePage, zones);
    }

    [Fact]
    public async Task Reproduction_the_zones_on_the_page_encode_back_to_the_panel_bytes()
    {
        var section = new ZoneAssignmentSection(Capabilities);
        var written = new List<(string Address, byte Value)>();

        await section.WriteAsync((request, _) =>
        {
            written.Add((string.Join(",", request.SectionAddress), Assert.Single(request.SectionData)));
            return Task.FromResult(new SectionResult(true));
        }, 1, Enumerable.Range(1, 32).Select(z => ZonesOnThePage.Contains(z)).ToArray(), CancellationToken.None);

        Assert.Equal(new[] { ("201,1", (byte)0xFF), ("201,2", (byte)0xFF), ("201,3", (byte)0x1F), ("201,4", (byte)0x03) }, written);
    }

    /// <summary>
    /// Section [200] is one byte; a read of four bytes that runs on into section [201] gives the Config column of the
    /// Partitions tab. These bytes do not pass through the zone map code.
    /// </summary>
    [Fact]
    public async Task Reproduction_a_partition_enable_read_that_runs_on_into_the_zone_map_gives_the_config_column()
    {
        var memory = new byte[] { 0x01 }.Concat(PanelBytes).ToArray();
        var section = new PartitionEnableSection(Capabilities);

        await section.ReadAllAsync((request, _) =>
        {
            Assert.Equal(new ushort[] { 200, 1 }, request.SectionAddress);
            return Answer(request, memory.Take(request.Count).ToArray());
        }, CancellationToken.None);

        Assert.Equal(new[] { "Enabled", "255", "255", "31" }, section.Values.Select(v => v.ToString()));
    }

    [Fact]
    public async Task The_lowest_zone_of_each_byte_is_in_bit_0()
    {
        var section = await ReadFromPanel();

        var (partition, zones) = Assert.Single(section.Items);
        Assert.Equal(1, partition);
        Assert.Equal(ZonesLowestBitFirst, zones);
    }

    private static PanelCapabilities Capabilities => new()
    {
        MaxZones = 32, MaxPartitions = 4, MaxUsers = 0, MaxFOBs = 0, MaxProxTags = 0, MaxOutputs = 0,
    };

    /// <summary>A panel that answers one byte per address [200 + partition][byte]; partitions 2 to 4 have no zones.</summary>
    private static async Task<ZoneAssignmentSection> ReadFromPanel()
    {
        var section = new ZoneAssignmentSection(Capabilities);
        await section.ReadAllAsync((request, _) =>
        {
            int partition = request.SectionAddress[0] - 200, index = request.SectionAddress[1] - 1;
            Assert.InRange(partition, 1, 4);
            Assert.InRange(index, 0, 3);
            return Answer(request, partition == 1 ? PanelBytes[index] : (byte)0x00);
        }, CancellationToken.None);
        return section;
    }

    /// <summary>The panel's answer, taken through the wire format the session decodes.</summary>
    private static Task<SectionReadResponse?> Answer(SectionRead request, params byte[] data)
    {
        var sent = new SectionReadResponse { SectionAddress = request.SectionAddress, Count = request.Count, SectionData = data };
        return Task.FromResult<SectionReadResponse?>(new SectionReadResponse { MessageBytes = sent.MessageBytes });
    }

    private static int[] Zones(params (int First, int Last)[] ranges) =>
        ranges.SelectMany(r => Enumerable.Range(r.First, r.Last - r.First + 1)).ToArray();
}
