using System.IO.Compression;
using VrTableManager.Services;
using VrTableManager.Models;

namespace SmokeTest;

public class VpxCabinetTests : SmokeBase
{
    [Fact]
    public void CabinetParts()
    {
        var root = Smoke.NewRoot();

        byte[] fakePng =
        [
            0x89,
            0x50,
            0x4E,
            0x47,
            0x0D,
            0x0A,
            0x1A,
            0x0A,
            1,
            2,
            3,
            4,
            5,
            6,
            7,
            8,
            9,
            10,
        ];
        var fakeVpx = Path.Combine(root, "fake table.vpx");
        using (var cfb = OpenMcdf.RootStorage.Create(fakeVpx))
        {
            var gs = cfb.CreateStorage("GameStg");
            void Put(string name, byte[] bytes)
            {
                using var s = gs.CreateStream(name);
                s.Write(bytes, 0, bytes.Length);
            }
            Put(
                "GameData",
                [.. Rec("LEFT", I32(0)), .. Rec("IMAG", Str("ball")), .. Rec("TOPX", I32(0))]
            ); // names a ball texture, like some tables
            Put("Image0", ImageStream("ball", 128, 128, [9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9]));
            Put("Image1", ImageStream("Playfield_4K", 2048, 4096, fakePng));
            Put(
                "Image2",
                ImageStream("LightOverlay", 3000, 6000, [7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7])
            );
        }
        // x,y,z, nx,ny,nz, u,v
        float[] tri = [0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 1, 1, 0, 0, 1, 0, 0, 0, 1, 0, 1];
        var cabVpx = Path.Combine(root, "cabinet table.vpx");
        using (var cfb = OpenMcdf.RootStorage.Create(cabVpx))
        {
            var gs = cfb.CreateStorage("GameStg");
            void Put(string name, byte[] bytes)
            {
                using var s = gs.CreateStream(name);
                s.Write(bytes, 0, bytes.Length);
            }
            byte[] chrome =
            [
                .. Rec("TYPE", I32(1)),
                .. Rec("NAME", Str("Chrome")),
                .. Rec("ROUG", F32(0.9f)),
                .. Rec("BASE", I32(0x00C8D2DC)),
                .. Rec("ENDB", []),
            ];
            Put(
                "GameData",
                [
                    .. Rec("LEFT", F32(0)),
                    .. Rec("TOPX", F32(0)),
                    .. Rec("RGHT", F32(952)),
                    .. Rec("BOTM", F32(2162)),
                    .. Rec("MATR", chrome),
                ]
            );
            // Body: scaled ×2, translated 10 along x, then turned 90° about z, then placed at (100, 200, 0).
            Put(
                "GameItem0",
                Prim(
                    "PinCab_Cabinet",
                    tri,
                    [0, 1, 2],
                    compress: false,
                    pos: [100, 200, 0],
                    size: [2, 2, 2],
                    rotZ: 90,
                    traX: 10,
                    mat: "Chrome"
                )
            );
            Put(
                "GameItem1",
                Prim(
                    "PinCab_Legs",
                    tri,
                    [0, 1, 2],
                    compress: true,
                    pos: [100, 200, -1000],
                    size: [100, 100, 100]
                )
            );
            Put(
                "GameItem2",
                Prim(
                    "Bolt12",
                    tri,
                    [0, 1, 2],
                    compress: false,
                    pos: [400, 900, 10],
                    size: [5, 5, 5]
                )
            );
            Put(
                "GameItem3",
                Prim(
                    "VR_Room_Floor",
                    tri,
                    [0, 1, 2],
                    compress: false,
                    pos: [100, 200, -1100],
                    size: [300, 300, 1]
                )
            );
            Put(
                "GameItem4",
                Prim(
                    "PinCab_Glass",
                    tri,
                    [0, 1, 2],
                    compress: false,
                    pos: [100, 200, 50],
                    size: [50, 50, 1]
                )
            );
            Put(
                "GameItem5",
                Prim(
                    "PinCab_Backglass",
                    tri,
                    [0, 1, 2],
                    compress: false,
                    pos: [100, -100, 300],
                    size: [50, 50, 1]
                )
            );
        }
        var cab = VpxCabinet.Load(cabVpx, frontZ: 0.7f);
        Check(
            cab != null
                && cab.Parts.Select(p => p.Name)
                    .OrderBy(n => n)
                    .SequenceEqual(["PinCab_Backglass", "PinCab_Cabinet", "PinCab_Legs"]),
            "VR cabinet: cabinet parts read (raw and compressed meshes); playfield bolt, playfield glass and room floor left out, backglass kept: "
                + string.Join(", ", cab?.Parts.Select(p => p.Name) ?? [])
        );
        if (cab != null)
        {
            var body = cab.Parts.Single(p => p.Name == "PinCab_Cabinet");
            System.Numerics.Vector3 V(int i) =>
                new(body.Positions[i * 3], body.Positions[i * 3 + 1], body.Positions[i * 3 + 2]);
            var s = VpxCabinet.VpuToMetres;
            // VPX: (1,0,0)·2 + (10,0,0) → rotate 90° → (0,12) vs (0,10): +2 along VPX y = towards the player = VR +z.
            var e1 = V(1) - V(0);
            var e2 = V(2) - V(0);
            Check(
                Math.Abs(e1.X) < 1e-5
                    && Math.Abs(e1.Y) < 1e-5
                    && Math.Abs(e1.Z - 2 * s) < 1e-5
                    && Math.Abs(e2.X + 2 * s) < 1e-5
                    && Math.Abs(e2.Z) < 1e-5,
                $"VPX transform order (scale → translate → rotate → position) and axis mapping: e1={e1}, e2={e2}"
            );
            Check(body.Indices.SequenceEqual([0, 1, 2]), "triangle order kept as VPX has it");
            Check(
                Math.Abs(body.Normals[1] - 1) < 1e-5,
                "normals follow the axes (VPX up → VR up)"
            );
            Check(
                body.Material is { Name: "Chrome", IsMetal: true } m
                    && Math.Abs(m.Roughness - 0.9f) < 1e-6
                    && m.Rgb.R > 0.85f
                    && m.Rgb.B < 0.8f,
                "10.8-style nested material read (metal, roughness, colour 0x00BBGGRR)"
            );
            Check(
                Math.Abs(cab.Min.Y) < 1e-5
                    && Math.Abs(cab.Max.Z - 0.7f) < 1e-5
                    && Math.Abs(cab.Min.X + cab.Max.X) < 1e-5,
                "cabinet anchored: floor at 0, front edge at 0.7 m, centred across"
            );
        }
        File.WriteAllText(Path.Combine(root, "desktop only.vpx"), "not a compound file");

        // Leveling: back legs touch at z = -0.7, front legs 15 cm up at z = 0.6 → tipped by atan(0.15 / 1.3).
        {
            float[] legs = [0, 0, -0.7f, 0, 0.15f, 0.6f, 0, 1.0f, 0];
            var tilt = VpxCabinet.LevelingTilt([legs]);
            Check(
                MathF.Abs(tilt - MathF.Atan2(0.15f, 1.3f)) < 1e-4f,
                "leveling tilt from the lowest front and back points"
            );
            Check(
                VpxCabinet.LevelingTilt([
                    [0, 0, -0.7f, 0, 0, 0.6f],
                ]) == 0
                    && VpxCabinet.LevelingTilt([
                        [0, 0, -0.7f, 0, 0.6f, 0.6f],
                    ]) == 0,
                "no tilt for a level cabinet, nor an implausible one (no front legs)"
            );
        }
        Check(
            VpxCabinet.Load(Path.Combine(root, "desktop only.vpx")) == null
                && VpxCabinet.Load(fakeVpx) == null,
            "no VR cabinet (or a damaged file): null, so VPX cabinet geometry isn't available"
        );
        Check(
            VpxCabinet.LooksLikeCabinetPart("TAFCabLeft")
                && VpxCabinet.LooksLikeCabinetPart("TAFCabFront1")
                && VpxCabinet.LooksLikeCabinetPart("PinCab_Rails")
                && !VpxCabinet.LooksLikeCabinetPart("ZipCable")
                && !VpxCabinet.LooksLikeCabinetPart("Vocabulary")
                && !VpxCabinet.LooksLikeCabinetPart("TAFcabLeft"), // camel-case means a capital C
            "cabinet parts: camel-case Cab panels (AC/DC's TAFCabLeft) count, words that merely contain cab don't"
        );
    }

    [Fact]
    public void PartsHiddenInVr()
    {
        var root = Smoke.NewRoot();

        float[] tri = [0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 1, 1, 0, 0, 1, 0, 0, 0, 1, 0, 1];
        // Parts the script hides in VR, and side walls of a few big triangles.
        var vrHideVpx = Path.Combine(root, "vr hide table.vpx");
        using (var cfb = OpenMcdf.RootStorage.Create(vrHideVpx))
        {
            var gs = cfb.CreateStorage("GameStg");
            void Put(string name, byte[] bytes)
            {
                using var s = gs.CreateStream(name);
                s.Write(bytes, 0, bytes.Length);
            }
            var code = System.Text.Encoding.Latin1.GetBytes(
                string.Join(
                    "\r\n",
                    "Sub Options",
                    "  If RenderingMode = 2 or VRTest Then BM_Rails.visible = 0",
                    "  If RenderingMode = 2 Then",
                    "    BM_Rails_DT.visible = 0",
                    "    If NoLegs Then",
                    "      PinCab_Legs.visible = 0",
                    "    End If",
                    "  Else",
                    "    PinCab_Cabinet.visible = 0",
                    "  End If",
                    "End Sub"
                )
            );
            Put(
                "GameData",
                [
                    .. Rec("LEFT", F32(0)),
                    .. Rec("TOPX", F32(0)),
                    .. Rec("RGHT", F32(952)),
                    .. Rec("BOTM", F32(2162)),
                    .. Rec("CODE", []),
                    .. I32(code.Length),
                    .. code,
                ]
            );
            var item = 0;
            foreach (
                var name in new[] { "PinCab_Cabinet", "PinCab_Legs", "BM_Rails", "BM_Rails_DT" }
            )
            {
                Put(
                    $"GameItem{item++}",
                    Prim(
                        name,
                        tri,
                        [0, 1, 2],
                        compress: false,
                        pos: [100, 200, -200 * item],
                        size: [50, 50, 50]
                    )
                );
            }
            // A tapered side wall the length of the playfield (tall at the back, low at the front), and a post.
            float[] wall =
            [
                .. new float[] { 0, 0, 0, 1, 0, 0, 0, 0 },
                .. new float[] { 0, 0, 397, 1, 0, 0, 0, 0 },
                .. new float[] { 0, 2110, 20, 1, 0, 0, 0, 0 },
                .. new float[] { 0, 2110, 0, 1, 0, 0, 0, 0 },
            ];
            Put(
                $"GameItem{item++}",
                Prim(
                    "Primitive111",
                    wall,
                    [0, 1, 2, 0, 2, 3],
                    compress: false,
                    pos: [0, 0, 0],
                    size: [1, 1, 1],
                    image: "railleft"
                )
            );
            Put(
                $"GameItem{item}",
                Prim(
                    "Post",
                    tri,
                    [0, 1, 2],
                    compress: false,
                    pos: [400, 900, 20],
                    size: [20, 20, 20],
                    image: "post"
                )
            );
        }
        var vrHidden = VpxCabinet.Load(vrHideVpx)?.Parts.Select(p => p.Name).Order().ToList() ?? [];
        Check(
            vrHidden.SequenceEqual(["PinCab_Cabinet", "PinCab_Legs"]),
            "parts the script hides in VR are left out (not the Else branch's, or an option's): "
                + string.Join(", ", vrHidden)
        );
    }

}
