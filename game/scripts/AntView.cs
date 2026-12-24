using Godot;
using SousBois.Sim;
using V2 = System.Numerics.Vector2; using V3 = System.Numerics.Vector3; using V4 = System.Numerics.Vector4;
namespace SousBois;

/// <summary>La fourmilière à l'écran : le dôme et ses aiguilles, et chaque ouvrière avec ses six pattes. Les pistes sont dessinées par le sol lui-même.</summary>
public sealed class AntView
{
    readonly Colony _c; readonly Batch _near, _far, _shade; readonly MeshInstance3D _hill, _bits; readonly Vector3 _at; readonly float[] _skin; readonly float[] _m; readonly (V2 Q, float Yaw, float At, float Sink, float Fade)[] _was; int _frame;
    /// <summary>Distance (à champ normal) où l'on ne distingue plus une fourmi, puis où ses pattes et ses antennes sont dessinées en détail.</summary>
    const float Reach = 8.5f, Close = 1.25f; const int N = Colony.N;
    public AntView(Node3D root, Colony c)
    {
        _c = c; _at = new(Colony.Site.X, c.Top(Colony.Site.X, Colony.Site.Y), Colony.Site.Y); var lift = Gfx.Keep("bosses du dome", () => Lift(c)); _skin = new float[N * N]; for (int k = 0; k < N * N; k++) _skin[k] = c.Skin[k] + lift[k]; _m = new float[c.All.Length * 12]; _was = new (V2, float, float, float, float)[c.All.Length]; for (int i = 0; i < _was.Length; i++) _was[i].Yaw = float.NaN;
        var holes = new Vector4[24]; for (int i = 0; i < Math.Min(24, c.Holes.Count); i++) { var (p, r) = c.Holes[i]; holes[i] = new(p.X, c.Top(p.X, p.Y), p.Y, r); } MeshInstance3D Put(Mesh m, bool shadow) { var n = new MeshInstance3D { Mesh = m, GIMode = GeometryInstance3D.GIModeEnum.Disabled, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off }; root.AddChild(n); return n; }
        _hill = Put(Gfx.Keep("dome", () => Gfx.Mesh(Hill(c, lift, _skin), Gfx.Mat("fourmiliere", ("tex_c", Gfx.Tex("sols/aiguilles_c.webp")), ("tex_n", Gfx.Tex("sols/aiguilles_n.webp")), ("holes", holes), ("hole_n", Math.Min(24, c.Holes.Count))))), true); _bits = Put(Gfx.Keep("aiguilles", () => Gfx.Mesh(Bits(c, lift), Gfx.Mat("aiguille"))), false);
        _near = new(root, Gfx.Keep("fourmi", () => Gfx.Mesh(Worker(true), Gfx.Mat("fourmi")))); _far = new(root, Gfx.Keep("fourmi loin", () => Gfx.Mesh(Worker(false), Gfx.Mat("fourmi")))); _shade = new(root, Gfx.Keep("ombre de fourmi", () => { var m = new MeshData(); for (int i = 0; i < 4; i++) { float x = i % 2 * 2 - 1, z = i / 2 * 2 - 1; m.Add(new(x * .46f, .02f, z * .66f + .02f), V3.UnitY, new(1, 0, 0, 1), new(x, z), V4.One); } m.Tri(0, 1, 2); m.Tri(1, 3, 2); var mat = Gfx.Mat("fourmi_ombre"); mat.RenderPriority = 2; return Gfx.Mesh(m, mat); }));
    }
    float Skin(float x, float z, float fade) { float h = Colony.On(_skin, x, z); return float.IsNaN(h) ? GroundView.Exact(x, z, fade) : h; }
    /// <summary>Place, dos et sens d'une ouvrière sur la surface réellement affichée : le corps suit la pente que ses pattes touchent.</summary>
    public void Pose(in Ant a, V3 eye, out V3 p, out V3 n, out V3 f)
    {
        _c.Pose(a, out p, out n, out f); float left = a.OnRoad ? _c.Roads[a.Road].Floor - a.At : 9; float fade = Relief.Smoothstep(8, 5, V3.Distance(p, eye)); if (left <= 0) { if (left > -.15f) { /* au pied du tronc, on part des bosses affichées, pas du sol lissé */ var r = _c.Roads[a.Road]; var b = r.Flat(r.Floor, out var t); b += new V2(-t.Y, t.X) * a.Off; p.Y += (Skin(b.X, b.Y, fade) - _c.Top(b.X, b.Y)) * Relief.Smoothstep(-.15f, 0, left); } p += n * .0016f; return; } float e = a.Long * .45f, h = Skin(p.X, p.Z, fade);
        if (left > .03f) { var g = V2.Normalize(new(f.X, f.Z)); float hf = (Skin(p.X + g.X * e, p.Z + g.Y * e, fade) - Skin(p.X - g.X * e, p.Z - g.Y * e, fade)) / (2 * e), hs = (Skin(p.X - g.Y * e, p.Z + g.X * e, fade) - Skin(p.X + g.Y * e, p.Z - g.X * e, fade)) / (2 * e); n = V3.Normalize(new(-g.X * hf + g.Y * hs, 1, -g.Y * hf - g.X * hs)); f = Colony.Along(f, n); }
        p.Y = h - a.Sink * a.Long * .9f; p += n * .0003f;
    }
    /// <param name="zoom">Rapprochement de la visée.</param>
    public void Sync(in View v, float zoom)
    {
        _frame++; float d = _at.DistanceTo(v.P) / zoom; _hill.Visible = d < 90; _bits.Visible = d < 13 && v.Column(_at - new Vector3(0, .8f, 0), 1.2f, 1.4f); _c.Zoom = zoom; _near.Begin(); _far.Begin(); _shade.Begin(); if (d < Reach + 20)
        {
            Span<float> t = stackalloc float[16]; var eye = v.P.N(); float reach = Reach * zoom; for (int i = 0; i < _c.All.Length; i++)
            {
                ref readonly var a = ref _c.All[i]; if (a.Hidden) continue; V2 q; float y = 0; if (a.OnRoad) { var r = _c.Roads[a.Road]; q = r.Flat(MathF.Min(a.At, r.Floor), out _); y = MathF.Max(0, a.At - r.Floor); } else q = a.Q; float dx = q.X - eye.X, dz = q.Y - eye.Z; if (dx * dx + dz * dz > reach * reach) continue; float gy = _c.Top(q.X, q.Y) + y; if (!v.Column(new(q.X, gy - .05f, q.Y), .1f, .06f)) continue; dx = MathF.Sqrt(dx * dx + dz * dz + (gy - eye.Y) * (gy - eye.Y)); float far = dx / zoom; if (far > Reach) continue;
                // une ouvrière immobile garde sa pose d'une image à l'autre
                var m = _m.AsSpan(i * 12, 12); var now = (q, a.Yaw, a.At + a.Off * 7, a.Sink, MathF.Round(Relief.Smoothstep(8, 5, dx) * 32)); if (_was[i] != now) { _was[i] = now; Pose(a, eye, out var p, out var n, out var f); var x = V3.Cross(n, f); m[0] = x.X; m[1] = n.X; m[2] = f.X; m[3] = p.X; m[4] = x.Y; m[5] = n.Y; m[6] = f.Y; m[7] = p.Y; m[8] = x.Z; m[9] = n.Z; m[10] = f.Z; m[11] = p.Z; }
                float s = a.Long * Relief.Smoothstep(Reach, Reach * .86f, far) * (y > Road.Up - .3f ? (Road.Up - y) / .3f : 1); if (s < .0004f) continue; if (far > 2.4f) s *= 1 + .16f * Relief.Smoothstep(2.4f, 5, far); /* un point ne doit pas scintiller */ for (int k = 0; k < 12; k++) t[k] = k % 4 == 3 ? m[k] : m[k] * s;
                t[12] = a.Phase - MathF.Floor(a.Phase); t[13] = Colony.Stride(MathF.Max(a.V, .012f), a.Long) * Colony.Stance / a.Long; t[14] = (int)a.Load + MathF.Min(1, a.Rear) * .9f; t[15] = MathF.Floor(a.Id * 99) + Math.Clamp(a.Yolk, 0, 1) * .9f; (far < Close ? _near : _far).Add(t, _frame); if (far < 2.6f && a.Sink < .1f) _shade.Add(t, _frame);
            }
        }
        _near.End(); _far.End(); _shade.End();
    }

    // ---------- le dôme
    /// <summary>Au pied, le tas épouse les bosses des feuilles mortes affichées ; plus haut, il les efface.</summary>
    static float[] Lift(Colony c) { var l = new float[N * N]; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { var p = Colony.Knot(i, j); float k = Relief.Smoothstep(.70f, 1, Colony.Ring(p)); if (k > 0) l[j * N + i] = k * (GroundView.Exact(p.X, p.Y, 1) - (c.Skin[j * N + i] - Colony.Swell(p.X, p.Y))); } return l; }
    static MeshData Hill(Colony c, float[] lift, float[] skin)
    {
        var m = new MeshData(); var at = new int[N * N]; Array.Fill(at, -1); float H(int i, int j) => skin[Math.Clamp(j, 0, N - 1) * N + Math.Clamp(i, 0, N - 1)];
        for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { var p = Colony.Knot(i, j); float u = Colony.Ring(p); if (u > 1.58f) continue; float y = H(i, j), dip = (H(i - 2, j) + H(i + 2, j) + H(i, j - 2) + H(i, j + 2) + H(i - 1, j - 1) + H(i + 1, j + 1) + H(i - 1, j + 1) + H(i + 1, j - 1)) / 8; at[j * N + i] = m.P.Count; m.Add(new(p.X, c.Skin[j * N + i], p.Y), V3.Normalize(new(H(i - 1, j) - H(i + 1, j), 2 * Colony.Pas, H(i, j - 1) - H(i, j + 1))), new(1, 0, 0, 1), p, new(u / 2, 0, 0, Math.Clamp(1.03f - (dip - y) * 42, .5f, 1)), new(lift[j * N + i], 0)); }
        for (int j = 0; j < N - 1; j++) for (int i = 0; i < N - 1; i++) { int a = at[j * N + i], b = at[j * N + i + 1], e = at[j * N + i + N], f = at[j * N + i + N + 1]; if (b < 0 || e < 0) continue; if (a >= 0) m.Tri(a, b, e); if (f >= 0) m.Tri(b, f, e); } return m;
    }
    /// <summary>Aiguilles de pin, bouts de brindilles et écailles de bourgeons en relief, posés en désordre ; quelques-uns débordent sur le sol.</summary>
    static MeshData Bits(Colony c, float[] lift)
    {
        var m = new MeshData(); var r = new Random(1207); float R(float a, float b) => a + (b - a) * r.NextSingle(); float G() => R(-1, 1) + R(-1, 1); static V3 Lin(float a, float b, float c) => new(MathF.Pow(a / 255, 2.2f), MathF.Pow(b / 255, 2.2f), MathF.Pow(c / 255, 2.2f)); V3[] tint = [Lin(128, 84, 50), Lin(150, 116, 80), Lin(92, 62, 42), Lin(112, 98, 80), Lin(84, 64, 48), Lin(156, 104, 62)];
        for (int k = 0; k < 8200; k++)
        {
            float a = R(0, MathF.Tau), u = k < 7000 ? MathF.Sqrt(R(0, 1)) * 1.04f : 1 + MathF.Abs(G()) * .42f, rim = Colony.Rim(a) * u; var p = new V2(Colony.Site.X + MathF.Cos(a) * rim, Colony.Site.Y + MathF.Sin(a) * rim); float top = Colony.On(c.Skin, p.X, p.Y); if (float.IsNaN(top) || c.Barred(p)) continue; bool hole = false; foreach (var (h, hr) in c.Holes) if (V2.Distance(h, p) < hr * .7f) hole = true; if (hole) continue;
            float type = R(0, 1), len, w; V3 col; if (type < .78f) { len = Math.Clamp(.010f + .022f * MathF.Pow(R(0, 1), 1.3f) + .024f * MathF.Pow(R(0, 1), 4), .009f, .056f); w = R(.00042f, .00064f); col = tint[r.Next(4)] * R(.62f, 1.25f); } else if (type < .88f) { len = R(.010f, .026f) + .022f * MathF.Pow(R(0, 1), 2); w = R(.0006f, .0013f); col = tint[4] * R(.6f, 1.3f); } else { len = R(.004f, .012f); w = len * R(.12f, .17f); col = tint[5] * R(.5f, 1.2f); }
            var n = c.Normal(p.X, p.Y, .02f); float yaw = R(0, MathF.Tau), tilt = type < .88f && R(0, 1) < .12f ? R(.2f, .85f) : R(-.09f, .16f), roll = R(-.5f, .5f), bend = G() * .10f * len, bump = Colony.On(lift, p.X, p.Y); var f = V3.Normalize(V3.Cross(n, new V3(MathF.Cos(yaw), 0, MathF.Sin(yaw)))); f = V3.Normalize(f + n * tilt); var x = V3.Normalize(V3.Cross(n, f) + n * roll); var up = V3.Cross(f, x); if (V3.Dot(up, n) < 0) up = -up;
            var at = new V3(p.X, top, p.Y) + n * (.0006f + R(0, .0034f) + MathF.Max(0, tilt) * len * .45f); float rank = R(0, 1); var s = new V4(col, rank);
            if (type is >= .78f and < .88f) { // brindille : un vrai petit bâton, un peu coudé aux nœuds
                int b0 = m.P.Count; const int rings = 5; float k1 = G() * .05f * len, k2 = G() * .05f * len; for (int i = 0; i < rings; i++) { float q = i / (rings - 1f) * 2 - 1, half = w * (1 - .22f * q) * (i % 2 == 1 ? 1.12f : 1); var o = at + up * w * .5f + f * (q * len * .5f) + x * (i == 1 ? k1 : i == 2 ? k1 * .4f : i == 3 ? k2 : 0) + up * (i == 2 ? k2 * .5f : 0); for (int e = 0; e < 4; e++) { float t = e * MathF.PI / 2 + .4f; var dir = x * MathF.Cos(t) + up * MathF.Sin(t); m.Add(o + dir * half, dir, new(dir, 1), new(bump, half), s); } if (i > 0) for (int e = 0; e < 4; e++) { int g = b0 + i * 4, h = (e + 1) % 4; m.Tri(g + e - 4, g + e, g + h - 4); m.Tri(g + h - 4, g + e, g + h); } } continue; }
            // les aiguilles du pin sylvestre tombent par deux, tenues par leur gaine ; le tri des ouvrières en sépare la plupart
            int two = type < .78f && len > .016f && R(0, 1) < .2f ? 2 : 1; float open = R(.08f, .30f); for (int z = 0; z < two; z++)
            {
                if (z == 1) { var foot = at - f * (len * .5f); f = V3.Normalize(f + x * open); x = V3.Normalize(V3.Cross(up, f)); if (V3.Dot(V3.Cross(f, x), n) < 0) x = -x; at = foot + f * (len * .5f); bend = -bend; }
                int b = m.P.Count; const int seg = 3; for (int i = 0; i <= seg; i++) { float q = i / (float)seg * 2 - 1, half = w * (type < .88f ? 1 - .45f * MathF.Pow(MathF.Max(0, q), 3) : 1 - .85f * q * q); var o = at + f * (q * len * .5f) + x * (bend * q * q); m.Add(o - x * half, V3.Normalize(up - x * .8f), new(x, 1), new(bump, -half), s); m.Add(o + x * half, V3.Normalize(up + x * .8f), new(x, 1), new(bump, half), s); if (i > 0) { int e = b + i * 2; m.Tri(e - 2, e - 1, e); m.Tri(e - 1, e + 1, e); } }
            }
        }
        return m;
    }

    // ---------- l'ouvrière : longueur du corps = 1, tête vers +z, dos vers +y ; les pattes ne sont que des anneaux, placés par le shader
    static MeshData Worker(bool fine)
    {
        var m = new MeshData(); V3 red = new(.300f, .078f, .024f), dark = new(.024f, .015f, .011f), limb = new(.085f, .032f, .014f); static V3 Mix(V3 a, V3 b, float k) => V3.Lerp(a, b, Math.Clamp(k, 0, 1));
        void Ball(V3 c, V3 r, int a, int b, int part, Func<V3, V3> color, bool map = false, float egg = 0) { if (!fine) (a, b) = (map ? 5 : 4, map ? 3 : 2); int k = m.P.Count; for (int j = 0; j <= b; j++) for (int i = 0; i <= a; i++) { float t = i * MathF.Tau / a, f = j * MathF.PI / b; var o = new V3(MathF.Sin(f) * MathF.Cos(t), MathF.Sin(f) * MathF.Sin(t), MathF.Cos(f)); float w = 1 + egg * o.Z * (1 - o.Z * o.Z); m.Add(c + o * r * new V3(w, w, 1), V3.Normalize(o / r), new(1, 0, 0, 1), new(part, 0), new(color(o), 1), map ? new(o.X, o.Z) : new(9, 9)); } for (int j = 0; j < b; j++) for (int i = 0; i < a; i++) { int o = k + j * (a + 1) + i, p = o + a + 1; if (j > 0) m.Tri(o, o + 1, p); if (j < b - 1) m.Tri(o + 1, p + 1, p); } }
        Ball(new(0, .250f, .398f), new(.106f, .068f, .108f), 8, 6, 0, o => Mix(red, dark, (o.Y * .9f + o.Z * .25f) * 1.8f), egg: -.35f); Ball(new(0, .258f, .222f), new(.073f, .072f, .098f), 8, 5, 0, o => Mix(red, dark, (o.Y - .45f) * 1.7f)); Ball(new(0, .245f, .060f), new(.054f, .060f, .105f), 7, 4, 0, _ => red); if (fine) Ball(new(0, .255f, -.066f), new(.036f, .062f, .017f), 6, 4, 0, _ => red * .9f);
        Ball(new(0, .250f, -.285f), new(.134f, .124f, .212f), 9, 8, 1, o => Mix(dark, red * .5f, (o.Z - .55f) * 2 - o.Y), true, .16f); if (fine) for (int s = -1; s <= 1; s += 2) Ball(new(s * .030f, .222f, .508f), new(.026f, .014f, .034f), 5, 3, 0, _ => limb);
        // proie : petite chenille ou moucheron, tenue dans les mandibules ; aiguille plus longue que la fourmi
        Ball(new(0, .262f, .615f), new(.205f, .056f, .062f), 7, 5, 5, o => new V3(.30f, .30f, .16f) * (.8f + .3f * MathF.Sin(o.X * 9))); { var a = new V3(-.78f, .20f, .42f); var b = new V3(.86f, .33f, .62f); Rod([a, (a + b) / 2 + new V3(0, .02f, .03f), b], .030f, .020f, 4, new(.26f, .145f, .070f), 0); }
        if (fine) for (int s = -1; s <= 1; s += 2) Rod([new(s * .050f, .282f, .470f), new(s * .150f, .335f, .545f), new(s * .165f, .270f, .660f), new(s * .120f, .200f, .760f)], .0105f, .0085f, s < 0 ? 2 : 3, limb, 1);
        void Rod(V3[] q, float r0, float r1, int part, V3 col, float along) { const int n = 3; for (int k = 0; k < q.Length; k++) { var d = V3.Normalize(q[Math.Min(q.Length - 1, k + 1)] - q[Math.Max(0, k - 1)]); var x = V3.Normalize(V3.Cross(d, V3.UnitY)); var y = V3.Cross(x, d); float u = k / (q.Length - 1f); for (int i = 0; i < n; i++) { float t = i * MathF.Tau / n; var o = x * MathF.Cos(t) + y * MathF.Sin(t); m.Add(q[k] + o * float.Lerp(r0, r1, u), o, new(1, 0, 0, 1), new(part, u * along), new(col, 1), new(9, 9)); } if (k == 0) continue; int b = m.P.Count - n; for (int i = 0; i < n; i++) { int f = (i + 1) % n; m.Tri(b + i - n, b + f - n, b + i); m.Tri(b + f - n, b + f, b + i); } } }
        for (int leg = 0; leg < 6; leg++) { float[] at = fine ? [0, .25f, .5f, .75f, 1] : [0, .5f, 1]; int n = fine ? 3 : 2; for (int k = 0; k < at.Length; k++) { for (int i = 0; i < n; i++) { float t = i * MathF.Tau / n; var o = new V3(MathF.Cos(t), MathF.Sin(t), 0); m.Add(o, fine ? o : V3.UnitY, new(1, 0, 0, 1), new(10 + leg, at[k]), new(Mix(limb * 1.5f, limb * .55f, at[k]), 1), new(9, 9)); } if (k == 0) continue; int b = m.P.Count - n; for (int i = 0; i < (fine ? n : 1); i++) { int f = (i + 1) % n; m.Tri(b + i - n, b + f - n, b + i); m.Tri(b + f - n, b + f, b + i); } } }
        return m;
    }
}
