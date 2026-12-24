using Godot;
using SousBois.Sim;
using V2 = System.Numerics.Vector2;
namespace SousBois;

/// <summary>Empreintes dans la neige et dans la boue : celles du promeneur, celles des bêtes qui passent, et les pistes laissées pendant la nuit.</summary>
public sealed class PrintsView
{
    enum Print { Boot, Deer, Boar, Fox, Bird, Squirrel }
    static readonly (float W, float L)[] Size = [(.125f, .31f), (.050f, .056f), (.078f, .085f), (.050f, .060f), (.040f, .046f), (.030f, .046f)]; const int Fresh = 700;
    /// <summary>Pistes de la nuit, pour les captures.</summary>
    public readonly List<(int Kind, V2 P)> Old = [];
    readonly MultiMesh _new; int _next; readonly Relief _r; readonly Ground _g; readonly bool _snow; readonly ShaderMaterial _mat;
    public PrintsView(Node3D root, Relief r, Ground g, Forest f, Season s)
    {
        (_r, _g, _snow) = (r, g, s == Season.Winter); _mat = Gfx.Mat("trace", ("shape", Shapes())); var mesh = new PlaneMesh { Size = new(1, 1), SubdivideDepth = 3, SubdivideWidth = 1, Material = _mat };
        _new = Make(root, mesh, Fresh); for (int i = 0; i < Fresh; i++) { _new.SetInstanceTransform(i, new(Basis.Identity, new(0, -500, 0))); _new.SetInstanceCustomData(i, new(0, 1, 0, 0)); }
        var l = new List<(Transform3D T, Color C)>(); Night(l, f); var old = Make(root, mesh, Math.Max(1, l.Count)); for (int i = 0; i < l.Count; i++) { old.SetInstanceTransform(i, l[i].T); old.SetInstanceCustomData(i, l[i].C); Old.Add(((int)l[i].C.R, new(l[i].T.Origin.X, l[i].T.Origin.Z))); } GD.Print($"TRACES {l.Count} empreintes de la nuit");
    }
    static MultiMesh Make(Node3D root, Mesh m, int n) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = m, InstanceCount = n }; root.AddChild(new MultiMeshInstance3D { Multimesh = mm, CustomAabb = new(new(-600, -100, -600), new(1200, 250, 1200)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); return mm; }
    /// <summary>Profondeur de l'empreinte à cet endroit : pleine dans la neige, selon la boue ailleurs. Rien sur les feuilles sèches.</summary>
    float Take(V2 p) => _snow ? _g.Bed(p.X, p.Y) > .4f ? 0 : 1 : Relief.Smoothstep(.30f, .62f, _g.Mud(p.X, p.Y)) * (_g.Bed(p.X, p.Y) > .4f ? 0 : .85f);
    /// <summary>dir : sens de la marche.</summary>
    static Transform3D Place(Print k, V2 p, V2 dir, float scale, bool flip) { var (w, l) = Size[(int)k]; var z = new Vector3(-dir.X, 0, -dir.Y); var x = new Vector3(dir.Y, 0, -dir.X) * -1; if (flip) x = -x; return new(new Basis(x * (w * 1.5f * scale), Vector3.Up, z * (l * 1.5f * scale)), new(p.X, 0, p.Y)); }
    void Add(Print k, V2 p, V2 dir, float scale, bool flip) { float t = Take(p); if (t < .05f) return; dir = V2.Normalize(dir); _new.SetInstanceTransform(_next, Place(k, p, dir, scale, flip)); _new.SetInstanceCustomData(_next, new((float)k, k == Print.Boot ? 26 : 16, t, 0)); _next = (_next + 1) % Fresh; }
    public void Walk(V2 p, float yaw, int side, float speed) { var f = new V2(-MathF.Sin(yaw), -MathF.Cos(yaw)); var r = new V2(-f.Y, f.X); Add(Print.Boot, p + r * (side * .095f) + f * .12f, f + r * (side * .13f), 1, side < 0); }
    public void Beasts(List<Mammal> l) { foreach (var m in l) if (!m.Gone && m.Q.Step >= 0 && m.Q.On == null) for (int f = 0; f < 4; f++) if (m.Q.Fell[f]) { var k = m.Skin switch { "chevrette" or "brocard" or "faon" or "cerf" or "biche" or "faon_biche" => Print.Deer, "laie" or "marcassin" => Print.Boar, "renarde" or "renardeau" => Print.Fox, _ when m is Squirrel => Print.Squirrel, _ => Print.Deer }; var p = m.Q.Foot(f); Add(k, new(p.X, p.Z), Quadruped.Dir(m.Q.Yaw), m.Skin switch { "faon" or "marcassin" or "renardeau" => .5f, "cerf" => 1.75f, "biche" => 1.35f, _ => m is Squirrel && f < 2 ? .72f : 1 }, f % 2 == 1); } }
    /// <summary>Ce que la nuit a écrit : chevreuils, renard, sangliers, oiseaux au matin.</summary>
    void Night(List<(Transform3D, Color)> l, Forest f)
    {
        var rnd = new Random(2027); float U(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
        void Track(Print k, float step, float wide, float len, int abreast)
        {
            var (o, d) = _r.OnTrail(U(0, _r.TrailLength)); float a = U(0, MathF.Tau), seed = U(0, 900); var p = o - new V2(MathF.Cos(a), MathF.Sin(a)) * len * U(.35f, .5f); for (int q = 0; q < abreast; q++)
            {
                var at = p + new V2(U(-2, 2), U(-2, 2)); float h = a; bool left = false; for (float t = 0; t < len; t += step)
                {
                    h = a + (Noise.Fbm(t * .045f, seed + q * 3.7f, 3, 77) - .5f) * 3.4f; var dir = new V2(MathF.Cos(h), MathF.Sin(h)); foreach (var tr in f.TreesNear(at.X, at.Y)) { var e = at - new V2(tr.X, tr.Z); float dd = e.Length(); if (dd < tr.R + .5f && dd > .01f) at += e / dd * (tr.R + .5f - dd); }
                    at += dir * step; if (!Relief.Inside(at.X, at.Y, 4)) break; left = !left; var side = new V2(-dir.Y, dir.X) * (left ? wide : -wide); var w = at + side + dir * U(-.03f, .03f); float take = Take(w); if (take < .05f) continue; l.Add((Place(k, w, V2.Normalize(dir + side * .8f), U(.92f, 1.06f), left), new((float)k, k == Print.Boar ? 18 : 15, take * U(.7f, 1), 0))); if (k is Print.Deer or Print.Boar && U(0, 1) < .5f) l.Add((Place(k, w - dir * U(.02f, .07f), V2.Normalize(dir + side), .92f, left), new((float)k, 15, take * .7f, 0)));
                }
            }
        }
        int m = _snow ? 1 : 3; for (int i = 0; i < 7 * m; i++) Track(Print.Deer, .43f, .055f, U(60, 120), rnd.Next(1, 3)); for (int i = 0; i < 5 * m; i++) Track(Print.Fox, .31f, .018f, U(70, 130), 1); for (int i = 0; i < 2 * m; i++) Track(Print.Boar, .39f, .075f, U(60, 100), 4);
        // écureuil : d'un tronc à l'autre, les deux grands pieds posés devant les deux petites mains
        if (_snow) for (int i = 0; i < 9; i++)
        {
            var (o, _) = _r.OnTrail(U(0, _r.TrailLength)); var near = f.TreesNear(o.X, o.Y).Concat(f.TreesNear(o.X + 9, o.Y)).Concat(f.TreesNear(o.X, o.Y + 9)).Concat(f.TreesNear(o.X - 9, o.Y - 6)).Where(t => t.R > .09f).ToArray(); if (near.Length < 2) continue; var a = near[rnd.Next(near.Length)]; var b = near.OrderBy(t => MathF.Abs(V2.Distance(new(t.X, t.Z), new(a.X, a.Z)) - U(7, 14))).First(); var p0 = new V2(a.X, a.Z); var to = new V2(b.X, b.Z) - p0; float len = to.Length(); if (len < 3) continue; to /= len; float bend = U(-1.2f, 1.2f);
            for (float t = a.R + .45f; t < len - b.R - .3f; t += U(.42f, .74f)) { float w = MathF.PI * t / len; var side = new V2(-to.Y, to.X); var c = p0 + to * t + side * (bend * MathF.Sin(w)); var dir = V2.Normalize(to + side * (bend * MathF.PI / len * MathF.Cos(w))); side = new(-dir.Y, dir.X); if (Take(c) < .1f) continue; for (int s = -1; s <= 1; s += 2) { l.Add((Place(Print.Squirrel, c + side * (.036f * s) + dir * U(.055f, .075f), V2.Normalize(dir + side * (.28f * s)), U(.95f, 1.08f), s < 0), new((float)Print.Squirrel, 13, U(.75f, 1), 0))); l.Add((Place(Print.Squirrel, c + side * (.016f * s) - dir * U(0, .02f), dir, .70f, s < 0), new((float)Print.Squirrel, 11, U(.6f, .9f), 0))); } }
        }
        if (_snow) for (int i = 0; i < 46; i++) { var (o, d) = _r.OnTrail(U(0, _r.TrailLength)); var p = o + new V2(U(-7, 7), U(-7, 7)); float h = U(0, 6.28f); int n = rnd.Next(8, 30); for (int k = 0; k < n; k++) { h += U(-.4f, .4f); var dir = new V2(MathF.Cos(h), MathF.Sin(h)); p += dir * U(.10f, .19f); if (Take(p) < .1f) continue; for (int s = -1; s <= 1; s += 2) l.Add((Place(Print.Bird, p + new V2(-dir.Y, dir.X) * (.018f * s), dir, U(.9f, 1.1f), s > 0), new((float)Print.Bird, 9, U(.6f, .95f), 0))); } }
    }
    /// <summary>Planche des formes : semelle crantée, deux onglons, onglons et gardes, coussinets et griffes, trois doigts et un pouce. L'avant est en haut.</summary>
    static ImageTexture Shapes()
    {
        const int W = 512, H = 256; var im = new byte[W * H * 2]; static float El(float x, float y, float cx, float cy, float rx, float ry, float a = 0) { x -= cx; y -= cy; float c = MathF.Cos(a), s = MathF.Sin(a), u = x * c + y * s, v = -x * s + y * c; float k = MathF.Sqrt(u * u / (rx * rx) + v * v / (ry * ry)); return (1 - k) * MathF.Min(rx, ry); }
        static float Seg(float x, float y, float ax, float ay, float bx, float by, float r) { float dx = bx - ax, dy = by - ay, t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1); return r - MathF.Sqrt(MathF.Pow(x - ax - dx * t, 2) + MathF.Pow(y - ay - dy * t, 2)); }
        for (int j = 0; j < H; j++) for (int i = 0; i < W; i++)
        {
            int cx = i / 128, cy = j / 128; int k = cx == 0 ? 0 : cy == 0 ? cx : cx == 1 ? 4 : cx == 2 ? 5 : -1; if (k < 0) continue; float x = ((i % 128) / 127f * 2 - 1) * 1.5f, y = (1 - (k == 0 ? j / 255f : (j % 128) / 127f) * 2) * 1.5f, wob = (Noise.Fbm(i * .07f, j * .07f, 3, 5) - .5f) * .09f; float d = k switch
            {
                0 => MathF.Max(MathF.Max(El(x, y * 2.2f, .04f, .95f, .92f, 1.22f), El(x, y * 2.2f, -.02f, -1.45f, .70f, .74f)), El(x, y * 2.2f, 0, -.35f, .60f, 1.2f)), 1 => MathF.Max(El(x, y, -.40f - .10f * y * -1, -.02f, .33f, .98f, -.10f), El(x, y, .40f + .10f * y * -1, -.02f, .33f, .98f, .10f)),
                2 => MathF.Max(MathF.Max(El(x, y, -.36f, .15f, .34f, .80f, -.06f), El(x, y, .36f, .15f, .34f, .80f, .06f)), MathF.Max(El(x, y, -.74f, -.85f, .15f, .22f, .5f), El(x, y, .74f, -.85f, .15f, .22f, -.5f))),
                3 => MathF.Max(MathF.Max(El(x, y, 0, -.42f, .42f, .34f), MathF.Max(El(x, y, -.24f, .52f, .19f, .30f, .08f), El(x, y, .24f, .52f, .19f, .30f, -.08f))), MathF.Max(MathF.Max(El(x, y, -.62f, .05f, .18f, .28f, .3f), El(x, y, .62f, .05f, .18f, .28f, -.3f)), MathF.Max(Seg(x, y, -.26f, .92f, -.27f, 1.05f, .045f), Seg(x, y, .26f, .92f, .27f, 1.05f, .045f)))),
                5 => MathF.Max(MathF.Max(El(x, y, 0, -.38f, .40f, .62f), MathF.Max(El(x, y, -.26f, -.02f, .20f, .24f), El(x, y, .26f, -.02f, .20f, .24f))), MathF.Max(MathF.Max(Seg(x, y, -.08f, .1f, -.13f, .98f, .095f), Seg(x, y, .12f, .1f, .20f, .94f, .095f)), MathF.Max(MathF.Max(Seg(x, y, -.26f, .05f, -.46f, .78f, .09f), Seg(x, y, .30f, .05f, .54f, .68f, .09f)), Seg(x, y, .30f, -.15f, .80f, .26f, .085f)))),
                _ => MathF.Max(MathF.Max(Seg(x, y, 0, -.1f, 0, .95f, .075f), Seg(x, y, 0, -.1f, -.52f, .72f, .07f)), MathF.Max(Seg(x, y, 0, -.1f, .52f, .72f, .07f), Seg(x, y, 0, -.1f, 0, -.85f, .075f))),
            } + wob * (k == 0 ? .7f : 1); float soft = k == 0 ? .16f : .12f, deep = Relief.Smoothstep(-.02f, soft, d), rim = Relief.Smoothstep(-.34f, -.04f, d) * (1 - Relief.Smoothstep(-.04f, .05f, d));
            if (k == 0) { float lug = Relief.Smoothstep(.25f, .55f, MathF.Abs(MathF.Sin(y * 13 + MathF.Abs(x) * 5))) * Relief.Smoothstep(.10f, .22f, d); deep *= .72f + .28f * lug; } im[(j * W + i) * 2] = (byte)(255 * Math.Clamp(deep, 0, 1)); im[(j * W + i) * 2 + 1] = (byte)(255 * Math.Clamp(rim * (.7f + 1.2f * MathF.Abs(wob) * 8), 0, 1));
        }
        var g = Image.CreateFromData(W, H, false, Image.Format.Rg8, im); g.GenerateMipmaps(); return ImageTexture.CreateFromImage(g);
    }
}
