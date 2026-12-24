using Godot;
using SousBois.Sim;
using V3 = System.Numerics.Vector3; using V2 = System.Numerics.Vector2; using V4 = System.Numerics.Vector4;
namespace SousBois;

/// <summary>Papillons et bourdons à l'écran. Les ailes viennent de photos de spécimens de musées (tools/insectes.py).</summary>
public sealed class InsectView
{
    readonly Insects _s; readonly Wind _wind; readonly Batch[] _b = new Batch[4]; readonly Batch _wings; int _frame;
    public InsectView(Node3D root, Insects s, Wind wind)
    {
        (_s, _wind) = (s, wind); var meta = Json.ParseString(FileAccess.GetFileAsString("res://assets/insectes/ailes.json")).AsGodotDictionary(); (float S, float F) M(string k) { var d = meta[k].AsGodotDictionary(); return (d["cote"].AsSingle(), d["avant"].AsSingle()); }
        var mat = new[] { .30f, .75f, .45f }; string[] n = ["tircis", "aurore", "tabac"]; for (int k = 0; k < 3; k++) _b[k] = new(root, Gfx.Mesh(Butterfly(k, M(n[k] + "_dos"), M(n[k] + "_ventre")), Gfx.Mat("papillon", ("wings", Gfx.Tex("insectes/ailes.png")), ("thin", mat[k]))), false, true);
        _b[3] = new(root, Gfx.Mesh(Bee(), Gfx.Mat("bourdon")), false, true); _wings = new(root, Gfx.Mesh(BeeWings(), Gfx.Mat("bourdon_aile")));
    }
    public void Sync(in View v)
    {
        _frame++; foreach (var b in _b) b.Begin(); _wings.Begin(); Span<float> t = stackalloc float[16]; foreach (var i in _s.All)
        {
            var p = i.Pos; if (!i.Flying && i.Flower is { } f) p += _wind.Herb(f.Root, f.P.Y - f.Root.Y, f.Id); float d = (p.G() - v.P).Length(); if (d > 30 || !v.Column(p.G() - new Vector3(0, .1f, 0), .2f, .1f)) continue;
            var z = V3.Normalize(i.Fwd); var x = V3.Normalize(V3.Cross(i.Up, z)); var y = V3.Cross(z, x); float s = i.Size; t[0] = x.X * s; t[1] = y.X * s; t[2] = z.X * s; t[3] = p.X; t[4] = x.Y * s; t[5] = y.Y * s; t[6] = z.Y * s; t[7] = p.Y; t[8] = x.Z * s; t[9] = y.Z * s; t[10] = z.Z * s; t[11] = p.Z;
            t[12] = i.Wing; t[13] = i.Kind == InsectKind.Bumblebee ? i.Flap * 7.3f % 1 : i.Flying && i.Wing != .32f ? MathF.Cos(i.Flap * MathF.Tau) * .45f : 0; t[14] = t[15] = 0; _b[(int)i.Kind].Add(t, _frame); if (i.Kind == InsectKind.Bumblebee && d < 14) { t[12] = i.Flying ? 1 : Math.Clamp(i.Wing, 0, 1); _wings.Add(t, _frame); }
        }
        foreach (var b in _b) b.End(); _wings.End();
    }
    static int Vtx(MeshData m, V3 p, V3 n, V4 c, V2 u = default, V2 u2 = default) => m.Add(p, n, new(1, 0, 0, 1), u, c, u2);
    /// <summary>Deux demi-ailes souples et un corps en fuseau avec ses antennes en massue.</summary>
    static MeshData Butterfly(int row, (float S, float F) a, (float S, float F) b)
    {
        var m = new MeshData(); const int nx = 5, nz = 3; for (int s = 0; s < 2; s++)
        {
            int k0 = m.P.Count; for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float x = i / (float)nx * a.S, z = a.F - j / (float)nz * a.S; Vtx(m, new((s * 2 - 1) * x, .0006f, z), V3.UnitY, new(i / (float)nx, s, 0, 0), new(i / (float)nx * .5f, (row + j / (float)nz) / 3), new(.5f + Math.Clamp(x / b.S, 0, .998f) * .5f, (row + Math.Clamp((b.F - z) / b.S, .002f, .998f)) / 3)); }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int o = k0 + j * (nx + 1) + i, p = o + nx + 1; if (s == 1) { m.Tri(o, o + 1, p); m.Tri(o + 1, p + 1, p); } else { m.Tri(o, p, o + 1); m.Tri(o + 1, p, p + 1); } }
        }
        float L = a.S * .60f; V4 c = row switch { 0 => new(.16f, .11f, .075f, 1), 1 => new(.20f, .20f, .21f, 1), _ => new(.30f, .19f, .07f, 1) }; (float Z, float R)[] prof = [(.46f, .02f), (.42f, .07f), (.33f, .075f), (.28f, .055f), (.18f, .105f), (.02f, .11f), (-.10f, .065f), (-.30f, .060f), (-.52f, .045f), (-.66f, .010f)]; const int q = 7; int f0 = m.P.Count;
        foreach (var (z, r) in prof) for (int i = 0; i < q; i++) { float t = i * MathF.Tau / q; var o = new V3(MathF.Cos(t), MathF.Sin(t), 0); float g = .7f + .5f * Noise.Rnd(i, (int)(z * 100) + 99); Vtx(m, new V3(o.X * r * L, o.Y * r * L, z * L), o, new(c.X * g, c.Y * g, c.Z * g, 1)); } for (int j = 0; j < prof.Length - 1; j++) for (int i = 0; i < q; i++) { int o = f0 + j * q + i, p = f0 + j * q + (i + 1) % q; m.Tri(o, o + q, p); m.Tri(p, o + q, p + q); }
        for (int s = -1; s <= 1; s += 2) { V3 p0 = new(s * .03f * L, .05f * L, .44f * L), p1 = p0 + new V3(s * .30f, .16f, .62f) * L; var w = new V3(.010f * L, 0, 0); int k = Vtx(m, p0 - w, V3.UnitY, new(.05f, .04f, .03f, 1)); Vtx(m, p0 + w, V3.UnitY, new(.05f, .04f, .03f, 1)); Vtx(m, p1 - w * 1.2f, V3.UnitY, new(.05f, .04f, .03f, 1)); Vtx(m, p1 + w * 1.2f, V3.UnitY, new(.05f, .04f, .03f, 1)); var e = p1 + (p1 - p0) * .10f; Vtx(m, e - w * 3, V3.UnitY, new(.08f, .05f, .03f, 1)); Vtx(m, e + w * 3, V3.UnitY, new(.08f, .05f, .03f, 1)); m.Tri(k, k + 1, k + 2); m.Tri(k + 1, k + 3, k + 2); m.Tri(k + 2, k + 3, k + 4); m.Tri(k + 3, k + 5, k + 4); }
        return m;
    }
    static MeshData Bee()
    {
        var m = new MeshData(); var r = new Random(5); float U(float a, float b) => a + (b - a) * (float)r.NextDouble();
        static V4 Coat(V3 p) => p.Z > .0052f && p.Z < .0074f ? new(.58f, .36f, .035f, 1) : p.Z < -.0018f && p.Z > -.0042f ? new(.60f, .38f, .04f, 1) : p.Z < -.0082f ? new(.74f, .71f, .64f, 1) : new(.022f, .018f, .015f, 1);
        void Ball(V3 c, V3 s, int hairs, float len, V4? col = null)
        {
            const int a = 12, b = 8; int k0 = m.P.Count; for (int j = 0; j <= b; j++) for (int i = 0; i <= a; i++) { float t = i * MathF.Tau / a, f = j * MathF.PI / b; var o = new V3(MathF.Sin(f) * MathF.Cos(t), MathF.Sin(f) * MathF.Sin(t), MathF.Cos(f)); var p = c + o * s; var q = col ?? Coat(p) * new V4(.7f, .7f, .7f, 0); Vtx(m, p, V3.Normalize(o / s), q); } for (int j = 0; j < b; j++) for (int i = 0; i < a; i++) { int o = k0 + j * (a + 1) + i, p = o + a + 1; m.Tri(o, p, o + 1); m.Tri(o + 1, p, p + 1); }
            for (int h = 0; h < hairs; h++) { float f = MathF.Acos(U(-1, 1)), t = U(0, MathF.Tau); var o = new V3(MathF.Sin(f) * MathF.Cos(t), MathF.Sin(f) * MathF.Sin(t), MathF.Cos(f)); var p = c + o * s * .96f; var n = V3.Normalize(o / s); var d = V3.Normalize(n + new V3(U(-.4f, .4f), U(-.4f, .4f), U(-.75f, -.05f))); var w = V3.Normalize(V3.Cross(d, new V3(U(-1, 1), U(-1, 1), U(-1, 1)))) * .00016f; var g = U(.75f, 1.3f); var q = Coat(p + d * len * .5f) * new V4(g, g, g, 1); float l = len * U(.6f, 1.15f); int k = Vtx(m, p - w, n, q); Vtx(m, p + w, n, q); Vtx(m, p + d * l, n, q * new V4(1.25f, 1.25f, 1.25f, 1)); m.Tri(k, k + 1, k + 2); }
        }
        Ball(new(0, 0, .0030f), new(.0040f, .0038f, .0040f), 700, .0021f); Ball(new(0, -.0004f, -.0056f), new(.0046f, .0042f, .0062f), 950, .0017f); Ball(new(0, -.0008f, .0082f), new(.0022f, .0022f, .0018f), 90, .0010f, new(.02f, .018f, .016f, 0));
        void Leg(params V3[] p) { for (int s = -1; s <= 1; s += 2) for (int i = 0; i < p.Length - 1; i++) { V3 A(V3 q) => q with { X = q.X * s }; var a = A(p[i]); var b = A(p[i + 1]); var d = V3.Normalize(b - a); var x = V3.Normalize(V3.Cross(d, V3.UnitZ + V3.UnitY * .3f)); var y = V3.Cross(d, x); int k = m.P.Count; for (int j = 0; j < 3; j++) { float t = j * 2.094f; var o = x * MathF.Cos(t) + y * MathF.Sin(t); Vtx(m, a + o * .00035f, o, new(.02f, .017f, .015f, 0)); Vtx(m, b + o * .00026f, o, new(.02f, .017f, .015f, 0)); } for (int j = 0; j < 3; j++) { int e = (j + 1) % 3; m.Tri(k + j * 2, k + j * 2 + 1, k + e * 2); m.Tri(k + e * 2, k + j * 2 + 1, k + e * 2 + 1); } } }
        Leg(new(.0022f, -.0030f, .0050f), new(.0048f, -.0040f, .0070f), new(.0040f, -.0068f, .0088f)); Leg(new(.0026f, -.0034f, .0030f), new(.0062f, -.0040f, .0030f), new(.0062f, -.0075f, .0036f)); Leg(new(.0024f, -.0032f, .0008f), new(.0060f, -.0034f, -.0022f), new(.0052f, -.0070f, -.0052f)); Leg(new(.0006f, .0008f, .0096f), new(.0020f, .0018f, .0122f), new(.0034f, .0004f, .0138f));
        for (int s = -1; s <= 1; s += 2) Ball(new(s * .0057f, -.0052f, -.0036f), new(.0009f, .0013f, .0010f), 0, 0, new(.62f, .56f, .36f, .4f)); return m;
    }
    /// <summary>Deux ailes par côté ; x : le long de l'aile, z : en travers.</summary>
    static MeshData BeeWings() { var m = new MeshData(); for (int s = 0; s < 2; s++) foreach (var (l, w) in new[] { (.0135f, .0026f), (.0095f, .0021f) }) { int k = m.P.Count; for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) Vtx(m, new(i * l, 0, (j * 2 - 1) * w), V3.UnitY, new(0, s, 0, 1), new(i, j)); m.Tri(k, k + 1, k + 2); m.Tri(k + 2, k + 1, k + 3); } return m; }
}
