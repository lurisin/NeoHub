using System.Text.Json;
using DSC.TLink.ITv2.Enumerations;
using DSC.TLink.ITv2.MediatR;
using DSC.TLink.ITv2.Messages;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NeoHub.Services;
using NeoHub.Services.Models;
using NeoHub.Tests.Infrastructure;
using static DSC.TLink.ITv2.Messages.NotificationArmDisarm;

namespace NeoHub.Tests;

/// <summary>
/// The arm_disarm message: one for each arm or disarm notification of a ready session, with the action, the method,
/// the user number and the user's name; none for what a panel reports when it connects. User numbers and names are
/// made up.
/// </summary>
public class ArmDisarmEventTests
{
    private const string Id = TestHost.SessionId;
    private static readonly DateTime T1 = new(2000, 1, 1, 0, 0, 1, 250, DateTimeKind.Utc);
    private const string ArmDisarmPrefix = "{\"type\":\"arm_disarm\",";
    private static readonly DateTime T2 = new(2000, 1, 1, 0, 0, 2, 0, DateTimeKind.Utc);

    private static Task Publish(ConditionsScenario s, int partition, ArmingMode mode, ArmDisarmMethod method, int user, DateTime receivedAt) =>
        s.Mediator.Publish(new SessionNotification<NotificationArmDisarm>(
            Id, new NotificationArmDisarm { Partition = partition, ArmMode = mode, Method = method, UserId = user }, receivedAt));

    private static List<string> Events(TestHost host, int since) =>
        host.Client.FramesSince(since).Where(f => f.StartsWith(ArmDisarmPrefix)).ToList();

    [Theory]
    [InlineData(ArmingMode.Disarm, "disarm")]
    [InlineData(ArmingMode.AwayArm, "arm_away")]
    [InlineData(ArmingMode.AwayArmWithNoEntryDelay, "arm_away")]
    [InlineData(ArmingMode.StayArm, "arm_home")]
    [InlineData(ArmingMode.StayArmWithNoEntryDelay, "arm_home")]
    [InlineData(ArmingMode.NightArm, "arm_night")]
    [InlineData(ArmingMode.NightArmWithNoEntryDelay, "arm_night")]
    [InlineData(ArmingMode.UserArm, "arm")]
    [InlineData(ArmingMode.ArmWithNoEntryDelay, "other")]
    [InlineData(ArmingMode.QuickArm, "other")]
    [InlineData(ArmingMode.GlobalStayArm, "other")]
    [InlineData(ArmingMode.GlobalAwayArm, "other")]
    [InlineData(ArmingMode.CustomizedArmingModeA, "other")]
    [InlineData(ArmingMode.InstantStayArm, "other")]
    [InlineData(ArmingMode.ArmingHidden, "other")]
    [InlineData(ArmingMode.Unknown, "other")]
    [InlineData((ArmingMode)10, "other")]    // not defined by the enum
    public void Every_arm_mode_has_an_action(ArmingMode mode, string action)
    {
        Assert.Equal(action, ArmDisarmEventService.ActionOf(mode));
    }

    [Fact]
    public void No_arm_mode_is_left_without_an_action()
    {
        var actions = new[] { "disarm", "arm_away", "arm_home", "arm_night", "arm", "other" };
        foreach (var mode in Enum.GetValues<ArmingMode>())
            Assert.Contains(ArmDisarmEventService.ActionOf(mode), actions);
    }

    [Theory]
    [InlineData(ArmDisarmMethod.AccessCode, "access_code")]
    [InlineData(ArmDisarmMethod.FunctionKey, "function_key")]
    [InlineData(ArmDisarmMethod.Unkown, null)]
    [InlineData((ArmDisarmMethod)9, null)]    // not defined by the enum
    public void The_method_is_snake_case_or_null(ArmDisarmMethod method, string? expected)
    {
        Assert.Equal(expected, ArmDisarmEventService.MethodOf(method));
    }

    [Fact]
    public async Task Each_notification_is_broadcast_once_with_action_method_user_and_name()
    {
        await using var s = await ConditionsScenario.StartAsync(interval: 0, time: new ManualTimeProvider());
        s.Session.SetUserLabel(7, "Test User");

        var n = s.Host.Client.Count;
        await Publish(s, 1, ArmingMode.UserArm, ArmDisarmMethod.AccessCode, 7, T1);       // keypad, with a code:
        await Publish(s, 1, ArmingMode.AwayArm, ArmDisarmMethod.AccessCode, 7, T1);       // no mode, then the mode
        await Publish(s, 1, ArmingMode.Disarm, ArmDisarmMethod.FunctionKey, 7, T2);       // by command, with a code
        await Publish(s, 2, ArmingMode.StayArm, ArmDisarmMethod.FunctionKey, 0, T2);      // by command: no user
        await Publish(s, 2, ArmingMode.NightArm, ArmDisarmMethod.Unkown, 12, T2);         // a user without a name
        await Publish(s, 2, (ArmingMode)10, (ArmDisarmMethod)9, 0, T2);                   // nothing NeoHub knows
        await Publish(s, 9, ArmingMode.Disarm, ArmDisarmMethod.AccessCode, 7, T2);        // a partition NeoHub does not know

        Assert.Equal(new[]
        {
            """{"type":"arm_disarm","session_id":"TESTSESSION","partition":1,"action":"arm","mode":"UserArm","method":"access_code","user":7,"user_label":"Test User","time":"2000-01-01T00:00:01.250Z"}""",
            """{"type":"arm_disarm","session_id":"TESTSESSION","partition":1,"action":"arm_away","mode":"AwayArm","method":"access_code","user":7,"user_label":"Test User","time":"2000-01-01T00:00:01.250Z"}""",
            """{"type":"arm_disarm","session_id":"TESTSESSION","partition":1,"action":"disarm","mode":"Disarm","method":"function_key","user":7,"user_label":"Test User","time":"2000-01-01T00:00:02.000Z"}""",
            """{"type":"arm_disarm","session_id":"TESTSESSION","partition":2,"action":"arm_home","mode":"StayArm","method":"function_key","user":null,"user_label":null,"time":"2000-01-01T00:00:02.000Z"}""",
            """{"type":"arm_disarm","session_id":"TESTSESSION","partition":2,"action":"arm_night","mode":"NightArm","method":null,"user":12,"user_label":null,"time":"2000-01-01T00:00:02.000Z"}""",
            """{"type":"arm_disarm","session_id":"TESTSESSION","partition":2,"action":"other","mode":"10","method":null,"user":null,"user_label":null,"time":"2000-01-01T00:00:02.000Z"}""",
            """{"type":"arm_disarm","session_id":"TESTSESSION","partition":9,"action":"disarm","mode":"Disarm","method":"access_code","user":7,"user_label":"Test User","time":"2000-01-01T00:00:02.000Z"}""",
        }, Events(s.Host, n));
    }

    [Fact]
    public async Task Partition_updates_and_full_state_carry_nothing_about_the_user()
    {
        var time = new ManualTimeProvider();
        await using var s = await ConditionsScenario.StartAsync(interval: 0, time: time);
        s.Session.SetUserLabel(7, "Test User");

        var n = s.Host.Client.Count;
        await Publish(s, 1, ArmingMode.StayArm, ArmDisarmMethod.FunctionKey, 7, T1);
        time.Advance(PartitionArmingService.ArmSettleTime);
        await Publish(s, 1, ArmingMode.Disarm, ArmDisarmMethod.FunctionKey, 7, T2);
        await s.Host.FromClient("""{"type":"get_full_state"}""");

        var others = s.Host.Client.FramesSince(n).Where(f => !f.StartsWith(ArmDisarmPrefix)).ToList();
        var types = others.Select(f => JsonDocument.Parse(f).RootElement.GetProperty("type").GetString()).ToList();
        Assert.Equal("full_state", types[^1]);
        Assert.All(types.SkipLast(1), t => Assert.Equal("partition_update", t));
        Assert.Contains("armed_home", string.Concat(others));
        Assert.All(others, f =>
        {
            Assert.DoesNotContain("user", f);
            Assert.DoesNotContain("Test User", f);
            Assert.DoesNotContain("method", f);
        });
        Assert.Contains("arm_disarm_events", JsonDocument.Parse(others[^1]).RootElement
            .GetProperty("capabilities").EnumerateArray().Select(c => c.GetString()));
    }

    [Fact]
    public async Task The_name_is_the_one_the_users_page_shows_else_the_label_read_from_the_panel()
    {
        await using var s = await ConditionsScenario.StartAsync(interval: 0, time: new ManualTimeProvider());
        var events = s.Host.Services.GetRequiredService<ArmDisarmEventService>();
        string? LabelOf(int user) => events.Describe(Id, new NotificationArmDisarm { Partition = 1, UserId = user }, T1).UserLabel;

        Assert.Null(LabelOf(7));

        s.Session.SetUserLabel(7, "  Night  Shift ");                                   // as the panel pads it
        Assert.Equal("Night  Shift", LabelOf(7));                                       // trimmed, inner spaces kept

        s.Session.UserList.Users[7] = new PanelUserState { UserIndex = 7, UserLabel = " Test User " };
        Assert.Equal("Test User", LabelOf(7));                                          // the Users page comes first

        s.Session.UserList.Users[7].UserLabel = "   ";                                  // no name there: the label read
        Assert.Equal("Night  Shift", LabelOf(7));

        s.Session.SetUserLabel(7, "   ");                                               // the panel has no name any more
        Assert.Null(LabelOf(7));

        s.Session.SetUserLabel(0, "Nobody");                                            // user 0 is no user
        var none = events.Describe(Id, new NotificationArmDisarm { Partition = 1, UserId = 0 }, T1);
        Assert.Null(none.User);
        Assert.Null(none.UserLabel);

        Assert.Null(events.Describe("OTHERSESSION", new NotificationArmDisarm { Partition = 1, UserId = 7 }, T1).UserLabel);
    }

    [Fact]
    public async Task Label_notifications_update_the_names_and_an_empty_label_removes_one()
    {
        await using var s = await ConditionsScenario.StartAsync(interval: 0, time: new ManualTimeProvider());
        s.Session.UserList.Users[10] = new PanelUserState { UserIndex = 10, UserLabel = "Old Name" };
        s.Session.SetUserLabel(12, "Gone");

        await s.Mediator.Publish(new SessionNotification<NotificationLabelText>(Id, new NotificationLabelText
        {
            Collection = NotificationLabelText.LabelCollection.User,
            Start = 9,
            End = 12,
            Labels = new[] { "Test User".PadRight(28), "New Name".PadRight(28), new string(' ', 28), new string(' ', 28) },
        }, T1));

        Assert.Equal(new Dictionary<int, string> { [9] = "Test User", [10] = "New Name" },
            s.Session.UserLabels.OrderBy(l => l.Key).ToDictionary(l => l.Key, l => l.Value));
        Assert.Equal("New Name", s.Session.UserList.Users[10].UserLabel);               // the Users page's copy follows
        Assert.False(s.Session.UserList.Users.ContainsKey(9));                          // and gets no new users
    }

    [Fact]
    public async Task The_connect_pull_reads_the_user_labels_and_reports_no_arm_or_disarm()
    {
        var time = new ManualTimeProvider();
        await using var host = await TestHost.StartAsync(time: time);
        var panel = new FakePanel { MaxUsers = 10 };
        panel.PartitionStatus[1] = (0x03, 0x00);   // stay armed
        panel.UserLabels[2] = "Test User".PadRight(28);
        panel.UserLabels[10] = "Night  Shift".PadRight(28);

        for (var connection = 1; connection <= 2; connection++)
        {
            var before = host.Client.Count;
            var session = host.NewSession(panel, $"connection {connection}");
            var loop = host.Connect(session);
            Assert.True(await TestHost.WaitUntil(() => host.State.GetSession(Id)?.IsInitialized == true));
            await host.Manager.LifecycleIdleAsync(Id).WaitAsync(TimeSpan.FromSeconds(10));   // the label read is done

            // Connecting to an armed panel is not an arming.
            Assert.Empty(Events(host, before));
            Assert.Equal(connection == 1 ? PartitionStatus.ArmedHome : PartitionStatus.Disarmed, host.State.GetSession(Id)!.Partitions[1].Status);
            Assert.Equal(new Dictionary<int, string> { [2] = "Test User", [10] = "Night  Shift" },
                host.State.GetSession(Id)!.UserLabels.OrderBy(l => l.Key).ToDictionary(l => l.Key, l => l.Value));

            // What the panel reports from then on is.
            session.Notify(new NotificationArmDisarm { Partition = 1, ArmMode = ArmingMode.Disarm, Method = ArmDisarmMethod.FunctionKey, UserId = 10 });
            Assert.True(await TestHost.WaitUntil(() => Events(host, before).Count == 1));
            var e = JsonDocument.Parse(Events(host, before).Single()).RootElement;
            Assert.Equal(("disarm", 10, "Night  Shift"),
                (e.GetProperty("action").GetString(), e.GetProperty("user").GetInt32(), e.GetProperty("user_label").GetString()));

            session.EndConnection();
            await loop.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.True(await TestHost.WaitUntil(() => host.State.GetSession(Id) is null));
            panel.PartitionStatus[1] = (0x02, 0x00);   // the second connection finds it disarmed: not a disarm either
        }

        var userLabelRequests = panel.ReceivedOf<CommandRequestMessage>()
            .Select(r => r.Request).OfType<NotificationLabelText>()
            .Where(r => r.Collection == NotificationLabelText.LabelCollection.User)
            .Select(r => (r.Start, r.End)).ToList();
        Assert.Equal(new[] { (1, 4), (5, 8), (9, 10), (1, 4), (5, 8), (9, 10) }, userLabelRequests);
    }

    [Fact]
    public async Task A_failed_user_label_request_ends_the_read()
    {
        await using var host = await TestHost.StartAsync(time: new ManualTimeProvider());
        var panel = new FakePanel { MaxUsers = 16, FailUserLabelsFrom = 9 };
        panel.UserLabels[2] = "Test User".PadRight(28);
        panel.UserLabels[14] = "Never Read".PadRight(28);

        var session = host.NewSession(panel, "A");
        _ = host.Connect(session);
        Assert.True(await TestHost.WaitUntil(() => host.State.GetSession(Id)?.IsInitialized == true));
        await host.Manager.LifecycleIdleAsync(Id).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(ConnectionPhase.Connected, host.State.GetSession(Id)!.ConnectionPhase);
        Assert.Equal(new[] { 2 }, host.State.GetSession(Id)!.UserLabels.Keys);
        Assert.Equal(new[] { 1, 5, 9 }, UserLabelRequests(panel));                      // nothing asked after the failure
        Assert.Contains(host.Logs.Entries, e => e.Level == LogLevel.Information
            && e.Text == "User labels 9-12 were not read (no answer); users from 9 on have no name until the next read");
        Assert.Equal(1, host.State.GetSession(Id)!.ConfigLock.CurrentCount);
    }

    [Fact]
    public async Task The_pull_is_complete_and_clients_have_the_state_while_the_user_labels_are_still_being_read()
    {
        await using var host = await TestHost.StartAsync(troubleRefreshIntervalSeconds: 60, time: new ManualTimeProvider());
        var panel = new FakePanel { HoldUserLabels = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously) };
        panel.UserLabels[2] = "Test User".PadRight(28);

        var before = host.Client.Count;
        var session = host.NewSession(panel, "A");
        _ = host.Connect(session);
        Assert.True(await TestHost.WaitUntil(() => UserLabelRequests(panel).Count == 1));

        // The first label request is waiting for its answer: the pull is complete and the clients have the state.
        var state = host.State.GetSession(Id)!;
        Assert.Equal(ConnectionPhase.Connected, state.ConnectionPhase);
        Assert.Contains(host.Client.FramesSince(before), f => f.StartsWith("{\"type\":\"full_state\""));
        Assert.Contains(host.Logs.Entries, e => e.Text == "Panel configuration pull complete");
        Assert.Empty(state.UserLabels);
        // The Users page and the trouble refresh wait until the labels are read: they must not send in between.
        Assert.False(state.IsInitialized);
        Assert.Equal(0, state.ConfigLock.CurrentCount);
        Assert.Equal(0, host.RefreshWorkers());

        // An arm or disarm in that time is reported, without a name.
        session.Notify(new NotificationArmDisarm { Partition = 1, ArmMode = ArmingMode.Disarm, Method = ArmDisarmMethod.FunctionKey, UserId = 2 });
        Assert.True(await TestHost.WaitUntil(() => Events(host, before).Count == 1));
        Assert.Contains("\"user\":2,\"user_label\":null", Events(host, before).Single());

        panel.HoldUserLabels.SetResult();
        await host.Manager.LifecycleIdleAsync(Id).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal("Test User", state.FindUserLabel(2));
        Assert.True(state.IsInitialized);
        Assert.Equal(1, state.ConfigLock.CurrentCount);
        Assert.True(await TestHost.WaitUntil(() => host.RefreshWorkers() == 1));
    }

    [Fact]
    public async Task A_user_label_request_the_panel_never_answers_is_given_up_after_its_timeout()
    {
        await using var host = await TestHost.StartAsync(time: new ManualTimeProvider());
        var panel = new FakePanel { HoldUserLabels = new TaskCompletionSource() };      // never completed

        var session = host.NewSession(panel, "A");
        _ = host.Connect(session);
        Assert.True(await TestHost.WaitUntil(() => host.State.GetSession(Id)?.ConnectionPhase == ConnectionPhase.Connected));

        var state = host.State.GetSession(Id)!;
        var limit = NeoHub.Services.Handlers.PanelConfigurationHandler.UserLabelAnswerTimeout.TotalSeconds + 10;
        Assert.True(await TestHost.WaitUntil(() => state.IsInitialized && state.ConfigLock.CurrentCount == 1, limit));
        Assert.Equal(new[] { 1 }, UserLabelRequests(panel));
        Assert.Contains(host.Logs.Entries, e => e.Level == LogLevel.Information
            && e.Text == "User labels 1-4 were not read (no answer in time); users from 1 on have no name until the next read");
        Assert.DoesNotContain(host.Logs.Entries, e => e.Level >= LogLevel.Warning
            && (e.Category.EndsWith("SessionMediator") || e.Category.EndsWith("PanelConfigurationHandler")));
    }

    [Fact]
    public async Task On_a_real_session_a_label_answer_that_comes_late_is_stored_and_the_next_label_request_gets_its_own_answer()
    {
        await using var host = await TestHost.StartAsync();
        var panel = new FakePanel { HoldUserLabels = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously) };
        panel.UserLabels[2] = "Late User".PadRight(28);
        panel.UserLabels[6] = "Next User".PadRight(28);
        var session = await RealSession.StartAsync(Id, host.Services.GetRequiredService<ILoggerFactory>());
        TransportPanel.Attach(session, panel);
        var loop = host.Connect(session.Session);
        try
        {
            // The panel does not answer the first label request in time: the read ends and the session is initialised.
            var limit = NeoHub.Services.Handlers.PanelConfigurationHandler.UserLabelAnswerTimeout.TotalSeconds + 10;
            Assert.True(await TestHost.WaitUntil(
                () => host.State.GetSession(Id) is { IsInitialized: true } s && s.ConfigLock.CurrentCount == 1, limit));
            var state = host.State.GetSession(Id)!;
            Assert.Equal(ConnectionPhase.Connected, state.ConnectionPhase);
            Assert.Contains(host.Logs.Entries, e => e.Level == LogLevel.Information
                && e.Text == "User labels 1-4 were not read (no answer in time); users from 1 on have no name until the next read");
            Assert.Empty(state.UserLabels);

            // Its answer comes now. No request waits for it any more, so the session passes it on as a notification.
            panel.HoldUserLabels.SetResult();
            Assert.True(await TestHost.WaitUntil(() => state.FindUserLabel(2) == "Late User"));

            // The next request of the same type (the Users page sends it) gets its own answer: the wait that was
            // given up does not take it.
            var response = await host.Services.GetRequiredService<IMediator>().Send(new SessionCommand
            {
                SessionID = Id,
                MessageData = new CommandRequestMessage
                {
                    Request = new NotificationLabelText { Collection = NotificationLabelText.LabelCollection.User, Start = 5, End = 8 }
                }
            }).WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(response.Success, response.ErrorMessage);
            var labels = Assert.IsType<NotificationLabelText>(response.MessageData);
            Assert.Equal((5, 8), (labels.Start, labels.End));
            Assert.Equal("Next User", labels.Labels[1].Trim());
            Assert.True(await TestHost.WaitUntil(() => state.FindUserLabel(6) == "Next User"));

            Assert.DoesNotContain(host.Logs.Entries, e => e.Level >= LogLevel.Warning
                && (e.Category.EndsWith("SessionMediator") || e.Category.EndsWith("PanelConfigurationHandler")
                    || e.Category.EndsWith("ITv2Session") || e.Category.EndsWith("LabelTextNotificationHandler")));
        }
        finally
        {
            session.Transport.EndInbound();
            await loop.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }

    private static List<int> UserLabelRequests(FakePanel panel) =>
        panel.ReceivedOf<CommandRequestMessage>().Select(r => r.Request).OfType<NotificationLabelText>()
            .Where(r => r.Collection == NotificationLabelText.LabelCollection.User).Select(r => r.Start).ToList();

    [Fact]
    public async Task The_connect_burst_is_logged_and_never_passed_on()
    {
        var logs = new CaptureLoggerProvider();
        using var loggers = LoggerFactory.Create(b => b.AddProvider(logs).SetMinimumLevel(LogLevel.Trace));
        var s = await RealSession.StartAsync("S1", loggers, waitUntilReady: false);
        try
        {
            s.Transport.Feed(0, new NotificationArmDisarm { Partition = 1, ArmMode = ArmingMode.Disarm, Method = ArmDisarmMethod.FunctionKey, UserId = 7 });
            s.Transport.Feed(0, new MultipleMessagePacket
            {
                Messages = new IMessageData[]
                {
                    new NotificationPartitionReadyStatus { PartitionNumber = 2, Status = NotificationPartitionReadyStatus.PartitionReadyStatusEnum.ReadyToArm },
                    new NotificationArmDisarm { Partition = 2, ArmMode = ArmingMode.StayArm, Method = ArmDisarmMethod.AccessCode, UserId = 12 },
                }
            });
            await s.WaitReadyAsync();

            s.Transport.Feed(0, new NotificationArmDisarm { Partition = 1, ArmMode = ArmingMode.AwayArm, Method = ArmDisarmMethod.FunctionKey, UserId = 0 });

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await foreach (var m in s.Session.GetNotificationsAsync(cts.Token))
            {
                // The first notification that comes out is the one sent after the burst.
                var live = Assert.IsType<NotificationArmDisarm>(m);
                Assert.Equal((1, ArmingMode.AwayArm), (live.Partition, live.ArmMode));
                break;
            }

            Assert.Equal(new[]
            {
                "Arm/disarm notification in the initial burst, not reported as an event: Partition 1 Disarm via FunctionKey by user 7",
                "Arm/disarm notification in the initial burst, not reported as an event: Partition 2 StayArm via AccessCode by user 12",
            }, logs.Entries.Where(e => e.Level == LogLevel.Information && e.Text.StartsWith("Arm/disarm notification")).Select(e => e.Text));
        }
        finally
        {
            await s.Session.DisposeAsync();
        }
    }

    [Fact]
    public async Task A_subscriber_that_fails_does_not_stop_the_status_handling()
    {
        await using var s = await ConditionsScenario.StartAsync(interval: 0, time: new ManualTimeProvider());
        s.Session.Partitions[1].Status = PartitionStatus.ArmedAway;
        s.Host.Services.GetRequiredService<ArmDisarmEventService>().ArmDisarm += (_, _) => throw new InvalidOperationException("subscriber");

        await Publish(s, 1, ArmingMode.Disarm, ArmDisarmMethod.FunctionKey, 7, T1);

        Assert.Equal(PartitionStatus.Disarmed, s.Session.Partitions[1].Status);
        Assert.Contains(s.Host.Logs.Entries, e => e.Level == LogLevel.Warning && e.Text.StartsWith("Arm/disarm event not reported"));
    }

    [Fact]
    public void The_message_has_no_field_that_could_hold_a_code()
    {
        var fields = typeof(NeoHub.Api.WebSocket.Models.ArmDisarmMessage).GetProperties().Select(p => p.Name).OrderBy(n => n).ToArray();
        Assert.Equal(new[] { "Action", "Method", "Mode", "Partition", "SessionId", "Time", "User", "UserLabel" }, fields);
    }
}
