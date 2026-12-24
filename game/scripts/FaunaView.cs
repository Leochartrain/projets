using Godot;
using SousBois.Sim;
using V2 = System.Numerics.Vector2; using V3 = System.Numerics.Vector3;
namespace SousBois;

/// <summary>Les bêtes à l'écran : la simulation décide, cette vue pose les corps, les robes de saison et l'entrée du terrier.</summary>
public sealed class FaunaView
{
    public readonly Fauna F; readonly List<(Mammal M, BeastView V)> _l = []; readonly List<BirdView> _birds = []; readonly Wind _wind; View _v; bool _on;
    public FaunaView(Node3D root, Fauna f, Wind wind)
    {
        F = f; _wind = wind; foreach (var b in f.Birds.Birds) _birds.Add(new(root, b)); foreach (var m in f.Mammals) _l.Add((m, new(root, m.Skin, m.Q))); root.AddChild(Burrow(f)); f.InView = p => _on && _v.Column(p.G() - new Vector3(0, .2f, 0), 1.2f, .8f);
        foreach (var (n, c) in Coats(f.Season)) { var s = BeastSkin.Get(n); foreach (var m in s.Mat) m.SetShaderParameter("coat", c); s.FurMat.SetShaderParameter("coat", c); }
    }
    /// <summary>Robes de saison : roux vif du chevreuil l'été, gris-brun l'hiver ; renard et sanglier plus sombres et plus fournis l'hiver.</summary>
    static IEnumerable<(string, Vector4)> Coats(Season s)
    {
        foreach (var n in new[] { "chevrette", "brocard" }) yield return (n, s switch { Season.Spring => new(.98f, .96f, .94f, .10f), Season.Summer => new(1.08f, .98f, .88f, 0), Season.Autumn => new(.80f, .82f, .86f, .55f), _ => new(.70f, .73f, .80f, .80f) });
        foreach (var n in new[] { "renarde", "laie" }) yield return (n, s switch { Season.Winter => new(.92f, .92f, .94f, .10f), Season.Autumn => new(.96f, .95f, .94f, .05f), _ => new(1, 1, 1, 0) });
    }
    public void Step(float dt, Walker? w, float still)
    {
        if (w != null) { var p = w.P; F.Walker = new() { Present = true, P = new(p.X, F.Relief.Height(p.X, p.Y) + w.Eye, p.Y), Speed = w.Speed, Low = w.Eye < 1.2f, Noise = F.StepNoise(new(p.X, p.Y), w.Speed, w.Eye < 1.2f), Still = still }; } F.Step(dt);
    }
    public void Sync(in View v, float zoom) { foreach (var b in _birds) b.Sync(v, zoom, _wind, F.Season == Season.Spring ? .15f : 0); _v = v; _on = true; F.Eye = v.P.N(); foreach (var (m, b) in _l) { var p = m.Pos.G(); float d = p.DistanceTo(v.P); b.Wet = F.Season == Season.Spring ? .22f : 0; b.Sync(v.P, !m.Gone && d < 150 && v.Column(p - new Vector3(0, .3f, 0), 1.6f, 1.2f)); } }

    /// <summary>Gueule du terrier : un conduit sombre qui s'enfonce dans le talus, bordé de terre fraîche et de racines.</summary>
    static MeshInstance3D Burrow(Fauna f)
    {
        var m = new MeshData(); var d = f.Den; var fw = Quadruped.Dir(d.Yaw); var right = new V2(-fw.Y, fw.X); const int n = 26, k = 9; float y0 = f.Relief.Height(d.Mouth.X, d.Mouth.Y);
        for (int j = 0; j <= k; j++)
        {
            float t = j / (float)k, z = .30f - t * 1.25f, r = j == 0 ? .30f : j == 1 ? .245f : .20f - .05f * t; float dark = MathF.Pow(1 - Relief.Smoothstep(.02f, .5f, t), 2);
            for (int i = 0; i <= n; i++) { float a = i * MathF.Tau / n, wob = 1 + .16f * (Noise.Fbm(MathF.Cos(a) * 1.7f + 5, MathF.Sin(a) * 1.7f + t * 3, 2, 31) - .5f) * 2; float x = MathF.Cos(a) * r * 1.08f * wob, y = MathF.Sin(a) * r * .92f * wob + .14f - t * .38f; var p = d.Mouth + right * x + fw * z; m.Add(new(p.X, y0 + y, p.Y), V3.Normalize(new(-MathF.Cos(a) * right.X, -MathF.Sin(a), -MathF.Cos(a) * right.Y)), new(right.X, 0, right.Y, 1), new(a / MathF.Tau * 2, t * 2.4f), new(dark, 0, 0, 1)); }
            if (j > 0) for (int i = 0; i < n; i++) { int q = j * (n + 1) + i, o = q - n - 1; m.Tri(o, q, o + 1); m.Tri(o + 1, q, q + 1); }
        }
        return new() { Mesh = Gfx.Mesh(m, Gfx.Mat("terrier", ("sol_c", GroundView.Colors), ("sol_n", GroundView.Normals))), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }
}
