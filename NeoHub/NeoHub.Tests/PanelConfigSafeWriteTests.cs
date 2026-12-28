using DSC.TLink.ITv2.Messages;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NeoHub.Services.PanelConfiguration;
using NeoHub.Services.PanelConfiguration.Sections;
using NeoHub.Tests.Infrastructure;

namespace NeoHub.Tests;

/// <summary>
/// The edit windows write a whole zone map or flag value although the user changed one setting in it. Nothing may be
/// written when the other settings on the panel are not the ones NeoHub holds, and values that were not read may not
/// get into a file.
/// </summary>
public class PanelConfigSafeWriteTests
{
    private static readonly byte[] PanelMap = { 0xFF, 0xFF, 0x1F, 0x03 };

    private static bool[] Zones(ZoneAssignmentSection section) => Enumerable.Range(0, 32).Select(z => section.Values[0, z]).ToArray();

    /// <summary>What the zone window does to take one zone off partition 1.</summary>
    private static Task<SectionResult> Remove(int zone, ZoneAssignmentSection section, ProgrammingMemory panel)
    {
        var shown = Zones(section);
        return section.WriteCheckedAsync(panel.Read, panel.Write, 1, shown, shown.Select((on, z) => on && z != zone - 1).ToArray(), CancellationToken.None);
    }

    [Fact]
    public async Task A_zone_map_the_panel_still_has_is_written()
    {
        var panel = new ProgrammingMemory(0x01, PanelMap);
        var section = (await panel.ReadConfigurationAsync()).ZoneAssignments;

        Assert.True((await Remove(20, section, panel)).Success);
        Assert.True((await Remove(1, section, panel)).Success);

        Assert.Equal(new byte[] { 0xFE, 0xFF, 0x17, 0x03 }, panel.ZoneMaps[..4]);
        Assert.Equal(new byte[] { 0xFE, 0xFF, 0x17, 0x03 }, section.ExportItem(1));
    }

    /// <summary>One read was not answered, for each byte: writing would take 8 zones off the partition.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public async Task A_zone_map_with_a_byte_that_was_not_read_is_not_written(int unread)
    {
        var panel = new ProgrammingMemory(0x01, PanelMap) { Unanswered = r => r.SectionAddress[1] == unread };
        var section = (await panel.ReadConfigurationAsync()).ZoneAssignments;

        // Still not answered, then answered.
        Assert.Contains("did not answer", (await Remove(20, section, panel)).ErrorMessage);
        panel.Unanswered = _ => false;
        Assert.Contains("is not what NeoHub shows", (await Remove(20, section, panel)).ErrorMessage);

        Assert.Empty(panel.Writes);
    }

    [Fact]
    public async Task A_zone_map_changed_elsewhere_or_taken_from_a_file_is_not_written()
    {
        var panel = new ProgrammingMemory(0x01, PanelMap);
        var read = (await panel.ReadConfigurationAsync()).ZoneAssignments;
        var previewed = SavedConfigFiles.Service().ImportFromBytes(SavedConfigFiles.Neohub051()).ZoneAssignments;
        panel.ZoneMaps = new byte[] { 0xFF, 0xFF, 0xFF, 0x03 };

        Assert.False((await Remove(5, read, panel)).Success);
        Assert.False((await Remove(5, previewed, panel)).Success);

        Assert.Empty(panel.Writes);
        Assert.Equal(PanelMap, read.ExportItem(1));
    }

    /// <summary>
    /// The partition window was open on zones 1 to 21, 25 and 26 while another window, on the same configuration, took
    /// zone 20 off. Saving another change in the first window would put zone 20 back.
    /// </summary>
    [Fact]
    public async Task A_window_does_not_undo_what_another_window_has_saved()
    {
        var panel = new ProgrammingMemory(0x01, PanelMap);
        var section = (await panel.ReadConfigurationAsync()).ZoneAssignments;
        var shown = Zones(section);
        Assert.True((await Remove(20, section, panel)).Success);

        var wanted = shown.Select((on, z) => on && z != 0).ToArray();
        Assert.False((await section.WriteCheckedAsync(panel.Read, panel.Write, 1, shown, wanted, CancellationToken.None)).Success);

        Assert.Equal(new byte[] { 0xFF, 0xFF, 0x17, 0x03 }, panel.ZoneMaps[..4]);
        Assert.Equal(new byte[] { 0xFF, 0xFF, 0x17, 0x03 }, section.ExportItem(1));
    }

    /// <summary>[002] has two bytes of flags per zone, [307] one: a changed flag sends all of them.</summary>
    [Theory]
    [InlineData(new byte[] { 0x19, 0x02 }, new byte[] { 0x03 }, true)]
    [InlineData(new byte[] { 0x19, 0x00 }, new byte[] { 0x01 }, false)]
    [InlineData(new byte[] { 0x19 }, new byte[] { }, false)]
    [InlineData(null, null, false)]
    public async Task Zone_flags_are_written_only_while_the_panel_has_the_ones_shown(byte[]? attributes, byte[]? reporting, bool written)
    {
        var config = new PanelConfigurationState(ProgrammingMemory.Capabilities);
        config.ZoneAttributes.ImportItem(7, new byte[] { 0x19, 0x02 });
        config.ZoneEventReporting.ImportItem(7, new byte[] { 0x03 });
        var (shownAttributes, shownReporting) = (config.ZoneAttributes[7], config.ZoneEventReporting[7]);
        var reads = new List<string>();
        var writes = new List<string>();
        Task<SectionReadResponse?> Read(SectionRead r, CancellationToken ct)
        {
            reads.Add(string.Join(",", r.SectionAddress));
            var data = r.SectionAddress[0] == 2 ? attributes : reporting;
            return Task.FromResult(data is null ? null : new SectionReadResponse { SectionAddress = r.SectionAddress, SectionData = data });
        }
        Task<SectionResult> Write(SectionWrite w, CancellationToken ct)
        {
            writes.Add($"{string.Join(",", w.SectionAddress)}={Convert.ToHexString(w.SectionData)}");
            return Task.FromResult(new SectionResult(true));
        }

        var a = await config.ZoneAttributes.WriteCheckedAsync(Read, Write, 7, shownAttributes, new ZoneAttributes((ZoneFunctionalAttributes)0x1D, (ZonePhysicalAttributes)0x02), CancellationToken.None);
        var e = await config.ZoneEventReporting.WriteCheckedAsync(Read, Write, 7, shownReporting, (ZoneEventReportingAttributes)0x07, CancellationToken.None);

        Assert.Equal((written, written), (a.Success, e.Success));
        Assert.Equal(new[] { "2,7", "307,7" }, reads);
        Assert.Equal(written ? new[] { "2,7=1D02", "307,7=07" } : Array.Empty<string>(), writes);
        Assert.Equal(new byte[] { (byte)(written ? 0x1D : 0x19), 0x02 }, config.ZoneAttributes.ExportItem(7));
        Assert.Equal(new byte[] { (byte)(written ? 0x07 : 0x03) }, config.ZoneEventReporting.ExportItem(7));
    }

    // ── The service ──

    private static async Task<(TestHost Host, FakePanel Panel, PanelConfigurationService Service)> StartAsync()
    {
        var host = await TestHost.StartAsync();
        var panel = new FakePanel { MaxZones = 32, MaxPartitions = 4 };
        _ = host.Connect(host.NewSession(panel, "A"));
        Assert.True(await TestHost.WaitUntil(() => host.State.GetSession(TestHost.SessionId)?.IsInitialized == true));
        return (host, panel, new PanelConfigurationService(
            host.Services.GetRequiredService<IMediator>(), host.State, NullLogger<PanelConfigurationService>.Instance));
    }

    /// <summary>Answers every section with as many bytes as were asked for, or two or 56 for each item.</summary>
    private static SendSectionRead Answer(Func<SectionRead, int, int>? length = null) => (r, _) =>
    {
        int full = r.Count * (r.SectionAddress[0] switch { 0 => 56, 2 => 2, _ => 1 });
        int bytes = length?.Invoke(r, full) ?? full;
        return Task.FromResult(bytes < 0 ? null : new SectionReadResponse { SectionAddress = r.SectionAddress, SectionData = new byte[bytes] });
    };

    [Theory]
    [InlineData(200, "Partition Enable")]
    [InlineData(203, "Zone Assignment")]
    [InlineData(1, "Zone Definition")]
    [InlineData(2, "Zone Attributes")]
    [InlineData(307, "Zone Event Reporting")]
    [InlineData(0, "Zone Label, Partition Label")]
    public async Task A_section_that_was_not_read_is_named_and_the_configuration_is_not_saved(int section, string names)
    {
        var (host, _, service) = await StartAsync();
        await using var _ = host;
        var files = SavedConfigFiles.Service();

        // Not answered, answered without data, and answered for a part of the 32 zones ([002] has two bytes for each).
        foreach (int length in section switch { 0 or 200 or 203 => new[] { -1, 0 }, 2 => new[] { -1, 0, 31, 32, 63 }, _ => new[] { -1, 0, 31 } })
        {
            await service.ReadSectionsAsync(TestHost.SessionId, Answer((r, full) => r.SectionAddress[0] == section ? length : full), CancellationToken.None);
            var config = host.State.GetSession(TestHost.SessionId)!.Configuration!;
            Assert.Equal(names, string.Join(", ", config.UnreadSections));
            Assert.Contains(names, Assert.Throws<InvalidOperationException>(() => files.ExportToBytes(config)).Message);
        }

        await service.ReadSectionsAsync(TestHost.SessionId, Answer(), CancellationToken.None);
        var complete = host.State.GetSession(TestHost.SessionId)!.Configuration!;
        Assert.Empty(complete.UnreadSections);
        Assert.Empty(files.ImportFromBytes(files.ExportToBytes(complete)).UnreadSections);
    }

    [Fact]
    public async Task A_read_that_throws_counts_as_not_read()
    {
        var (host, _, service) = await StartAsync();
        await using var _ = host;

        await service.ReadSectionsAsync(TestHost.SessionId, (r, ct) => r.SectionAddress[0] == 200 ? throw new IOException() : Answer()(r, ct), CancellationToken.None);

        Assert.Equal(new[] { "Partition Enable" }, host.State.GetSession(TestHost.SessionId)!.Configuration!.UnreadSections);
    }

    [Fact]
    public async Task Writes_hold_the_config_lock_in_read_write_mode_and_leave_it_afterwards()
    {
        var (host, panel, service) = await StartAsync();
        await using var _ = host;
        await service.ReadSectionsAsync(TestHost.SessionId, Answer(), CancellationToken.None);
        var session = host.State.GetSession(TestHost.SessionId)!;
        Task<SectionResult> Write(Func<Task<SectionResult>> operation) =>
            service.WriteInConfigModeAsync(TestHost.SessionId, session.Configuration!, "0000", operation, CancellationToken.None);

        await session.ConfigLock.WaitAsync();
        bool ran = false;
        var waiting = Write(() => { ran = true; Assert.Equal(0, session.ConfigLock.CurrentCount); return Task.FromResult(new SectionResult(true)); });
        await Task.Delay(100);
        Assert.False(ran);
        Assert.Empty(panel.ReceivedOf<ConfigurationEnter>());
        session.ConfigLock.Release();

        Assert.True((await waiting).Success);
        Assert.True(ran);
        Assert.Equal(ConfigurationEnter.ReadWriteAccessEnum.ReadWriteMode, Assert.Single(panel.ReceivedOf<ConfigurationEnter>()).ReadWrite);
        Assert.Single(panel.ReceivedOf<ConfigurationExit>());
        await Assert.ThrowsAsync<IOException>(() => Write(() => throw new IOException()));
        Assert.Equal(1, session.ConfigLock.CurrentCount);
    }

    /// <summary>
    /// Another tab reads the panel while an edit window is open: a write would go to the panel, but the page would
    /// keep showing the values of the new read, without the change.
    /// </summary>
    [Fact]
    public async Task A_window_opened_before_the_configuration_was_read_again_writes_nothing()
    {
        var (host, panel, service) = await StartAsync();
        await using var _ = host;
        await service.ReadSectionsAsync(TestHost.SessionId, Answer(), CancellationToken.None);
        var opened = host.State.GetSession(TestHost.SessionId)!.Configuration!;
        await service.ReadSectionsAsync(TestHost.SessionId, Answer(), CancellationToken.None);

        var result = await service.WriteInConfigModeAsync(TestHost.SessionId, opened, "0000",
            () => throw new InvalidOperationException("must not run"), CancellationToken.None);

        Assert.False(result.Success);
        Assert.Contains("read again", result.ErrorMessage);
        Assert.Empty(panel.ReceivedOf<ConfigurationEnter>());
    }
}
