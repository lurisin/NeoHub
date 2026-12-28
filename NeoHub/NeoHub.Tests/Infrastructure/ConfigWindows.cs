using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using DSC.TLink.ITv2.Enumerations;
using DSC.TLink.ITv2.Messages;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using MudBlazor;
using MudBlazor.Services;
using NeoHub.Components.Pages;
using NeoHub.Services.PanelConfiguration;

namespace NeoHub.Tests.Infrastructure;

/// <summary>
/// The edit windows of the Panel Config page, rendered in MudBlazor's dialog provider without a browser, on the real
/// configuration service, session mediator and a simulated panel with 32 zones and 4 partitions. Zones 1 to 21, 25 and
/// 26 are on partition 1, the only enabled one.
/// </summary>
internal sealed class ConfigWindows : IAsyncDisposable
{
    private readonly TestHost _host;
    private readonly ServiceProvider _services;
    private readonly HtmlRenderer _renderer;
    private readonly ConcurrentDictionary<string, byte[]> _items = new();

    public ProgrammingMemory Memory { get; } = new(0x01, 0xFF, 0xFF, 0x1F, 0x03);
    public PanelConfigurationService Service { get; }
    public FakePanel Panel { get; }

    /// <summary>Every write the panel got, as "section,subsection=bytes", also the refused and unanswered ones.</summary>
    public ConcurrentQueue<string> Writes { get; } = new();

    /// <summary>Refuses the messages it returns true for, with a NACK.</summary>
    public Func<IMessageData, bool> Refuse { get; set; } = _ => false;

    /// <summary>Never answers the messages it returns true for. A write is carried out all the same.</summary>
    public Func<IMessageData, bool> Silent { get; set; } = _ => false;

    /// <summary>Runs before a message is answered.</summary>
    public Func<IMessageData, Task> Before { get; set; } = _ => Task.CompletedTask;

    public SemaphoreSlim ConfigLock => _host.State.GetSession(TestHost.SessionId)!.ConfigLock;
    public PanelConfigurationState Config => _host.State.GetSession(TestHost.SessionId)!.Configuration!;
    public string[] Messages => _services.GetRequiredService<ISnackbar>().ShownSnackbars.Select(s => s.Message ?? "").ToArray();

    private ConfigWindows(TestHost host, FakePanel panel)
    {
        _host = host;
        Panel = panel;
        panel.Answer = AnswerAsync;
        Service = new PanelConfigurationService(
            host.Services.GetRequiredService<IMediator>(), host.State, NullLogger<PanelConfigurationService>.Instance)
        {
            AnswerTimeout = TimeSpan.FromSeconds(1),
        };

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMudServices(options => options.PopoverOptions.CheckForPopoverProvider = false);
        services.AddSingleton(NullProxy.Create<IJSRuntime>());
        services.AddSingleton<NavigationManager, Navigation>();
        services.AddSingleton<IPanelConfigurationService>(Service);
        services.AddSingleton<IPanelConfigFileService>(SavedConfigFiles.Service());
        _services = services.BuildServiceProvider();
        // The dialog service waits up to 5 s for the first render to be reported, which only a browser does.
        _services.GetRequiredService<IDialogService>().DialogInstanceAddedAsync += dialog =>
        {
            dialog.RenderCompleteTaskCompletionSource.TrySetResult(true);
            return Task.CompletedTask;
        };
        _renderer = new HtmlRenderer(_services, _services.GetRequiredService<ILoggerFactory>());
    }

    public static async Task<ConfigWindows> StartAsync()
    {
        var host = await TestHost.StartAsync();
        var panel = new FakePanel { MaxZones = 32, MaxPartitions = 4 };
        _ = host.Connect(host.NewSession(panel, "A"));
        Assert.True(await TestHost.WaitUntil(() => host.State.GetSession(TestHost.SessionId)?.IsInitialized == true));
        var windows = new ConfigWindows(host, panel);
        await windows._renderer.Dispatcher.InvokeAsync(() => windows._renderer.RenderComponentAsync<MudDialogProvider>());
        await windows.ReadPanelAsync();
        Assert.Empty(windows.Config.UnreadSections);
        panel.Received.Clear();
        return windows;
    }

    public async Task ReadPanelAsync() =>
        Assert.True((await Service.ReadAllAsync(TestHost.SessionId, "0000", CancellationToken.None)).Success);

    public Task<Window> OpenZoneAsync(int zone) => OpenAsync<ZoneEditDialog>(new DialogParameters<ZoneEditDialog>
    {
        { x => x.ZoneNumber, zone }, { x => x.Config, Config }, { x => x.SessionId, TestHost.SessionId }, { x => x.InstallerCode, "0000" },
    });

    public Task<Window> OpenPartitionAsync(int partition) => OpenAsync<PartitionEditDialog>(new DialogParameters<PartitionEditDialog>
    {
        { x => x.PartitionNumber, partition }, { x => x.Config, Config }, { x => x.SessionId, TestHost.SessionId }, { x => x.InstallerCode, "0000" },
    });

    public Task<Window> OpenDiffAsync(PanelConfigurationState file) => OpenAsync<ConfigDiffDialog>(new DialogParameters<ConfigDiffDialog>
    {
        { x => x.Diffs, SavedConfigFiles.Service().Compare(Config, file) }, { x => x.CurrentConfig, Config }, { x => x.IncomingConfig, file },
        { x => x.SessionId, TestHost.SessionId }, { x => x.InstallerCode, "0000" },
    });

    private Task<Window> OpenAsync<T>(DialogParameters parameters) where T : IComponent => _renderer.Dispatcher.InvokeAsync(async () =>
    {
        var reference = await _services.GetRequiredService<IDialogService>().ShowAsync<T>("", parameters);
        Assert.IsType<T>(reference.Dialog);
        return new Window(_renderer, reference);
    });

    private async Task<IMessageData?> AnswerAsync(IMessageData message, CancellationToken ct)
    {
        await Before(message);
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
    internal sealed class Window(HtmlRenderer renderer, IDialogReference reference)
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private object Component => reference.Dialog!;

        public bool IsOpen => !reference.Result.IsCompleted;
        public T Get<T>(string field) => (T)Component.GetType().GetField(field, Private)!.GetValue(Component)!;
        public void Set(string field, object value) => Component.GetType().GetField(field, Private)!.SetValue(Component, value);
        public Task SaveAsync() => PressAsync(Component is ConfigDiffDialog ? "ApplyAsync" : "SaveAsync");
        public Task CancelAsync() => PressAsync("Cancel");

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
        public Navigation() => Initialize("http://localhost/", "http://localhost/");
    }
}
