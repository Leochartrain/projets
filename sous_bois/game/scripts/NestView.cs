using Godot;
using SousBois.Sim;
using V3 = System.Numerics.Vector3; using V4 = System.Numerics.Vector4;
namespace SousBois;

/// <summary>Le nid du merle à l'écran : une coupe de brins tressés un par un, et les oisillons dedans.</summary>
public sealed class NestView
{
    readonly Nest _n; readonly MeshInstance3D _near, _far; readonly List<BirdView> _c = []; static Material? _mat; static Material Mat => _mat ??= Gfx.Mat("nid");
    public NestView(Node parent, Nest n) { _n = n; parent.AddChild(_near = new() { Mesh = Gfx.Mesh(Weave(1500), Mat), GIMode = GeometryInstance3D.GIModeEnum.Disabled }); parent.AddChild(_far = new() { Mesh = Gfx.Mesh(Weave(160), Mat), GIMode = GeometryInstance3D.GIModeEnum.Disabled }); foreach (var c in n.Chicks) _c.Add(new(parent, c)); }
    public void Sync(in View v, float zoom, Wind wind)
    {
        var p = _n.P.G() + wind.At(_n.At.P, _n.At.Root, _n.At.Sway, _n.At.Phase, _n.At.Sway * 1.2f).G(); float d = p.DistanceTo(v.P) / zoom; bool see = d < 45 && v.Column(p - new Vector3(0, .1f, 0), .3f, .3f); _near.Visible = see && d < 7; _far.Visible = see && d >= 7; _near.Position = _far.Position = p; if (d < 16) foreach (var c in _c) c.Sync(v, zoom, wind, 0); else foreach (var c in _c) c.Hide();
    }

    /// <summary>Brins posés en rond, couche par couche : paroi, rebord, doublure fine ; mousse et feuilles mortes dehors.</summary>
    static MeshData Weave(int strands)
    {
        var m = new MeshData(); var r = new Random(12); float R(float a, float b) => a + (b - a) * r.NextSingle(); static V4 C(float a, float b, float c, float ao) => new(MathF.Sqrt(a), MathF.Sqrt(b), MathF.Sqrt(c), ao); static float In(float h) => Nest.Cup * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(MathF.Max(0, 1 - h / Nest.Lip), 2.2f))); static float Out(float y) => .079f * MathF.Sqrt(MathF.Max(.02f, 1 - MathF.Pow((y - .030f) / .078f, 2)));
        // masse de terre et de racines sous les brins
        (float R, float Y, float A)[] prof = [(0, .001f, .30f), (.018f, .003f, .32f), (.034f, .011f, .40f), (.045f, .026f, .55f), (.050f, .046f, .85f), (.057f, .058f, 1), (.067f, .054f, 1), (.074f, .040f, .9f), (.073f, .018f, .75f), (.062f, -.010f, .6f), (.040f, -.032f, .5f), (0, -.040f, .45f)]; const int k = 30;
        for (int j = 0; j < prof.Length; j++) for (int i = 0; i <= k; i++) { float a = i * MathF.Tau / k, w = 1 + .05f * MathF.Sin(a * 3 + j) + .03f * MathF.Sin(a * 7 + j * 2); var q = prof[j]; var pr = prof[Math.Max(0, j - 1)]; var nx = prof[Math.Min(prof.Length - 1, j + 1)]; var nn = V3.Normalize(new(-(nx.Y - pr.Y), nx.R - pr.R, 0)); var n = new V3(nn.X * MathF.Cos(a), nn.Y, nn.X * MathF.Sin(a)); if (j is 0 or 1) n = V3.UnitY; m.Add(new(q.R * w * MathF.Cos(a), q.Y, q.R * w * MathF.Sin(a)), n, new(0, 1, 0, 1), default, C(.075f, .052f, .032f, q.A)); if (j > 0 && i > 0) { int o = m.P.Count - 1; m.Tri(o - k - 2, o - k - 1, o - 1); m.Tri(o - k - 1, o, o - 1); } }
        for (int s = 0; s < strands; s++)
        {
            float t = r.NextSingle(); int kind = t < .42f ? 0 : t < .68f ? 1 : 2; float a0 = R(0, MathF.Tau), arc = kind == 0 ? R(.7f, 2.6f) : kind == 1 ? R(1.4f, 4.2f) : R(.9f, 3.4f); if (r.Next(2) == 0) arc = -arc; float y0 = kind == 0 ? R(-.030f, .050f) : kind == 1 ? R(.046f, .064f) : R(.003f, .050f), dy = kind == 0 ? R(-.022f, .022f) : kind == 1 ? R(-.007f, .007f) : R(-.012f, .012f), w = (kind == 2 ? R(.00028f, .0007f) : R(.0004f, .0014f)) * (strands < 400 ? 2.4f : 1), lay = R(0, 1), wob = R(2, 6), ph = R(0, 6.28f), loose = kind != 2 && r.NextSingle() < .22f ? R(.010f, .038f) : 0, drop = R(-.6f, .5f);
            var c = r.NextSingle() switch { < .46f => new V3(.42f, .33f, .19f), < .66f => new(.27f, .19f, .10f), < .84f => new(.11f, .075f, .045f), < .93f => new(.52f, .45f, .30f), _ => new(.16f, .19f, .07f) } * R(.65f, 1.2f); if (kind == 2) c = V3.Lerp(c, new(.40f, .31f, .18f), .5f); int seg = strands < 400 ? 6 : 6 + (int)(MathF.Abs(arc) * 3), b = m.P.Count; V3 last = default; for (int i = 0; i <= seg; i++)
            {
                float u = i / (float)seg, a = a0 + arc * u, y = y0 + dy * u + .0016f * MathF.Sin(u * wob * 3 + ph), rad = kind == 0 ? Out(y) + .0005f + .0055f * lay : kind == 1 ? .050f + .021f * lay + (.060f - MathF.Abs(y - .056f)) * .05f : In(MathF.Max(.0015f, y)) - .0006f - .0022f * lay; rad += .0014f * MathF.Sin(u * wob * 5 + ph * 2); float l = MathF.Max(0, u - .72f) / .28f; if (loose > 0) { rad += loose * l * l; y += loose * drop * l * l; }
                var p = new V3(MathF.Cos(a) * rad, y, MathF.Sin(a) * rad); var o = kind == 2 ? new V3(-MathF.Cos(a), .5f, -MathF.Sin(a)) : new V3(MathF.Cos(a), kind == 1 ? 1.6f : .25f, MathF.Sin(a)); o = V3.Normalize(o + new V3(0, .4f * MathF.Sin(ph + u * 9), 0)); var d = i == 0 ? new V3(-MathF.Sin(a), 0, MathF.Cos(a)) * MathF.Sign(arc) : V3.Normalize(p - last); last = p; var sd = V3.Normalize(V3.Cross(d, o)) * (w * (1 - .7f * MathF.Pow(MathF.Abs(u * 2 - 1), 4))); float ao = kind == 2 ? .30f + .6f * MathF.Pow(Math.Clamp(y / Nest.Lip, 0, 1), 1.4f) : kind == 1 ? .75f + .25f * lay : (.45f + .5f * lay) * (.65f + .35f * Math.Clamp((y + .03f) / .06f, 0, 1)); var col = C(c.X, c.Y, c.Z, ao); m.Add(p - sd, o, new(d, 1), default, col); m.Add(p + sd, o, new(d, 1), default, col); if (i > 0) { int q = b + i * 2; m.Tri(q - 2, q - 1, q); m.Tri(q - 1, q + 1, q); }
            }
        }
        // mousse et feuilles mortes accrochées à la paroi
        for (int s = 0; s < strands / 4; s++) { float a = 1.1f * MathF.Sin(s * 1.9f) + s * 2.4f, y = R(-.030f, .046f), rad = Out(y) + R(.002f, .008f); if (Noise.Fbm(MathF.Cos(a) * 2, y * 30 + MathF.Sin(a) * 2, 2, 5) < .47f) continue; var o = new V3(MathF.Cos(a), .4f, MathF.Sin(a)); var p = new V3(MathF.Cos(a) * rad, y, MathF.Sin(a) * rad); float g = R(.7f, 1.3f); var col = C(.085f * g, .115f * g, .030f * g, R(.6f, 1)); for (int q = 0; q < 5; q++) { var d = V3.Normalize(o + new V3(R(-1, 1), R(-.8f, 1), R(-1, 1)) * .9f); var sd = V3.Normalize(V3.Cross(d, o + new V3(.01f, .3f, .02f))) * R(.0006f, .0012f); float l = R(.004f, .010f); int b = m.Add(p - sd, o, new(0, 1, 0, 1), default, col); m.Add(p + sd, o, new(0, 1, 0, 1), default, col); m.Add(p + d * l, o, new(0, 1, 0, 1), default, col with { W = 1 }); m.Tri(b, b + 1, b + 2); } }
        for (int s = 0; s < 9; s++) { float a = R(0, 6.28f), y = R(-.034f, .030f), rad = Out(y) + .004f; var o = new V3(MathF.Cos(a), .1f, MathF.Sin(a)); var x = V3.Normalize(new(-o.Z, R(-.7f, .7f), o.X)); var up = V3.Normalize(V3.Cross(x, o)); var p = o * rad + new V3(0, y, 0); float L = R(.020f, .030f), W = L * .58f, g = R(.7f, 1.2f); var col = C(.23f * g, .125f * g, .058f * g, .9f); int b = m.P.Count; for (int i = 0; i <= 8; i++) { float u = i / 8f * 2 - 1, w = W * MathF.Sqrt(MathF.Max(0, 1 - u * u)) * (1 - .25f * u); var q = p + x * (u * L) + o * (.010f * u * u * R(.6f, 1.2f)); m.Add(q - up * w + o * .003f, o, new(x, 1), default, col); m.Add(q, o, new(x, 1), default, col with { W = .6f }); m.Add(q + up * w + o * .003f, o, new(x, 1), default, col); if (i > 0) for (int e = 0; e < 2; e++) { int z = b + i * 3 + e; m.Tri(z - 3, z - 2, z); m.Tri(z - 2, z + 1, z); } } }
        return m;
    }

    static ArrayMesh? _grub; /// <summary>Becquée d'une petite mésange : une chenille verte pincée en travers du bec.</summary>
    public static ArrayMesh Grub()
    {
        if (_grub != null) return _grub; var m = new MeshData(); const int n = 14; for (int i = 0; i <= n; i++) { float u = i / (float)n * 2 - 1; var p = new V3(u * .0058f, -.0034f * u * u + .0009f * MathF.Sin(u * 5), .0012f + .0012f * MathF.Cos(u * 4)); float e = .00085f * MathF.Sqrt(MathF.Max(.05f, 1 - u * u * u * u)) * (1 + .12f * MathF.Sin(i * 3.1f)); for (int q = 0; q <= 6; q++) { float a = q * MathF.Tau / 6; var o = new V3(0, MathF.Cos(a), MathF.Sin(a)); m.Add(p + o * e, o, new(1, 0, 0, 1), default, new(.36f, .52f - .06f * (i % 2), .20f, 1)); } if (i > 0) for (int q = 0; q < 6; q++) { int z = i * 7 + q; m.Tri(z - 7, z - 6, z); m.Tri(z - 6, z + 1, z); } }
        return _grub = Gfx.Mesh(m, Mat);
    }
    static ArrayMesh? _worm; /// <summary>Becquée : trois vers qui pendent de chaque côté du bec.</summary>
    public static ArrayMesh Worms()
    {
        if (_worm != null) return _worm; var m = new MeshData(); var r = new Random(5); for (int k = 0; k < 4; k++) { float x = (k % 2 * 2 - 1) * .004f, l = .016f + .010f * r.NextSingle(), ph = r.NextSingle() * 6; var pts = new List<V3>(); for (int i = -6; i <= 10; i++) { float u = i / 10f, s = MathF.Sign(x); pts.Add(new(s * (.0035f + .006f * MathF.Max(0, u)) * (i < 0 ? 1 + u * 1.6f : 1), -.0015f - l * MathF.Max(0, u) * MathF.Max(0, u) - .002f * k * MathF.Max(0, u), -.004f - .0022f * k + .003f * MathF.Sin(u * 5 + ph))); } int b = m.P.Count; for (int i = 0; i < pts.Count; i++) { float e = .0012f * MathF.Min(1, (pts.Count - i) / 4f + .25f); for (int q = 0; q <= 6; q++) { float a = q * MathF.Tau / 6; var o = new V3(MathF.Cos(a), 0, MathF.Sin(a)); if (i < 7) o = new(0, MathF.Cos(a), MathF.Sin(a)); m.Add(pts[i] + o * e, o, new(0, 1, 0, 1), default, new(.62f + .1f * MathF.Sin(i * 2.1f), .40f, .36f, 1)); } if (i > 0) for (int q = 0; q < 6; q++) { int z = b + i * 7 + q; m.Tri(z - 7, z - 6, z); m.Tri(z - 6, z + 1, z); } } }
        return _worm = Gfx.Mesh(m, Mat);
    }
}
