using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using NeoHub.Services.PanelConfiguration;
using NeoHub.Services.Settings;

namespace NeoHub.Tests.Infrastructure;

/// <summary>Panel configuration files, as "Save to Server" and "Export File" write them.</summary>
internal static class SavedConfigFiles
{
    /// <summary>
    /// Written by the code of NeoHub 0.5.1 (24e2f03) for a panel with 32 zones and 4 partitions, partition mask 01 and
    /// zone map FF FF 1F 03 for partition 1; cut down to the two sections with bitmaps (<see cref="Neohub051"/> adds the others). "data" holds the bytes the
    /// panel sent; the zone lists and the Partition Enable values in "items" are the wrong ones 0.5.1 showed.
    /// </summary>
    private const string Neohub051Bitmaps = """
        {
          "formatVersion": "2.0",
          "exportedAtUtc": "2026-01-01T00:00:00Z",
          "capabilities": {
            "maxZones": 32,
            "maxPartitions": 4,
            "maxUsers": 0,
            "maxFOBs": 0,
            "maxProxTags": 0,
            "maxOutputs": 0
          },
          "sections": {
            "Partition Enable": {
              "data": "Af//Hw==",
              "items": {
                "1": "01 [0000 0001] Enabled",
                "2": "FF [1111 1111] 255",
                "3": "FF [1111 1111] 255",
                "4": "1F [0001 1111] 31"
              }
            },
            "Zone Assignment": {
              "data": "//8fAwAAAAAAAAAAAAAAAA==",
              "items": {
                "1": "FF[1111 1111] FF[1111 1111] 1F[0001 1111] 03[0000 0011] \u2192 Zones: 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 20, 21, 22, 23, 24, 31, 32",
                "2": "00[0000 0000] 00[0000 0000] 00[0000 0000] 00[0000 0000] \u2192 Zones: (none)",
                "3": "00[0000 0000] 00[0000 0000] 00[0000 0000] 00[0000 0000] \u2192 Zones: (none)",
                "4": "00[0000 0000] 00[0000 0000] 00[0000 0000] 00[0000 0000] \u2192 Zones: (none)"
              }
            }
          }
        }
        """;

    /// <summary>The file 0.5.1 wrote, with blank data for the other sections, after <paramref name="change"/> to its sections.</summary>
    public static byte[] Neohub051(Action<JsonObject>? change = null)
    {
        var root = JsonNode.Parse(Neohub051Bitmaps)!.AsObject();
        var sections = root["sections"]!.AsObject();
        foreach (var blank in ProgrammingMemory.BlankConfiguration().AllSections)
            if (!sections.ContainsKey(blank.DisplayName))
                sections[blank.DisplayName] = new JsonObject { ["data"] = Convert.ToBase64String(blank.Export()) };
        change?.Invoke(sections);
        return Encoding.UTF8.GetBytes(root.ToJsonString());
    }

    public static PanelConfigFileService Service() => new(new TempFolder(), NullLogger<PanelConfigFileService>.Instance);

    private sealed class TempFolder : ISettingsPersistenceService
    {
        public string PersistPath { get; } = Path.Combine(Path.GetTempPath(), "neohub-config-files-test");
        public object GetSettings(Type settingsType) => throw new NotSupportedException();
        public Task SaveSettingsAsync(Type settingsType, object settings) => throw new NotSupportedException();
    }
}
