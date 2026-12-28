using NeoHub.Services.PanelConfiguration;
using NeoHub.Services.PanelConfiguration.Sections;

namespace NeoHub.Tests.Infrastructure;

/// <summary>One checked write, as the edit windows make it.</summary>
internal static class CheckedWrites
{
    public static Task<SectionResult> WriteCheckedAsync<T>(
        this SectionGroup<T> section, SendSectionRead read, SendSectionWrite send, int item, T shown, T value) =>
        RunAsync(() => section.CheckAsync(read, item, shown, CancellationToken.None), () => section.WriteAsync(send, item, value, CancellationToken.None));

    public static Task<SectionResult> WriteCheckedAsync(
        this ZoneAssignmentSection section, SendSectionRead read, SendSectionWrite send, int partition, bool[] shown, bool[] zones) =>
        RunAsync(() => section.CheckAsync(read, partition, shown, CancellationToken.None), () => section.WriteAsync(send, partition, zones, CancellationToken.None));

    private static Task<SectionResult> RunAsync(Func<Task<SectionResult?>> check, Func<Task<SectionResult>> write)
    {
        var save = new PanelSave();
        save.Add("Setting", check, write);
        return save.RunAsync();
    }
}
