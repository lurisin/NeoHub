using NeoHub.Services.PanelConfiguration.Sections;

namespace NeoHub.Services.PanelConfiguration;

/// <summary>Writes the differences between a loaded configuration file and the panel's configuration to the panel.</summary>
internal static class PanelConfigDiffWriter
{
    /// <summary>
    /// Writes each item of <paramref name="incoming"/> that differs from <paramref name="current"/>, which then holds
    /// what the panel accepted, also of an item that was refused or accepted only in part. So the page does not show a
    /// refused change as done, and another attempt, or loading a backup, finds the difference. All of it is checked
    /// first (<see cref="PanelSave"/>): the panel must have the values that the list of changes showed.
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
                AddZoneMaps(save, current, maps, changed.Select(i => (i, maps.Merge(i, newSection.ExportItem(i)))).ToList(), read, send, ct);
                AddPartitionEnables(save, current, incoming, PartitionEnable.Disabled, read, send, ct);
                continue;
            }

            foreach (int i in changed)
                save.Add($"{curSection.DisplayName} {i}", () => curSection.CheckItemAsync(read, i, ct), () => WriteItemAsync(curSection, newSection, i, send, ct));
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
                save.Add($"{mask.DisplayName} {item}", () => mask.CheckItemAsync(read, item, ct),
                    () => mask.WriteAsync(send, item, value, ct), chained: true);
        }
    }

    /// <summary>
    /// Adds zones everywhere before it takes any off, so that a zone that moves is always on a partition. A map that
    /// both gains and loses zones is therefore written twice. When zones are taken off, the other partitions and the
    /// partition mask are checked too: such a zone must still be on the partition it has left, and that one enabled.
    /// </summary>
    private static void AddZoneMaps(
        PanelSave save, PanelConfigurationState current, ZoneAssignmentSection maps, List<(int Partition, bool[] Zones)> changed,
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

        var takenOff = losses.SelectMany(l => maps.GetZones(l.Partition).Select((on, z) => on && !l.Zones[z] ? z + 1 : 0))
            .Where(zone => zone > 0).ToList();
        foreach (int other in Enumerable.Range(1, maps.MaxItems).Except(changed.Select(c => c.Partition)))
            save.AddCheck($"{maps.DisplayName} {other}", () => maps.CheckAsync(read, other, maps.GetZones(other), ct, takenOff));
        if (takenOff.Count > 0)
            save.AddCheck("Partitions", () => current.PartitionEnables.CheckItemAsync(read, 1, ct));

        var isChecked = new HashSet<int>();
        foreach (var (partition, zones, name) in gains.Concat(losses))
        {
            save.Add(name,
                isChecked.Add(partition) ? () => maps.CheckItemAsync(read, partition, ct) : null,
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
