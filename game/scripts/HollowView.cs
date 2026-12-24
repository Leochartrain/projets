using Godot;
using SousBois.Sim;
using V3 = System.Numerics.Vector3; using V4 = System.Numerics.Vector4;
namespace SousBois;

/// <summary>La loge du pic noir à l'écran : l'entrée sur le fût, et au printemps les copeaux clairs qui jonchent le pied de l'arbre.</summary>
public sealed class HollowView
{
    readonly Hollow _h; readonly MeshInstance3D _hole; readonly MeshInstance3D? _chips; static V4 C(float r, float g, float b, float ao = 1) => new(MathF.Sqrt(r), MathF.Sqrt(g), MathF.Sqrt(b), ao);
    public HollowView(Node parent, Hollow h, Relief relief, Season s)
    {
        _h = h; bool fresh = s is Season.Spring or Season.Summer; var mat = Gfx.Mat("loge", ("out_n", h.N.G()), ("oval", new Vector2(Hollow.Wide, Hollow.Tall)), ("fresh", s == Season.Spring ? 1f : s == Season.Summer ? .6f : .2f), ("bark_c", Gfx.Tex("ecorces/hetre_c.webp"))); parent.AddChild(_hole = new() { Mesh = Gfx.Mesh(Rim(h), mat), GIMode = GeometryInstance3D.GIModeEnum.Disabled, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        if (fresh) parent.AddChild(_chips = new() { Mesh = Gfx.Mesh(Chips(h, relief, s == Season.Spring ? 1 : .55f), Gfx.Mat("nid")), GIMode = GeometryInstance3D.GIModeEnum.Disabled });
    }
    public void Sync(in View v, float zoom, Wind wind)
    {
        float k = _h.T.SwayAt(_h.H); var t = _h.T.T; var p = _h.P.G(); float d = p.DistanceTo(v.P) / zoom; _hole.Visible = d < 60 && v.Column(p - new Vector3(0, .3f, 0), .6f, .4f); _hole.Position = wind.At(_h.P, new(t.X, t.Y, t.Z), k, _h.T.M.TrunkPhase, k * 1.2f).G();
        if (_chips != null) { var q = new Vector3(t.X, t.Y, t.Z); _chips.Visible = q.DistanceTo(v.P) / zoom < 26 && v.Column(q - new Vector3(0, .5f, 0), 1, 3); }
    }
    /// <summary>Anneaux posés sur l'écorce : le trou, sa lèvre usée par les griffes, le bourrelet, puis l'écorce.</summary>
    static MeshData Rim(Hollow h)
    {
        var m = new MeshData(); var r = new Random(8); const int n = 40; float base_ = h.T.Bark(h.H, h.Az); (float S, float Off, V4 Col)[] rings = [(0, .004f, C(.02f, .015f, .01f)), (.55f, .004f, C(.02f, .015f, .01f)), (.99f, .004f, C(.30f, .21f, .13f)), (1.04f, .007f, C(.24f, .165f, .100f)), (1.13f, .009f, C(.17f, .125f, .085f)), (1.28f, .007f, C(.13f, .105f, .078f)), (1.48f, .002f, C(.13f, .105f, .078f)), (1.62f, -.005f, C(.13f, .105f, .078f))];
        for (int j = 0; j < rings.Length; j++) for (int i = 0; i <= n; i++)
            {
                float a = i * MathF.Tau / n, wob = j < 4 ? 0 : (Noise.Fbm(MathF.Cos(a) * 1.6f + j, MathF.Sin(a) * 1.6f + 4, 3, 12) - .5f) * .30f * (j - 3), s = rings[j].S * (1 + wob * .5f), u = MathF.Cos(a) * Hollow.Wide * s, v = MathF.Sin(a) * Hollow.Tall * s * (MathF.Sin(a) < 0 ? 1.06f : 1), az = h.Az + u / base_; var o = new V3(MathF.Cos(az), 0, MathF.Sin(az)); var p = h.T.Axis(h.H + v) + o * (h.T.Bark(h.H + v, az) + rings[j].Off);
                float slope = j is 0 or 1 or 2 ? 0 : j == 3 ? -.9f : j == 4 ? 0 : j == 5 ? .30f : .45f; var side = new V3(-h.N.Z, 0, h.N.X); var nn = V3.Normalize(o + (side * MathF.Cos(a) + V3.UnitY * MathF.Sin(a)) * slope); var c = rings[j].Col; if (j is 3 or 4 && MathF.Sin(a) < -.4f) c = new(c.X * .86f, c.Y * .80f, c.Z * .74f, c.W); /* seuil bruni par les pattes */ m.Add(p, nn, new(0, 1, 0, 1), new(MathF.Cos(a) * Hollow.Wide * rings[j].S, MathF.Sin(a) * Hollow.Tall * rings[j].S), c); if (j > 0 && i > 0) { int q = m.P.Count - 1; m.Tri(q - n - 2, q - n - 1, q - 1); m.Tri(q - n - 1, q, q - 1); }
            }
        return m;
    }
    /// <summary>Copeaux de hêtre : éclats plats et arqués, jusqu'à une douzaine de centimètres, semés devant l'arbre.</summary>
    static MeshData Chips(Hollow h, Relief relief, float bright)
    {
        var m = new MeshData(); var r = new Random(21); float R(float a, float b) => a + (b - a) * r.NextSingle(); float G() => R(-1, 1) + R(-1, 1); var foot = h.T.At; float rad = h.T.T.R; var f = new System.Numerics.Vector2(h.N.X, h.N.Z); var sd = new System.Numerics.Vector2(-f.Y, f.X); for (int k = 0; k < 560; k++)
        {
            var p = foot + f * (rad + .15f + MathF.Abs(G()) * .95f) + sd * (G() * .95f); float big = MathF.Pow(r.NextSingle(), 2.2f), l = .014f + .105f * big, w = l * R(.045f, .115f) + .0015f, th = .0010f + .0026f * big, cut0 = R(.25f, 1), cut1 = R(.1f, .8f), bend = R(-.12f, .12f); float y = relief.Height(p.X, p.Y) + .003f + R(0, .006f), bump = GroundView.Bump(p.X, p.Y), yaw = R(0, MathF.Tau), tilt = R(-.22f, .22f), roll = R(-.35f, .35f), arch = R(-.10f, .22f) * l; var nrm = relief.Normal(p.X, p.Y, .4f);
            var x = V3.Normalize(new V3(MathF.Cos(yaw), 0, MathF.Sin(yaw)) + V3.UnitY * tilt); x = V3.Normalize(x - nrm * V3.Dot(x, nrm) + nrm * tilt * .6f); var z = V3.Normalize(V3.Cross(x, nrm) + nrm * roll); var up = V3.Normalize(V3.Cross(z, x)); if (up.Y < 0) up = -up; float g = R(.70f, 1.12f) * bright, grey = R(0, .35f) + (1 - bright) * .5f; var c = V3.Lerp(new V3(.60f, .425f, .255f), new V3(.40f, .36f, .30f), grey) * g; var at = new V3(p.X, y, p.Y); const int seg = 5; int b = m.P.Count;
            for (int i = 0; i <= seg; i++) { float u = i / (float)seg * 2 - 1, half = w * (u < 0 ? 1 - (1 - cut0) * u * u : 1 - (1 - cut1) * u * u) * (1 + .20f * MathF.Sin(k + i * 2.1f)); var q = at + x * (u * l * .5f) + z * (bend * l * u * u) + up * (arch * (1 - u * u) + th); var col = C(c.X, c.Y, c.Z, .95f); var low = C(c.X * .8f, c.Y * .75f, c.Z * .7f, .45f); m.Add(q - z * half, up, new(x, 1), new(bump, 0), col); m.Add(q + z * half, up, new(x, 1), new(bump, 0), col); m.Add(q - z * half - up * th * 1.6f, V3.Normalize(-z + up * .3f), new(x, 1), new(bump, 0), low); m.Add(q + z * half - up * th * 1.6f, V3.Normalize(z + up * .3f), new(x, 1), new(bump, 0), low); if (i > 0) { int o = b + i * 4; Face(o - 4, o - 3, o, up); Face(o - 3, o + 1, o, up); Face(o - 4, o, o - 2, -z); Face(o, o + 2, o - 2, -z); Face(o - 3, o - 1, o + 1, z); Face(o + 1, o - 1, o + 3, z); } }
        }
        return m; /* Godot montre les faces dans le sens horaire : chaque triangle est tourné vers son dehors */ void Face(int a, int b, int c, V3 o) { if (V3.Dot(V3.Cross(m.P[b] - m.P[a], m.P[c] - m.P[a]), o) > 0) m.Tri(a, c, b); else m.Tri(a, b, c); }
    }
}
