using Godot;
using SousBois.Sim;
using V2 = System.Numerics.Vector2; using V3 = System.Numerics.Vector3;
namespace SousBois;

/// <summary>Les bêtes à l'écran : la simulation décide, cette vue pose les corps, les robes de saison et l'entrée du terrier.</summary>
public sealed class FaunaView
{
    public readonly Fauna F; readonly List<(Mammal M, BeastView V)> _l = []; readonly List<BirdView> _birds = []; readonly List<OwlView> _owls = []; readonly NestView? _nest; readonly DreyView? _drey; readonly HollowView? _hollow; readonly Wind _wind; View _v; bool _on;
    public FaunaView(Node3D root, Fauna f, Wind wind)
    {
        F = f; f.Bumps = GroundView.Micro; _wind = wind; foreach (var b in f.Birds.Birds) _birds.Add(new(root, b)); if (f.Birds.Nest is { } nest) _nest = new(root, nest); if (f.Birds.Hollow is { } hole) _hollow = new(root, hole, f.Relief, f.Season); if (f.Litter is { } lt) _drey = new(root, lt.Nest); if (f.Birds.Owl is { } owl) { _owls.Add(new(root, owl)); foreach (var y in owl.Young) _owls.Add(new(root, y)); root.AddChild(Limb(owl.Seat)); } foreach (var m in f.Mammals) _l.Add((m, new(root, m.Skin, m.Q))); root.AddChild(Burrow(f)); f.InView = p => _on && _v.Column(p.G() - new Vector3(0, .2f, 0), 1.2f, .8f);
        foreach (var (n, c) in Coats(f.Season)) { var s = BeastSkin.Get(n); foreach (var m in s.Mat) m.SetShaderParameter("coat", c); s.CoatMat.SetShaderParameter("coat", c); }
    }
    /// <summary>Robes de saison : roux vif du chevreuil l'été, gris-brun l'hiver ; renard et sanglier plus sombres et plus fournis l'hiver.</summary>
    static IEnumerable<(string, Vector4)> Coats(Season s)
    {
        foreach (var n in new[] { "chevrette", "brocard" }) yield return (n, s switch { Season.Spring => new(.62f, .60f, .59f, .10f), Season.Summer => new(.74f, .64f, .56f, 0), Season.Autumn => new(.60f, .59f, .58f, .50f), _ => new(.86f, .80f, .73f, .68f) }); if (s is Season.Spring or Season.Summer) yield return ("faon", new(.72f, .70f, .68f, 0));
        if (s != Season.Spring) yield return ("biche", s switch { Season.Summer => new(1.22f, .94f, .72f, 0), Season.Autumn => new(1, 1, 1, 0), _ => new(.86f, .87f, .90f, .20f) }); if (s == Season.Autumn) yield return ("cerf", new(1, 1, 1, 0));
        foreach (var (n, k) in new[] { ("renarde", .82f), ("laie", .60f) }) yield return (n, s switch { Season.Winter => new(.92f * k, .92f * k, .94f * k, .10f), Season.Autumn => new(.96f * k, .95f * k, .94f * k, .05f), _ => new(k, k, k, 0) }); if (s is Season.Spring or Season.Summer) yield return ("marcassin", new(.84f, .81f, .78f, 0));
    }
    public void Step(float dt, Walker? w, float still)
    {
        if (w != null) { var p = w.P; F.Walker = new() { Present = true, P = new(p.X, F.Relief.Height(p.X, p.Y) + w.Eye, p.Y), Speed = w.Speed, Low = w.Eye < 1.2f, Noise = F.StepNoise(new(p.X, p.Y), w.Speed, w.Eye < 1.2f), Still = still }; } F.Step(dt);
    }
    public void Sync(in View v, float zoom) { foreach (var b in _birds) b.Sync(v, zoom, _wind, F.Season == Season.Spring ? .15f : 0); foreach (var o in _owls) o.Sync(v, zoom, _wind, 0); _nest?.Sync(v, zoom, _wind); _drey?.Sync(v, zoom, _wind); _hollow?.Sync(v, zoom, _wind); _v = v; _on = true; F.Eye = v.P.N(); foreach (var (m, b) in _l) { var p = m.Pos.G(); float d = p.DistanceTo(v.P); b.Wet = F.Season == Season.Spring ? .22f : 0; b.Sync(v.P, !m.Gone && d < 150 && v.Column(p - new Vector3(0, .3f, 0), 1.6f, 1.2f), zoom, _wind); } }

    /// <summary>Branche morte où dort la hulotte : col contre le tronc, nœuds, bout cassé en échardes.</summary>
    static MeshInstance3D Limb(Owl.Limb l)
    {
        var m = new MeshData(); const int n = 30, k = 16; for (int j = 0; j <= n; j++)
        {
            float s = -.10f + (l.Length + .10f) * j / n; var c = l.Axis(s); var d = V3.Normalize(l.Axis(s + .01f) - l.Axis(s - .01f)); var x = V3.Normalize(V3.Cross(V3.UnitY, d)); var y = V3.Cross(d, x); float r = l.Radius(s); for (int i = 0; i <= k; i++) { float a = i * MathF.Tau / k; var o = x * MathF.Cos(a) + y * MathF.Sin(a); float knot = 1 + .10f * (Noise.Fbm(MathF.Cos(a) * 1.3f + s * 5, MathF.Sin(a) * 1.3f + 9, 3, 41) - .5f) * 2, end = j == n ? (Noise.Rnd(i % k, 7) - .35f) * .16f : j == n - 1 ? (Noise.Rnd(i % k, 8) - .5f) * .04f : 0; m.Add(c + o * (r * knot * (j == n ? .55f : 1)) + d * end, o, new(d, 1), new(i / (float)k, s * -.45f), new(0, 0, 1, 1)); }
            if (j > 0) for (int i = 0; i < k; i++) { int q = j * (k + 1) + i, o = q - k - 1; m.Tri(o, q, o + 1); m.Tri(o + 1, q, q + 1); }
        }
        int t = m.P.Count; { var c = l.Axis(l.Length - .05f); var d = l.Dir; for (int i = 0; i <= k; i++) m.Add(m.P[n * (k + 1) + i], d, new(0, 1, 0, 1), new(.5f + .1f * i / k, .3f), new(0, 0, 1, 1)); int z = m.Add(c, d, new(0, 1, 0, 1), new(.5f, .5f), new(0, 0, 1, 1)); for (int i = 0; i < k; i++) m.Tri(t + i, z, t + i + 1); }
        string b = l.Kind == Species.Oak ? "chene" : "hetre"; return new() { Mesh = Gfx.Mesh(m, Gfx.Mat("objet", ("tex_c", Gfx.Tex($"ecorces/{b}_c.webp")), ("tex_n", Gfx.Tex($"ecorces/{b}_n.webp")), ("moss_c", Gfx.Tex("ecorces/mousse_c.webp")), ("mossy", .95f), ("hollows", .5f), ("tint", new Vector3(.84f, .76f, .64f)))) };
    }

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
