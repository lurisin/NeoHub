using NeoHub.Services.PanelConfiguration.Sections;

namespace NeoHub.Services.PanelConfiguration;

/// <summary>
/// The partitions as they are held when this is created: which ones are enabled, and the zones of each. A window that
/// changes the partitions of a zone creates it when it opens, so that a save can tell whether the rest is still as the
/// user saw it. The zone could otherwise end on no partition, or only on a disabled one, although the window showed an
/// enabled one.
/// </summary>
internal sealed class ShownPartitions(PanelConfigurationState config)
{
    private readonly PartitionEnable[] _enables = config.PartitionEnables.Values.ToArray();
    private readonly bool[][] _zones =
        Enumerable.Range(1, config.ZoneAssignments.MaxItems).Select(config.ZoneAssignments.GetZones).ToArray();

    /// <summary>
    /// Adds the checks for a save that changes the partitions of <paramref name="zones"/> (1-indexed): these zones in
    /// the maps that the save does not write, and the partition mask. The maps in <paramref name="written"/> have a
    /// check of their own.
    /// </summary>
    public void AddChecks(
        PanelSave save, SendSectionRead read, IReadOnlyCollection<int> zones, IEnumerable<int> written, CancellationToken ct)
    {
        var maps = config.ZoneAssignments;
        foreach (int partition in Enumerable.Range(1, _zones.Length).Except(written))
        {
            var shown = maps.GetZones(partition);
            foreach (int zone in zones)
                shown[zone - 1] = _zones[partition - 1][zone - 1];
            save.AddCheck($"Partition {partition}", () => maps.CheckAsync(read, partition, shown, ct, zones));
        }

        // The panel is compared with the mask held now, which another window may have changed.
        save.AddCheck("Partitions", () => _enables.AsSpan().SequenceEqual(config.PartitionEnables.Values.ToArray())
            ? config.PartitionEnables.CheckItemAsync(read, 1, ct)
            : Task.FromResult<SectionResult?>(PanelValueCheck.Changed("Partition Enable [200]")));
    }
}
