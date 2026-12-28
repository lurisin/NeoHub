using DSC.TLink.ITv2.Enumerations;
using DSC.TLink.ITv2.Messages;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NeoHub.Services;
using NeoHub.Services.PanelConfiguration;
using NeoHub.Services.PanelConfiguration.Sections;
using NeoHub.Tests.Infrastructure;

namespace NeoHub.Tests;

/// <summary>
/// What the windows of the Panel Config page send to the panel, also when two of them are open, the panel refuses or
/// does not answer, or the window is closed meanwhile, and what the page says about it.
/// </summary>
public class PanelConfigWindowTests
{
    private static readonly byte[] Map = { 0xFF, 0xFF, 0x1F, 0x03 };
    private const string OldMap = "201,1=FF 201,2=FF 201,3=1F 201,4=03";

    private static string Sent(ConfigWindows windows) => string.Join(" ", windows.Writes);

    /// <summary>Returns the failure that the page shows, or nothing.</summary>
    private static async Task<string> SaveAsync(ConfigWindows windows, int zone, Action<ConfigWindows.Window> edit)
    {
        var window = await windows.OpenZoneAsync(zone);
        edit(window);
        await window.SaveAsync();
        Assert.False(window.IsOpen);
        return window.Failure;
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
        Assert.StartsWith("Partition 1: save failed: Nothing was written. ", partition.Failure);
        Assert.Contains("is not what NeoHub shows", partition.Failure);
        Assert.StartsWith("Zone 5: save failed: Event reporting: Refused", zone.Failure);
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
        Assert.NotEmpty(window.Failure);
        Assert.Empty(windows.Writes);

        windows.Panel.ResponseCodes.Clear();
        await window.SaveAsync();
        Assert.False(window.IsOpen);
        Assert.Equal("307,5=07", Sent(windows));
    }

    /// <summary>
    /// Zone 20 moves from partition 1 to partition 2, but partition 2 cannot be written: its map was changed elsewhere,
    /// its check is not answered, or the panel refuses the write. The zone must not end up on no partition.
    /// </summary>
    [Theory]
    [InlineData("changed", "Nothing was written. Add to partition 2: Zone Assignment [202] on the panel is not what NeoHub shows", "")]
    [InlineData("silent", "Nothing was written. Add to partition 2: The panel did not answer within", "")]
    [InlineData("refused", "Therefore not written: Take off partition 1", "202,1=00 202,2=00 202,3=08")]
    public async Task A_zone_that_cannot_be_moved_stays_on_its_partition(string problem, string failure, string sent)
    {
        await using var windows = await ConfigWindows.StartAsync();
        if (problem == "changed") windows.Memory.ZoneMaps = Map.Concat(new byte[] { 0, 0, 0, 0x20 }).ToArray();
        if (problem == "silent") windows.Silent = m => m is SectionRead { SectionAddress: [202, 1] };
        if (problem == "refused") windows.Refuse = m => m is SectionWrite { SectionAddress: [202, 3] };

        Assert.Contains(failure, await SaveAsync(windows, 20, w => { SetPartition(w, 1, false); SetPartition(w, 2, true); }));

        Assert.Equal(sent, Sent(windows));
        Assert.Equal(Map, windows.Memory.ZoneMaps[..4]);
    }

    [Fact]
    public async Task A_zone_is_added_to_its_new_partition_before_it_is_taken_off_the_old_one()
    {
        await using var windows = await ConfigWindows.StartAsync();

        await SaveAsync(windows, 20, w => { SetPartition(w, 1, false); SetPartition(w, 2, true); });

        Assert.Equal("202,1=00 202,2=00 202,3=08 202,4=00 201,1=FF 201,2=FF 201,3=17 201,4=03", Sent(windows));
    }

    /// <summary>
    /// The page shows zone 5 on partitions 1 and 2 and the user takes it off 1, in its own window or in that of the
    /// partition. Meanwhile it was taken off 2, or partition 2 was disabled, in another tab or at the keypad: it would
    /// be left on no partition, or only on a disabled one, with "saved".
    /// </summary>
    [Theory]
    [MemberData(nameof(ChangedElsewhere))]
    public async Task A_zone_is_not_taken_off_when_the_partition_it_should_stay_on_has_changed(bool partitionWindow, bool keypad, bool disabled)
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Memory.Mask = 0x03;
        windows.Memory.ZoneMaps = Map.Concat(new byte[] { 0x10 }).ToArray();
        await windows.ReadPanelAsync();
        var window = partitionWindow ? await windows.OpenPartitionAsync(1) : await windows.OpenZoneAsync(5);
        if (keypad && disabled) windows.Memory.Mask = 0x01;
        else if (keypad) windows.Memory.ZoneMaps = Map.Concat(new byte[1]).ToArray();
        else
        {
            var other = await windows.OpenPartitionAsync(2);
            if (disabled) other.Set("_enabled", PartitionEnable.Disabled);
            else other.Get<bool[]>("_assignedZones")[4] = false;
            await other.SaveAsync();
            Assert.Equal("", other.Failure);
        }
        windows.Writes.Clear();

        if (partitionWindow) window.Get<bool[]>("_assignedZones")[4] = false;
        else SetPartition(window, 1, false);
        await window.SaveAsync();

        Assert.Contains("Nothing was written. Partition" + (disabled
            ? "s: Partition Enable [200] on the panel is not what NeoHub shows"
            : " 2: Zone Assignment [202] on the panel is not what NeoHub shows"), window.Failure);
        Assert.Empty(windows.Writes);
    }

    public static IEnumerable<object[]> ChangedElsewhere =>
        from partitionWindow in new[] { false, true }
        from keypad in new[] { false, true }
        from disabled in new[] { false, true }
        select new object[] { partitionWindow, keypad, disabled };

    /// <summary>The page shows partition 2 as enabled, but it was disabled at the keypad since.</summary>
    [Fact]
    public async Task A_zone_is_not_moved_to_a_partition_that_was_disabled_since_the_read()
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Memory.Mask = 0x03;
        await windows.ReadPanelAsync();
        windows.Memory.Mask = 0x01;

        var failure = await SaveAsync(windows, 5, w => { SetPartition(w, 1, false); SetPartition(w, 2, true); });

        Assert.Contains("Nothing was written. Partitions: Partition Enable [200] on the panel is not what NeoHub shows", failure);
        Assert.Empty(windows.Writes);
    }

    /// <summary>Two windows are open for different zones of the same partitions. Neither stands in the way of the other.</summary>
    [Fact]
    public async Task Another_window_may_change_other_zones_meanwhile()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenZoneAsync(5);
        await SaveAsync(windows, 6, w => { SetPartition(w, 1, false); SetPartition(w, 2, true); });

        SetPartition(window, 1, false);
        SetPartition(window, 3, true);
        await window.SaveAsync();

        Assert.Equal("", window.Failure);
        Assert.Equal(new byte[] { 0xCF, 0x20, 0x10 }, new[] { windows.Memory.ZoneMaps[0], windows.Memory.ZoneMaps[4], windows.Memory.ZoneMaps[8] });
    }

    /// <summary>Another tab has moved zone 5 from partition 1 to 2. Moved to partition 3 from the old window, it would be on 2 and 3.</summary>
    [Fact]
    public async Task A_zone_that_another_window_has_moved_is_not_moved_again()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenZoneAsync(5);
        await SaveAsync(windows, 5, w => { SetPartition(w, 1, false); SetPartition(w, 2, true); });
        windows.Writes.Clear();

        SetPartition(window, 1, false);
        SetPartition(window, 3, true);
        await window.SaveAsync();

        Assert.Contains("Nothing was written. ", window.Failure);
        Assert.Empty(windows.Writes);
    }

    /// <summary>The panel refuses the zones, so the partition stays enabled with them.</summary>
    [Fact]
    public async Task A_partition_is_disabled_after_its_zones_are_changed_and_enabled_before()
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Refuse = m => m is SectionWrite { SectionAddress: [201, 1] };
        await SavePartitionAsync(PartitionEnable.Disabled, 1, []);
        Assert.Equal("201,1=00", Sent(windows));

        windows.Refuse = _ => false;
        windows.Writes.Clear();
        await SavePartitionAsync(PartitionEnable.Disabled, 1, []);
        await SavePartitionAsync(PartitionEnable.Enabled, 1, [1]);
        Assert.Equal("201,1=00 201,2=00 201,3=00 201,4=00 200,1=00 200,1=01 201,1=01 201,2=00 201,3=00 201,4=00", Sent(windows));

        async Task SavePartitionAsync(PartitionEnable enabled, int partition, int[] zones)
        {
            var window = await windows.OpenPartitionAsync(partition);
            window.Set("_enabled", enabled);
            window.Set("_assignedZones", Enumerable.Range(1, 32).Select(zones.Contains).ToArray());
            await window.SaveAsync();
        }
    }

    /// <summary>One change is refused, one is made: the page says which.</summary>
    [Fact]
    public async Task A_save_that_failed_in_part_says_what_was_written()
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Refuse = m => m is SectionWrite { SectionAddress: [1, 5] };

        var failure = await SaveAsync(windows, 5, w =>
        {
            w.Set("_definition", ZoneDefinition.Interior);
            w.Set("_eventReporting", (ZoneEventReportingAttributes)0x07);
        });

        Assert.Matches(@"^Zone 5: save failed: Definition: Refused by .*\. Written: Event reporting$", failure);
        Assert.Equal(ZoneDefinition.Instant, windows.Config.ZoneDefinitions[5]);
        Assert.Equal(0x07, (byte)windows.Config.ZoneEventReporting[5]);
    }

    /// <summary>Two windows show the same zone. The second one still shows the old definition, so its save may be a mistake.</summary>
    [Fact]
    public async Task A_definition_changed_by_another_window_is_not_overwritten()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenZoneAsync(5);
        await SaveAsync(windows, 5, w => w.Set("_definition", ZoneDefinition.Interior));

        window.Set("_definition", ZoneDefinition.Delay1);
        await window.SaveAsync();

        Assert.Contains("Definition: Zone Definition [001][005] on the panel is not what NeoHub shows", window.Failure);
        Assert.Equal("1,5=04", Sent(windows));
    }

    /// <summary>The two lines are one value on the panel. Another window has changed line 1, this one changes line 2.</summary>
    [Fact]
    public async Task A_label_line_changed_by_another_window_is_not_undone()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenZoneAsync(5);
        await SaveAsync(windows, 5, w => w.Set("_line1", "Front door"));

        window.Set("_line2", "Hall");
        await window.SaveAsync();

        Assert.Contains("Label: Zone Label [000][001][005] on the panel is not what NeoHub shows", window.Failure);
        Assert.Equal("Front door", windows.Config.ZoneLabels[5]);
        await SaveAsync(windows, 5, w => w.Set("_line2", "Hall"));
        Assert.Equal("Front door    Hall", windows.Config.ZoneLabels[5]);
    }

    /// <summary>Partition 3 was enabled at the keypad since the read: the old mask would disable it.</summary>
    [Fact]
    public async Task The_partition_window_does_not_undo_a_change_of_another_partition()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenPartitionAsync(2);
        windows.Memory.Mask = 0x05;
        window.Set("_enabled", PartitionEnable.Enabled);

        await window.SaveAsync();

        Assert.Contains("Partition Enable [200] on the panel is not what NeoHub shows", window.Failure);
        Assert.Empty(windows.Writes);
    }

    [Fact]
    public async Task A_partition_label_changed_by_another_window_is_not_overwritten()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenPartitionAsync(1);
        var other = await windows.OpenPartitionAsync(1);
        other.Set("_label", "Home");
        await other.SaveAsync();

        window.Set("_label", "House");
        await window.SaveAsync();

        Assert.StartsWith("Partition 1: save failed: Nothing was written. Label: ", window.Failure);
        Assert.Equal("Home", windows.Config.PartitionLabels[1]);
    }

    /// <summary>The flags are written together, so the one another window has changed would go back to its old value.</summary>
    [Theory]
    [InlineData("Attributes")]
    [InlineData("Event reporting")]
    public async Task Flags_changed_by_another_window_are_not_undone(string setting)
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenZoneAsync(5);
        await SaveAsync(windows, 5, w =>
        {
            w.Set("_attributes", new ZoneAttributes((ZoneFunctionalAttributes)0x1D, (ZonePhysicalAttributes)0x02));
            w.Set("_eventReporting", (ZoneEventReportingAttributes)0x07);
        });
        windows.Writes.Clear();

        if (setting == "Attributes") window.Set("_attributes", new ZoneAttributes((ZoneFunctionalAttributes)0x39, (ZonePhysicalAttributes)0x02));
        else window.Set("_eventReporting", (ZoneEventReportingAttributes)0x0B);
        await window.SaveAsync();

        Assert.StartsWith($"Zone 5: save failed: Nothing was written. {setting}: ", window.Failure);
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
        Assert.Contains("read again", window.Failure);
    }

    /// <summary>The connect-time read can hold the lock until the panel reconnects.</summary>
    [Fact]
    public async Task A_save_does_not_wait_for_ever_for_another_operation()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var window = await windows.OpenZoneAsync(5);
        SetPartition(window, 1, false);
        await windows.ConfigLock.WaitAsync();

        await window.SaveAsync().WaitAsync(TimeSpan.FromSeconds(20));

        Assert.True(window.IsOpen);
        Assert.Contains("nothing was written", window.Failure);
        Assert.Empty(windows.Panel.Received);
        Assert.Equal(0, windows.ConfigLock.CurrentCount);
        windows.ConfigLock.Release();
        await window.SaveAsync();
        Assert.False(window.IsOpen);
        Assert.Equal(0xEF, windows.Memory.ZoneMaps[0]);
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
        var file = Backup(windows);
        file.PartitionLabels[1] = "Home";
        var diff = await windows.OpenDiffAsync(file);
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
        Assert.Equal(!written, window.Failure.Contains("did not answer within"));
        Assert.Equal(written, windows.Messages.Contains("Zone 20 saved"));
        Assert.Equal(written ? "201,1=FF 201,2=FF 201,3=17 201,4=03" : "", Sent(windows));
        Assert.IsType<ConfigurationExit>(windows.Panel.Received.Last());
        Assert.Equal(1, windows.ConfigLock.CurrentCount);

        windows.Silent = _ => false;
        if (window.IsOpen) await window.CancelAsync();
        await SaveAsync(windows, 21, w => SetPartition(w, 1, false));
        Assert.Equal(written ? 0x07 : 0x0F, windows.Memory.ZoneMaps[2]);
    }

    /// <summary>The panel may have the new value or the old one, so nothing more is written until it is read again.</summary>
    [Fact]
    public async Task After_a_write_without_an_answer_the_panel_must_be_read_again()
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Silent = m => m is SectionWrite { SectionAddress: [201, 3] };
        var failure = await SaveAsync(windows, 20, w => { SetPartition(w, 1, false); w.Set("_definition", ZoneDefinition.Interior); });
        windows.Silent = _ => false;

        Assert.Equal("1,20=04 201,1=FF 201,2=FF 201,3=17", Sent(windows));
        Assert.Contains("did not confirm the change of section [201]", failure);
        Assert.EndsWith("Before that: Written: Definition", failure);
        Assert.Contains("[201]", windows.Config.NotFromPanel);
        Assert.Contains(windows.Config.NotFromPanel + ". Press Read Panel", await windows.PageAsync());
        Assert.Throws<InvalidOperationException>(() => SavedConfigFiles.Service().ExportToBytes(windows.Config));

        var again = await windows.OpenZoneAsync(5);
        again.Set("_definition", ZoneDefinition.Interior);
        await again.SaveAsync();
        Assert.Equal(4, windows.Writes.Count);
        Assert.Contains("Read the panel again first", again.Failure);
        await again.CancelAsync();

        await windows.ReadPanelAsync();
        Assert.Null(windows.Config.NotFromPanel);
        Assert.Equal(new byte[] { 0xFF, 0xFF, 0x17, 0x03 }, windows.Config.ZoneAssignments.ExportItem(1));
        await SaveAsync(windows, 5, w => w.Set("_definition", ZoneDefinition.Interior));
        Assert.Equal("1,5=04", windows.Writes.Last());
    }

    /// <summary>A response code is an answer: the panel has the old value, and the next save may follow.</summary>
    [Fact]
    public async Task A_write_that_the_panel_answers_with_an_error_code_is_refused()
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Replace = m => m is SectionWrite ? new CommandResponse { ResponseCode = (CommandResponseCode)1 } : null;

        Assert.StartsWith("Zone 5: save failed: Definition: ", await SaveAsync(windows, 5, w => w.Set("_definition", ZoneDefinition.Interior)));

        Assert.Null(windows.Config.NotFromPanel);
        Assert.Equal(ZoneDefinition.Instant, windows.Config.ZoneDefinitions[5]);
        Assert.False((await windows.Service.CreateWriteDelegate("ANOTHER")(new SectionWrite { SectionAddress = [1, 5], SectionData = [4] }, CancellationToken.None)).Success);
    }

    /// <summary>
    /// When the session is gone before the save ends, for which the delay is, the page has no configuration to show any
    /// more. It must show the failure all the same.
    /// </summary>
    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, 200)]
    [InlineData(true, 0)]
    [InlineData(true, 200)]
    public async Task A_write_during_which_the_connection_ends_is_not_confirmed(bool partition, int disposeDelay)
    {
        await using var windows = await ConfigWindows.StartAsync();
        var config = windows.Config;
        windows.Session.DisposeDelayMs = disposeDelay;
        var window = partition ? await windows.OpenPartitionAsync(1) : await windows.OpenZoneAsync(5);
        window.Set(partition ? "_label" : "_line1", "Home");
        windows.Silent = m => m is SectionWrite;
        windows.Before = m => { if (m is SectionWrite) windows.Session.EndConnection(); return Task.CompletedTask; };

        await window.SaveAsync();
        await window.ClosedAsync();

        Assert.Contains("did not confirm the change of section [000]", window.Failure);
        Assert.Contains("[000]", config.NotFromPanel);
        Assert.True(await TestHost.WaitUntil(() => windows.State is null));
        var page = await windows.PageAsync();
        if (disposeDelay > 0) Assert.Contains("Waiting for configuration data", page);
        Assert.Contains("did not confirm the change of section [000]", page);
    }

    /// <summary>
    /// The answer to the abandoned read comes when the next save reads another address. Taken for the answer to that
    /// read, it would let a check pass on the wrong byte.
    /// </summary>
    [Fact]
    public async Task The_late_answer_to_a_read_that_was_given_up_is_not_taken_for_another()
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Silent = m => m is SectionRead { SectionAddress: [201, 1] };
        await SaveAsync(windows, 20, w => SetPartition(w, 1, false));
        windows.Silent = _ => false;
        windows.Memory.ZoneMaps = new byte[] { 0xFF, 0xFF, 0x1F, 0x03, 0x20 };

        windows.Replace = OtherAddress;
        Assert.Contains("answered an earlier read", await SaveAsync(windows, 5, w => SetPartition(w, 2, true)));

        Assert.Empty(windows.Writes);
    }

    /// <summary>It is not certain that every panel repeats the address in its answer, so it only counts after a read was given up.</summary>
    [Fact]
    public async Task The_address_of_an_answer_does_not_count_before_that()
    {
        await using var windows = await ConfigWindows.StartAsync();

        windows.Replace = OtherAddress;
        Assert.Empty(await SaveAsync(windows, 5, w => SetPartition(w, 2, true)));

        Assert.Equal(0x10, windows.Memory.ZoneMaps[4]);
    }

    private static IMessageData? OtherAddress(IMessageData message) =>
        message is SectionRead { SectionAddress: [202, 1] } ? new SectionReadResponse { SectionAddress = [201, 1], SectionData = [0x00] } : null;

    /// <summary>
    /// Every read fails at once then. The blank values must not be kept for the panel: at the next connect, NeoHub
    /// would take all its partitions for disabled.
    /// </summary>
    [Fact]
    public async Task A_panel_read_during_which_the_connection_ends_stores_nothing()
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Before = async m =>
        {
            if (m is not SectionRead) return;
            await windows.Session.DisposeAsync();
            Assert.True(await TestHost.WaitUntil(() => windows.State is null));
        };

        var result = await windows.Service.ReadAllAsync(TestHost.SessionId, "0000", CancellationToken.None);

        Assert.False(result.Success);
        Assert.Null(windows.State);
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

        Assert.Matches(@"^Zone Definition 6: Refused by .*\. Written: Zone Definition 7$", window.Failure);
        Assert.Equal(6, Assert.Single(window.Get<IReadOnlyList<ConfigDiffEntry>>("_diffs")).ItemNumber);
    }

    /// <summary>The list showed the old values. One of them was changed at the keypad since.</summary>
    [Fact]
    public async Task A_file_is_not_written_over_a_value_that_the_list_did_not_show()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var file = Backup(windows);
        file.ZoneDefinitions[5] = ZoneDefinition.Interior;
        file.ZoneLabels[6] = "Hall";
        var diff = await windows.OpenDiffAsync(file);
        windows.Replace = m => m is SectionRead { SectionAddress: [1, 5] } ? new SectionReadResponse { SectionAddress = [1, 5], SectionData = [7] } : null;

        await diff.SaveAsync();

        Assert.Contains("Nothing was written. Zone Definition 5: Zone Definition [001][005] on the panel is not what NeoHub shows", diff.Failure);
        Assert.Empty(windows.Writes);
    }

    // ── The page ──

    /// <summary>A previewed file is shown in place of the panel's configuration. Saving from it would report success for values the panel does not have.</summary>
    [Fact]
    public async Task Nothing_is_written_or_saved_from_a_previewed_file()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var file = Backup(windows);
        file.ZoneDefinitions[7] = ZoneDefinition.Interior;
        await (await windows.OpenDiffAsync(file)).PreviewAsync();
        Assert.Same(file, windows.Config);
        Assert.Contains("This is a preview of the file backup.json, not the configuration of the panel. Press Read Panel", await windows.PageAsync());
        Assert.Contains("This is a preview of the file backup.json", SavedConfigFiles.Service().GeneratePrintHtml(windows.Config));

        var window = await windows.OpenZoneAsync(5);
        window.Set("_definition", ZoneDefinition.Interior);
        await window.SaveAsync();

        Assert.True(window.IsOpen);
        Assert.Contains("This is a preview", window.Failure);
        Assert.Empty(windows.Panel.Received);
        Assert.Throws<InvalidOperationException>(() => SavedConfigFiles.Service().ExportToBytes(windows.Config));

        await windows.ClickAsync("ReadAllAsync");
        Assert.DoesNotContain("This is a preview", await windows.PageAsync());
    }

    /// <summary>The windows have closed, so this is the only sign that nothing was saved. It stays until it is closed or the panel is read.</summary>
    [Fact]
    public async Task The_page_shows_every_failed_save()
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Refuse = m => m is SectionWrite;

        for (int zone = 1; zone <= 7; zone++)
            await SaveAsync(windows, zone, w => w.Set("_definition", ZoneDefinition.Interior));

        var page = await windows.PageAsync();
        Assert.All(Enumerable.Range(1, 7), zone => Assert.Contains($"Zone {zone}: save failed: ", page));
        windows.Refuse = _ => false;
        await windows.ClickAsync("ReadAllAsync");
        Assert.DoesNotContain("save failed", await windows.PageAsync());
    }

    [Fact]
    public async Task The_page_and_the_printout_name_the_sections_that_were_not_read()
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Refuse = m => m is SectionRead { SectionAddress: [201, 2] };

        await windows.ClickAsync("ReadAllAsync");

        Assert.Contains("NeoHub could not read all of Zone Assignment from the panel", await windows.PageAsync());
        Assert.Contains("NeoHub could not read all of Zone Assignment from the panel", SavedConfigFiles.Service().GeneratePrintHtml(windows.Config));
    }

    /// <summary>The list would show zones that leave a partition, although they stay.</summary>
    [Fact]
    public async Task A_file_from_a_panel_of_another_size_is_not_loaded()
    {
        await using var windows = await ConfigWindows.StartAsync();
        var small = new PanelConfigurationState(new PanelCapabilities { MaxZones = 16, MaxPartitions = 4, MaxUsers = 0, MaxFOBs = 0, MaxProxTags = 0, MaxOutputs = 0 });

        await windows.ClickAsync("ShowDiffDialogAsync", small, "small.json").WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Contains(windows.Messages, m => m.Contains("small.json is from another panel"));
        Assert.NotSame(small, windows.Config);
    }

    /// <summary>Only a page without any values sends the user to the start page, and not one that the user has left.</summary>
    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public async Task A_panel_read_that_fails_does_not_send_the_user_away(bool hasValues, bool left, bool sentAway)
    {
        await using var windows = await ConfigWindows.StartAsync();
        windows.Silent = m => m is SectionRead;
        if (!hasValues) windows.ForgetPageValues();
        if (left) windows.LeavePage();

        await windows.ClickAsync("ReadAllAsync");

        Assert.Contains(windows.Messages, m => m.Contains("Failed to read configuration: The panel did not answer"));
        Assert.Equal(sentAway ? new[] { "/" } : [], windows.Navigations);
    }

    /// <summary>The time limit is for the pages: a slow panel is still read when it connects.</summary>
    [Fact]
    public async Task The_connect_time_read_has_no_time_limit()
    {
        PanelConfigurationService? service = null;
        await using var host = await TestHost.StartAsync(configure: services => services.AddSingleton<IPanelConfigurationService>(sp =>
            service = new PanelConfigurationService(sp.GetRequiredService<IMediator>(), sp.GetRequiredService<IPanelStateService>(), NullLogger<PanelConfigurationService>.Instance)
            {
                AnswerTimeout = TimeSpan.FromMilliseconds(50),
            }));
        host.Connection.InstallerCode = "0000";
        var panel = new FakePanel { MaxZones = 32, MaxPartitions = 4 };
        panel.Answer = async (message, ct) =>
        {
            if (message is ConfigurationEnter or ConfigurationExit or SectionRead { SectionAddress: [1, 1] })
                await Task.Delay(300, ct);
            return message is SectionRead read
                ? new SectionReadResponse { SectionAddress = read.SectionAddress, SectionData = Enumerable.Repeat((byte)1, read.Count * (read.SectionAddress[0] switch { 0 => 56, 2 => 2, _ => 1 })).ToArray() }
                : null;
        };

        _ = host.Connect(host.NewSession(panel, "A"));
        Assert.True(await TestHost.WaitUntil(() => host.State.GetSession(TestHost.SessionId)?.IsInitialized == true));

        Assert.NotNull(service);
        var config = host.State.GetSession(TestHost.SessionId)!.Configuration!;
        Assert.Empty(config.UnreadSections);
        Assert.Equal(ZoneDefinition.Delay1, config.ZoneDefinitions[32]);
        Assert.Single(panel.ReceivedOf<ConfigurationExit>());
    }
}
