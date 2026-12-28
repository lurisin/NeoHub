using DSC.TLink.ITv2.Messages;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NeoHub.Services.PanelConfiguration;
using NeoHub.Services.PanelConfiguration.Sections;
using NeoHub.Tests.Infrastructure;
using static NeoHub.Services.PanelConfiguration.Sections.PartitionEnable;

namespace NeoHub.Tests;

/// <summary>
/// More cases for writes of the partition mask [200][001], next to the upstream tests in
/// <see cref="PartitionEnableSectionTests"/>: a wrong byte here switches partitions on or off.
/// </summary>
public class PartitionEnableWriteTests
{
    private static async Task<PartitionEnableSection> ReadFrom(ProgrammingMemory panel)
    {
        var section = new PartitionEnableSection(ProgrammingMemory.Capabilities);
        await section.ReadAllAsync(panel.Read, CancellationToken.None);
        return section;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task After_a_failed_read_nothing_is_written(bool emptyAnswer)
    {
        var panel = new ProgrammingMemory(0x01);
        var section = new PartitionEnableSection(ProgrammingMemory.Capabilities);
        await section.ReadAllAsync((r, _) => Task.FromResult(emptyAnswer ? new SectionReadResponse { SectionAddress = r.SectionAddress } : null), CancellationToken.None);

        Assert.False((await section.WriteAsync(panel.Write, 2, Enabled, CancellationToken.None)).Success);

        Assert.Empty(panel.Writes);
    }

    [Fact]
    public async Task Bits_of_partitions_NeoHub_does_not_know_are_kept()
    {
        var panel = new ProgrammingMemory(0xA1);
        var section = await ReadFrom(panel);

        await section.WriteAsync(panel.Write, 2, Enabled, CancellationToken.None);
        await section.WriteAsync(panel.Write, 2, Disabled, CancellationToken.None);

        Assert.Equal(new[] { "200,1=A3", "200,1=A1" }, panel.Writes);
    }

    [Fact]
    public async Task A_refused_write_is_not_part_of_the_next_one()
    {
        var panel = new ProgrammingMemory(0x01) { Refuse = w => w.SectionData[0] == 0x03 };
        var section = await ReadFrom(panel);

        Assert.False((await section.WriteAsync(panel.Write, 2, Enabled, CancellationToken.None)).Success);
        Assert.Equal(Disabled, section[2]);
        Assert.True((await section.WriteAsync(panel.Write, 3, Enabled, CancellationToken.None)).Success);

        Assert.Equal(new[] { "200,1=03", "200,1=05" }, panel.Writes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(9)]
    public async Task A_partition_the_panel_does_not_have_is_refused(int partition)
    {
        var panel = new ProgrammingMemory(0x01);

        Assert.False((await (await ReadFrom(panel)).WriteAsync(panel.Write, partition, Enabled, CancellationToken.None)).Success);

        Assert.Empty(panel.Writes);
    }

    [Fact]
    public async Task A_checked_write_is_sent_only_while_the_panel_has_the_mask_that_was_read()
    {
        var panel = new ProgrammingMemory(0x01);
        var section = await ReadFrom(panel);
        Task<SectionResult> Enable(PartitionEnableSection s, int partition, SendSectionRead? read = null) =>
            s.WriteCheckedAsync(read ?? panel.Read, panel.Write, partition, Disabled, Enabled, CancellationToken.None);

        Assert.True((await Enable(section, 2)).Success);
        Assert.True((await Enable(section, 3)).Success);
        Assert.Equal(new[] { "200,1=03", "200,1=07" }, panel.Writes);

        Assert.False((await Enable(section, 4, (_, _) => Task.FromResult<SectionReadResponse?>(null))).Success);
        Assert.False((await Enable(new PartitionEnableSection(ProgrammingMemory.Capabilities), 4)).Success);
        panel.Mask = 0x05;
        Assert.False((await Enable(section, 4)).Success);
        Assert.Equal(2, panel.Writes.Count);
    }

    /// <summary>
    /// Through the real service and session mediator: a write that the panel interface refuses with a NACK is a failed
    /// write, so the page does not say "saved" and the next write does not carry the refused bit.
    /// </summary>
    [Fact]
    public async Task A_write_refused_with_a_NACK_has_failed()
    {
        await using var host = await TestHost.StartAsync();
        var panel = new FakePanel();
        _ = host.Connect(host.NewSession(panel, "A"));
        Assert.True(await TestHost.WaitUntil(() => host.State.GetSession(TestHost.SessionId)?.IsInitialized == true));
        var service = new PanelConfigurationService(
            host.Services.GetRequiredService<IMediator>(), host.State, NullLogger<PanelConfigurationService>.Instance);
        var send = service.CreateWriteDelegate(TestHost.SessionId);
        var section = await ReadFrom(new ProgrammingMemory(0x01));

        panel.NackCodes[typeof(SectionWrite)] = 16;
        var refused = await section.WriteAsync(send, 2, Enabled, CancellationToken.None);
        Assert.False(refused.Success);
        Assert.Contains("NACK", refused.ErrorMessage);
        Assert.Equal(Disabled, section[2]);

        panel.NackCodes.Clear();
        Assert.True((await section.WriteAsync(send, 3, Enabled, CancellationToken.None)).Success);
        Assert.Equal(new byte[] { 0x03, 0x05 }, panel.ReceivedOf<SectionWrite>().Select(w => w.SectionData.Single()));
    }
}
