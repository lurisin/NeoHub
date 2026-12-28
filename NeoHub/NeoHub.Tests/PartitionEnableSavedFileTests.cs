using System.Text.Json.Nodes;
using NeoHub.Services.PanelConfiguration;
using NeoHub.Services.PanelConfiguration.Sections;
using NeoHub.Tests.Infrastructure;
using static NeoHub.Services.PanelConfiguration.Sections.PartitionEnable;

namespace NeoHub.Tests;

/// <summary>
/// Partition Enable in configuration files. NeoHub up to 0.5.1 read section [200] with a request that ran on into the
/// zone map, and saved those bytes: the mask of all partitions, then zone map bytes. "Load" compares a file with the
/// panel and can write the differences to it, so such a file must not enable a partition.
/// </summary>
public class PartitionEnableSavedFileTests
{
    private static readonly PanelConfigFileService Files = SavedConfigFiles.Service();

    [Fact]
    public async Task A_file_saved_by_0_5_1_has_no_difference_to_the_panel_it_came_from()
    {
        var current = await new ProgrammingMemory(0x01, 0xFF, 0xFF, 0x1F, 0x03).ReadConfigurationAsync();
        var file = Files.ImportFromBytes(SavedConfigFiles.Neohub051());

        Assert.Equal(new[] { Enabled, Disabled, Disabled, Disabled }, current.PartitionEnables.Values);
        Assert.Equal(new[] { Enabled, Disabled, Disabled, Disabled }, file.PartitionEnables.Values);
        Assert.Empty(Files.Compare(current, file));
    }

    /// <summary>
    /// With only zone 1 on partition 1, 0.5.1 saved 01 01 00 00. As one byte per partition that would be partitions 1
    /// and 2; the item texts show that it is not.
    /// </summary>
    [Fact]
    public async Task A_file_saved_by_0_5_1_is_recognised_without_a_byte_above_1()
    {
        var current = await new ProgrammingMemory(0x01, 0x01).ReadConfigurationAsync();
        var file = Files.ImportFromBytes(SavedConfigFiles.Neohub051(sections =>
        {
            sections["Zone Assignment"]!["data"] = Convert.ToBase64String(new byte[] { 0x01 }.Concat(new byte[15]).ToArray());
            sections["Partition Enable"] = new JsonObject
            {
                ["data"] = Convert.ToBase64String(new byte[] { 0x01, 0x01, 0x00, 0x00 }),
                ["items"] = new JsonObject
                {
                    ["1"] = "01 [0000 0001] Enabled",
                    ["2"] = "01 [0000 0001] Enabled",
                    ["3"] = "00 [0000 0000] Disabled",
                    ["4"] = "00 [0000 0000] Disabled",
                },
            };
        }));

        Assert.Equal(new[] { Enabled, Disabled, Disabled, Disabled }, file.PartitionEnables.Values);
        Assert.Empty(Files.Compare(current, file));
    }

    /// <summary>The same without item texts: a byte other than 0 and 1 shows it.</summary>
    [Theory]
    [InlineData(new byte[] { 0x01, 0xFF, 0xFF, 0x1F }, new[] { Enabled, Disabled, Disabled, Disabled })]
    [InlineData(new byte[] { 0x01, 0x00, 0x00, 0x80 }, new[] { Enabled, Disabled, Disabled, Disabled })]
    [InlineData(new byte[] { 0x01, 0x02, 0x00, 0x00 }, new[] { Enabled, Disabled, Disabled, Disabled })]
    [InlineData(new byte[] { 0x02, 0x00, 0x00, 0x00 }, new[] { Disabled, Enabled, Disabled, Disabled })]
    [InlineData(new byte[] { 0x0A, 0xFF, 0x00, 0x01 }, new[] { Disabled, Enabled, Disabled, Enabled })]
    public void The_first_byte_of_an_older_file_is_the_mask_of_all_partitions(byte[] saved, PartitionEnable[] expected)
    {
        var file = Files.ImportFromBytes(SavedConfigFiles.Neohub051(sections =>
            sections["Partition Enable"] = new JsonObject { ["data"] = Convert.ToBase64String(saved) }));

        Assert.Equal(expected, file.PartitionEnables.Values);
    }

    [Fact]
    public async Task A_file_saved_now_loads_with_the_same_values_for_every_mask()
    {
        for (byte mask = 0x00; mask <= 0x0F; mask++)
        {
            var current = await new ProgrammingMemory(mask, 0x01, 0x01, 0x01, 0x01, 0xFF, 0xFF, 0x1F, 0x03).ReadConfigurationAsync();

            var file = Files.ImportFromBytes(Files.ExportToBytes(current));

            Assert.Equal(Enumerable.Range(0, 4).Select(p => (mask >> p & 1) == 1 ? Enabled : Disabled), file.PartitionEnables.Values);
            Assert.Equal(current.ZoneAssignments.Export(), file.ZoneAssignments.Export());
            Assert.Empty(Files.Compare(current, file));
        }
    }

    /// <summary>
    /// A missing section would load as empty. For the zone map that means no zone on any partition, and "Apply" would
    /// erase it on the panel.
    /// </summary>
    [Theory]
    [InlineData("Zone Assignment")]
    [InlineData("Partition Enable")]
    [InlineData("Zone Definition")]
    [InlineData("Zone Label")]
    public void A_file_without_the_data_of_a_section_is_refused(string name)
    {
        foreach (var change in new Action<JsonObject>[]
        {
            sections => sections.Remove(name),
            sections => sections[name] = new JsonObject(),
            sections => sections[name] = new JsonObject { ["data"] = "" },
        })
        {
            var error = Assert.Throws<InvalidOperationException>(() => Files.ImportFromBytes(SavedConfigFiles.Neohub051(change)));
            Assert.Equal($"The file has no data for \"{name}\"", error.Message);
        }
    }
}
