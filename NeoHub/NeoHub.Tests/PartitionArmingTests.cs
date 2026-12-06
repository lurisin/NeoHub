using System.Text.Json;
using DSC.TLink.ITv2.Enumerations;
using DSC.TLink.ITv2.Messages;
using Microsoft.Extensions.Logging;
using NeoHub.Services;
using NeoHub.Services.Models;
using NeoHub.Tests.Infrastructure;
using static DSC.TLink.ITv2.Messages.NotificationArmDisarm;
using static DSC.TLink.ITv2.Messages.NotificationExitDelay;
using static NeoHub.Tests.Infrastructure.ConditionsScenario;

namespace NeoHub.Tests;

/// <summary>
/// The partition status around the exit and entry delays (<see cref="PartitionArmingService"/>): the two sequences
/// captured from a PowerSeries Neo panel replayed message by message, with the partition_update frames after each,
/// and what happens when the panel does not send what is awaited. Time is a clock the tests move.
/// </summary>
public class PartitionArmingTests
{
    private const ExitDelayFlags Running = ExitDelayFlags.AudibleExitDelay | ExitDelayFlags.ExitDelayActive;
    private const ExitDelayFlags Urgent = Running | ExitDelayFlags.ExitDelayUrgency;

    // The three entry delay messages captured (partition 1): started, last 10 seconds, expired.
    private const string EntryStarted = "01-01-01-01-2D";
    private const string EntryUrgent = "01-01-03-01-0A";
    private const string EntryExpired = "01-01-00-01-00";

    private static async Task<(ConditionsScenario, ManualTimeProvider)> StartAsync()
    {
        var time = new ManualTimeProvider();
        var s = await ConditionsScenario.StartAsync(time: time);
        s.Pull(false, false);
        s.Mark();
        return (s, time);
    }

    private static List<string> Warnings(ConditionsScenario s) =>
        s.Host.Logs.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Text).ToList();

    private static string[] One(string frame) => new[] { frame };

    // ---- The captured sequences

    [Fact]
    public async Task Captured_away_from_a_function_key_then_entry_delay_and_disarm()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        // Away key: the arm notification with the mode, then the exit delay. No armed status before Arming.
        await s.ArmDisarm(1, ArmingMode.AwayArm, ArmDisarmMethod.FunctionKey, user: 0);
        Assert.Equal(One("p1 disarmed none"), s.StatusUpdates());
        await s.ExitDelay(1, 45, Running);
        Assert.Equal(One("p1 arming exit:45:audible"), s.StatusUpdates());

        time.Advance(35);
        await s.ExitDelay(1, 10, Urgent);
        Assert.Equal(One("p1 arming exit:10:urgent:audible"), s.StatusUpdates());

        // End of the exit delay, then the arm notification with the mode: still Arming in between.
        time.Advance(10);
        await s.ExitDelay(1, 0, 0);
        Assert.Equal(One("p1 arming none"), s.StatusUpdates());
        await s.ArmDisarm(1, ArmingMode.AwayArm, ArmDisarmMethod.FunctionKey, user: 0);
        Assert.Equal(One("p1 armed_away none"), s.StatusUpdates());

        // A delay door opens: Pending, with the seconds of the entry delay.
        time.Advance(16);
        await s.EntryDelay(EntryStarted);
        Assert.Equal(One("p1 pending entry:45"), s.StatusUpdates());
        Assert.Equal(PartitionStatus.ArmedAway, s.Session.Partitions[1].ArmedMode);

        // Disarmed within the delay: the panel sends no entry delay message for it, only ready and disarm.
        time.Advance(18);
        await s.Ready(1);
        Assert.Equal(One("p1 disarmed none"), s.StatusUpdates());
        await s.ArmDisarm(1, ArmingMode.Disarm, ArmDisarmMethod.AccessCode, user: 7);
        Assert.Equal(One("p1 disarmed none"), s.StatusUpdates());

        // Nothing is awaited any more, so nothing changes later.
        Assert.Equal(0, time.PendingTimers);
        time.Advance(600);
        Assert.Empty(s.StatusUpdates());
        Assert.Empty(Warnings(s));
    }

    [Fact]
    public async Task Captured_arm_with_a_code_turned_into_stay_then_entry_delay_left_to_expire()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        // Armed with a code: the arm notification without a mode, then the exit delay.
        await s.ArmDisarm(1, ArmingMode.UserArm, ArmDisarmMethod.AccessCode, user: 7);
        Assert.Equal(One("p1 disarmed none"), s.StatusUpdates());
        await s.ExitDelay(1, 45, Running);
        Assert.Equal(One("p1 arming exit:45:audible"), s.StatusUpdates());

        // Nobody left: at the end of the exit delay the panel arms Stay. No ArmedAway in between.
        time.Advance(45);
        await s.ExitDelay(1, 0, 0);
        Assert.Equal(One("p1 arming none"), s.StatusUpdates());
        await s.ArmDisarm(1, ArmingMode.StayArm, ArmDisarmMethod.AccessCode, user: 7);
        Assert.Equal(One("p1 armed_home none"), s.StatusUpdates());

        time.Advance(12);
        await s.EntryDelay(EntryStarted);
        Assert.Equal(One("p1 pending entry:45"), s.StatusUpdates());

        time.Advance(35);
        await s.EntryDelay(EntryUrgent);
        Assert.Equal(One("p1 pending entry:10:urgent"), s.StatusUpdates());

        // The delay expires: bell on, end of the entry delay and alarm memory, in the order of the captured packet.
        // The bell gives Triggered in the same update as the siren, and the end of the delay does not undo it.
        time.Advance(10);
        await s.Bell("01-01-01-01-02-00-F0");
        Assert.Equal(One("p1 triggered none siren"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
        await s.EntryDelay(EntryExpired);
        Assert.Equal(One("p1 triggered none siren"), s.StatusUpdates());
        await s.Memory("01-01-01");
        Assert.Equal(One("p1 triggered none siren memory"), s.StatusUpdates());

        // The code is entered: bell off, then ready and disarm 0.3 s later. No armed status in between.
        time.Advance(3.5);
        await s.Bell("01-01-00-00-02-00-00");
        Assert.Equal(One("p1 triggered none memory"), s.StatusUpdates());

        time.Advance(0.3);
        Assert.Empty(s.StatusUpdates());
        await s.Ready(1);
        Assert.Equal(One("p1 disarmed none memory"), s.StatusUpdates());
        await s.ArmDisarm(1, ArmingMode.Disarm, ArmDisarmMethod.AccessCode, user: 7);
        Assert.Equal(One("p1 disarmed none memory"), s.StatusUpdates());

        Assert.Equal(0, time.PendingTimers);
        time.Advance(600);
        Assert.Empty(s.StatusUpdates());
        Assert.Empty(Warnings(s));
    }

    // ---- Arming without an exit delay, and what is awaited at most

    [Theory]
    [InlineData(ArmingMode.StayArm, "armed_home")]                    // Stay with no entry delay comes back as StayArm
    [InlineData(ArmingMode.StayArmWithNoEntryDelay, "armed_home")]
    [InlineData(ArmingMode.AwayArmWithNoEntryDelay, "armed_away")]
    [InlineData(ArmingMode.NightArm, "armed_night")]
    public async Task An_arm_with_no_exit_delay_is_reported_after_the_settle_time(ArmingMode mode, string status)
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        await s.ArmDisarm(1, mode, ArmDisarmMethod.FunctionKey, user: 0);
        Assert.Equal(One("p1 disarmed none"), s.StatusUpdates());

        time.Advance(PartitionArmingService.ArmSettleTime - TimeSpan.FromMilliseconds(1));
        Assert.Empty(s.StatusUpdates());
        time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(One($"p1 {status} none"), s.StatusUpdates());

        Assert.Equal(0, time.PendingTimers);
        Assert.Empty(Warnings(s));
    }

    [Fact]
    public async Task A_mode_notification_while_armed_is_applied_at_once()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;
        await s.ArmDisarm(1, ArmingMode.AwayArm);
        time.Advance(PartitionArmingService.ArmSettleTime);
        s.StatusUpdates();

        await s.ArmDisarm(1, ArmingMode.StayArm);
        Assert.Equal(One("p1 armed_home none"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
    }

    [Fact]
    public async Task An_arm_without_a_mode_and_nothing_after_it_becomes_armed_away_with_a_warning()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        await s.ArmDisarm(1, ArmingMode.UserArm);
        Assert.Equal(One("p1 disarmed none"), s.StatusUpdates());
        time.Advance(PartitionArmingService.ArmModeTimeout - TimeSpan.FromMilliseconds(1));
        Assert.Empty(s.StatusUpdates());

        time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(One("p1 armed_away none"), s.StatusUpdates());
        Assert.Equal(
            One($"Partition 1: neither an exit delay nor an arm mode within 2 s of the arm notification; reporting ArmedAway (Session: {Id})"),
            Warnings(s));
    }

    [Fact]
    public async Task No_mode_after_the_exit_delay_falls_back_to_the_last_mode_seen_else_away()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        // Partition 1: Stay named at the start. Partition 2: no mode at all.
        await s.ArmDisarm(1, ArmingMode.StayArm);
        await s.ExitDelay(1, 45, Running);
        await s.ArmDisarm(2, ArmingMode.UserArm);
        await s.ExitDelay(2, 45, Running);
        time.Advance(45);
        await s.ExitDelay(1, 0, 0);
        await s.ExitDelay(2, 0, 0);
        Assert.Equal(new[] { "p1 disarmed none", "p1 arming exit:45:audible", "p2 disarmed none", "p2 arming exit:45:audible", "p1 arming none", "p2 arming none" },
            s.StatusUpdates());

        time.Advance(PartitionArmingService.ArmModeTimeout - TimeSpan.FromMilliseconds(1));
        Assert.Empty(s.StatusUpdates());
        time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(new[] { "p1 armed_home none", "p2 armed_away none" }, s.StatusUpdates());
        Assert.Equal(new[]
        {
            $"Partition 1: no arm mode within 2 s of the end of the exit delay; reporting ArmedHome (Session: {Id})",
            $"Partition 2: no arm mode within 2 s of the end of the exit delay; reporting ArmedAway (Session: {Id})",
        }, Warnings(s));

        // The mode that arrives late after all is still applied.
        await s.ArmDisarm(2, ArmingMode.StayArm);
        Assert.Equal(One("p2 armed_home none"), s.StatusUpdates());
    }

    [Fact]
    public async Task An_exit_delay_whose_end_is_not_reported_is_ended_ten_seconds_after_its_seconds()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        await s.ArmDisarm(1, ArmingMode.UserArm);
        await s.ExitDelay(1, 45, Running);
        time.Advance(35);
        await s.ExitDelay(1, 10, Urgent);   // restarts the wait: 10 s + 10 s from here
        s.StatusUpdates();

        time.Advance(19.9);
        Assert.Empty(s.StatusUpdates());
        time.Advance(0.1);
        Assert.Equal(One("p1 armed_away none"), s.StatusUpdates());
        Assert.Equal(One($"Partition 1: no end of the exit delay within 10 s after its 10 s; reporting ArmedAway (Session: {Id})"), Warnings(s));
        Assert.False(s.Session.Partitions[1].ExitDelayActive);
    }

    [Fact]
    public async Task A_disarm_ends_whatever_is_awaited_and_nothing_arms_the_partition_later()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        // During the settle time of an arm with a mode.
        await s.ArmDisarm(1, ArmingMode.StayArm);
        await s.ArmDisarm(1, ArmingMode.Disarm);
        // After an arm without a mode.
        await s.ArmDisarm(2, ArmingMode.UserArm);
        await s.Ready(2);
        s.StatusUpdates();
        Assert.Equal(0, time.PendingTimers);

        // During the exit delay (ready status, then disarm), and after the exit delay ended (disarm only).
        await s.ArmDisarm(1, ArmingMode.AwayArm);
        await s.ExitDelay(1, 45, Running);
        await s.Ready(1);
        await s.ArmDisarm(1, ArmingMode.Disarm);
        await s.ArmDisarm(2, ArmingMode.UserArm);
        await s.ExitDelay(2, 45, Running);
        await s.ExitDelay(2, 0, 0);
        await s.ArmDisarm(2, ArmingMode.Disarm);
        Assert.Equal(new[]
        {
            "p1 disarmed none", "p1 arming exit:45:audible", "p1 disarmed none", "p1 disarmed none",
            "p2 disarmed none", "p2 arming exit:45:audible", "p2 arming none", "p2 disarmed none",
        }, s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
        Assert.Null(s.Session.Partitions[1].ArmedMode);

        time.Advance(600);
        Assert.Empty(s.StatusUpdates());
        Assert.Empty(Warnings(s));
    }

    [Fact]
    public async Task An_exit_delay_end_with_no_exit_delay_running_changes_nothing()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        await s.ExitDelay(1, 0, 0);
        Assert.Equal(One("p1 disarmed none"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
    }

    // ---- Entry delay

    [Theory]
    [InlineData("")]
    [InlineData("01-01")]                   // no seconds
    [InlineData("01-01-01")]                // no seconds
    [InlineData("01-01-01-01")]             // the seconds' length byte only
    [InlineData("01-01-01-02-2D")]          // seconds cut off
    [InlineData("01-01-01-01-2D-00")]       // a trailing byte
    [InlineData("02-01")]                   // partition cut off
    public async Task A_malformed_entry_delay_is_logged_with_its_hex_and_ignored(string payload)
    {
        Assert.False(new NotificationEntryDelay { Payload = PanelNotificationParserTests.Hex(payload) }.TryParse(out _));

        var (s, time) = await StartAsync();
        await using var scope = s;
        await s.ArmDisarm(1, ArmingMode.AwayArm);
        time.Advance(PartitionArmingService.ArmSettleTime);
        s.StatusUpdates();

        await s.EntryDelay(payload);

        Assert.Empty(s.StatusUpdates());
        Assert.Equal(PartitionStatus.ArmedAway, s.Session.Partitions[1].Status);
        Assert.Equal(0, time.PendingTimers);
        var hex = payload.Length == 0 ? "[]" : $"[{payload}]";
        Assert.Contains(s.Host.Logs.Entries, e => e.Level == LogLevel.Information
            && e.Text == $"Ignoring an entry delay notification that does not fit the expected layout: {hex}");
    }

    [Theory]
    [InlineData(EntryStarted, 1, 0x01, 45, false, false)]
    [InlineData(EntryUrgent, 1, 0x03, 10, true, false)]
    [InlineData(EntryExpired, 1, 0x00, 0, false, true)]
    [InlineData("01-02-02-02-01-2C", 2, 0x02, 300, true, false)]   // two-byte seconds; never captured
    [InlineData("01-01-00-01-1E", 1, 0x00, 30, false, false)]      // flags 00 with seconds left: running; never captured
    [InlineData("01-01-01-01-00", 1, 0x01, 0, false, false)]       // a flag with no seconds left: running; never captured
    public void Entry_delay_parses_partition_flags_and_seconds(string payload, int partition, byte flags, int seconds, bool urgent, bool ended)
    {
        var message = Assert.IsType<NotificationEntryDelay>(MessageFactory.DeserializeMessage(
            new byte[] { 0x02, 0x31 }.Concat(PanelNotificationParserTests.Hex(payload)).ToArray()));
        Assert.True(message.TryParse(out var delay));
        Assert.Equal(new EntryDelay(partition, flags, seconds), delay);
        Assert.Equal(urgent, delay.Urgent);
        Assert.Equal(ended, delay.Ended);
    }

    [Fact]
    public async Task An_entry_delay_whose_end_is_not_reported_goes_back_to_the_armed_status_with_a_warning()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;
        await s.ArmDisarm(1, ArmingMode.StayArm);
        time.Advance(PartitionArmingService.ArmSettleTime);
        s.StatusUpdates();

        await s.EntryDelay(EntryStarted);
        time.Advance(35);
        await s.EntryDelay(EntryUrgent);    // restarts the wait: 10 s + 10 s from here
        Assert.Equal(new[] { "p1 pending entry:45", "p1 pending entry:10:urgent" }, s.StatusUpdates());

        time.Advance(19.9);
        Assert.Empty(s.StatusUpdates());
        Assert.Empty(Warnings(s));

        time.Advance(0.1);
        Assert.Equal(One("p1 armed_home none"), s.StatusUpdates());
        Assert.Equal(
            One($"Partition 1: no end of the entry delay and no disarm within 10 s after its 10 s; reporting ArmedHome again (Session: {Id})"),
            Warnings(s));
        Assert.False(s.Session.Partitions[1].EntryDelayActive);
        Assert.Equal(0, time.PendingTimers);
    }

    [Fact]
    public async Task The_first_entry_delay_message_alone_is_ended_after_its_seconds_plus_ten()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;
        await s.ArmDisarm(1, ArmingMode.AwayArm);
        time.Advance(PartitionArmingService.ArmSettleTime);
        await s.EntryDelay(EntryStarted);
        s.StatusUpdates();

        time.Advance(54.9);
        Assert.Empty(s.StatusUpdates());
        time.Advance(0.1);
        Assert.Equal(One("p1 armed_away none"), s.StatusUpdates());
        Assert.Single(Warnings(s));
    }

    [Fact]
    public async Task Entry_delay_messages_for_an_unknown_partition_or_with_nothing_to_end_change_nothing()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        await s.EntryDelay("01-05-01-01-2D");   // partition 5 is not a partition of the session
        await s.EntryDelay("01-00-01-01-2D");   // partition 0
        Assert.Empty(s.StatusUpdates());
        Assert.Equal(new byte[] { 1, 2 }, s.Session.Partitions.Keys.OrderBy(k => k));
        Assert.Equal(2, s.Host.Logs.Entries.Count(e => e.Level == LogLevel.Information
            && e.Text.StartsWith("Ignoring the entry delay notification of partition ")));

        // "Ended" while no entry delay runs: announced, unchanged.
        await s.EntryDelay(EntryExpired);
        Assert.Equal(One("p1 disarmed none"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
    }

    [Fact]
    public async Task Another_arm_mode_during_the_entry_delay_is_the_new_status()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;
        await s.ArmDisarm(1, ArmingMode.AwayArm);
        time.Advance(PartitionArmingService.ArmSettleTime);
        await s.EntryDelay(EntryStarted);
        s.StatusUpdates();

        await s.ArmDisarm(1, ArmingMode.StayArm);
        Assert.Equal(One("p1 armed_home none"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
    }

    // ---- Status reads of the connect pull

    private static (ModulePartitionStatus.PartitionStatus1, ModulePartitionStatus.PartitionStatus2) Bits(byte s1, byte s2 = 0) =>
        ((ModulePartitionStatus.PartitionStatus1)s1, (ModulePartitionStatus.PartitionStatus2)s2);

    private static void Read(ConditionsScenario s, byte partition, byte s1, byte s2 = 0)
    {
        var (status1, status2) = Bits(s1, s2);
        var state = s.Session.Partitions[partition];
        ((PartitionArmingService)s.Host.Services.GetService(typeof(PartitionArmingService))!).ApplyStatusRead(Id, state, status1, status2);
        s.Host.State.UpdatePartition(Id, state);
    }

    [Theory]
    [InlineData(0x02, "disarmed none")]      // ready to arm
    [InlineData(0x01, "armed_away none")]
    [InlineData(0x03, "armed_home none")]
    [InlineData(0x09, "armed_night none")]
    [InlineData(0x21, "armed_away none")]    // exit delay bit alone: no duration, so not Arming
    public async Task A_status_read_with_no_entry_delay_gives_the_status_of_its_bits_and_no_delay(byte s1, string expected)
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        Read(s, 1, s1);

        Assert.Equal(One("p1 " + expected), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
    }

    [Fact]
    public async Task A_status_read_during_the_entry_delay_gives_pending_and_keeps_the_armed_status_to_return_to()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        Read(s, 1, 0x43);   // stay armed + entry delay in progress
        Assert.Equal(One("p1 pending entry:?"), s.StatusUpdates());

        // The panel's own messages take over: the last seconds, then the end.
        await s.EntryDelay(EntryUrgent);
        await s.EntryDelay(EntryExpired);
        Assert.Equal(new[] { "p1 pending entry:10:urgent", "p1 armed_home none" }, s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);

        // With no message at all it ends after the longest delay a panel can have.
        Read(s, 2, 0x41);
        Assert.Equal(One("p2 pending entry:?"), s.StatusUpdates());
        time.Advance(PartitionArmingService.LongestDelaySeconds + 9.9);
        Assert.Empty(s.StatusUpdates());
        time.Advance(0.1);
        Assert.Equal(One("p2 armed_away none"), s.StatusUpdates());
        Assert.Single(Warnings(s));
    }

    [Fact]
    public async Task A_status_read_ends_a_pending_or_arming_status_the_bits_no_longer_show()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        // Pending from a notification; the read shows disarmed.
        await s.ArmDisarm(1, ArmingMode.AwayArm);
        time.Advance(PartitionArmingService.ArmSettleTime);
        await s.EntryDelay(EntryStarted);
        // Arming from a notification; the read shows armed with no exit delay.
        await s.ArmDisarm(2, ArmingMode.UserArm);
        await s.ExitDelay(2, 45, Running);
        s.StatusUpdates();

        Read(s, 1, 0x02);
        Read(s, 2, 0x03);
        Assert.Equal(new[] { "p1 disarmed none", "p2 armed_home none" }, s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);

        time.Advance(600);
        Assert.Empty(s.StatusUpdates());
        Assert.Empty(Warnings(s));
    }

    [Fact]
    public async Task A_status_read_keeps_an_exit_delay_that_notifications_told_of_while_its_bit_is_set()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;
        await s.ArmDisarm(1, ArmingMode.UserArm);
        await s.ExitDelay(1, 45, Running);
        s.StatusUpdates();

        Read(s, 1, 0x21);
        Assert.Equal(One("p1 arming exit:45:audible"), s.StatusUpdates());

        await s.ExitDelay(1, 0, 0);
        await s.ArmDisarm(1, ArmingMode.AwayArm);
        Assert.Equal(new[] { "p1 arming none", "p1 armed_away none" }, s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
    }

    [Fact]
    public async Task A_reconnect_with_no_delay_active_shows_the_armed_status_and_no_delay_in_full_state()
    {
        var time = new ManualTimeProvider();
        await using var host = await TestHost.StartAsync(time: time);
        var panel = new FakePanel();
        panel.PartitionStatus[1] = (0x03, 0x00);   // stay armed
        panel.PartitionStatus[2] = (0x02, 0x00);   // ready to arm

        for (var connection = 1; connection <= 2; connection++)
        {
            var session = host.NewSession(panel, $"connection {connection}");
            var loop = host.Connect(session);
            Assert.True(await TestHost.WaitUntil(() => host.State.GetSession(Id)?.IsInitialized == true));

            var n = host.Client.Count;
            await host.FromClient("""{"type":"get_full_state"}""");
            var state = JsonDocument.Parse(host.Client.FramesSince(n).Last()).RootElement;
            Assert.Contains("partition_delay", state.GetProperty("capabilities").EnumerateArray().Select(c => c.GetString()));
            var partitions = state.GetProperty("sessions")[0].GetProperty("partitions").EnumerateArray()
                .Select(p => $"p{p.GetProperty("partition_number").GetInt32()} {StatusText(p)}").ToList();
            Assert.Equal(new[] { "p1 armed_home none", "p2 disarmed none" }, partitions);
            Assert.Equal(0, time.PendingTimers);

            session.EndConnection();
            await loop.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.True(await TestHost.WaitUntil(() => host.State.GetSession(Id) is null));
        }

        time.Advance(600);
        Assert.DoesNotContain(host.Logs.Entries, e => e.Level >= LogLevel.Warning && e.Category.EndsWith(nameof(PartitionArmingService)));
    }

    [Fact]
    public async Task Removing_the_session_drops_what_was_awaited()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;
        await s.ArmDisarm(1, ArmingMode.UserArm);
        await s.ExitDelay(1, 45, Running);
        await s.ArmDisarm(2, ArmingMode.AwayArm);
        time.Advance(PartitionArmingService.ArmSettleTime);
        await s.EntryDelay("01-02-01-01-2D");
        Assert.Equal(2, time.PendingTimers);
        s.StatusUpdates();

        await s.Mediator.Publish(new DSC.TLink.ITv2.MediatR.SessionDisconnectedNotification(Id));

        Assert.Equal(0, time.PendingTimers);
        time.Advance(600);
        Assert.Empty(s.StatusUpdates());
        Assert.Null(s.Host.State.GetSession(Id));
        Assert.Empty(Warnings(s));
    }
}
