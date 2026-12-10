using System;
using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Clips;
using ZweiAmSteuer.Core.Release;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Steam-Vorarbeit (10.12.2026): Build-Varianten (Plan 4.1), Wunschlisten-Link (4.10), Kamerafahrten (3.23).</summary>
public class ReleaseTests
{
    [Theory]
    [InlineData("demo", BuildVariant.Demo)]
    [InlineData(" DEMO ", BuildVariant.Demo)]
    [InlineData("friendspass", BuildVariant.FriendsPass)]
    [InlineData("freundespass", BuildVariant.FriendsPass)]
    [InlineData("voll", BuildVariant.Full)]
    [InlineData("", BuildVariant.Full)]
    [InlineData(null, BuildVariant.Full)]
    public void Variante_aus_Text(string? text, BuildVariant expected) => Assert.Equal(expected, BuildRules.Parse(text));

    [Fact]
    public void Kommandozeile_schlaegt_Feature_Tag()
    {
        Assert.Equal(BuildVariant.Full, BuildRules.Detect(Array.Empty<string>(), _ => false));
        Assert.Equal(BuildVariant.Demo, BuildRules.Detect(Array.Empty<string>(), f => f == "demo"));
        Assert.Equal(BuildVariant.FriendsPass, BuildRules.Detect(Array.Empty<string>(), f => f is "demo" or "friendspass"));
        Assert.Equal(BuildVariant.Full, BuildRules.Detect(new[] { "--variante=voll" }, f => f == "demo"));
        Assert.Equal(BuildVariant.Demo, BuildRules.Detect(new[] { "--smoke-test", "--variante=demo" }, _ => false));
    }

    [Fact]
    public void Demo_hat_ein_Biom_und_einen_Wagen()
    {
        var v = BuildVariant.Demo;
        Assert.Single(Biomes.Playable, b => BuildRules.AllowsBiome(v, b));
        Assert.Single(Vehicles.Playable, k => BuildRules.AllowsVehicle(v, k));
        Assert.Equal(BiomeId.Beach, BuildRules.Clamp(v, BiomeId.Volcano));
        Assert.Equal(VehicleKind.IceCreamTruck, BuildRules.Clamp(v, VehicleKind.DrivingSchool));
        Assert.True(BuildRules.AllowsMode(v, PlayMode.Couch));
        Assert.True(BuildRules.AllowsMode(v, PlayMode.OnlineHost));
        Assert.False(BuildRules.AllowsMode(v, PlayMode.Race));
        Assert.False(BuildRules.AllowsMode(v, PlayMode.Duel));
        Assert.True(BuildRules.SavesProgress(v));
        Assert.True(BuildRules.ShowsWishlist(v));
        Assert.Equal("demo", BuildRules.Slug(v));
    }

    [Fact]
    public void Vollversion_erlaubt_alles()
    {
        var v = BuildVariant.Full;
        Assert.All(Biomes.Playable, b => Assert.True(BuildRules.AllowsBiome(v, b)));
        Assert.All(Vehicles.Playable, k => Assert.True(BuildRules.AllowsVehicle(v, k)));
        Assert.All(Enum.GetValues<PlayMode>(), m => Assert.True(BuildRules.AllowsMode(v, m)));
        Assert.Equal(BiomeId.Volcano, BuildRules.Clamp(v, BiomeId.Volcano));
        Assert.False(BuildRules.ShowsWishlist(v));
        Assert.Equal("voll", BuildRules.Slug(v));
    }

    [Fact]
    public void Friends_Pass_tritt_nur_bei_und_speichert_nichts()
    {
        var v = BuildVariant.FriendsPass;
        Assert.Equal(new[] { PlayMode.OnlineJoin }, Enum.GetValues<PlayMode>().Where(m => BuildRules.AllowsMode(v, m)));
        Assert.False(BuildRules.SavesProgress(v));
        Assert.True(BuildRules.ShowsWishlist(v));
        // Inhalte kommen vom Host: Biome und Wagen sperrt der Pass nicht.
        Assert.True(BuildRules.AllowsBiome(v, BiomeId.Harbour));
        Assert.Equal("friendspass", BuildRules.Slug(v));
    }

    [Fact]
    public void Store_Link_erst_mit_App_ID()
    {
        Assert.Null(StoreLinks.StoreUrl(0));
        Assert.Null(StoreLinks.SteamClientUrl(0));
        Assert.Equal("https://store.steampowered.com/app/123/", StoreLinks.StoreUrl(123));
        Assert.Equal("steam://store/123", StoreLinks.SteamClientUrl(123));
        Assert.Null(StoreLinks.StoreUrl(StoreLinks.FullGameAppId)); // bis zum Partnerkonto
    }

    [Fact]
    public void Kamerafahrten_schauen_auf_den_Wagen()
    {
        var focus = new Vector3(10f, 0f, -5f);
        foreach (var move in CameraMoves.All)
            for (float t = 0f; t < 20f; t += 0.7f)
            {
                var pose = CameraMoves.Evaluate(move, t, focus, new Vector2(0f, -1f));
                Assert.True(pose.Position.Y > 0.3f, $"{move} unter dem Boden bei {t}");
                Assert.True(Vector3.Distance(pose.Position, pose.LookAt) > 2f, $"{move} zu nah bei {t}");
                Assert.True(Vector3.Distance(pose.LookAt, focus) < 8f, $"{move} schaut weg bei {t}");
                Assert.InRange(pose.Fov, 30f, 70f);
            }
    }

    [Fact]
    public void Kreisfahrt_haelt_Abstand_und_Kran_steigt()
    {
        var focus = Vector3.Zero;
        for (float t = 0f; t < 20f; t += 1f)
        {
            var p = CameraMoves.Evaluate(CameraMove.Orbit, t, focus, Vector2.UnitX).Position;
            Assert.Equal(CameraMoves.OrbitRadius, new Vector2(p.X, p.Z).Length(), 3);
        }
        float low = CameraMoves.Evaluate(CameraMove.Crane, 0.1f, focus, Vector2.UnitX).Position.Y;
        float high = CameraMoves.Evaluate(CameraMove.Crane, CameraMoves.CraneSeconds - 0.1f, focus, Vector2.UnitX).Position.Y;
        Assert.True(high > low + 20f);
        // Vorbeiflug: erst vor, dann hinter dem Wagen.
        var fwd = new Vector2(1f, 0f);
        Assert.True(CameraMoves.Evaluate(CameraMove.Flyby, 0.1f, focus, fwd).Position.X > 5f);
        Assert.True(CameraMoves.Evaluate(CameraMove.Flyby, CameraMoves.FlybySeconds - 0.1f, focus, fwd).Position.X < -5f);
        // Verfolger: hinter dem Wagen, tief.
        var chase = CameraMoves.Evaluate(CameraMove.Chase, 0f, focus, fwd).Position;
        Assert.True(chase.X < -5f && chase.Y < 3f);
        // Ohne Fahrtrichtung gilt -Z; von oben direkt über dem Wagen.
        Assert.True(CameraMoves.Evaluate(CameraMove.Chase, 0f, focus, Vector2.Zero).Position.Z > 5f);
        Assert.Equal(CameraMoves.TopDownHeight, CameraMoves.Evaluate(CameraMove.TopDown, 3f, focus, fwd).Position.Y, 3);
    }

    [Fact]
    public void Fahrten_im_Kreis_durchschalten()
    {
        var m = CameraMove.Free;
        for (int i = 0; i < CameraMoves.All.Length; i++) m = CameraMoves.Next(m);
        Assert.Equal(CameraMove.Free, m);
        Assert.Equal(CameraMove.Orbit, CameraMoves.Next(CameraMove.Free));
    }

    [Fact]
    public void Freie_Kamera_fliegt_und_bleibt_in_Grenzen()
    {
        var cam = new FreeCamera { Position = new Vector3(0f, 5f, 0f), Yaw = 0f, Pitch = 0f };
        cam.Step(new Vector2(0f, 1f), 0f, Vector2.Zero, fast: false, dt: 1f);
        Assert.Equal(-FreeCamera.Speed, cam.Position.Z, 3);
        cam.Step(new Vector2(1f, 0f), 0f, Vector2.Zero, fast: true, dt: 1f);
        Assert.Equal(FreeCamera.Speed * FreeCamera.FastFactor, cam.Position.X, 3);
        cam.Step(Vector2.Zero, -1f, Vector2.Zero, fast: true, dt: 10f);
        Assert.Equal(FreeCamera.MinHeight, cam.Position.Y, 3);
        cam.Step(Vector2.Zero, 0f, new Vector2(0f, -1f), fast: false, dt: 10f);
        Assert.Equal(FreeCamera.MinPitch, cam.Pitch, 3);
        // Rechts drehen: Blick wandert von -Z nach +X.
        var turn = new FreeCamera { Pitch = 0f };
        turn.Step(Vector2.Zero, 0f, new Vector2(1f, 0f), false, MathF.PI / 2f / FreeCamera.TurnSpeed);
        Assert.Equal(1f, turn.Forward.X, 3);
        turn.Zoom(-500f);
        Assert.Equal(FreeCamera.MinFov, turn.Fov);
        turn.Zoom(500f);
        Assert.Equal(FreeCamera.MaxFov, turn.Fov);
    }

    [Fact]
    public void Freie_Kamera_uebernimmt_Blick()
    {
        var cam = new FreeCamera();
        var dir = Vector3.Normalize(new Vector3(1f, -1f, -1f));
        cam.LookFrom(new Vector3(1f, 2f, 3f), dir, 50f);
        Assert.Equal(dir.X, cam.Forward.X, 3);
        Assert.Equal(dir.Y, cam.Forward.Y, 3);
        Assert.Equal(dir.Z, cam.Forward.Z, 3);
        Assert.Equal(50f, cam.Fov);
        cam.LookFrom(Vector3.Zero, Vector3.Zero, 200f);
        Assert.Equal(-1f, cam.Forward.Z, 3);
        Assert.Equal(FreeCamera.MaxFov, cam.Fov);
    }
}
