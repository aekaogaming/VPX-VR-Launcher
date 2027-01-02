using VrTableManager.Models;
using VrTableManager.Services;

namespace SmokeTest;

public class CatalogTests : SmokeBase
{
    [Fact]
    public void CatalogLoads()
    {
        var games = Smoke.Games;
        var vrGames = games
            .Where(g => g.TableFiles!.Any(t => VpsCatalog.IsVpx(t) && VpsCatalog.IsVrReady(t)))
            .ToList();
        Console.WriteLine(
            $"catalog: {games.Count} VPX games with supported tables, {vrGames.Count} VPX VR-ready"
        );
        Check(games.Count > 500, "catalog loads");
        Check(vrGames.Count > 50, "VR filter finds tables");
        Check(
            VpsCatalog.HasSupportedTables(
                new VpsGame { TableFiles = [new VpsTableFile { TableFormat = "VPX" }] }
            )
                && !VpsCatalog.HasSupportedTables(
                    new VpsGame { TableFiles = [new VpsTableFile { TableFormat = "FP" }] }
                ),
            "catalog exposes VPX table files only"
        );
        Check(
            VpsCatalog.IsRelevantForLookup(
                new VpsGame { PupPackFiles = [new VpsFile { Id = "matrix-pup" }] }
            )
                && !VpsCatalog.IsRelevantForLookup(new VpsGame { Name = "unrelated empty record" }),
            "PuP-only sibling records are retained for add-on matching without admitting empty records"
        );
        Check(
            PupPacks.HasCatalogSource(
                new VpsGame
                {
                    TableFiles =
                    [
                        new VpsTableFile
                        {
                            TableFormat = "VPX",
                            Features = [PupPacks.BundledFeature],
                        },
                    ],
                }
            ),
            "a VPX table tagged incl. PuP shows availability even when its download link cannot be resolved"
        );
    }
}
