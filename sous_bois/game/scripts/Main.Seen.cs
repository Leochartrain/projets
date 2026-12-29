using Godot;
using SousBois.Sim;
using V3 = System.Numerics.Vector3;
namespace SousBois;

/// <summary>Ce qu'un marcheur voit vraiment (--vus=9 --graine=4) : un tour du sentier en accéléré, chaque bête peinte d'une couleur pure et comptée à l'écran. Troncs, fougères et relief comptent donc exactement comme dans le jeu.</summary>
public sealed partial class Main
{
    sealed class Sight { public float Seen, Good, Far, At; public int Top; }
    void StartSeen()
    {
        const float Tick = .5f, Fov = 65; float end = F(Arg("vus")) * 60, s = Relief.Gate, halt = 0, next = 40, time = 0, look = 0, still = 0; var rnd = new Random((int)F(Arg("graine", "1")) * 13 + 5); var vp = GetViewport(); GetWindow().Mode = Window.ModeEnum.Windowed; GetWindow().Size = new(960, 540); vp.Msaa3D = Viewport.Msaa.Disabled; vp.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Disabled; vp.Scaling3DScale = 1; DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        _env.TonemapMode = Godot.Environment.ToneMapper.Linear; _env.AdjustmentEnabled = false; _env.FogEnabled = _env.VolumetricFogEnabled = _env.GlowEnabled = false; _cam.Fov = Fov; _snap = true;
        // une couleur pure par espèce : trois niveaux par composante, sans gris
        var kinds = Fauna.Mammals.Select(m => m.Skin).Distinct().ToArray(); byte[] lv = [0, 128, 255]; var tint = new List<(byte R, byte G, byte B)>(); foreach (var r in lv) foreach (var g in lv) foreach (var b in lv) if (Math.Max(r, Math.Max(g, b)) == 255 && Math.Min(r, Math.Min(g, b)) == 0) tint.Add((r, g, b)); tint = [.. tint.OrderBy(c => c.G > 0 && c.B == 0 ? 1 : 0)];
        for (int k = 0; k < kinds.Length; k++) { var skin = BeastSkin.Get(kinds[k]); var flat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Color.Color8(tint[k].R, tint[k].G, tint[k].B), DisableFog = true }; foreach (var m in skin.Mesh) m.SurfaceSetMaterial(0, flat); skin.Coat.SurfaceSetMaterial(0, flat); skin.Plume?.SurfaceSetMaterial(0, flat); }
        var bins = new (double Sum, int N)[8]; float[] cut = [0, .05f, .1f, .2f, .35f, .5f, .7f, 1.01f]; var tally = kinds.ToDictionary(k => k, _ => new Sight()); bool shot = false; int frames = 0; float tan = MathF.Tan(Mathf.DegToRad(Fov) / 2) * 1.9f; for (int i = 0; i < 1200; i++) Fauna.Step(.1f);
        _tool = _ =>
        {
            if (shot)
            {
                shot = false; frames++; var im = vp.GetTexture().GetImage(); im.Convert(Image.Format.Rgb8); var d = im.GetData(); int n = im.GetWidth() * im.GetHeight(); float unit = 1920f * 1080 / n; var c = new int[kinds.Length];
                for (int i = 0; i < n; i++) { byte r = d[i * 3], g = d[i * 3 + 1], b = d[i * 3 + 2]; if (Math.Max(r, Math.Max(g, b)) < 252 || Math.Min(r, Math.Min(g, b)) > 3) continue; for (int k = 0; k < c.Length; k++) if (Math.Abs(r - tint[k].R) < 4 && Math.Abs(g - tint[k].G) < 4 && Math.Abs(b - tint[k].B) < 4) { c[k]++; break; } }
                { var eye0 = _cam.GlobalPosition.N(); foreach (var m in Fauna.Mammals) if (!m.Gone && m.Skin is "chevrette" or "brocard" or "laie" or "renarde" or "cerf") { float l = V3.Distance(m.Pos, eye0); if (l is < 12 or > 75 || !_cam.IsPositionInFrustum((m.Pos + new V3(0, .4f, 0)).G())) continue; float big = m.Skin switch { "cerf" => 1.25f, "renarde" => .12f, "laie" => .45f, _ => .33f } * MathF.Pow(847 / l, 2), see = Fauna.Vista.Clear(m.Pos + new V3(0, m.Q.Leg * .85f, 0), eye0); int q = Array.FindLastIndex(cut, v => see >= v); bins[q].Sum += MathF.Min(1.5f, c[Array.IndexOf(kinds, m.Skin)] * unit / big); bins[q].N++; } }
                for (int k = 0; k < c.Length; k++) { int px = (int)(c[k] * unit); var q = tally[kinds[k]]; if (px >= 80) q.Seen += Tick; if (px >= 400) q.Good += Tick; if (px > q.Top) { q.Top = px; q.At = s; q.Far = Fauna.Mammals.Where(m => m.Skin == kinds[k] && !m.Gone).Select(m => V3.Distance(m.Pos, _cam.GlobalPosition.N())).DefaultIfEmpty().Min(); if (px >= 80) im.SavePng($"{Arg("vers", "D:/claude/Projets/sous_bois/captures/")}vu-{Season}-{Arg("graine", "1")}-{kinds[k]}.png"); } }
            }
            while (time < end)
            {
                for (float u = 0; u < Tick; u += .05f)
                {
                    float v = halt <= 0 ? 1.3f : 0; halt -= .05f; s += v * .05f; next -= v * .05f; still = v == 0 ? still + .05f : 0; if (next < 0) { next = 40 + 30 * rnd.NextSingle(); halt = 8 + 14 * rnd.NextSingle(); } var (p, dir) = Relief.OnTrail(s % Relief.TrailLength); _walker.P = new(p.X, p.Y); _walker.Speed = v; _walker.Eye = 1.66f; look = .62f * MathF.Sin(time * .38f) + .28f * MathF.Sin(time * .97f + 1); _walker.Yaw = MathF.Atan2(-dir.X, -dir.Y) + look; _fauna.Step(.05f, _walker, still); time += .05f;
                }
                _walker.Pitch = -.03f; _walker.Speed = 0; _walker.Place(0); var eye = _cam.GlobalPosition.N(); var f = -_cam.GlobalBasis.Z.N(); foreach (var m in Fauna.Mammals) { if (m.Gone) continue; var to = m.Pos - eye; float l = to.Length(); if (l < 95 && V3.Dot(to, f) > l / MathF.Sqrt(1 + tan * tan)) { shot = true; break; } } if (shot) return;
            }
            GD.Print($"VUS {Season} graine {Arg("graine", "1")} : un tour de {time / 60:0.0} min, {frames} images comptées"); foreach (var (k, q) in tally.OrderByDescending(p => p.Value.Seen)) GD.Print($"  {k,-12} visible {q.Seen,5:0.0} s, bien visible {q.Good,5:0.0} s, au mieux {q.Top,6} px2 à {q.Far:0} m (sentier {q.At % Relief.TrailLength:0} m)"); GD.Print("  calcul de vue -> part réellement visible : " + string.Join("  ", bins.Take(7).Select((b, i) => $"{cut[i]:0.00}+ {(b.N > 0 ? b.Sum / b.N : 0):0.00} ({b.N})"))); _tool = _ => { }; GetTree().Quit();
        };
    }
}
