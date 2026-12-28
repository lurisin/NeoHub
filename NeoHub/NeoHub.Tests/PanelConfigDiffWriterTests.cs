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

    private static Task<(int Written, int Failed, string? FirstError)> Apply(
        PanelConfigurationState current, PanelConfigurationState incoming, ProgrammingMemory panel) =>
        PanelConfigDiffWriter.WriteAsync(current, incoming, panel.Read, panel.Write, CancellationToken.None);

    [Fact]
    public async Task A_file_saved_by_0_5_1_writes_nothing_to_the_panel_it_came_from()
    {
        var panel = new ProgrammingMemory(0x01, PanelMap);
        var file = SavedConfigFiles.Service().ImportFromBytes(SavedConfigFiles.Neohub051());

        Assert.Equal((0, 0, null), await Apply(await panel.ReadConfigurationAsync(), file, panel));

        Assert.Empty(panel.Writes);
    }

    [Fact]
    public async Task A_file_saved_by_0_5_1_restores_the_zones_and_the_partitions()
    {
        var panel = new ProgrammingMemory(0x03, 0xFF, 0xFF, 0x17, 0x03, 0x00, 0x00, 0x08, 0x00);
        var file = SavedConfigFiles.Service().ImportFromBytes(SavedConfigFiles.Neohub051());

        Assert.Equal((3, 0, null), await Apply(await panel.ReadConfigurationAsync(), file, panel));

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

        Assert.Equal((0, 2, "Partition Enable 2: refused by the panel"), await Apply(current, incoming, panel));
        Assert.Equal(new[] { Enabled, Disabled, Disabled, Disabled }, current.PartitionEnables.Values);
        Assert.Equal(PanelMap, current.ZoneAssignments.ExportItem(1));

        panel.Refuse = _ => false;
        Assert.Equal((2, 0, null), await Apply(current, incoming, panel));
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

        Assert.Equal((0, 1, "Zone Assignment 1: refused by the panel"), await Apply(current, incoming, panel));
        Assert.Equal(new[] { "201,1=0F", "201,2=FF", "201,3=17" }, panel.Writes);
        Assert.Equal(new byte[] { 0x0F, 0xFF, 0x1F, 0x03 }, panel.ZoneMaps[..4]);
        Assert.Equal(panel.ZoneMaps, current.ZoneAssignments.Export());

        panel.Refuse = _ => false;
        var next = backup ? SavedConfigFiles.Service().ImportFromBytes(SavedConfigFiles.Neohub051()) : incoming;
        Assert.Equal((1, 0, null), await Apply(current, next, panel));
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

    /// <summary>One changed item in every section, all refused, then all accepted.</summary>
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
        int sections = before.Count, sent = 0;
        SendSectionWrite answer(bool accepted) => (_, _) => { sent++; return Task.FromResult(new SectionResult(accepted, "refused")); };

        for (int attempt = 1; attempt <= 2; attempt++)
        {
            var (written, failed, _) = await PanelConfigDiffWriter.WriteAsync(current, incoming, panel.Read, answer(false), CancellationToken.None);
            Assert.Equal((0, sections, sections * attempt), (written, failed, sent));
            Assert.Equal(before, current.AllSections.Select(s => s.Export()));
        }

        Assert.Equal((sections, 0, null), await PanelConfigDiffWriter.WriteAsync(current, incoming, panel.Read, answer(true), CancellationToken.None));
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
            var (written, failed, error) = await Apply(previewed, incoming, panel);
            Assert.Equal((0, 1), (written, failed));
            Assert.Contains("Read Partition Enable [200] from the panel", error);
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
            var (written, failed, error) = await Apply(current, incoming, panel);
            Assert.Equal((0, 1), (written, failed));
            Assert.Contains("is not what NeoHub shows", error);
        }

        Assert.Empty(panel.Writes);
        Assert.Equal(before, current.PartitionEnables.Export());

        Assert.Equal((2, 0, null), await Apply(await panel.ReadConfigurationAsync(), incoming, panel));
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

        var (written, failed, error) = await Apply(current, incoming, panel);

        Assert.Equal((0, 1), (written, failed));
        Assert.Contains("Zone Assignment [201] on the panel is not what NeoHub shows", error);
        Assert.Empty(panel.Writes);

        Assert.Equal((1, 0, null), await Apply(await panel.ReadConfigurationAsync(), incoming, panel));
        Assert.Equal(new byte[] { 0xFF, 0xFF, 0x17, 0x03 }, panel.ZoneMaps[..4]);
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

        Assert.Equal((1, 0, null), await Apply(await panel.ReadConfigurationAsync(), small, panel));

        Assert.Equal(new byte[] { 0x0F, 0xFF, 0x1F, 0x03 }, panel.ZoneMaps[..4]);
    }
}
