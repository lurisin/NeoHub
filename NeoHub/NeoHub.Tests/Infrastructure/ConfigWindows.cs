using System.Collections.Concurrent;
using System.Net;
using System.Reflection;
using System.Text;
using DSC.TLink.ITv2.Enumerations;
using DSC.TLink.ITv2.MediatR;
using DSC.TLink.ITv2.Messages;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using MudBlazor;
using MudBlazor.Services;
using NeoHub.Components.Pages;
using NeoHub.Services;
using NeoHub.Services.Models;
using NeoHub.Services.PanelConfiguration;
using NeoHub.Services.Settings;

namespace NeoHub.Tests.Infrastructure;

/// <summary>
/// The Panel Config page and its windows, rendered in MudBlazor's dialog provider without a browser, on the real
/// configuration service, session mediator and a simulated panel with 32 zones and 4 partitions. Zones 1 to 21, 25 and
/// 26 are on partition 1, the only enabled one.
/// </summary>
internal sealed class ConfigWindows : IAsyncDisposable
{
    private readonly TestHost _host;
    private readonly ServiceProvider _services;
    private readonly HtmlRenderer _renderer;
    private readonly Activator _activator = new();
    private readonly Navigation _navigation = new();
    private IDialogReference? _opened;
    private HtmlRootComponent _pageOutput;
    private PanelConfig _page = null!;
    private readonly ConcurrentDictionary<string, byte[]> _items = new();

    public ProgrammingMemory Memory { get; } = new(0x01, 0xFF, 0xFF, 0x1F, 0x03);
    public PanelConfigurationService Service { get; }
    public FakePanel Panel { get; }
    public FakeSession Session { get; }

    /// <summary>Every write the panel got, as "section,subsection=bytes", also the refused and unanswered ones.</summary>
    public ConcurrentQueue<string> Writes { get; } = new();

    /// <summary>Refuses the messages it returns true for, with a NACK.</summary>
    public Func<IMessageData, bool> Refuse { get; set; } = _ => false;

    /// <summary>Puts another answer in place of the panel's, for example a late one, when it returns one.</summary>
    public Func<IMessageData, IMessageData?> Replace { get; set; } = _ => null;

    /// <summary>Never answers the messages it returns true for. A write is carried out all the same.</summary>
    public Func<IMessageData, bool> Silent { get; set; } = _ => false;

    /// <summary>Runs before a message is answered.</summary>
    public Func<IMessageData, Task> Before { get; set; } = _ => Task.CompletedTask;

    public SemaphoreSlim ConfigLock => _host.State.GetSession(TestHost.SessionId)!.ConfigLock;
    public SessionState? State => _host.State.GetSession(TestHost.SessionId);
    public PanelConfigurationState Config => State!.Configuration!;

    /// <summary>The messages that pass by at the corner of the page.</summary>
    public string[] Messages => _services.GetRequiredService<ISnackbar>().ShownSnackbars.Select(s => s.Message ?? "").ToArray();

    /// <summary>Pages the user was sent to.</summary>
    public IReadOnlyList<string> Navigations => _navigation.Uris;

    private ConfigWindows(TestHost host, FakePanel panel, FakeSession session)
    {
        _host = host;
        Panel = panel;
        Session = session;
        panel.Answer = AnswerAsync;
        Service = new PanelConfigurationService(
            host.Services.GetRequiredService<IMediator>(), host.State, NullLogger<PanelConfigurationService>.Instance)
        {
            AnswerTimeout = TimeSpan.FromSeconds(1),
            BusyTimeout = TimeSpan.FromSeconds(3),
        };

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMudServices(options => options.PopoverOptions.CheckForPopoverProvider = false);
        services.AddSingleton(NullProxy.Create<IJSRuntime>());
        services.AddSingleton<NavigationManager>(_navigation);
        services.AddSingleton<IComponentActivator>(_activator);
        services.AddSingleton<IPanelStateService>(host.State);
        services.AddSingleton<IITv2SessionManager>(host.Manager);
        services.AddSingleton(host.Services.GetRequiredService<ISessionMonitor>());
        services.AddSingleton(host.Services.GetRequiredService<IOptionsMonitor<PanelConnectionsSettings>>());
        services.AddSingleton(InstallerCode.Create());
        services.AddSingleton<IPanelConfigurationService>(Service);
        services.AddSingleton<IPanelConfigFileService>(SavedConfigFiles.Service());
        _services = services.BuildServiceProvider();
        // The dialog service waits up to 5 s for the first render to be reported, which only a browser does.
        _services.GetRequiredService<IDialogService>().DialogInstanceAddedAsync += dialog =>
        {
            dialog.RenderCompleteTaskCompletionSource.TrySetResult(true);
            _opened = dialog;
            return Task.CompletedTask;
        };
        _renderer = new HtmlRenderer(_services, _services.GetRequiredService<ILoggerFactory>());
    }

    public static async Task<ConfigWindows> StartAsync()
    {
        var host = await TestHost.StartAsync();
        var panel = new FakePanel { MaxZones = 32, MaxPartitions = 4 };
        var session = host.NewSession(panel, "A");
        _ = host.Connect(session);
        Assert.True(await TestHost.WaitUntil(() => host.State.GetSession(TestHost.SessionId)?.IsInitialized == true));
        var windows = new ConfigWindows(host, panel, session);
        await windows.ReadPanelAsync();
        await windows._renderer.Dispatcher.InvokeAsync(async () =>
        {
            await windows._renderer.RenderComponentAsync<MudDialogProvider>();
            windows._pageOutput = await windows._renderer.RenderComponentAsync<PanelConfig>();
            windows._page = Assert.IsType<PanelConfig>(windows._activator.Page);
            await (Task)PageMethod("OnAfterRenderAsync").Invoke(windows._page, [true])!;
        });
        Assert.Empty(windows.Config.UnreadSections);
        panel.Received.Clear();
        return windows;
    }

    public async Task ReadPanelAsync() =>
        Assert.True((await Service.ReadAllAsync(TestHost.SessionId, "0000", CancellationToken.None)).Success);

    private static MethodInfo PageMethod(string name) => typeof(PanelConfig).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Calls a handler of the page, as a click does.</summary>
    public Task ClickAsync(string handler, params object[] arguments) =>
        _renderer.Dispatcher.InvokeAsync(() => (Task)PageMethod(handler).Invoke(_page, arguments)!);

    public Task<string> PageAsync() => _renderer.Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(_pageOutput.ToHtmlString()));

    /// <summary>The page as it is before the first read of the panel.</summary>
    public void ForgetPageValues() => typeof(PanelConfig).GetField("_config", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_page, null);

    /// <summary>The user goes to another page of NeoHub.</summary>
    public void LeavePage() => _page.Dispose();

    public Task<Window> OpenZoneAsync(int zone) => OpenAsync("EditZoneAsync", zone);
    public Task<Window> OpenPartitionAsync(int partition) => OpenAsync("EditPartitionAsync", partition);
    public Task<Window> OpenDiffAsync(PanelConfigurationState file) => OpenAsync("ShowDiffDialogAsync", file, "backup.json");

    private async Task<Window> OpenAsync(string handler, params object[] arguments)
    {
        _opened = null;
        var page = ClickAsync(handler, arguments); // ends when the window closes
        Assert.True(await TestHost.WaitUntil(() => _opened?.Dialog is not null || page.IsFaulted));
        if (page.IsFaulted) await page;
        return new Window(_renderer, _opened!, page);
    }

    private async Task<IMessageData?> AnswerAsync(IMessageData message, CancellationToken ct)
    {
        await Before(message);
        if (Replace(message) is { } other)
            return other;
        IMessageData? answer = Refuse(message)
            ? new CommandError { NackCommand = MessageFactory.GetCommand(message), NackCode = (ITv2NackCode)16 }
            : message switch
            {
                SectionRead read when read.SectionAddress[0] is >= 200 and <= 204 => await Memory.Read(read, ct),
                SectionRead read => new SectionReadResponse
                {
                    SectionAddress = read.SectionAddress, Count = read.Count,
                    SectionData = Enumerable.Range(0, read.Count).SelectMany(i => Item(read.SectionAddress, i)).ToArray(),
                },
                _ => null,
            };

        if (message is SectionWrite write)
        {
            Writes.Enqueue($"{string.Join(",", write.SectionAddress)}={Convert.ToHexString(write.SectionData)}");
            if (answer is null && write.SectionAddress[0] is >= 200 and <= 204)
                await Memory.Write(write, ct);
            else if (answer is null)
                _items[string.Join(",", write.SectionAddress)] = write.SectionData;
        }

        if (Silent(message))
            await Task.Delay(Timeout.Infinite, ct);
        return answer;
    }

    private byte[] Item(ushort[] address, int offset)
    {
        var item = address.ToArray();
        item[^1] += (ushort)offset;
        return _items.TryGetValue(string.Join(",", item), out var written) ? written : item[0] switch
        {
            0 => Encoding.BigEndianUnicode.GetBytes((item[1] == 1 ? $"Zone {item[2]}" : $"Partition {item[1] - 100}").PadRight(28)),
            1 => [0x03],
            2 => [0x19, 0x02],
            _ => [0x03],
        };
    }

    public async ValueTask DisposeAsync()
    {
        await _renderer.DisposeAsync();
        await _services.DisposeAsync();
        await _host.DisposeAsync();
    }

    /// <summary>One open window. Its fields and buttons are the private members of the component.</summary>
    internal sealed class Window(HtmlRenderer renderer, IDialogReference reference, Task page)
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private object Component => reference.Dialog!;

        public bool IsOpen => !reference.Result.IsCompleted;

        /// <summary>What the window says while it is open, and what it hands to the page when it closes after a failure.</summary>
        public string Failure => (IsOpen ? Get<string?>(Component is ConfigDiffDialog ? "_applyError" : "_error") : reference.Result.Result!.Data as string) ?? "";

        public T Get<T>(string field) => (T)Component.GetType().GetField(field, Private)!.GetValue(Component)!;
        public void Set(string field, object value) => Component.GetType().GetField(field, Private)!.SetValue(Component, value);
        public Task SaveAsync() => PressAsync(Component is ConfigDiffDialog ? "ApplyAsync" : "SaveAsync");
        public Task CancelAsync() => PressAsync("Cancel");

        /// <summary>Until the page has dealt with what the window handed to it.</summary>
        public Task ClosedAsync() => page.WaitAsync(TimeSpan.FromSeconds(10));

        public async Task PreviewAsync()
        {
            await renderer.Dispatcher.InvokeAsync(() => Component.GetType().GetMethod("PreviewOnly", Private)!.Invoke(Component, null));
            await page;
        }

        /// <summary>As with the X, Escape or a closed browser tab: the window is not asked.</summary>
        public async Task CloseAsync()
        {
            await renderer.Dispatcher.InvokeAsync(() => reference.Close(DialogResult.Cancel()));
            Assert.True(await TestHost.WaitUntil(() => Get<CancellationTokenSource>("_closed").IsCancellationRequested));
        }

        private Task PressAsync(string handler) => renderer.Dispatcher.InvokeAsync(
            () => Component.GetType().GetMethod(handler, Private)!.Invoke(Component, null) as Task ?? Task.CompletedTask);
    }

    private sealed class Navigation : NavigationManager
    {
        public List<string> Uris { get; } = [];
        public Navigation() => Initialize("http://localhost/", "http://localhost/");
        protected override void NavigateToCore(string uri, NavigationOptions options) => Uris.Add(uri);
    }

    private sealed class Activator : IComponentActivator
    {
        public IComponent? Page { get; private set; }

        public IComponent CreateInstance(Type type)
        {
            var component = (IComponent)System.Activator.CreateInstance(type)!;
            if (component is PanelConfig) Page = component;
            return component;
        }
    }

    /// <summary>The installer code is in the connection settings.</summary>
    public class InstallerCode : DispatchProxy
    {
        public static IPanelAccessCodeService Create() => DispatchProxy.Create<IPanelAccessCodeService, InstallerCode>();

        protected override object? Invoke(MethodInfo? method, object?[]? args) =>
            method!.Name == nameof(IPanelAccessCodeService.GetConnectionCode) ? "0000" : throw new NotSupportedException(method.Name);
    }
}
