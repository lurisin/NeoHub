using DSC.TLink.ITv2.Messages;

namespace NeoHub.Services.PanelConfiguration.Sections;

/// <summary>
/// The check before a write of a value that holds several settings (a mask, a zone map, flags). The settings the user
/// did not touch are written back as the page showed them. That would change them on the panel when they were not read,
/// come from a previewed file, or were changed elsewhere since (keypad, another browser tab).
/// </summary>
internal static class PanelValueCheck
{
    /// <summary>Null when the panel has <paramref name="shown"/> at <paramref name="address"/>, else the refusal.</summary>
    public static async Task<SectionResult?> CheckAsync(
        SendSectionRead read, ushort[] address, byte[] shown, string name, CancellationToken ct)
    {
        var response = await read(new SectionRead { SectionAddress = address }, ct);
        if (response?.SectionData is not { } data || data.Length < shown.Length)
            return new SectionResult(false, $"The panel did not answer the read of {name}, so it was not changed");

        return data.AsSpan(0, shown.Length).SequenceEqual(shown)
            ? null
            : new SectionResult(false, $"{name} on the panel is not what NeoHub shows. Read the panel again before changing it");
    }
}
