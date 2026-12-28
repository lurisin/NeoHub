using System.Text;
using DSC.TLink.ITv2.Messages;
using NeoHub.Services.PanelConfiguration;
using NeoHub.Services.PanelConfiguration.Sections;
using NeoHub.Tests.Infrastructure;

namespace NeoHub.Tests;

/// <summary>
/// Bit order of the partition zone map (installer sections [201] and up), with the bytes a real panel with 32 zones
/// and 4 partitions sent for partition 1: FF FF 1F 03.
/// </summary>
public class ZoneAssignmentBitOrderTests
{
    private static readonly byte[] PanelBytes = { 0xFF, 0xFF, 0x1F, 0x03 };

    /// <summary>The zones on partition 1. Read from the highest bit, the same bytes gave 1-16, 20-24, 31 and 32.</summary>
    private static readonly int[] PanelZones = Zones((1, 21), (25, 26));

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
        Assert.Equal(PanelZones, zones);
    }

    /// <summary>The panel must lose zone 20 and nothing else. The code before the fix wrote 0F, which removes zone 21.</summary>
    [Fact]
    public async Task Removing_zone_20_clears_only_its_own_bit()
    {
        var section = await ReadFromPanel();
        var zones = ZonesOfPartition1(section);
        zones[20 - 1] = false;

        Assert.Equal(new byte[] { 0xFF, 0xFF, 0x17, 0x03 }, await Write(section, zones));
        Assert.Equal(PanelZones.Except(new[] { 20 }), Assert.Single(section.Items).Zones);
    }

    [Fact]
    public async Task Changing_any_one_zone_changes_only_that_zones_bit()
    {
        for (int zone = 1; zone <= 32; zone++)
        {
            var section = await ReadFromPanel();
            var zones = ZonesOfPartition1(section);
            zones[zone - 1] = !zones[zone - 1];
            var expected = PanelBytes.ToArray();
            expected[(zone - 1) / 8] ^= (byte)(1 << ((zone - 1) % 8));

            Assert.Equal(expected, await Write(section, zones));
        }
    }

    /// <summary>What was read goes back to the panel and into a file as the same bytes, for every value of every byte.</summary>
    [Fact]
    public async Task An_unchanged_map_is_written_and_saved_as_the_bytes_that_were_read()
    {
        for (int position = 0; position < 4; position++)
        for (int value = 0; value <= 0xFF; value++)
        {
            var bytes = PanelBytes.ToArray();
            bytes[position] = (byte)value;
            var section = await ReadFromPanel(bytes);

            Assert.Equal(bytes, section.ExportItem(1));
            Assert.Equal(bytes.Concat(new byte[12]), section.Export());
            Assert.Equal(bytes, await Write(section, ZonesOfPartition1(section)));
            Assert.Equal(bytes, await Written(send => section.WriteItemAsync(send, 1, CancellationToken.None)));
        }
    }

    [Fact]
    public async Task A_file_saved_by_0_5_1_loads_with_the_right_zones_and_keeps_its_bytes()
    {
        var loaded = SavedConfigFiles.Service().ImportFromBytes(Encoding.UTF8.GetBytes(SavedConfigFiles.Neohub051));

        var (partition, zones) = Assert.Single(loaded.ZoneAssignments.Items);
        Assert.Equal(1, partition);
        Assert.Equal(PanelZones, zones);
        Assert.Equal(PanelBytes.Concat(new byte[12]), loaded.ZoneAssignments.Export());
        Assert.Equal((await ReadFromPanel()).Export(), loaded.ZoneAssignments.Export());
    }

    private static PanelCapabilities Capabilities => new()
    {
        MaxZones = 32, MaxPartitions = 4, MaxUsers = 0, MaxFOBs = 0, MaxProxTags = 0, MaxOutputs = 0,
    };

    /// <summary>A panel that answers one byte per address [200 + partition][byte]; partitions 2 to 4 have no zones.</summary>
    private static async Task<ZoneAssignmentSection> ReadFromPanel(byte[]? partition1 = null)
    {
        partition1 ??= PanelBytes;
        var section = new ZoneAssignmentSection(Capabilities);
        await section.ReadAllAsync((request, _) =>
        {
            int partition = request.SectionAddress[0] - 200, index = request.SectionAddress[1] - 1;
            Assert.InRange(partition, 1, 4);
            Assert.InRange(index, 0, 3);
            return Answer(request, partition == 1 ? partition1[index] : (byte)0x00);
        }, CancellationToken.None);
        return section;
    }

    /// <summary>The check boxes of partition 1 as the edit windows fill them in.</summary>
    private static bool[] ZonesOfPartition1(ZoneAssignmentSection section) =>
        Enumerable.Range(0, 32).Select(z => section.Values[0, z]).ToArray();

    private static Task<byte[]> Write(ZoneAssignmentSection section, bool[] zones) =>
        Written(send => section.WriteAsync(send, 1, zones, CancellationToken.None));

    /// <summary>The bytes a write puts at [201][1] to [201][4] of a panel, taken through the wire format.</summary>
    private static async Task<byte[]> Written(Func<SendSectionWrite, Task<SectionResult>> write)
    {
        var bytes = new List<byte>();
        var result = await write((request, _) =>
        {
            var onTheWire = new SectionWrite { MessageBytes = request.MessageBytes };
            Assert.Equal(new ushort[] { 201, (ushort)(bytes.Count + 1) }, onTheWire.SectionAddress);
            bytes.Add(Assert.Single(onTheWire.SectionData));
            return Task.FromResult(new SectionResult(true));
        });
        Assert.True(result.Success);
        return bytes.ToArray();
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
