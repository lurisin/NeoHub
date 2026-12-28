using DSC.TLink.ITv2.Messages;
using NeoHub.Services.PanelConfiguration;
using NeoHub.Services.PanelConfiguration.Sections;

namespace NeoHub.Tests.Infrastructure;

/// <summary>
/// Installer sections [200] to [204] of a panel with 32 zones and 4 partitions: the partition mask and one zone map per
/// partition. They follow each other in memory, so a read of [200] with a count runs on into the zone map. Every other
/// section is unanswered. Requests go through the wire format.
/// </summary>
internal sealed class ProgrammingMemory
{
    private readonly byte[] _memory = new byte[1 + 4 * 4];

    public ProgrammingMemory(byte mask, params byte[] zoneMaps)
    {
        _memory[0] = mask;
        zoneMaps.CopyTo(_memory, 1);
    }

    public static PanelCapabilities Capabilities => new()
    {
        MaxZones = 32, MaxPartitions = 4, MaxUsers = 0, MaxFOBs = 0, MaxProxTags = 0, MaxOutputs = 0,
    };

    public byte Mask { get => _memory[0]; set => _memory[0] = value; }
    public byte[] ZoneMaps { get => _memory[1..]; set => value.CopyTo(_memory, 1); }

    /// <summary>Every write the panel got, as "section,subsection=byte", also the refused ones.</summary>
    public List<string> Writes { get; } = new();

    /// <summary>Refuses the writes it returns true for.</summary>
    public Func<SectionWrite, bool> Refuse { get; set; } = _ => false;

    /// <summary>Does not answer the reads it returns true for.</summary>
    public Func<SectionRead, bool> Unanswered { get; set; } = _ => false;

    public Task<SectionReadResponse?> Read(SectionRead request, CancellationToken ct)
    {
        var sent = new SectionRead { MessageBytes = request.MessageBytes };
        if (sent.SectionAddress[0] is < 200 or > 204 || Unanswered(sent))
            return Task.FromResult<SectionReadResponse?>(null);
        var answer = new SectionReadResponse
        {
            SectionAddress = sent.SectionAddress,
            Count = sent.Count,
            SectionData = _memory.Skip(Offset(sent.SectionAddress)).Take(sent.Count).ToArray(),
        };
        return Task.FromResult<SectionReadResponse?>(new SectionReadResponse { MessageBytes = answer.MessageBytes });
    }

    public Task<SectionResult> Write(SectionWrite request, CancellationToken ct)
    {
        var sent = new SectionWrite { MessageBytes = request.MessageBytes };
        var value = Assert.Single(sent.SectionData);
        Writes.Add($"{string.Join(",", sent.SectionAddress)}={value:X2}");
        if (Refuse(sent))
            return Task.FromResult(new SectionResult(false, "refused by the panel"));
        _memory[Offset(sent.SectionAddress)] = value;
        return Task.FromResult(new SectionResult(true));
    }

    public async Task<PanelConfigurationState> ReadConfigurationAsync()
    {
        var config = new PanelConfigurationState(Capabilities);
        foreach (var section in config.AllSections)
            await section.ReadAllAsync(Read, CancellationToken.None);
        return config;
    }

    /// <summary>What NeoHub holds after a read in which the panel answered nothing.</summary>
    public static PanelConfigurationState BlankConfiguration()
    {
        var config = new PanelConfigurationState(Capabilities);
        foreach (var section in config.AllSections)
            section.ReadAllAsync((_, _) => Task.FromResult<SectionReadResponse?>(null), CancellationToken.None).GetAwaiter().GetResult();
        return config;
    }

    private static int Offset(ushort[] address)
    {
        Assert.Equal(2, address.Length);
        Assert.InRange(address[1], 1, address[0] == 200 ? 1 : 4);
        return address[0] == 200 ? 0 : 1 + (address[0] - 201) * 4 + address[1] - 1;
    }
}
