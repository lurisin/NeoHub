using DSC.TLink.ITv2.Messages;

namespace NeoHub.Services.PanelConfiguration.Sections;

/// <summary>
/// Partition-to-zone assignments from installer programming sections [201+].
/// Address: [201 + partition - 1][byteIdx] — bitmap encoding.
/// This section does not extend <see cref="SectionGroup{T}"/> because
/// its 2D bitmap structure and multi-read-per-item addressing are unique.
/// </summary>
public class ZoneAssignmentSection : IConfigSection
{
    private readonly PanelCapabilities _capabilities;
    // [partition, zone] both 0-indexed. Always sized MaxPartitions x MaxZones, so every method
    // works before the first read; all false means nothing assigned.
    private bool[,] _assignments;

    public string DisplayName => "Zone Assignment";
    public bool IsSupported => true;
    public int MaxItems => _capabilities.MaxPartitions;
    public int MinBytesPerItem => 1; // read byte by byte

    /// <summary>
    /// Raw assignment matrix. _assignments[partitionIndex, zoneIndex] where both are 0-indexed.
    /// </summary>
    public bool[,] Values => _assignments;

    /// <summary>
    /// Snapshot of zone assignments grouped by partition, 1-indexed.
    /// Each entry contains the partition number and the list of assigned zone numbers.
    /// </summary>
    public IReadOnlyList<(int Partition, int[] Zones)> Items
    {
        get
        {
            var assignments = _assignments;
            int partitions = assignments.GetLength(0);
            int zones = assignments.GetLength(1);

            var result = new List<(int Partition, int[] Zones)>();
            for (int p = 0; p < partitions; p++)
            {
                var assignedZones = new List<int>();
                for (int z = 0; z < zones; z++)
                {
                    if (assignments[p, z])
                        assignedZones.Add(z + 1);
                }
                if (assignedZones.Count > 0)
                    result.Add((p + 1, assignedZones.ToArray()));
            }
            return result;
        }
    }

    public ZoneAssignmentSection(PanelCapabilities capabilities)
    {
        _capabilities = capabilities;
        _assignments = new bool[capabilities.MaxPartitions, capabilities.MaxZones];
    }

    /// <summary>Formats the section address for a given partition (1-indexed).</summary>
    public string FormatAddress(int partition) => $"[{200 + partition:D3}]";

    public async Task ReadAllAsync(SendSectionRead send, CancellationToken ct)
    {
        int maxZones = _capabilities.MaxZones;
        int maxPartitions = _capabilities.MaxPartitions;
        int bytesPerPartition = (maxZones + 7) / 8;

        _assignments = new bool[maxPartitions, maxZones];

        for (int partition = 1; partition <= maxPartitions; partition++)
        {
            var data = new byte[bytesPerPartition];

            for (int byteIdx = 0; byteIdx < bytesPerPartition; byteIdx++)
            {
                var response = await send(
                    new SectionRead
                    {
                        SectionAddress = [(ushort)(200 + partition), (ushort)(1 + byteIdx)]
                    }, ct);

                if (response?.SectionData is { Length: >= 1 })
                    data[byteIdx] = response.SectionData[0];
            }

            DecodeBitmap(data, partition - 1, maxZones);
        }
    }

    public async Task ReadAsync(SendSectionRead send, int partition, CancellationToken ct)
    {
        int bytesPerPartition = (_capabilities.MaxZones + 7) / 8;
        var data = new byte[bytesPerPartition];

        for (int byteIdx = 0; byteIdx < bytesPerPartition; byteIdx++)
        {
            var response = await send(
                new SectionRead
                {
                    SectionAddress = [(ushort)(200 + partition), (ushort)(1 + byteIdx)]
                }, ct);

            if (response?.SectionData is { Length: >= 1 })
                data[byteIdx] = response.SectionData[0];
        }

        DecodeBitmap(data, partition - 1, _capabilities.MaxZones);
    }

    public async Task<SectionResult> WriteAsync(SendSectionWrite send, int partition, bool[] zones, CancellationToken ct)
    {
        int maxZones = _capabilities.MaxZones;
        var data = EncodeZones(zones, maxZones);
        int partIndex = partition - 1;

        for (int byteIdx = 0; byteIdx < data.Length; byteIdx++)
        {
            var result = await send(
                new SectionWrite
                {
                    SectionAddress = [(ushort)(200 + partition), (ushort)(1 + byteIdx)],
                    SectionData = [data[byteIdx]]
                }, ct);

            if (!result.Success)
                return result;

            // Byte by byte: when a later one is refused, the panel already has this one.
            for (int z = byteIdx * 8; z < Math.Min(byteIdx * 8 + 8, maxZones); z++)
            {
                if (partIndex < _assignments.GetLength(0) && z < _assignments.GetLength(1))
                    _assignments[partIndex, z] = (data[byteIdx] & ZoneBitMask(z % 8)) != 0;
            }
        }

        return new(true);
    }

    /// <summary>
    /// Null when the panel has the zone map the user started from, <paramref name="shown"/>, else the refusal of the
    /// write (see <see cref="PanelValueCheck"/>). With <paramref name="zones"/> (1-indexed), only the bytes with these
    /// zones are read.
    /// </summary>
    public async Task<SectionResult?> CheckAsync(
        SendSectionRead read, int partition, bool[] shown, CancellationToken ct, IEnumerable<int>? zones = null)
    {
        var shownBytes = EncodeZones(shown, _capabilities.MaxZones);
        foreach (int byteIdx in zones?.Select(z => (z - 1) / 8).Distinct() ?? Enumerable.Range(0, shownBytes.Length))
        {
            byte expected = shownBytes[byteIdx];
            var refusal = await PanelValueCheck.CheckAsync(read, [(ushort)(200 + partition), (ushort)(1 + byteIdx)], 1,
                data => data[0] == expected, $"{DisplayName} {FormatAddress(partition)}", ct);
            if (refusal is not null)
                return refusal;
        }

        return null;
    }

    public Task<SectionResult?> CheckItemAsync(SendSectionRead read, int item, CancellationToken ct)
        => CheckAsync(read, item, GetZones(item), ct);

    /// <summary>The zones of a partition (1-indexed) as they are held here; index 0 = zone 1.</summary>
    public bool[] GetZones(int partition)
    {
        var zones = new bool[_capabilities.MaxZones];
        for (int z = 0; z < zones.Length; z++)
            zones[z] = _assignments[partition - 1, z];
        return zones;
    }

    /// <summary>The zones (1-indexed) that are on only one of two maps.</summary>
    public static IEnumerable<int> Differences(bool[] a, bool[] b) =>
        Enumerable.Range(1, a.Length).Where(zone => a[zone - 1] != b[zone - 1]);

    /// <summary>The zones of a partition with a bitmap from a file put over them. Zones it does not reach stay as they are.</summary>
    public bool[] Merge(int partition, byte[] bitmap) =>
        GetZones(partition).Select((on, z) => z / 8 < bitmap.Length ? (bitmap[z / 8] & ZoneBitMask(z % 8)) != 0 : on).ToArray();

    /// <summary>Exports all assignment data as a contiguous bitmap buffer (partition-major).</summary>
    public byte[] Export()
    {
        int maxPartitions = _capabilities.MaxPartitions;
        int maxZones = _capabilities.MaxZones;
        int bytesPerPartition = (maxZones + 7) / 8;
        var data = new byte[maxPartitions * bytesPerPartition];

        for (int p = 0; p < maxPartitions; p++)
        {
            var bitmap = EncodeBitmap(p, maxZones);
            Buffer.BlockCopy(bitmap, 0, data, p * bytesPerPartition, bytesPerPartition);
        }

        return data;
    }

    /// <summary>Imports assignment data from a contiguous bitmap buffer (partition-major).</summary>
    public void Import(byte[] data)
    {
        int maxPartitions = _capabilities.MaxPartitions;
        int maxZones = _capabilities.MaxZones;
        int bytesPerPartition = (maxZones + 7) / 8;

        _assignments = new bool[maxPartitions, maxZones];

        for (int p = 0; p < maxPartitions; p++)
        {
            var partitionData = new byte[bytesPerPartition];
            int offset = p * bytesPerPartition;
            if (offset + bytesPerPartition <= data.Length)
                Buffer.BlockCopy(data, offset, partitionData, 0, bytesPerPartition);
            DecodeBitmap(partitionData, p, maxZones);
        }
    }

    /// <summary>Exports a single partition's assignment bitmap (1-indexed).</summary>
    public byte[] ExportItem(int item) => EncodeBitmap(item - 1, _capabilities.MaxZones);

    /// <summary>Imports a single partition's assignment bitmap (1-indexed).</summary>
    public void ImportItem(int item, byte[] data)
    {
        DecodeBitmap(data, item - 1, _capabilities.MaxZones);
    }

    /// <summary>Returns a human-readable list of assigned zone numbers for a partition (1-indexed),
    /// preceded by the raw bitmap bytes shown as nibble-grouped bitfields.</summary>
    public string FormatItemValue(int item)
    {
        var bitmap = EncodeBitmap(item - 1, _capabilities.MaxZones);
        var bitmapStr = string.Join(" ", bitmap.Select(b =>
        {
            var bits = Convert.ToString(b, 2).PadLeft(8, '0');
            return $"{b:X2}[{bits[..4]} {bits[4..]}]";
        }));

        var zones = new List<int>();
        for (int z = 0; z < _capabilities.MaxZones; z++)
            if (item - 1 < _assignments.GetLength(0) && _assignments[item - 1, z])
                zones.Add(z + 1);

        var zoneStr = zones.Count > 0 ? string.Join(", ", zones) : "(none)";
        return $"{bitmapStr} → Zones: {zoneStr}";
    }

    /// <summary>Writes the current in-memory assignment for a single partition to the panel (1-indexed).</summary>
    public async Task<SectionResult> WriteItemAsync(SendSectionWrite send, int item, CancellationToken ct)
    {
        return await WriteAsync(send, item, GetZones(item), ct);
    }

    private void DecodeBitmap(byte[] data, int partitionIndex, int maxZones)
    {
        for (int byteIndex = 0; byteIndex < data.Length; byteIndex++)
        {
            byte bitmap = data[byteIndex];
            for (int bit = 0; bit < 8; bit++)
            {
                int zoneIndex = byteIndex * 8 + bit;
                if (zoneIndex >= maxZones) return;

                _assignments[partitionIndex, zoneIndex] = (bitmap & ZoneBitMask(bit)) != 0;
            }
        }
    }

    private byte[] EncodeBitmap(int partitionIndex, int maxZones)
    {
        var zones = new bool[maxZones];
        for (int z = 0; z < maxZones; z++)
            zones[z] = _assignments[partitionIndex, z];
        return EncodeZones(zones, maxZones);
    }

    /// <summary>
    /// Encodes zone flags (index 0 = zone 1) into the panel's bitmap layout.
    /// Shared by <see cref="EncodeBitmap"/> and <see cref="WriteAsync"/> so reads and writes cannot disagree.
    /// </summary>
    private static byte[] EncodeZones(bool[] zones, int maxZones)
    {
        int bytesPerPartition = (maxZones + 7) / 8;
        var data = new byte[bytesPerPartition];

        for (int byteIndex = 0; byteIndex < bytesPerPartition; byteIndex++)
        {
            byte bitmap = 0;
            for (int bit = 0; bit < 8; bit++)
            {
                int zoneIndex = byteIndex * 8 + bit;
                if (zoneIndex < maxZones && zoneIndex < zones.Length && zones[zoneIndex])
                    bitmap |= ZoneBitMask(bit);
            }
            data[byteIndex] = bitmap;
        }

        return data;
    }

    /// <summary>
    /// Bitmaps in sections [201]+ are LSB-first: bit 0 (0x01) of subsection 001 is zone 1,
    /// bit 7 (0x80) is zone 8, bit 0 of subsection 002 is zone 9 (issue #56).
    /// Confirmed with the OEM DLS software: unassigning zone 8 clears 0x80 of the first byte.
    /// </summary>
    private static byte ZoneBitMask(int bit) => (byte)(1 << bit);
}
