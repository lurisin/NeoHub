using NeoHub.Services.PanelConfiguration.Sections;

namespace NeoHub.Services.PanelConfiguration;

/// <summary>Writes the differences between a loaded configuration file and the panel's configuration to the panel.</summary>
internal static class PanelConfigDiffWriter
{
    /// <summary>
    /// Writes each item of <paramref name="incoming"/> that differs from <paramref name="current"/>, which then holds
    /// what the panel accepted, also of an item that was refused or accepted only in part. So the page does not show a
    /// refused change as done, and another attempt, or loading a backup, finds the difference. <paramref name="read"/>
    /// is used for the <see cref="PanelValueCheck"/> of the partition mask and the zone maps.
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

                var writeResult = (curSection, newSection) switch
                {
                    (PartitionEnableSection cur, PartitionEnableSection wanted) => await cur.WriteCheckedAsync(read, send, i, cur[i], wanted[i], ct),
                    (ZoneAssignmentSection cur, _) => await cur.WriteItemCheckedAsync(read, send, i, newBytes, ct),
                    _ => await WriteItemAsync(curSection, i, curBytes, newBytes, send, ct),
                };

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

    /// <summary>For sections that send an item in one write: a refused item goes back to the old value.</summary>
    private static async Task<SectionResult> WriteItemAsync(
        IConfigSection section, int item, byte[] oldBytes, byte[] newBytes, SendSectionWrite send, CancellationToken ct)
    {
        section.ImportItem(item, newBytes);
        var result = new SectionResult(false);
        try
        {
            return result = await section.WriteItemAsync(send, item, ct);
        }
        finally
        {
            if (!result.Success)
                section.ImportItem(item, oldBytes);
        }
    }
}
