using System.Text.Json;
using DSC.TLink.ITv2.Enumerations;
using DSC.TLink.ITv2.Messages;
using Microsoft.Extensions.Logging;
using NeoHub.Services;
using NeoHub.Services.Models;
using NeoHub.Tests.Infrastructure;
using static DSC.TLink.ITv2.Messages.NotificationExitDelay;
using static NeoHub.Tests.Infrastructure.ConditionsScenario;

namespace NeoHub.Tests;

/// <summary>
/// The Triggered status (<see cref="PartitionArmingService"/>): it follows the siren of a partition that is armed or
/// in its entry delay, and ends with a disarm, with another status the panel reports, or a moment after the siren
/// stopped. The partition_update frames after each step; time is a clock the tests move.
/// </summary>
public class PartitionAlarmTests
{
    private const ExitDelayFlags Running = ExitDelayFlags.AudibleExitDelay | ExitDelayFlags.ExitDelayActive;

    private const string BellOn = "01-01-01-01-02-00-F0";
    private const string BellOff = "01-01-00-00-02-00-00";
    private const string EntryStarted = "01-01-01-01-2D";
    private const string EntryExpired = "01-01-00-01-00";

    private static readonly double Hold = PartitionArmingService.AlarmEndHold.TotalSeconds;

    private static async Task<(ConditionsScenario, ManualTimeProvider)> StartAsync()
    {
        var time = new ManualTimeProvider();
        var s = await ConditionsScenario.StartAsync(time: time);
        s.Pull(false, false);
        s.Mark();
        return (s, time);
    }

    /// <summary>Partition 1 armed in this mode, with nothing awaited.</summary>
    private static async Task<(ConditionsScenario, ManualTimeProvider)> ArmedAsync(ArmingMode mode = ArmingMode.StayArm)
    {
        var (s, time) = await StartAsync();
        await s.ArmDisarm(1, mode);
        time.Advance(PartitionArmingService.ArmSettleTime);
        Assert.Equal(0, time.PendingTimers);
        s.StatusUpdates();
        return (s, time);
    }

    private static PartitionArmingService Arming(ConditionsScenario s) =>
        (PartitionArmingService)s.Host.Services.GetService(typeof(PartitionArmingService))!;

    private static List<string> Warnings(ConditionsScenario s) =>
        s.Host.Logs.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Text).ToList();

    private static string[] One(string frame) => new[] { frame };

    /// <summary>A status read of the connect pull, applied the way the pull applies it: the conditions, then the status.</summary>
    private static void PullRead(ConditionsScenario s, byte partition, byte s1, byte s2)
    {
        var state = s.Session.Partitions[partition];
        var requestedAt = s.Request();
        s.Conditions.ApplyStatusRead(Id, s.Session, state, (ModulePartitionStatus.PartitionStatus2)s2, requestedAt, StatusReadKind.ConnectPull, s.Log);
        Arming(s).ApplyStatusRead(Id, state, (ModulePartitionStatus.PartitionStatus1)s1, (ModulePartitionStatus.PartitionStatus2)s2);
        s.Host.State.UpdatePartition(Id, state);
    }

    // ---- The siren turns on

    [Theory]
    [InlineData(ArmingMode.AwayArm, "armed_away")]
    [InlineData(ArmingMode.StayArm, "armed_home")]
    [InlineData(ArmingMode.NightArm, "armed_night")]
    public async Task The_siren_of_an_armed_partition_gives_triggered_and_its_end_the_armed_status_again(ArmingMode mode, string armed)
    {
        var (s, time) = await ArmedAsync(mode);
        await using var scope = s;

        // An alarm with no entry delay (an instant zone): one update tells the siren and the status.
        await s.Bell(BellOn);
        Assert.Equal(One("p1 triggered none siren"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
        time.Advance(600);
        Assert.Empty(s.StatusUpdates());

        // The siren stops by itself (the bell time-out): the siren is off at once, the armed status follows.
        await s.Bell(BellOff);
        Assert.Equal(One("p1 triggered none"), s.StatusUpdates());
        time.Advance(Hold - 0.1);
        Assert.Empty(s.StatusUpdates());
        time.Advance(0.1);
        Assert.Equal(One($"p1 {armed} none"), s.StatusUpdates());

        Assert.Equal(0, time.PendingTimers);
        time.Advance(600);
        Assert.Empty(s.StatusUpdates());
        Assert.Empty(Warnings(s));
    }

    [Fact]
    public async Task The_siren_during_the_entry_delay_gives_triggered_and_its_end_the_armed_status_of_before_the_delay()
    {
        var (s, time) = await ArmedAsync(ArmingMode.AwayArm);
        await using var scope = s;
        await s.EntryDelay(EntryStarted);
        Assert.Equal(One("p1 pending entry:45"), s.StatusUpdates());

        // The delay is over for clients too, and its safety timer with it.
        await s.Bell(BellOn);
        Assert.Equal(One("p1 triggered none siren"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);

        await s.Bell(BellOff);
        time.Advance(Hold);
        Assert.Equal(new[] { "p1 triggered none", "p1 armed_away none" }, s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
        Assert.Empty(Warnings(s));
    }

    [Fact]
    public async Task The_siren_of_a_partition_that_is_disarmed_or_arming_does_not_change_the_status()
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        // Disarmed (a fire key, say): the siren alone, as before.
        await s.Bell(BellOn);
        await s.Bell(BellOff);
        Assert.Equal(new[] { "p1 disarmed none siren", "p1 disarmed none" }, s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);

        // During the exit delay: Arming stays, and the arm notification with the mode turns the siren off.
        await s.ArmDisarm(1, ArmingMode.UserArm);
        await s.ExitDelay(1, 45, Running);
        s.StatusUpdates();
        await s.Bell(BellOn);
        Assert.Equal(One("p1 arming exit:45:audible siren"), s.StatusUpdates());
        await s.ExitDelay(1, 0, 0);
        await s.ArmDisarm(1, ArmingMode.AwayArm);
        Assert.Equal(new[] { "p1 arming none siren", "p1 armed_away none" }, s.StatusUpdates());

        Assert.Equal(0, time.PendingTimers);
        time.Advance(600);
        Assert.Empty(s.StatusUpdates());
        Assert.Empty(Warnings(s));
    }

    // ---- How the alarm ends

    [Fact]
    public async Task A_disarm_while_the_siren_sounds_gives_disarmed_and_turns_the_siren_off_in_one_update()
    {
        var (s, time) = await ArmedAsync();
        await using var scope = s;
        await s.Bell(BellOn);
        s.StatusUpdates();

        await s.ArmDisarm(1, ArmingMode.Disarm);
        Assert.Equal(One("p1 disarmed none"), s.StatusUpdates());

        Assert.Equal(0, time.PendingTimers);
        time.Advance(600);
        Assert.Empty(s.StatusUpdates());
    }

    [Fact]
    public async Task The_siren_sounding_again_before_the_armed_status_is_reported_keeps_the_alarm()
    {
        var (s, time) = await ArmedAsync();
        await using var scope = s;
        await s.Bell(BellOn);
        await s.Bell(BellOff);
        time.Advance(Hold - 0.5);
        s.StatusUpdates();

        await s.Bell(BellOn);
        Assert.Equal(One("p1 triggered none siren"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
        time.Advance(600);
        Assert.Empty(s.StatusUpdates());

        // The armed status it returns to is still the one of before the alarm.
        await s.Bell(BellOff);
        time.Advance(Hold);
        Assert.Equal(new[] { "p1 triggered none", "p1 armed_home none" }, s.StatusUpdates());
    }

    [Fact]
    public async Task A_siren_that_is_on_again_when_the_hold_ends_keeps_the_alarm()
    {
        var (s, time) = await ArmedAsync();
        await using var scope = s;
        await s.Bell(BellOn);
        await s.Bell(BellOff);
        s.StatusUpdates();

        // The siren is on again, and the arming service has not been told yet when the time is over.
        s.Session.Partitions[1].SirenActive = true;
        time.Advance(Hold);

        Assert.Empty(s.StatusUpdates());
        Assert.Equal(PartitionStatus.Triggered, s.Session.Partitions[1].Status);
    }

    [Fact]
    public async Task An_arm_mode_while_in_alarm_is_the_new_status()
    {
        var (s, time) = await ArmedAsync(ArmingMode.AwayArm);
        await using var scope = s;
        await s.Bell(BellOn);
        s.StatusUpdates();

        await s.ArmDisarm(1, ArmingMode.StayArm);
        Assert.Equal(One("p1 armed_home none"), s.StatusUpdates());

        Assert.Equal(0, time.PendingTimers);
        time.Advance(600);
        Assert.Empty(s.StatusUpdates());
    }

    [Fact]
    public async Task An_arm_without_a_mode_while_in_alarm_turns_the_siren_off_and_the_armed_status_follows()
    {
        var (s, time) = await ArmedAsync();
        await using var scope = s;
        await s.Bell(BellOn);
        s.StatusUpdates();

        await s.ArmDisarm(1, ArmingMode.UserArm);
        Assert.Equal(One("p1 triggered none"), s.StatusUpdates());
        time.Advance(Hold);
        Assert.Equal(One("p1 armed_home none"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
        Assert.Empty(Warnings(s));
    }

    [Fact]
    public async Task An_exit_delay_while_in_alarm_gives_arming()
    {
        var (s, time) = await ArmedAsync();
        await using var scope = s;
        await s.Bell(BellOn);
        await s.Bell(BellOff);
        s.StatusUpdates();

        await s.ExitDelay(1, 45, Running);
        Assert.Equal(One("p1 arming exit:45:audible"), s.StatusUpdates());

        // Only the exit delay is awaited: the hold of the alarm is gone.
        Assert.Equal(1, time.PendingTimers);
        time.Advance(Hold);
        Assert.Empty(s.StatusUpdates());
    }

    /// <summary>
    /// The handler applies the arm or disarm to the status first and turns the siren off after it. Neither order
    /// leaves the alarm's hold running or brings an armed status back later.
    /// </summary>
    [Theory]
    [InlineData(ArmingMode.Disarm, true, "disarmed")]
    [InlineData(ArmingMode.Disarm, false, "disarmed")]
    [InlineData(ArmingMode.NightArm, true, "armed_night")]
    [InlineData(ArmingMode.NightArm, false, "armed_night")]
    public async Task An_arm_or_disarm_ends_the_alarm_whichever_of_status_and_siren_is_applied_first(ArmingMode mode, bool statusFirst, string expected)
    {
        var (s, time) = await ArmedAsync();
        await using var scope = s;
        await s.Bell(BellOn);
        s.StatusUpdates();
        var partition = s.Session.Partitions[1];

        if (statusFirst)
            Arming(s).ApplyArmDisarm(Id, partition, mode);
        s.Conditions.ClearSirenForArmDisarm(Id, partition, s.Log);
        if (!statusFirst)
            Arming(s).ApplyArmDisarm(Id, partition, mode);
        s.Host.State.UpdatePartition(Id, partition);

        Assert.Equal(One($"p1 {expected} none"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
        time.Advance(600);
        Assert.Empty(s.StatusUpdates());
    }

    // ---- Entry delay messages while in alarm

    [Fact]
    public async Task An_entry_delay_message_while_the_siren_sounds_does_not_change_the_status()
    {
        var (s, time) = await ArmedAsync();
        await using var scope = s;
        await s.Bell(BellOn);
        s.StatusUpdates();

        await s.EntryDelay(EntryStarted);
        Assert.Equal(One("p1 triggered none siren"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
        Assert.Contains(s.Host.Logs.Entries, e => e.Level == LogLevel.Information && e.Text.Contains("while its siren sounds"));

        await s.EntryDelay(EntryExpired);
        Assert.Equal(One("p1 triggered none siren"), s.StatusUpdates());
        Assert.Empty(Warnings(s));
    }

    [Fact]
    public async Task An_entry_delay_that_starts_just_after_the_siren_stopped_gives_pending_at_once()
    {
        var (s, time) = await ArmedAsync();
        await using var scope = s;
        await s.Bell(BellOn);
        await s.Bell(BellOff);
        time.Advance(Hold / 2);
        s.StatusUpdates();

        await s.EntryDelay(EntryStarted);
        Assert.Equal(One("p1 pending entry:45"), s.StatusUpdates());

        // Only the entry delay is awaited, and it ends in the armed status of before the alarm.
        Assert.Equal(1, time.PendingTimers);
        time.Advance(Hold);
        Assert.Empty(s.StatusUpdates());
        await s.EntryDelay(EntryExpired);
        Assert.Equal(One("p1 armed_home none"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
        Assert.Empty(Warnings(s));
    }

    // ---- Status reads

    [Fact]
    public async Task A_reread_that_shows_the_siren_on_an_armed_partition_gives_triggered_and_one_without_it_ends_it()
    {
        var (s, time) = await ArmedAsync();
        await using var scope = s;

        s.ReadBits(1, SirenBit);
        Assert.Equal(One("p1 triggered none siren"), s.StatusUpdates());

        s.ReadBits(1, 0);
        Assert.Equal(One("p1 triggered none"), s.StatusUpdates());
        time.Advance(Hold);
        Assert.Equal(One("p1 armed_home none"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);

        // Disarmed: the siren alone, as before.
        s.ReadBits(2, SirenBit);
        Assert.Equal(One("p2 disarmed none siren"), s.StatusUpdates());
    }

    [Theory]
    [InlineData(0x03, 0x41, "triggered none siren")]            // stay armed, alarm bit and siren bit
    [InlineData(0x03, 0x40, "triggered none siren")]            // the siren bit without the alarm bit
    [InlineData(0x43, 0x40, "triggered none siren")]            // the siren outranks the entry delay bit
    [InlineData(0x03, 0x01, "triggered none")]                  // the alarm bit alone, as before
    [InlineData(0x02, 0x01, "triggered none")]                  // ... also while not armed, as before
    [InlineData(0x02, 0x40, "disarmed none siren")]             // the siren of a disarmed partition
    [InlineData(0x21, 0x40, "armed_away none siren")]           // exit delay bit: not an alarm from the siren alone
    public async Task The_pull_gives_triggered_for_the_alarm_bit_or_for_the_siren_of_an_armed_partition(byte s1, byte s2, string expected)
    {
        var (s, time) = await StartAsync();
        await using var scope = s;

        PullRead(s, 1, s1, s2);

        Assert.Equal(One("p1 " + expected), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
        time.Advance(600);
        Assert.Empty(s.StatusUpdates());
    }

    [Theory]
    [InlineData(0x03, 0x41, "armed_home")]     // armed bits: back to them
    [InlineData(0x43, 0x40, "armed_home")]
    [InlineData(0x02, 0x41, "disarmed")]       // an alarm while not armed
    public async Task An_alarm_known_from_the_pull_ends_like_any_other_when_its_siren_stops(byte s1, byte s2, string after)
    {
        var (s, time) = await StartAsync();
        await using var scope = s;
        PullRead(s, 1, s1, s2);
        s.StatusUpdates();

        await s.Bell(BellOff);
        time.Advance(Hold);

        Assert.Equal(new[] { "p1 triggered none", $"p1 {after} none" }, s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);
        Assert.Empty(Warnings(s));
    }

    [Fact]
    public async Task A_pull_while_in_alarm_keeps_triggered_with_no_other_status_in_between()
    {
        var (s, time) = await ArmedAsync();
        await using var scope = s;
        await s.Bell(BellOn);
        s.StatusUpdates();

        // Still sounding: the one update of the pull, the same status.
        PullRead(s, 1, 0x03, 0x41);
        Assert.Equal(One("p1 triggered none siren"), s.StatusUpdates());
        PullRead(s, 1, 0x03, 0x40);
        Assert.Equal(One("p1 triggered none siren"), s.StatusUpdates());
        Assert.Equal(0, time.PendingTimers);

        await s.Bell(BellOff);
        time.Advance(Hold);
        Assert.Equal(new[] { "p1 triggered none", "p1 armed_home none" }, s.StatusUpdates());
    }

    [Theory]
    [InlineData(0x03, 0x00, "armed_home none")]     // the alarm is over
    [InlineData(0x03, 0x01, "triggered none")]      // the alarm bit is still set: Triggered stays, as before
    [InlineData(0x02, 0x00, "disarmed none")]
    public async Task A_pull_replaces_what_was_known_of_an_alarm(byte s1, byte s2, string expected)
    {
        // Once while the siren sounds, once just after it stopped (the armed status not reported again yet).
        foreach (var stopped in new[] { false, true })
        {
            var (s, time) = await ArmedAsync();
            await using var scope = s;
            await s.Bell(BellOn);
            if (stopped)
                await s.Bell(BellOff);
            s.StatusUpdates();

            PullRead(s, 1, s1, s2);

            Assert.Equal(One("p1 " + expected), s.StatusUpdates());
            Assert.Equal(0, time.PendingTimers);
            time.Advance(600);
            Assert.Empty(s.StatusUpdates());
            Assert.Empty(Warnings(s));
        }
    }

    [Fact]
    public async Task The_pull_judges_the_siren_by_the_status_it_reads_not_by_the_status_of_before()
    {
        var (s, time) = await ArmedAsync();
        await using var scope = s;

        PullRead(s, 1, 0x02, 0x40);   // not armed any more, siren bit

        Assert.Equal(One("p1 disarmed none siren"), s.StatusUpdates());
        Assert.DoesNotContain(s.Host.Logs.Entries, e => e.Text.Contains("in alarm"));
        Assert.Equal(0, time.PendingTimers);
    }

    [Fact]
    public async Task On_a_connection_the_pull_reads_the_siren_before_the_status()
    {
        var time = new ManualTimeProvider();
        await using var host = await TestHost.StartAsync(time: time);
        var panel = new FakePanel();
        panel.PartitionStatus[1] = (0x03, 0x40);   // stay armed, siren bit, no alarm bit
        panel.PartitionStatus[2] = (0x02, 0x40);   // not armed, siren bit

        var session = host.NewSession(panel, "connection");
        var loop = host.Connect(session);
        Assert.True(await TestHost.WaitUntil(() => host.State.GetSession(Id)?.IsInitialized == true));

        var n = host.Client.Count;
        await host.FromClient("""{"type":"get_full_state"}""");
        var state = JsonDocument.Parse(host.Client.FramesSince(n).Last()).RootElement;
        var partitions = state.GetProperty("sessions")[0].GetProperty("partitions").EnumerateArray()
            .Select(p => $"p{p.GetProperty("partition_number").GetInt32()} {StatusText(p)}").ToList();
        Assert.Equal(new[] { "p1 triggered none siren", "p2 disarmed none siren" }, partitions);
        Assert.Equal(0, time.PendingTimers);

        session.EndConnection();
        await loop.WaitAsync(TimeSpan.FromSeconds(10));
    }

    // ---- The session goes away

    [Fact]
    public async Task Removing_the_session_drops_the_hold_of_an_alarm()
    {
        var (s, time) = await ArmedAsync();
        await using var scope = s;
        await s.Bell(BellOn);
        await s.Bell(BellOff);
        Assert.Equal(1, time.PendingTimers);
        s.StatusUpdates();

        await s.Mediator.Publish(new DSC.TLink.ITv2.MediatR.SessionDisconnectedNotification(Id));

        Assert.Equal(0, time.PendingTimers);
        time.Advance(600);
        Assert.Empty(s.StatusUpdates());
        Assert.Null(s.Host.State.GetSession(Id));
    }
}
