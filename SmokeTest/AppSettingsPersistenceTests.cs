using System.Text.Json;
using VrTableManager.Services;

public class AppSettingsPersistenceTests
{
    [Fact]
    public void RemovedFeatureSettingsAreIgnoredWhenLoadingAndNotWritten()
    {
        const string oldSettings = """
            {
              "FpDir": "C:\\FuturePinball",
              "FuturePinballGamepadBindings": { "profile": { "button": 1 } },
              "UevrDir": "C:\\UEVR",
              "ZenRuntime": "OpenVR",
              "ShowLobbyVideoTip": false,
              "LobbyWaitsForTable": false,
              "LobbyCabinetMode": true,
              "LobbyDof": true,
              "LobbyGenericCabinetTables": [ "C:\\Tables\\Example" ],
              "CabinetUsesVpxFrontend": true,
              "ManagerExe": "C:\\Old\\VrTableManager.exe",
              "AutoVrRoom": true,
              "OfferTableFixes": true,
              "DmdFixDeclined": [ "C:\\Tables\\Example.vpx" ]
            }
            """;

        var settings = JsonSerializer.Deserialize<AppSettings>(oldSettings)!;

        Assert.False(settings.AutoVrRoom);
        Assert.False(settings.OfferTableFixes);

        var saved = JsonSerializer.Serialize(settings);
        foreach (var key in new[]
        {
            "FpDir", "FuturePinballGamepadBindings", "UevrDir", "ZenRuntime",
            "ShowLobbyVideoTip", "LobbyWaitsForTable", "LobbyCabinetMode", "LobbyDof",
            "LobbyGenericCabinetTables", "CabinetUsesVpxFrontend", "ManagerExe",
            "AutoVrRoom", "OfferTableFixes", "DmdFixDeclined"
        })
        {
            Assert.DoesNotContain("\"" + key + "\"", saved);
        }

        Assert.Contains("\"VpxDir\"", saved);
        Assert.Contains("\"TablesDir\"", saved);
        Assert.Contains("\"UseVrGraphics\"", saved);
        Assert.Contains("\"VrTableXOffsetCm\"", saved);
    }
}
