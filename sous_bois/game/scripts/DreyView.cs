using Godot;
using SousBois.Sim;
using V3 = System.Numerics.Vector3; using V4 = System.Numerics.Vector4;
namespace SousBois;

/// <summary>Nid d'écureuil : rameaux secs enroulés en boule contre le tronc, feuilles mortes prises dedans, bouts qui dépassent.</summary>
public sealed class DreyView
{
    readonly Drey _n; readonly MeshInstance3D _near, _far;
    public DreyView(Node parent, Drey n) { _n = n; var mat = Gfx.Mat("nid"); MeshInstance3D Mi(int twigs, float fat) { var m = new MeshInstance3D { Mesh = Gfx.Mesh(Ball(twigs, fat), mat), GIMode = GeometryInstance3D.GIModeEnum.Disabled, Rotation = new(0, -n.Az, 0) }; parent.AddChild(m); return m; } _near = Mi(950, 1); _far = Mi(230, 2.1f); }
    public void Sync(in View v, float zoom, Wind wind)
    {
        float k = _n.T.SwayAt(_n.H); var t = _n.T.T; var p = _n.P.G() + wind.At(_n.P, new(t.X, t.Y, t.Z), k, _n.T.M.TrunkPhase, k * 1.2f).G(); float d = p.DistanceTo(v.P) / zoom; bool see = d < 60 && v.Column(p - new Vector3(0, .3f, 0), .7f, .6f); _near.Visible = see && d < 12; _far.Visible = see && d >= 12; _near.Position = _far.Position = p;
    }
    static MeshData Ball(int twigs, float fat)
    {
        var m = new MeshData(); var r = new Random(31); float R(float a, float b) => a + (b - a) * r.NextSingle(); static V4 C(V3 c, float ao) => new(MathF.Sqrt(c.X), MathF.Sqrt(c.Y), MathF.Sqrt(c.Z), ao); V3 Dir() { float y = R(-1, 1), a = R(0, MathF.Tau), s = MathF.Sqrt(1 - y * y); return new(s * MathF.Cos(a), y, s * MathF.Sin(a)); }
        // la boule est un peu écrasée, plus large que haute
        static V3 Shape(V3 d, float k) => new V3(d.X * 1.04f, d.Y * .88f, d.Z * 1.08f) * (Drey.R * k); const int W = 18, H = 10; for (int j = 0; j <= H; j++) for (int i = 0; i <= W; i++) { float a = i * MathF.Tau / W, b = MathF.PI * j / H; var d = new V3(MathF.Sin(b) * MathF.Cos(a), MathF.Cos(b), MathF.Sin(b) * MathF.Sin(a)); m.Add(Shape(d, .84f + .05f * MathF.Sin(a * 3 + b * 5)), d, new(0, 1, 0, 1), default, C(new(.050f, .036f, .024f), .32f)); if (i > 0 && j > 0) { int o = m.P.Count - 1; m.Tri(o - W - 2, o - W - 1, o - 1); m.Tri(o - W - 1, o, o - 1); } }
        V3[] bark = [new(.21f, .165f, .125f), new(.135f, .100f, .072f), new(.27f, .235f, .19f), new(.17f, .150f, .115f), new(.095f, .070f, .050f)];
        for (int s = 0; s < twigs; s++)
        {
            var n = Dir(); var t = V3.Normalize(V3.Cross(n, Dir())); if (r.NextSingle() < .55f) t = V3.Normalize(t * new V3(1, .35f, 1)); float len = R(.09f, .34f), lay = R(.84f, 1.03f), w = R(.0008f, .0021f) * fat, loose = r.NextSingle() < .38f ? R(.02f, .09f) : R(0, .012f), curl = R(-.5f, .5f); var c = bark[r.Next(bark.Length)] * R(.7f, 1.2f); int seg = 5 + (int)(len * 14), b0 = m.P.Count; V3 last = default;
            for (int i = 0; i <= seg; i++)
            {
                float u = i / (float)seg, ang = (u - .5f) * len / Drey.R; var side = V3.Cross(n, t); var d = V3.Normalize(n * MathF.Cos(ang) + t * MathF.Sin(ang) + side * (curl * .18f * MathF.Sin(ang * 2))); float free = MathF.Pow(MathF.Abs(u * 2 - 1), 3) * (u > .5f ? 1 : .35f); var p = Shape(d, lay) + (d * .7f + t * MathF.Sign(u - .5f) * .5f) * (loose * free); p += new V3(MathF.Sin(u * 11 + s), MathF.Sin(u * 13 + s * 2), MathF.Sin(u * 9 + s * 3)) * .0022f;
                var f = i == 0 ? t : V3.Normalize(p - last); last = p; var x = V3.Normalize(V3.Cross(f, d)) * (w * (1 - .65f * u)); float ao = Math.Clamp(.30f + (lay - .84f) * 3.2f + free * .5f, .25f, 1) * (.80f + .20f * d.Y); m.Add(p - x, V3.Normalize(d - x * 160), new(f, 1), default, C(c, ao)); m.Add(p + x, V3.Normalize(d + x * 160), new(f, 1), default, C(c, ao)); if (i > 0) { int q = b0 + i * 2; m.Tri(q - 2, q - 1, q); m.Tri(q - 1, q + 1, q); }
            }
        }
        // feuilles mortes de hêtre et de chêne, coincées entre les rameaux
        V3[] dead = [new(.24f, .125f, .058f), new(.17f, .092f, .046f), new(.30f, .18f, .092f), new(.12f, .072f, .042f)]; int leaves = fat > 1.5f ? 70 : 130;
        for (int s = 0; s < leaves; s++)
        {
            var n = Dir(); var t = V3.Normalize(V3.Cross(n, Dir())); var o = V3.Normalize(n + Dir() * .55f); t = V3.Normalize(t - o * V3.Dot(t, o)); var x = V3.Cross(t, o); float l = R(.045f, .085f), w = l * R(.26f, .36f), k = R(.90f, 1.06f), fold = R(.1f, .5f), roll = R(-.5f, .7f); var c = dead[r.Next(dead.Length)] * R(.75f, 1.2f); var at = Shape(n, k); int b0 = m.P.Count; float ao = Math.Clamp(.4f + (k - .9f) * 3.4f, .35f, 1) * (.8f + .2f * n.Y);
            for (int i = 0; i <= 4; i++) { float u = i / 4f, half = w * MathF.Pow(MathF.Sin(MathF.PI * MathF.Min(1, .06f + u * .94f)), .7f); var mid = at + t * ((u - .4f) * l) + o * (roll * l * (u - .4f) * (u - .4f)); m.Add(mid - x * half + o * (half * fold), V3.Normalize(o + x * fold), new(t, 1), default, C(c, ao)); m.Add(mid, o, new(t, 1), default, C(c * .85f, ao)); m.Add(mid + x * half + o * (half * fold), V3.Normalize(o - x * fold), new(t, 1), default, C(c, ao)); if (i > 0) { int q = b0 + i * 3; for (int e = 0; e < 2; e++) { m.Tri(q - 3 + e, q - 2 + e, q + e); m.Tri(q - 2 + e, q + 1 + e, q + e); } } }
        }
        return m;
    }
}
