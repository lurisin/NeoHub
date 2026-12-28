using NeoHub.Services.PanelConfiguration.Sections;

namespace NeoHub.Services.PanelConfiguration;

/// <summary>Writes the differences between a loaded configuration file and the panel's configuration to the panel.</summary>
internal static class PanelConfigDiffWriter
{
    /// <summary>
    /// Writes each item of <paramref name="incoming"/> that differs from <paramref name="current"/>, which then holds
    /// what the panel accepted, also of an item that was refused or accepted only in part. So the page does not show a
    /// refused change as done, and another attempt, or loading a backup, finds the difference. <paramref name="read"/>
    /// is used to check the partition mask before each change of it.
    /// </summary>
    public static async Task<(int Written, int Failed, string? FirstError)> WriteAsync(
        PanelConfigurationState current, PanelConfigurationState incoming,
        SendSectionRead read, SendSectionWrite send, CancellationToken ct)
    {
        int written = 0;
        int failed = 0;
        string? firstError = null;

        for (int s = 0; s < current.AllSections.Count; s++)
        {
            var curSection = current.AllSections[s];
            var newSection = incoming.AllSections[s];

            if (!curSection.IsSupported || curSection.DisplayName != newSection.DisplayName)
                continue;

            for (int i = 1; i <= Math.Min(curSection.MaxItems, newSection.MaxItems); i++)
            {
                var curBytes = curSection.ExportItem(i);
                var newBytes = newSection.ExportItem(i);

                if (curBytes.AsSpan().SequenceEqual(newBytes))
                    continue;

                var writeResult = (curSection, newSection) is (PartitionEnableSection cur, PartitionEnableSection wanted)
                    ? await cur.WriteCheckedAsync(read, send, i, wanted[i], ct)
                    : await WriteItemAsync(curSection, i, curBytes, newBytes, send, ct);

                if (writeResult.Success)
                {
                    written++;
                }
                else
                {
                    failed++;
                    firstError ??= $"{curSection.DisplayName} {i}: {writeResult.ErrorMessage}";
                }
            }
        }

        return (written, failed, firstError);
    }

    private static async Task<SectionResult> WriteItemAsync(
        IConfigSection section, int item, byte[] oldBytes, byte[] newBytes, SendSectionWrite send, CancellationToken ct)
    {
        section.ImportItem(item, newBytes);
        var sentBytes = section.ExportItem(item);
        int accepted = 0;
        var result = new SectionResult(false);
        try
        {
            result = await section.WriteItemAsync(async (request, token) =>
            {
                var answer = await send(request, token);
                if (answer.Success) accepted += request.SectionData.Length;
                return answer;
            }, item, ct);
            return result;
        }
        finally
        {
            // A zone map is sent byte by byte: the panel has the accepted bytes, and still its old ones after them.
            if (!result.Success)
                section.ImportItem(item, [.. sentBytes[..accepted], .. oldBytes[accepted..]]);
        }
    }
}
