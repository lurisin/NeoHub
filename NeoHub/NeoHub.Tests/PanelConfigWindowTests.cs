using DSC.TLink.ITv2.Messages;
using NeoHub.Services.PanelConfiguration;
using NeoHub.Services.PanelConfiguration.Sections;
using NeoHub.Tests.Infrastructure;

namespace NeoHub.Tests;

/// <summary>
/// What the edit windows of the Panel Config page send to the panel when Save is pressed, also when two of them are
/// open, the panel refuses or does not answer, or the window is closed meanwhile.
/// </summary>
public class PanelConfigWindowTests
{
    private static readonly byte[] Map = { 0xFF, 0xFF, 0x1F, 0x03 };
    private const string OldMap = "201,1=FF 201,2=FF 201,3=1F 201,4=03";

    private static string Sent(ConfigWindows windows) => string.Join(" ", windows.Writes);

    private static async Task SaveAsync(ConfigWindows windows, int zone, Action<ConfigWindows.Window> edit)
    {
        var window = await windows.OpenZoneAsync(zone);
        edit(window);
        await window.SaveAsync();
        Assert.False(window.IsOpen);
    }

    private static void SetPartition(ConfigWindows.Window window, int partition, bool on) => window.Get<bool[]>("_partitionAssigned")[partition - 1] = on;

    [Fact]
    public async Task The_zone_window_writes_only_what_was_changed()
    {
        await using var windows = await ConfigWindows.StartAsync();

        await SaveAsync(windows, 20, _ => { });
        Assert.Empty(windows.Writes);

        await SaveAsync(windows, 20, w => SetPartition(w, 1, false));
        await SaveAsync(windows, 6, w =>
        {
            w.Set("_definition", ZoneDefinition.Interior);
            w.Set("_attributes", new ZoneAttributes((ZoneFunctionalAttributes)0x1D, (ZonePhysicalAttributes)0x02));
            w.Set("_eventReporting", (ZoneEventReportingAttributes)0x07);
        });

        Assert.Equal("201,1=FF 201,2=FF 201,3=17 201,4=03 1,6=04 2,6=1D02 307,6=07", Sent(windows));
        Assert.Contains("Zone 6 saved", windows.Messages);
    }

    /// <summary>A line with a non-breaking space at its end is trimmed by the window: not a change by the user.</summary>
    [Fact]
    public async Task A_label_that_was_not_changed_is_not_written()
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Config.ZoneLabels[5] = "Front door   \u00A0Hall";

        await SaveAsync(windows, 5, w => w.Set("_definition", ZoneDefinition.Interior));

        Assert.Equal("1,5=04", Sent(windows));
    }

    [Fact]
    public async Task The_partition_window_writes_the_mask_and_the_zone_map()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenPartitionAsync(2);
        window.Set("_enabled", PartitionEnable.Enabled);
        window.Get<bool[]>("_assignedZones")[29] = true;

        await window.SaveAsync();

        Assert.Equal("200,1=03 202,1=00 202,2=00 202,3=00 202,4=20", Sent(windows));
        Assert.Contains("Partition 2 saved", windows.Messages);
    }

    /// <summary>
    /// The panel refused the first Save. A second Save from the same window, which still has its old values, would put
    /// back everything that another window has changed since.
    /// </summary>
    [Fact]
    public async Task A_window_closes_when_a_save_fails()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var partition = await windows.OpenPartitionAsync(1);
        var zone = await windows.OpenZoneAsync(5);
        await SaveAsync(windows, 20, w => SetPartition(w, 1, false));
        windows.Writes.Clear();

        partition.Get<bool[]>("_assignedZones")[0] = false;
        await partition.SaveAsync();
        windows.Refuse = m => m is SectionWrite;
        zone.Set("_eventReporting", (ZoneEventReportingAttributes)0x07);
        await zone.SaveAsync();

        Assert.False(partition.IsOpen);
        Assert.False(zone.IsOpen);
        Assert.Equal("307,5=07", Sent(windows));
        Assert.Equal(new byte[] { 0xFF, 0xFF, 0x17, 0x03 }, windows.Memory.ZoneMaps[..4]);
        Assert.Contains(windows.Messages, m => m.StartsWith("Partition 1: save failed: ") && m.Contains("is not what NeoHub shows"));
        Assert.Contains(windows.Messages, m => m.StartsWith("Zone 5: save failed: ") && m.Contains("NACK"));
    }

    /// <summary>Nothing reached the panel, so the window stays open, and a second Save writes only its own change.</summary>
    [Fact]
    public async Task After_a_save_that_did_not_start_a_second_save_writes_only_the_users_change()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenZoneAsync(5);
        await SaveAsync(windows, 5, w => w.Set("_definition", ZoneDefinition.Standard24HourFire));
        windows.Writes.Clear();
        window.Set("_eventReporting", (ZoneEventReportingAttributes)0x07);

        windows.Panel.ResponseCodes[typeof(ConfigurationEnter)] = 1;
        await window.SaveAsync();
        Assert.True(window.IsOpen);
        Assert.Empty(windows.Writes);

        windows.Panel.ResponseCodes.Clear();
        await window.SaveAsync();
        Assert.False(window.IsOpen);
        Assert.Equal("307,5=07", Sent(windows));
    }

    /// <summary>The flags are written together, so the one another window has changed would go back to its old value.</summary>
    [Fact]
    public async Task Flags_changed_by_another_window_are_not_undone()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenZoneAsync(5);
        await SaveAsync(windows, 5, w =>
        {
            w.Set("_attributes", new ZoneAttributes((ZoneFunctionalAttributes)0x1D, (ZonePhysicalAttributes)0x02));
            w.Set("_eventReporting", (ZoneEventReportingAttributes)0x07);
        });
        windows.Writes.Clear();

        window.Set("_attributes", new ZoneAttributes((ZoneFunctionalAttributes)0x39, (ZonePhysicalAttributes)0x02));
        window.Set("_eventReporting", (ZoneEventReportingAttributes)0x0B);
        await window.SaveAsync();

        Assert.Empty(windows.Writes);
        Assert.Equal(new byte[] { 0x1D, 0x02 }, windows.Config.ZoneAttributes.ExportItem(5));
    }

    /// <summary>Another tab reads the panel while this save waits for it: the page shows the new read from then on.</summary>
    [Fact]
    public async Task A_save_that_waited_while_the_panel_was_read_writes_nothing()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenZoneAsync(5);
        SetPartition(window, 1, false);

        await windows.ConfigLock.WaitAsync();
        var save = window.SaveAsync();
        await windows.Service.ReadSectionsAsync(TestHost.SessionId, windows.Service.CreateReadDelegate(TestHost.SessionId), CancellationToken.None);
        windows.ConfigLock.Release();
        await save;

        Assert.Empty(windows.Writes);
        Assert.True(window.IsOpen);
        Assert.Contains(windows.Messages, m => m.Contains("read again"));
    }

    /// <summary>Another tab works on the panel, so the save waits. The user gives up and closes the window.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Closing_a_window_that_waits_for_the_panel_drops_the_save(bool cancel)
    {
        await using var windows = await ConfigWindows.StartAsync();
        var zone = await windows.OpenZoneAsync(5);
        var partition = await windows.OpenPartitionAsync(1);
        var diff = await windows.OpenDiffAsync(ProgrammingMemory.BlankConfiguration());
        SetPartition(zone, 1, false);
        partition.Set("_label", "Home");

        await windows.ConfigLock.WaitAsync();
        var saves = new List<Task>();
        foreach (var window in new[] { zone, partition, diff })
        {
            saves.Add(window.SaveAsync());
            await (cancel ? window.CancelAsync() : window.CloseAsync());
        }
        windows.ConfigLock.Release();
        await Task.WhenAll(saves);

        Assert.Empty(windows.Panel.Received);
        Assert.Equal(3, windows.Messages.Count(m => m.Contains("nothing was written")));
    }

    [Fact]
    public async Task Closing_a_window_while_the_panel_enters_programming_mode_drops_the_save()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenZoneAsync(20);
        SetPartition(window, 1, false);
        windows.Before = m => m is ConfigurationEnter ? window.CancelAsync() : Task.CompletedTask;

        await window.SaveAsync();

        Assert.Equal(new[] { typeof(ConfigurationEnter), typeof(ConfigurationExit) }, windows.Panel.Received.Select(m => m.GetType()));
        Assert.Contains(windows.Messages, m => m.Contains("nothing was written"));
    }

    /// <summary>A save that has started is not cut off by closing the window: programming mode is left at its end.</summary>
    [Fact]
    public async Task Closing_a_window_while_it_writes_lets_the_save_finish()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenZoneAsync(20);
        SetPartition(window, 1, false);
        bool closed = false;
        windows.Before = async m =>
        {
            if (m is not SectionWrite || closed) return;
            closed = true;
            await window.CancelAsync();
        };

        await window.SaveAsync();

        Assert.True(closed);
        Assert.Equal(new byte[] { 0xFF, 0xFF, 0x17, 0x03 }, windows.Memory.ZoneMaps[..4]);
        Assert.IsType<ConfigurationExit>(windows.Panel.Received.Last());
        Assert.Contains("Zone 20 saved", windows.Messages);
    }

    [Theory]
    [InlineData(typeof(ConfigurationEnter))]
    [InlineData(typeof(SectionRead))]
    [InlineData(typeof(SectionWrite))]
    public async Task A_click_during_the_save_is_not_saved_nor_shown_as_saved(Type during)
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenPartitionAsync(1);
        window.Get<bool[]>("_assignedZones")[0] = false;
        windows.Before = m =>
        {
            if (m.GetType() == during) window.Get<bool[]>("_assignedZones")[29] = true;
            return Task.CompletedTask;
        };

        await window.SaveAsync();

        var written = new byte[] { 0xFE, 0xFF, 0x1F, 0x03 };
        Assert.Equal(written, windows.Memory.ZoneMaps[..4]);
        Assert.Equal(written, windows.Config.ZoneAssignments.ExportItem(1));
    }

    // ── A panel that does not answer ──

    /// <summary>The save ends, programming mode is left and the lock is free. Nothing was written, so a new save may follow.</summary>
    [Theory]
    [InlineData(typeof(SectionRead))]
    [InlineData(typeof(ConfigurationEnter))]
    [InlineData(typeof(ConfigurationExit))]
    public async Task A_command_without_an_answer_does_not_block_the_page(Type silent)
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenZoneAsync(20);
        SetPartition(window, 1, false);
        windows.Silent = m => m.GetType() == silent;

        await window.SaveAsync().WaitAsync(TimeSpan.FromSeconds(20));

        bool written = silent == typeof(ConfigurationExit);
        Assert.Contains(windows.Messages, m => written ? m == "Zone 20 saved" : m.Contains("did not answer within"));
        Assert.Equal(written ? "201,1=FF 201,2=FF 201,3=17 201,4=03" : "", Sent(windows));
        Assert.IsType<ConfigurationExit>(windows.Panel.Received.Last());
        Assert.Equal(1, windows.ConfigLock.CurrentCount);

        windows.Silent = _ => false;
        await SaveAsync(windows, 21, w => SetPartition(w, 1, false));
        Assert.Equal(written ? 0x07 : 0x0F, windows.Memory.ZoneMaps[2]);
    }

    /// <summary>The panel may have the new value or the old one, so nothing more is written until it is read again.</summary>
    [Fact]
    public async Task After_a_write_without_an_answer_the_panel_must_be_read_again()
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Silent = m => m is SectionWrite { SectionAddress: [201, 3] };
        await SaveAsync(windows, 20, w => { SetPartition(w, 1, false); SetPartition(w, 2, true); });
        windows.Silent = _ => false;

        Assert.Equal("201,1=FF 201,2=FF 201,3=17", Sent(windows));
        Assert.Contains(windows.Messages, m => m.Contains("did not confirm the change of section [201]"));
        Assert.Contains("[201]", windows.Config.NotFromPanel);
        Assert.Throws<InvalidOperationException>(() => SavedConfigFiles.Service().ExportToBytes(windows.Config));

        var again = await windows.OpenZoneAsync(5);
        again.Set("_definition", ZoneDefinition.Interior);
        await again.SaveAsync();
        Assert.Equal(3, windows.Writes.Count);
        Assert.Contains(windows.Messages, m => m.Contains("Read the panel again first"));

        await windows.ReadPanelAsync();
        Assert.Null(windows.Config.NotFromPanel);
        Assert.Equal(new byte[] { 0xFF, 0xFF, 0x17, 0x03 }, windows.Config.ZoneAssignments.ExportItem(1));
        await SaveAsync(windows, 5, w => w.Set("_definition", ZoneDefinition.Interior));
        Assert.Equal("1,5=04", windows.Writes.Last());
    }

    /// <summary>A read that is given up keeps the values of the last complete read.</summary>
    [Fact]
    public async Task A_panel_read_without_an_answer_keeps_the_configuration()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var before = windows.Config;
        windows.Silent = m => m is SectionRead { SectionAddress: [201, 2] };

        var result = await windows.Service.ReadAllAsync(TestHost.SessionId, "0000", CancellationToken.None);

        Assert.Contains("did not answer within", result.ErrorMessage);
        Assert.Same(before, windows.Config);
        Assert.Equal(new ushort[] { 201, 2 }, windows.Panel.ReceivedOf<SectionRead>().Last().SectionAddress);
        Assert.IsType<ConfigurationExit>(windows.Panel.Received.Last());
        Assert.Equal(1, windows.ConfigLock.CurrentCount);
    }

    // ── A file: the difference window and the preview ──

    private static PanelConfigurationState Backup(ConfigWindows windows)
    {
        var files = SavedConfigFiles.Service();
        return files.ImportFromBytes(files.ExportToBytes(windows.Config));
    }

    [Fact]
    public async Task The_difference_window_writes_only_what_it_lists()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var file = Backup(windows);
        file.PartitionLabels[1] = "Home";
        var window = await windows.OpenDiffAsync(file);
        await SaveAsync(windows, 7, w => { w.Set("_definition", ZoneDefinition.Standard24HourFire); SetPartition(w, 1, false); });
        windows.Writes.Clear();

        await window.SaveAsync();
        Assert.True(window.IsOpen);
        Assert.Empty(windows.Writes);
        Assert.Contains("nothing was written", window.Get<string>("_applyError"));
        Assert.Equal(new[] { "Zone Definition", "Zone Assignment", "Partition Label" },
            window.Get<IReadOnlyList<ConfigDiffEntry>>("_diffs").Select(d => d.SectionName));

        // The user has seen the new list and presses the button again.
        await window.SaveAsync();
        Assert.False(window.IsOpen);
        Assert.StartsWith($"1,7=03 {OldMap} 0,101=", Sent(windows));
        Assert.Contains("Applied 3 changes to panel", windows.Messages);
    }

    [Fact]
    public async Task After_a_refusal_the_difference_window_lists_what_is_left()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var file = Backup(windows);
        file.ZoneDefinitions[6] = ZoneDefinition.Interior;
        file.ZoneDefinitions[7] = ZoneDefinition.Interior;
        var window = await windows.OpenDiffAsync(file);
        windows.Refuse = m => m is SectionWrite { SectionAddress: [1, 6] };

        await window.SaveAsync();

        Assert.Contains("1 written, 1 failed", window.Get<string>("_applyError"));
        Assert.Equal(6, Assert.Single(window.Get<IReadOnlyList<ConfigDiffEntry>>("_diffs")).ItemNumber);
    }

    /// <summary>A previewed file is shown in place of the panel's configuration. Saving from it would report success for values the panel does not have.</summary>
    [Fact]
    public async Task Nothing_is_written_or_saved_from_a_previewed_file()
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Config.NotFromPanel = "This is a preview";
        var window = await windows.OpenZoneAsync(5);
        window.Set("_definition", ZoneDefinition.Interior);

        await window.SaveAsync();

        Assert.True(window.IsOpen);
        Assert.Empty(windows.Panel.Received);
        Assert.Contains("Zone 5: save failed: This is a preview. Read the panel again first", windows.Messages);
        Assert.Throws<InvalidOperationException>(() => SavedConfigFiles.Service().ExportToBytes(windows.Config));
        Assert.Equal(Map, windows.Memory.ZoneMaps[..4]);
    }
}
