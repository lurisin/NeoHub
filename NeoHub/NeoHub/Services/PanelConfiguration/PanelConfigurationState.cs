using NeoHub.Services.PanelConfiguration.Sections;

namespace NeoHub.Services.PanelConfiguration;

/// <summary>
/// Holds all installer configuration data read from the panel via SectionRead.
/// One instance per session, stored on SessionState.Configuration.
/// Null on SessionState until a config read is explicitly triggered by the user.
/// </summary>
public class PanelConfigurationState
{
    public PanelCapabilities Capabilities { get; }

    public ZoneDefinitionSection ZoneDefinitions { get; }
    public ZoneAttributeSection ZoneAttributes { get; }
    public ZoneEventReportingSection ZoneEventReporting { get; }
    public ZoneLabelSection ZoneLabels { get; }
    public ZoneAssignmentSection ZoneAssignments { get; }
    public PartitionLabelSection PartitionLabels { get; }
    public PartitionEnableSection PartitionEnables { get; }

    /// <summary>All sections in read order, for generic iteration (read, export, import).</summary>
    public IReadOnlyList<IConfigSection> AllSections { get; }

    public DateTime? LastReadAt { get; set; }

    /// <summary>
    /// Sections with values the panel did not answer. Those values are held as zero or blank, which is not what the
    /// panel has, so the page says so and the configuration is not saved to a file.
    /// </summary>
    public List<string> UnreadSections { get; } = [];

    /// <summary>
    /// Set, with the reason, when the values here are not the panel's or may not be: a previewed file, or a write that
    /// the panel did not confirm. Nothing is written from them and they are not saved to a file; reading the panel
    /// replaces this object.
    /// </summary>
    public string? NotFromPanel { get; set; }

    public PanelConfigurationState(PanelCapabilities capabilities)
    {
        Capabilities = capabilities;
        ZoneDefinitions = new(capabilities);
        ZoneAttributes = new(capabilities);
        ZoneEventReporting = new(capabilities);
        ZoneLabels = new(capabilities);
        ZoneAssignments = new(capabilities);
        PartitionLabels = new(capabilities);
        PartitionEnables = new(capabilities);

        AllSections =
        [
            ZoneDefinitions,
            ZoneAttributes,
            ZoneEventReporting,
            PartitionEnables,
            ZoneAssignments,
            ZoneLabels,
            PartitionLabels,
        ];
    }
}
