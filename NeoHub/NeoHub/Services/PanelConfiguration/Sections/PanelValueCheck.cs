using DSC.TLink.ITv2.Messages;

namespace NeoHub.Services.PanelConfiguration.Sections;

/// <summary>
/// The check before a write. A mask, a zone map, flags and a label hold more than what the user has changed: the rest
/// is written back as the page showed it. That would change it on the panel when it was not read, or was changed
/// elsewhere since (keypad, another browser tab).
/// </summary>
internal static class PanelValueCheck
{
    /// <summary>Null when the panel's value at <paramref name="address"/> is the one shown, else the refusal.</summary>
    public static async Task<SectionResult?> CheckAsync(
        SendSectionRead read, ushort[] address, int minBytes, Func<byte[], bool> isShown, string name, CancellationToken ct)
    {
        var response = await read(new SectionRead { SectionAddress = address }, ct);
        if (response?.SectionData is not { } data || data.Length < minBytes)
            return new SectionResult(false, $"NeoHub could not read {name} from the panel");

        return isShown(data)
            ? null
            : Changed(name);
    }

    public static SectionResult Changed(string name) =>
        new(false, $"{name} on the panel is not what NeoHub shows. Read the panel again before changing it");
}
