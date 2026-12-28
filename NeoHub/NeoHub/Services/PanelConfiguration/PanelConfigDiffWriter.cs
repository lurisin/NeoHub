using NeoHub.Services.PanelConfiguration.Sections;

namespace NeoHub.Services.PanelConfiguration;

/// <summary>Writes the differences between a loaded configuration file and the panel's configuration to the panel.</summary>
internal static class PanelConfigDiffWriter
{
    /// <summary>
    /// Writes each item of <paramref name="incoming"/> that differs from <paramref name="current"/>, which then holds
    /// what the panel accepted, also of an item that was refused or accepted only in part. So the page does not show a
    /// refused change as done, and another attempt, or loading a backup, finds the difference. The partition mask and
    /// the zone maps are checked first (<see cref="PanelSave"/>).
    /// </summary>
    public static Task<SectionResult> WriteAsync(
        PanelConfigurationState current, PanelConfigurationState incoming,
        SendSectionRead read, SendSectionWrite send, CancellationToken ct)
    {
        var save = new PanelSave();

        for (int s = 0; s < current.AllSections.Count; s++)
        {
            var curSection = current.AllSections[s];
            var newSection = incoming.AllSections[s];

            if (!curSection.IsSupported || curSection.DisplayName != newSection.DisplayName)
                continue;

            var changed = Enumerable.Range(1, Math.Min(curSection.MaxItems, newSection.MaxItems))
                .Where(i => !curSection.ExportItem(i).AsSpan().SequenceEqual(newSection.ExportItem(i)))
                .ToList();

            if (curSection is PartitionEnableSection)
                continue; // with the zone maps

            if (curSection is ZoneAssignmentSection maps)
            {
                AddPartitionEnables(save, current, incoming, PartitionEnable.Enabled, read, send, ct);
                AddZoneMaps(save, maps, changed.Select(i => (i, maps.Merge(i, newSection.ExportItem(i)))).ToList(), read, send, ct);
                AddPartitionEnables(save, current, incoming, PartitionEnable.Disabled, read, send, ct);
                continue;
            }

            foreach (int i in changed)
                save.Add($"{curSection.DisplayName} {i}", null, () => WriteItemAsync(curSection, newSection, i, send, ct));
        }

        return save.RunAsync();
    }

    /// <summary>The partitions that <paramref name="incoming"/> enables, or those that it disables.</summary>
    private static void AddPartitionEnables(
        PanelSave save, PanelConfigurationState current, PanelConfigurationState incoming, PartitionEnable value,
        SendSectionRead read, SendSectionWrite send, CancellationToken ct)
    {
        var mask = current.PartitionEnables;
        var wanted = incoming.PartitionEnables;
        for (int i = 1; i <= Math.Min(mask.MaxItems, wanted.MaxItems); i++)
        {
            int item = i;
            if (wanted[item] == value && mask[item] != value)
                save.Add($"{mask.DisplayName} {item}", () => mask.CheckAsync(read, item, mask[item], ct),
                    () => mask.WriteAsync(send, item, value, ct), chained: true);
        }
    }

    /// <summary>
    /// Adds zones everywhere before it takes any off, so that a zone that moves is always on a partition. A map that
    /// both gains and loses zones is therefore written twice.
    /// </summary>
    private static void AddZoneMaps(
        PanelSave save, ZoneAssignmentSection maps, List<(int Partition, bool[] Zones)> changed,
        SendSectionRead read, SendSectionWrite send, CancellationToken ct)
    {
        var gains = new List<(int Partition, bool[] Zones, string Name)>();
        var losses = new List<(int Partition, bool[] Zones, string Name)>();
        foreach (var (partition, zones) in changed)
        {
            string name = $"{maps.DisplayName} {partition}";
            var held = maps.GetZones(partition);
            var both = held.Zip(zones, (a, b) => a || b).ToArray();
            bool gain = !both.SequenceEqual(held), loss = !both.SequenceEqual(zones);
            if (gain) gains.Add((partition, both, loss ? $"{name} (zones added)" : name));
            if (loss) losses.Add((partition, zones, gain ? $"{name} (zones taken off)" : name));
        }

        var isChecked = new HashSet<int>();
        foreach (var (partition, zones, name) in gains.Concat(losses))
        {
            var held = maps.GetZones(partition);
            save.Add(name,
                isChecked.Add(partition) ? () => maps.CheckAsync(read, partition, held, ct) : null,
                () => maps.WriteAsync(send, partition, zones, ct), chained: true);
        }
    }

    /// <summary>For the sections that send an item in one write: the item is held only once the panel has it.</summary>
    private static async Task<SectionResult> WriteItemAsync(
        IConfigSection current, IConfigSection incoming, int item, SendSectionWrite send, CancellationToken ct)
    {
        var result = await incoming.WriteItemAsync(send, item, ct);
        if (result.Success)
            current.ImportItem(item, incoming.ExportItem(item));
        return result;
    }
}
