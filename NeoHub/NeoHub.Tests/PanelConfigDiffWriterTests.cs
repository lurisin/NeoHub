using DSC.TLink.ITv2.Messages;
using NeoHub.Services.PanelConfiguration;
using NeoHub.Services.PanelConfiguration.Sections;
using NeoHub.Tests.Infrastructure;
using static NeoHub.Services.PanelConfiguration.Sections.PartitionEnable;

namespace NeoHub.Tests;

/// <summary>What "Load" and then "Write changes to panel" send to the panel, and what NeoHub shows afterwards.</summary>
public class PanelConfigDiffWriterTests
{
    private static readonly byte[] PanelMap = { 0xFF, 0xFF, 0x1F, 0x03 };

    private static readonly SectionResult Done = new(true);

    private static Task<SectionResult> Apply(
        PanelConfigurationState current, PanelConfigurationState incoming, ProgrammingMemory panel) =>
        PanelConfigDiffWriter.WriteAsync(current, incoming, panel.Read, panel.Write, CancellationToken.None);

    [Fact]
    public async Task A_file_saved_by_0_5_1_writes_nothing_to_the_panel_it_came_from()
    {
        var panel = new ProgrammingMemory(0x01, PanelMap);
        var file = SavedConfigFiles.Service().ImportFromBytes(SavedConfigFiles.Neohub051());

        Assert.Equal(Done, await Apply(await panel.ReadConfigurationAsync(), file, panel));

        Assert.Empty(panel.Writes);
    }

    [Fact]
    public async Task A_file_saved_by_0_5_1_restores_the_zones_and_the_partitions()
    {
        var panel = new ProgrammingMemory(0x03, 0xFF, 0xFF, 0x17, 0x03, 0x00, 0x00, 0x08, 0x00);
        var file = SavedConfigFiles.Service().ImportFromBytes(SavedConfigFiles.Neohub051());

        Assert.Equal(Done, await Apply(await panel.ReadConfigurationAsync(), file, panel));

        Assert.Equal(0x01, panel.Mask);
        Assert.Equal(PanelMap.Concat(new byte[12]), panel.ZoneMaps);
    }

    [Fact]
    public async Task Several_partitions_are_changed_one_bit_at_a_time()
    {
        var panel = new ProgrammingMemory(0x01);
        var current = await panel.ReadConfigurationAsync();

        await Apply(current, await new ProgrammingMemory(0x0B).ReadConfigurationAsync(), panel);

        Assert.Equal(new[] { "200,1=03", "200,1=0B" }, panel.Writes);
        Assert.Equal(new[] { Enabled, Enabled, Disabled, Enabled }, current.PartitionEnables.Values);
    }

    /// <summary>A second attempt used to find no difference any more: it wrote nothing and reported success.</summary>
    [Fact]
    public async Task A_refused_write_keeps_the_panels_value_and_is_sent_again_by_a_second_attempt()
    {
        var panel = new ProgrammingMemory(0x01, PanelMap) { Refuse = _ => true };
        var current = await panel.ReadConfigurationAsync();
        var incoming = await new ProgrammingMemory(0x03, 0xFF, 0xFF, 0x17, 0x03).ReadConfigurationAsync();

        Assert.Equal("Partition Enable 2: refused by the panel. Therefore not written: Zone Assignment 1", (await Apply(current, incoming, panel)).ErrorMessage);
        Assert.Equal(new[] { Enabled, Disabled, Disabled, Disabled }, current.PartitionEnables.Values);
        Assert.Equal(PanelMap, current.ZoneAssignments.ExportItem(1));

        panel.Refuse = _ => false;
        Assert.Equal(Done, await Apply(current, incoming, panel));
        Assert.Equal(0x03, panel.Mask);
        Assert.Equal(new byte[] { 0xFF, 0xFF, 0x17, 0x03 }, panel.ZoneMaps[..4]);
    }

    /// <summary>
    /// The panel took the first two bytes of a zone map and refused the third. NeoHub must hold what the panel has now:
    /// with the old map, loading a backup would find no difference and leave zones 5 to 8 without a partition.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task After_a_zone_map_refused_part_way_the_new_map_and_a_backup_can_both_be_written(bool backup)
    {
        var panel = new ProgrammingMemory(0x01, PanelMap) { Refuse = w => w.SectionAddress[1] == 3 };
        var current = await panel.ReadConfigurationAsync();
        var incoming = await new ProgrammingMemory(0x01, 0x0F, 0xFF, 0x17, 0x03).ReadConfigurationAsync();

        Assert.Equal("Zone Assignment 1: refused by the panel", (await Apply(current, incoming, panel)).ErrorMessage);
        Assert.Equal(new[] { "201,1=0F", "201,2=FF", "201,3=17" }, panel.Writes);
        Assert.Equal(new byte[] { 0x0F, 0xFF, 0x1F, 0x03 }, panel.ZoneMaps[..4]);
        Assert.Equal(panel.ZoneMaps, current.ZoneAssignments.Export());

        panel.Refuse = _ => false;
        var next = backup ? SavedConfigFiles.Service().ImportFromBytes(SavedConfigFiles.Neohub051()) : incoming;
        Assert.Equal(Done, await Apply(current, next, panel));
        Assert.Equal(backup ? PanelMap : new byte[] { 0x0F, 0xFF, 0x17, 0x03 }, panel.ZoneMaps[..4]);
    }

    [Fact]
    public async Task A_write_that_ends_with_an_exception_leaves_what_the_panel_accepted()
    {
        var panel = new ProgrammingMemory(0x01, PanelMap) { Refuse = w => w.SectionAddress[1] == 3 ? throw new IOException() : false };
        var current = await panel.ReadConfigurationAsync();
        var incoming = await new ProgrammingMemory(0x01, 0x0F, 0xFF, 0x17, 0x03).ReadConfigurationAsync();

        await Assert.ThrowsAsync<IOException>(() => Apply(current, incoming, panel));

        Assert.Equal(panel.ZoneMaps, current.ZoneAssignments.Export());
    }

    /// <summary>
    /// One changed item in every section, all refused, then all accepted. The zone map is left out while the partition
    /// mask before it is refused.
    /// </summary>
    [Fact]
    public async Task A_refused_write_is_sent_again_for_every_section()
    {
        var panel = new ProgrammingMemory(0x01, PanelMap);
        var current = await panel.ReadConfigurationAsync();
        var incoming = await panel.ReadConfigurationAsync();
        foreach (var section in incoming.AllSections)
        {
            var bytes = section.ExportItem(1);
            bytes[^1] ^= 1;
            section.ImportItem(1, bytes);
        }
        var before = current.AllSections.Select(s => s.Export()).ToList();
        int refusals = before.Count - 1, sent = 0;
        // Answers every check with the value that is held.
        SendSectionRead read = async (request, ct) => await panel.Read(request, ct) ?? new SectionReadResponse
        {
            SectionAddress = request.SectionAddress,
            SectionData = current.AllSections.Single(s => s.FormatAddress(1) == string.Concat(request.SectionAddress.Select(a => $"[{a:D3}]"))).ExportItem(1),
        };
        SendSectionWrite answer(bool accepted) => (_, _) => { sent++; return Task.FromResult(new SectionResult(accepted, "refused")); };

        for (int attempt = 1; attempt <= 2; attempt++)
        {
            Assert.False((await PanelConfigDiffWriter.WriteAsync(current, incoming, read, answer(false), CancellationToken.None)).Success);
            Assert.Equal(refusals * attempt, sent);
            Assert.Equal(before, current.AllSections.Select(s => s.Export()));
        }

        Assert.Equal(Done, await PanelConfigDiffWriter.WriteAsync(current, incoming, read, answer(true), CancellationToken.None));
        Assert.Equal(incoming.AllSections.Select(s => s.Export()), current.AllSections.Select(s => s.Export()));
    }

    /// <summary>After "Preview Only" the configuration comes from a file: the panel's mask is not known, so nothing is written.</summary>
    [Fact]
    public async Task Partitions_of_a_previewed_file_are_not_written_and_every_attempt_says_so()
    {
        var panel = new ProgrammingMemory(0x05, PanelMap);
        var previewed = SavedConfigFiles.Service().ImportFromBytes(SavedConfigFiles.Neohub051());
        var incoming = await new ProgrammingMemory(0x03, PanelMap).ReadConfigurationAsync();

        for (int attempt = 1; attempt <= 2; attempt++)
        {
            Assert.Contains("Read Partition Enable [200] from the panel", (await Apply(previewed, incoming, panel)).ErrorMessage);
        }

        Assert.Empty(panel.Writes);
        Assert.Equal(0x05, panel.Mask);
    }

    /// <summary>
    /// Partition 2 was switched on or off at the keypad after NeoHub read the mask. A write that starts from the old
    /// mask would switch it back, at the first attempt or at a second one.
    /// </summary>
    [Theory]
    [InlineData(0x01, 0x03, 0x05)]
    [InlineData(0x03, 0x01, 0x07)]
    public async Task Partitions_changed_elsewhere_since_the_read_are_not_overwritten(byte read, byte changed, byte file)
    {
        var panel = new ProgrammingMemory(read, PanelMap);
        var current = await panel.ReadConfigurationAsync();
        var incoming = await new ProgrammingMemory(file, PanelMap).ReadConfigurationAsync();
        var before = current.PartitionEnables.Export();
        panel.Mask = changed;

        for (int attempt = 1; attempt <= 2; attempt++)
        {
            Assert.Contains("is not what NeoHub shows", (await Apply(current, incoming, panel)).ErrorMessage);
        }

        Assert.Empty(panel.Writes);
        Assert.Equal(before, current.PartitionEnables.Export());

        Assert.Equal(Done, await Apply(await panel.ReadConfigurationAsync(), incoming, panel));
        Assert.Equal(file, panel.Mask);
    }

    /// <summary>
    /// The zone map on the panel is not the one the file was compared with: a byte that was not read, or zone 22 added
    /// at the keypad since. The user has confirmed another change than the one that would be made.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_zone_map_that_differs_from_the_one_compared_is_not_written(bool unread)
    {
        var panel = new ProgrammingMemory(0x01, PanelMap) { Unanswered = r => unread && r.SectionAddress is [201, 2] };
        var current = await panel.ReadConfigurationAsync();
        panel.Unanswered = _ => false;
        if (!unread)
            panel.ZoneMaps = new byte[] { 0xFF, 0xFF, 0x3F, 0x03 };
        var incoming = await new ProgrammingMemory(0x01, 0xFF, 0xFF, 0x17, 0x03).ReadConfigurationAsync();

        Assert.Contains("Zone Assignment [201] on the panel is not what NeoHub shows", (await Apply(current, incoming, panel)).ErrorMessage);
        Assert.Empty(panel.Writes);

        Assert.Equal(Done, await Apply(await panel.ReadConfigurationAsync(), incoming, panel));
        Assert.Equal(new byte[] { 0xFF, 0xFF, 0x17, 0x03 }, panel.ZoneMaps[..4]);
    }

    /// <summary>
    /// Zone 5 is on partitions 1 and 2, in the file only on 2, so the list has one change. At the keypad, zone 5 was
    /// taken off partition 2 since: the write would leave it on no partition.
    /// </summary>
    [Fact]
    public async Task A_zone_is_not_taken_off_when_another_partition_has_changed()
    {
        var panel = new ProgrammingMemory(0x03, 0xFF, 0, 0, 0, 0x10);
        var current = await panel.ReadConfigurationAsync();
        var incoming = await new ProgrammingMemory(0x03, 0xEF, 0, 0, 0, 0x10).ReadConfigurationAsync();
        panel.ZoneMaps = new byte[] { 0xFF, 0, 0, 0, 0 };

        Assert.StartsWith("Nothing was written. Partition 2: Zone Assignment [202]", (await Apply(current, incoming, panel)).ErrorMessage);
        Assert.Empty(panel.Writes);

        panel.ZoneMaps = new byte[] { 0xFF, 0, 0, 0, 0x10 };
        panel.Mask = 0x01; // partition 2 was disabled
        Assert.StartsWith("Nothing was written. Partitions: ", (await Apply(current, incoming, panel)).ErrorMessage);
        Assert.Empty(panel.Writes);

        panel.Mask = 0x03;
        Assert.Equal(Done, await Apply(current, incoming, panel));
        Assert.Equal(0xEF, panel.ZoneMaps[0]);
    }

    /// <summary>
    /// The file has zone 20 on partition 2 and zone 9 on partition 1, the panel the other way round. Whatever the panel
    /// refuses, no zone may be left without a partition.
    /// </summary>
    [Fact]
    public async Task Zones_are_added_everywhere_before_they_are_taken_off_anywhere()
    {
        byte[] now = { 0xFF, 0x00, 0x08, 0x00, 0x00, 0x01, 0x00, 0x00 }, wanted = { 0xFF, 0x01, 0x00, 0x00, 0x00, 0x00, 0x08, 0x00 };
        var incoming = await new ProgrammingMemory(0x03, wanted).ReadConfigurationAsync();

        for (int refused = 1; refused <= 17; refused++)
        {
            int count = 0;
            var panel = new ProgrammingMemory(0x03, now) { Refuse = _ => ++count == refused };
            var current = await panel.ReadConfigurationAsync();

            var result = await Apply(current, incoming, panel);

            Assert.True(((panel.ZoneMaps[1] | panel.ZoneMaps[5]) & 0x01) != 0 && ((panel.ZoneMaps[2] | panel.ZoneMaps[6]) & 0x08) != 0, $"write {refused}");
            Assert.Equal(refused == 17, result.Success);
            Assert.Equal(Math.Min(refused, 16), panel.Writes.Count);
            Assert.Equal(panel.ZoneMaps, current.ZoneAssignments.Export());
        }
    }

    /// <summary>
    /// The file moves zone 4 to partition 2 and enables it, or moves the zone back and disables partition 2. Whatever the
    /// panel refuses, no zone may be left on a disabled partition only.
    /// </summary>
    [Theory]
    [InlineData(0x01, 0x03, 0xFF, 0x00, 0xF7, 0x08)]
    [InlineData(0x03, 0x01, 0xF7, 0x08, 0xFF, 0x00)]
    public async Task No_zone_is_left_on_a_disabled_partition(byte mask, byte wantedMask, byte zones1, byte zones2, byte wanted1, byte wanted2)
    {
        var incoming = await new ProgrammingMemory(wantedMask, wanted1, 0, 0, 0, wanted2).ReadConfigurationAsync();
        bool success = false;

        for (int refused = 1; !success; refused++)
        {
            int count = 0;
            var panel = new ProgrammingMemory(mask, zones1, 0, 0, 0, zones2) { Refuse = _ => ++count == refused };

            success = (await Apply(await panel.ReadConfigurationAsync(), incoming, panel)).Success;

            Assert.Equal(0xFF, panel.ZoneMaps[0] | ((panel.Mask & 0x02) != 0 ? panel.ZoneMaps[4] : 0));
            Assert.InRange(refused, 1, 20);
        }
    }

    /// <summary>The map of partition 2 is not the one the file was compared with. Taking zone 20 off partition 1 would leave it nowhere.</summary>
    [Fact]
    public async Task Everything_is_checked_before_the_first_write()
    {
        var panel = new ProgrammingMemory(0x01, 0xFF, 0x00, 0x08, 0x00);
        var current = await panel.ReadConfigurationAsync();
        var incoming = await new ProgrammingMemory(0x03, 0xFF, 0x00, 0x00, 0x00, 0x00, 0x00, 0x08, 0x00).ReadConfigurationAsync();
        panel.ZoneMaps = new byte[] { 0xFF, 0x00, 0x08, 0x00, 0x00, 0x00, 0x00, 0x20 };

        Assert.StartsWith("Nothing was written. Zone Assignment 2: ", (await Apply(current, incoming, panel)).ErrorMessage);

        Assert.Empty(panel.Writes);
    }

    /// <summary>A file of a panel with 16 zones: zones 17 to 32 of this panel stay as they are.</summary>
    [Fact]
    public async Task A_file_with_fewer_zones_leaves_the_other_zones_alone()
    {
        var panel = new ProgrammingMemory(0x01, PanelMap);
        var small = new PanelConfigurationState(new PanelCapabilities
        {
            MaxZones = 16, MaxPartitions = 1, MaxUsers = 0, MaxFOBs = 0, MaxProxTags = 0, MaxOutputs = 0,
        });
        foreach (var section in small.AllSections)
            await section.ReadAllAsync((_, _) => Task.FromResult<SectionReadResponse?>(null), CancellationToken.None);
        small.PartitionEnables.Import(new byte[] { 1 });
        small.ZoneAssignments.Import(new byte[] { 0x0F, 0xFF });

        Assert.Equal(Done, await Apply(await panel.ReadConfigurationAsync(), small, panel));

        Assert.Equal(new byte[] { 0x0F, 0xFF, 0x1F, 0x03 }, panel.ZoneMaps[..4]);
    }
}
