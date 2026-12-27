using VrTableManager.Services;

namespace SmokeTest;

public class PlayStatsTests : SmokeBase
{
    [Fact]
    public async Task FavouritesAndPlayStats()
    {
        var root = Smoke.NewRoot();

        // ---- Favourites and play stats ----
        {
            var sp = Path.Combine(root, "stats", "play-stats.json");
            var tA = Path.Combine(root, "A.vpx");
            var tB = Path.Combine(root, "B.vpx");
            var tC = Path.Combine(root, "C.vpx");
            PlayStats.Mutate(
                s =>
                {
                    s.RecordPlay(tA, DateTime.Now.AddHours(-3));
                    s.RecordPlay(tA, DateTime.Now.AddHours(-2));
                    s.RecordPlay(tB, DateTime.Now.AddHours(-1));
                    s.SetFavourite(tC, true);
                },
                sp
            );
            var st = PlayStats.Load(sp);
            Check(
                st.MostPlayed().SequenceEqual([tA, tB])
                    && st.Recent().SequenceEqual([tB, tA])
                    && st.Favourites().SequenceEqual([tC]),
                "most played / recently played / favourites"
            );
            Check(st.IsFavourite(tC.ToUpperInvariant()), "table paths compare case-insensitively");

            // Several processes counting at once mustn't lose plays.
            await Task.WhenAll(
                Enumerable
                    .Range(0, 20)
                    .Select(_ =>
                        Task.Run(() => PlayStats.Mutate(s => s.RecordPlay(tB, DateTime.Now), sp))
                    )
            );
            Check(
                PlayStats.Load(sp).PlaysOf(tB) == 21,
                "concurrent play counting loses nothing (21 plays)"
            );
            PlayStats.Mutate(s => s.AddTime(tB, TimeSpan.FromMinutes(90)), sp);
            Check(Math.Abs(PlayStats.Load(sp).MinutesOf(tB) - 90) < 0.01, "time played adds up");

            // Favourites and recents from the old separate frontend are carried into My Tables once.
            var legacyDir = Path.Combine(root, "legacy");
            Directory.CreateDirectory(legacyDir);
            var legacy = Path.Combine(legacyDir, "lobby-state.json");
            File.WriteAllText(
                legacy,
                $$"""{"Favourites":[{{JsonEsc(tA)}}],"Recent":[{{JsonEsc(tB)}},{{JsonEsc(tA)}}],"Filter":"Favourites","View":"wall"}"""
            );
            PlayStats.MigrateLegacyLobbyState(legacy);
            var migrated = PlayStats.Load(PlayStats.PathBeside(legacy));
            Check(
                migrated.IsFavourite(tA)
                    && migrated.Recent().SequenceEqual([tB, tA])
                    && !File.Exists(legacy),
                "old favourites and recent plays are migrated into My Tables; obsolete frontend state is removed"
            );

            Check(
                TableNavigation.Filters.Contains("Most played") && !TableNavigation.Filters.Contains("VPX"),
                "built-in table filters include Most played but not a redundant engine filter"
            );
        }
    }
}
