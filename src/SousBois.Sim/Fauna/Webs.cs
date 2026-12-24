using System.Numerics;
namespace SousBois.Sim;

public enum WebKind { Metellina, Araneus, Linyphia }
/// <summary>Attache d'une toile : un point d'une vraie branche, dont elle suit le balancement.</summary>
public readonly record struct Tie(Vector3 P, float Sway, float Phase);
/// <summary>Un bout de fil. Drop : rayon moyen de ses gouttes de rosée ; Step : écart entre elles ; Along : longueur déjà parcourue ; Id : hasard propre au fil. Rank et Pitch : rang et écart d'une spire ; de loin, les rangs élevés s'effacent pour qu'on distingue encore des cercles.</summary>
public readonly record struct Silk(Vector3 A, Vector3 B, float Drop, float Step, float Along, float Id, float Rank = 0, float Pitch = 0);

/// <summary>
/// Une toile et son araignée. Toile ronde : cadre entre trois branches, rayons, spirale aux gouttes serrées. Nappe : un voile bombé, suspendu à des dizaines de fils.
/// Les mesures viennent de docs/ethogrammes/araignees.md.
/// </summary>
public sealed class Web
{
    public readonly WebKind Kind; public readonly Tie[] Ties; public readonly Vector3 Hub, Side, Up, N, Root; public readonly float R, Size, Dew; public readonly List<Silk> Threads = []; public int Spokes { get; private set; } readonly Vector2[] _q; readonly float _bary;
    // l'araignée, dans le plan de la toile : place, cap (angle depuis Side), chemin parcouru
    public Vector2 At, Prey; public float Head, Walked; public bool Caught; public string Doing = "attend au moyeu"; readonly Vector2 _den; float _t, _next, _head; bool _seen;
    public bool Sheet => Kind == WebKind.Linyphia; readonly Random _r;
    float U(float a, float b) => a + (b - a) * _r.NextSingle();

    internal Web(WebKind kind, Tie[] ties, Vector3 hub, Vector3 n, Vector3 root, float radius, float dew, Vector3[] twigs, int seed)
    {
        _r = new(seed); (Kind, Ties, Root, R, Dew) = (kind, ties, root, radius, dew); N = n; var h = Vector3.Cross(n, Vector3.UnitY); Side = h.LengthSquared() < .01f ? Vector3.UnitX : Vector3.Normalize(h); Up = Vector3.Normalize(Vector3.Cross(Side, N)); if (Up.Y < 0) { Up = -Up; Side = -Side; }
        Hub = Sheet ? hub : hub + Up * (radius * .11f); /* moyeu décalé vers le haut : plus de spires en bas */ _q = [.. ties.Select(t => Flat(t.P))]; _bary = Cross(_q[1] - _q[0], _q[2] - _q[0]); Size = kind switch { WebKind.Araneus => U(.0095f, .0150f), WebKind.Linyphia => U(.0046f, .0060f), _ => U(.0042f, .0060f) };
        if (Sheet) Veil(twigs); else Orb(); _den = _q.OrderByDescending(p => p.Y).First() * .93f; if (Sheet) _den = Vector2.Normalize(_den + new Vector2(.001f, 0)) * R * .8f; Head = _head = Sheet ? U(0, MathF.Tau) : -MathF.PI / 2 + U(-.12f, .12f); _t = U(2, 30); _next = U(20, 1100);
    }
    static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
    public Vector2 Flat(Vector3 p) => new(Vector3.Dot(p - Hub, Side), Vector3.Dot(p - Hub, Up));
    /// <summary>Point de la toile : son poids et celui de la rosée la creusent un peu ; la nappe, elle, est bombée.</summary>
    public Vector3 Point(Vector2 q) { float k = MathF.Max(0, 1 - q.LengthSquared() / (R * R * 1.5f)); return Hub + Side * q.X + Up * q.Y + (Sheet ? N * (R * .20f * k) : new Vector3(0, -R * .035f * k, 0)); }
    /// <summary>Part de chacune des trois attaches dans le mouvement d'un point, puis souplesse de la toile à cet endroit.</summary>
    public Vector4 Hold(Vector3 p) { var q = Flat(p); if (MathF.Abs(_bary) < 1e-6f) return new(1, 0, 0, 0); float b = Cross(q - _q[0], _q[2] - _q[0]) / _bary, c = Cross(_q[1] - _q[0], q - _q[0]) / _bary; b = Math.Clamp(b, 0, 1); c = Math.Clamp(c, 0, 1 - b); return new(1 - b - c, b, c, MathF.Max(0, 1 - q.LengthSquared() / (R * R * 1.7f))); }
    /// <summary>Déplacement dû au vent : même calcul que toile.gdshader.</summary>
    public Vector3 Drift(Wind w, Vector3 p)
    {
        var h = Hold(p); var o = Vector3.Zero; for (int i = 0; i < 3; i++) o += w.At(Ties[i].P, Root, Ties[i].Sway, Ties[i].Phase, Ties[i].Sway * 1.2f) * (i == 0 ? h.X : i == 1 ? h.Y : h.Z);
        return o + N * (h.W * R * w.Local(Root.X, Root.Z) * (.10f + .13f * MathF.Sin(w.T * 2.3f + Root.X * 3) + .05f * MathF.Sin(w.T * 6.1f + Root.Z * 5)));
    }

    // ---------- tissage
    static float Rank(int turn) => turn % 4 == 0 ? 0 : turn % 2 == 0 ? .5f : 1;
    void Line(Vector3 a, Vector3 b, float drop, float step, int parts, float sag, ref float along, float id, float rank = 0, float pitch = 0)
    {
        float l = Vector3.Distance(a, b); var last = a; for (int i = 1; i <= parts; i++) { float t = i / (float)parts; var p = Vector3.Lerp(a, b, t) - new Vector3(0, sag * l * 4 * t * (1 - t), 0); Threads.Add(new(last, p, drop, step, along, id, rank, pitch)); along += Vector3.Distance(last, p); last = p; }
    }
    void One(Vector3 a, Vector3 b, float drop, float step, int parts, float sag) { float z = 0; Line(a, b, drop, step, parts, sag, ref z, U(0, 1)); }
    void Orb()
    {
        bool big = Kind == WebKind.Araneus; int n = Spokes = big ? _r.Next(25, 31) : _r.Next(18, 24); float mm = .001f * Dew, frame = .17f * mm; var loop = new List<Vector2>();
        // cadre : trois grands fils entre les branches, et un fil qui coupe chaque angle ; les rayons les tirent un peu vers le centre
        void Bow(Vector2 a, Vector2 b, float pull) { for (int i = 0; i < 6; i++) { float t = i / 6f; var p = Vector2.Lerp(a, b, t); loop.Add(p - Vector2.Normalize(p) * (pull * Vector2.Distance(a, b) * 4 * t * (1 - t))); } }
        var cut = new (Vector2 A, Vector2 B)[3]; for (int i = 0; i < 3; i++)
        {
            var q = _q[i]; float d = q.Length(), k = MathF.Min(d * .80f, R * U(1.03f, 1.16f)); var o = q / d; Vector2 On(Vector2 to) => Vector2.Lerp(q, to, Math.Clamp((d - k) / MathF.Max(1e-4f, d - Vector2.Dot(to, o)), .02f, .48f)); cut[i] = (On(_q[(i + 2) % 3]), On(_q[(i + 1) % 3]));
            One(Point(cut[i].A), Ties[i].P, frame, .0019f, 2, .004f); One(Point(cut[i].B), Ties[i].P, frame, .0019f, 2, .004f);
        }
        for (int i = 0; i < 3; i++) { Bow(cut[i].A, cut[i].B, .10f); Bow(cut[i].B, cut[(i + 1) % 3].A, .045f); } for (int i = 0; i < loop.Count; i++) One(Point(loop[i]), Point(loop[(i + 1) % loop.Count]), frame, .0019f, 1, 0);
        float Edge(float a) { var d = new Vector2(MathF.Cos(a), MathF.Sin(a)); for (int i = 0; i < loop.Count; i++) { var p = loop[i]; var e = loop[(i + 1) % loop.Count] - p; float c = Cross(d, e); if (MathF.Abs(c) < 1e-9f) continue; float t = Cross(p, e) / c, u = Cross(p, d) / c; if (t > 0 && u >= -1e-4f && u <= 1.0001f) return t; } return R; }
        // rayons : jamais tout à fait réguliers
        var ang = new float[n + 1]; float sum = 0; var gap = new float[n]; for (int i = 0; i < n; i++) sum += gap[i] = U(.74f, 1.26f); ang[0] = U(0, MathF.Tau); for (int i = 0; i < n; i++) ang[i + 1] = ang[i] + gap[i] / sum * MathF.Tau; var end = new float[n + 1]; for (int i = 0; i <= n; i++) end[i] = Edge(ang[i % n]); Vector2 P(int k, float r) => new Vector2(MathF.Cos(ang[k]), MathF.Sin(ang[k])) * r;
        float open = R * (big ? .035f : .085f); for (int i = 0; i < n; i++) One(Point(P(i, open * U(.85f, 1.1f))), Point(P(i, end[i])), .105f * mm, .0014f, 3, .003f);
        // contour de la spirale : elle s'arrête avant le cadre et ne part jamais en pointe dans un coin
        var lim = new float[n + 1]; for (int i = 0; i < n; i++) lim[i] = MathF.Min(end[i] * .975f, R * 1.28f) * U(.965f, 1); for (int q = 0; q < 12; q++) for (int i = 0; i < n; i++) lim[i] = MathF.Min(lim[i], (lim[(i + 1) % n] + lim[(i + n - 1) % n]) * .515f); lim[n] = lim[0];
        // moyeu : quelques tours serrés et secs, puis une zone libre avant la spirale collante
        float hub = R * (big ? .13f : .16f), free = R * (big ? .22f : .25f), id = U(0, 1), along = 0; int tight = big ? 7 : 5; for (int m = 0; m < tight; m++) for (int k = 0; k < n; k++) { float a = open + (hub - open) * (m + k / (float)n) / tight, b = open + (hub - open) * (m + (k + 1f) / n) / tight; Line(Point(P(k, a)), Point(P(k + 1, b)), .060f * mm, .0016f, 1, 0, ref along, id, Rank(m), (hub - open) / tight); }
        float pitch = big ? U(.0030f, .0037f) : U(.0021f, .0027f); var hole = new (float A, float R, float W)[_r.Next(0, 3)]; for (int i = 0; i < hole.Length; i++) hole[i] = (U(0, MathF.Tau), R * U(.45f, .95f), U(.16f, .42f)); id = U(0, 1);
        float Rad(int k, int m) { int s = m * n + k; m = s / n; k = s % n; float up = MathF.Sin(ang[k]); return (free + pitch * (m + k / (float)n)) * (1 + .07f * up) + (Noise.Rnd(k, m, (int)(id * 9999)) - .5f) * pitch * .30f; }
        for (int m = 0; m < 200; m++)
        {
            bool any = false; for (int k = 0; k < n; k++)
            {
                float a = Rad(k, m), b = Rad(k + 1, m); if (a > lim[k] || b > lim[k + 1]) continue; any = true; float th = (ang[k] + ang[k + 1]) / 2; bool torn = _r.NextSingle() < .006f; foreach (var h in hole) if (MathF.Abs(MathF.IEEERemainder(th - h.A, MathF.Tau)) < h.W * (1 - MathF.Abs(a - h.R) / (R * .22f)) && _r.NextSingle() < .9f) torn = true;
                var p = Point(P(k, a)); var q = Point(P(k + 1, b)); float l = Vector3.Distance(p, q); if (torn) { along += l; if (_r.NextSingle() < .10f) One(p, p - new Vector3(U(-.2f, .2f), 1, U(-.2f, .2f)) * (l * U(.8f, 2.2f)), .15f * mm, .0010f, 2, 0); continue; }
                Line(p, q, .235f * mm, .00092f, 2, .035f, ref along, id, Rank(m), pitch);
            }
            if (!any) break;
        }
    }
    /// <summary>Nappe de linyphie : un réseau de fils sans ordre, et le chapiteau qui la tient.</summary>
    void Veil(Vector3[] twigs)
    {
        float mm = .001f * Dew, g = MathF.Max(.0052f, R * .055f); int w = (int)(R * 1.15f / g) + 1, seed = _r.Next(9999); var at = new Dictionary<(int, int), Vector3>(); float Rim(Vector2 q) => R * (.80f + .34f * Noise.Fbm(MathF.Atan2(q.Y, q.X) * .9f + seed % 97, .5f, 2, 5));
        for (int j = -w; j <= w; j++) for (int i = -w; i <= w; i++) { var q = new Vector2((i + (j & 1) * .5f + U(-.42f, .42f)) * g, (j * .87f + U(-.42f, .42f)) * g); if (q.Length() < Rim(q)) at[(i, j)] = Point(q) + N * U(-.0012f, .0012f); }
        var all = at.Values.ToArray(); if (all.Length < 12) return; foreach (var (k, p) in at) foreach (var (i, j) in new[] { (1, 0), (k.Item2 & 1, 1), ((k.Item2 & 1) - 1, 1) }) if (_r.NextSingle() < .70f && at.TryGetValue((k.Item1 + i, k.Item2 + j), out var q)) One(p, q, .150f * mm, .00125f, 1, 0);
        for (int i = 0; i < 46; i++) { var a = all[_r.Next(all.Length)]; var b = all[_r.Next(all.Length)]; if (Vector3.Distance(a, b) < R * 1.1f) One(a, b, .125f * mm, .0013f, 2, .01f); }
        foreach (var t in twigs) { int m = t.Y > Hub.Y + R * .1f ? _r.Next(4, 9) : _r.Next(2, 4); for (int i = 0; i < m; i++) { Vector3 best = default; float bd = 1e9f; for (int k = 0; k < 9; k++) { var a = all[_r.Next(all.Length)]; float d = Vector2.Distance(new(a.X, a.Z), new(t.X, t.Z)); if (d < bd) { bd = d; best = a; } } One(best, t, .115f * mm, .0017f, 2, .006f); } }
        // fils d'arrêt croisés au-dessus du voile : les insectes s'y cognent et tombent
        for (int i = 0; i < 26 && twigs.Length > 2; i++) { var a = twigs[_r.Next(twigs.Length)]; var b = twigs[_r.Next(twigs.Length)]; var c = all[_r.Next(all.Length)]; if (a.Y < Hub.Y || b.Y < Hub.Y || a == b) continue; var m = Vector3.Lerp(a, b, U(.2f, .8f)); One(m, c, .105f * mm, .0018f, 2, .004f); One(a, b, .105f * mm, .0018f, 2, .006f); }
    }

    // ---------- la vie de l'araignée
    enum State { Wait, Feel, Run, Wrap, Back, Eat, Flee, Hide }
    State _s = State.Wait;
    bool Go(Vector2 to, float speed, float dt) { var d = to - At; float l = d.Length(); if (l < .002f) return true; Face(MathF.Atan2(d.Y, d.X), dt * 14); float s = MathF.Min(l, speed * dt); At += d / l * s; Walked += s; return l - s < .002f; }
    void Face(float a, float k) { float d = MathF.IEEERemainder(a - Head, MathF.Tau); Head += Math.Clamp(d, -k, k); }
    internal void Step(float dt, Vector3 eye, float speed)
    {
        _t -= dt; float d = Vector3.Distance(eye, Hub), slow = Kind == WebKind.Araneus ? 1 : .8f; if (d < .40f + .10f * speed && _s is not (State.Flee or State.Hide)) { _s = State.Flee; _seen = true; }
        switch (_s)
        {
            case State.Wait: Doing = Sheet ? "attend sous la nappe" : "attend au moyeu"; Face(_head, dt * 2); if (_t < 0) { _t = U(6, 40); _head += U(-.16f, .16f); if (!Sheet) _head = Math.Clamp(_head, -1.85f, -1.3f); } if ((_next -= dt) < 0) { float a = U(0, MathF.Tau); Prey = new Vector2(MathF.Cos(a), MathF.Sin(a)) * (R * U(.35f, .85f)); Caught = true; _s = State.Feel; _t = U(.25f, 1.1f); } break;
            case State.Feel: Doing = "sent vibrer un fil"; Face(MathF.Atan2(Prey.Y - At.Y, Prey.X - At.X), dt * 9); if (_t < 0) _s = State.Run; break;
            case State.Run: Doing = "court sur la proie"; if (Go(Prey * (1 - Size * .8f / MathF.Max(Prey.Length(), .01f)), .11f * slow, dt)) { _s = State.Wrap; _t = U(7, 16); } break;
            case State.Wrap: Doing = "emballe la proie"; Walked += dt * .008f; Face(MathF.Atan2(Prey.Y - At.Y, Prey.X - At.X) + MathF.Sin(_t * 3) * .4f, dt * 5); if (_t < 0) _s = State.Back; break;
            case State.Back: Doing = "revient au centre"; if (Go(default, .045f * slow, dt)) { _s = Caught ? State.Eat : State.Wait; _t = Caught ? U(70, 260) : U(4, 20); } if (Caught) Prey = At + new Vector2(MathF.Cos(Head), MathF.Sin(Head)) * (Size * .55f); break;
            case State.Eat: Doing = "mange au centre"; Face(_head, dt * 2); Prey = At + new Vector2(MathF.Cos(Head), MathF.Sin(Head)) * (Size * .55f); if (_t < 0) { Caught = false; _s = State.Wait; _t = U(5, 30); _next = U(200, 1500); } break;
            case State.Flee: Doing = "file à l'abri"; if (Go(_den, .16f * slow, dt)) { _s = State.Hide; _t = U(35, 100); } break;
            default: Doing = "cachée au bord"; if (d < .9f && speed > .2f) _t = MathF.Max(_t, 25); if (_t < 0) { _s = State.Back; if (Caught) Caught = false; } break;
        }
    }
    /// <summary>L'araignée a déjà fui devant le promeneur.</summary>
    public bool Startled => _seen; /// <summary>Pour les essais : un moucheron se prend tout de suite.</summary>
    public void Lure() => _next = 0;
}

/// <summary>Toutes les toiles de la promenade, tendues entre de vraies branches d'arbustes le long du sentier.</summary>
public sealed class Webs
{
    public readonly List<Web> All = []; public Vector3 Walker = new(9999, 0, 0); public float WalkerSpeed; /// <summary>Pour les captures : personne n'approche.</summary>
    public bool Alone;
    public Webs(Relief r, Forest f, Cover c, Season s, Vector3 sun, int seed)
    {
        var (meta, arane, liny, dew) = s switch { Season.Spring => (30, 0, 0, 1f), Season.Summer => (14, 0, 0, .50f), Season.Autumn => (0, 26, 30, 1.12f), _ => (0, 0, 0, 0f) }; if (meta + arane + liny == 0) return;
        var leaves = new Dictionary<int, List<Vector3>>(); var rnd = new Random(seed * 53 + 11); float U(float a, float b) => a + (b - a) * rnd.NextSingle(); var found = new List<(float V, WebKind K, Tie[] T, Vector3 Hub, Vector3 N, Vector3 Root, float R, Vector3[] Twigs)>();
        foreach (var p in f.Shrubs)
        {
            float tr = r.TrailAt(p.X, p.Z); if (tr is < .7f or > 4.2f || !Relief.Inside(p.X, p.Z, 12) || p.H < .45f) continue; var st = new Stem(p, f.ShrubModels[p.Variant]); var root = new Vector3(p.X, p.Y, p.Z); var pts = new List<(Tie T, Bough G)>();
            foreach (var g in st.Boughs) for (float q = .06f; q < g.Length; q += .042f) { var a = g.At(q); float h = a.Y - r.Height(a.X, a.Z); if (h is > .14f and < 2.3f) pts.Add((new(a, g.Sway * g.Sway, g.Phase), g)); } if (pts.Count < 8) continue; var bole = new List<(Vector3 P, float R)>(); for (float h = .06f; h < MathF.Min(st.Top, 2.6f); h += .05f) bole.Add((st.Axis(h), st.Radius(h)));
            // feuilles en travers d'une toile : l'araignée tisse là où il n'y en a pas, ou presque
            int Cut(Vector3 hub, Vector3 n, float R)
            {
                if (s == Season.Winter) return 0; if (!leaves.TryGetValue(p.Variant, out var l)) f.ShrubModels[p.Variant].Leaves(lines: leaves[p.Variant] = l = []);
                var h = st.Local(hub); var nn = Vector3.Normalize(st.Local(hub + n) - h); float R2 = R * R / (p.Scale * p.Scale); int hits = 0; for (int i = 0; i < l.Count; i += 2) { var a = l[i] - h; if (a.LengthSquared() > R2 * 4 + .05f) continue; var b = l[i + 1] - h; float da = Vector3.Dot(a, nn), db = Vector3.Dot(b, nn); if (da * db < 0 && Vector3.Lerp(a, b, da / (da - db)).LengthSquared() < R2) hits++; } return hits;
            }
            var (near, line) = Look(r, p); float lean = 47 + 13 * (U(-1, 1) + U(-1, 1)); /* inclinaison recherchée sur cet arbuste : 50° en moyenne, presque toujours entre 30 et 75° */ float Seen(Vector3 hub, Vector3 n) { float best = -1; for (int k = -1; k <= 1; k++) { var o = near + line * (k * 1.6f); var to = Vector3.Normalize(hub - new Vector3(o.X, r.Height(o.X, o.Z) + 1.62f, o.Z)); float face = n == Vector3.UnitY ? .45f : MathF.Abs(Vector3.Dot(to, n)), back = MathF.Max(0, Vector3.Dot(to, sun)); best = MathF.Max(best, face < .3f ? face * .3f : face * .5f + back * .9f); } return best; }
            if (meta + arane > 0) for (int i = 0, got = 0; i < 700 && got < 6; i++)
                {
                    bool big = arane > 0; var a = pts[rnd.Next(pts.Count)]; var b = pts[rnd.Next(pts.Count)]; var d = pts[rnd.Next(pts.Count)]; float la = Vector3.Distance(b.T.P, d.T.P), lb = Vector3.Distance(d.T.P, a.T.P), lc = Vector3.Distance(a.T.P, b.T.P), per = la + lb + lc; if (per < .5f || MathF.Max(la, MathF.Max(lb, lc)) > (big ? 1.5f : .95f)) continue; var x = Vector3.Cross(b.T.P - a.T.P, d.T.P - a.T.P); float area = x.Length() / 2, ri = 2 * area / per; if (ri < (big ? .115f : .064f)) continue;
                    var n = Vector3.Normalize(x); if (n.Y < 0) n = -n; float tilt = MathF.Acos(Math.Clamp(n.Y, 0, 1)) * 57.3f; if (big ? tilt < 72 : tilt is < 30 or > 75) continue; var hub = (a.T.P * la + b.T.P * lb + d.T.P * lc) / per; float h = hub.Y - r.Height(hub.X, hub.Z); if (h < (big ? .45f : .28f) || h > 1.75f || r.TrailAt(hub.X, hub.Z) < .72f) continue; float R = MathF.Min(ri * .93f, big ? U(.12f, .17f) : U(.068f, .102f));
                    // ni branche ni tronc en travers du disque
                    bool free = true; foreach (var (q, br) in bole) { var o = q - hub; float off = Vector3.Dot(o, n); if (MathF.Abs(off) < br + .03f && (o - n * off).Length() < R * 1.1f + br) { free = false; break; } } foreach (var q in pts) { var o = q.T.P - hub; float off = Vector3.Dot(o, n); if (MathF.Abs(off) < .032f && (o - n * off).Length() < R * 1.04f) { free = false; break; } } if (!free) continue; int cut = Cut(hub, n, R * .96f); if (cut > 3) continue;
                    got++; found.Add((Seen(hub, n) - cut * .22f + MathF.Min(1.3f, c.SunAt(hub) * 3.5f) - MathF.Abs(tilt - (big ? 84 : lean)) / (big ? 60 : 12) + U(0, .5f), big ? WebKind.Araneus : WebKind.Metellina, [a.T, b.T, d.T], hub, n, root, R, []));
                }
            if (liny > 0 && p.H < 3.4f) for (int i = 0, got = 0; i < 90 && got < 3; i++)
                {
                    var a = pts[rnd.Next(pts.Count)].T; float R = U(.075f, .145f), az = U(0, MathF.Tau); var hub = a.P + new Vector3(MathF.Cos(az), 0, MathF.Sin(az)) * (R * U(.3f, 1.0f)) - new Vector3(0, U(.03f, .13f), 0); float h = hub.Y - r.Height(hub.X, hub.Z); if (h is < .16f or > 1.25f || r.TrailAt(hub.X, hub.Z) < .72f) continue; var tw = new List<Tie>(); int quad = 0, above = 0; bool free = true; foreach (var (q, br) in bole) if (MathF.Abs(q.Y - hub.Y) < .07f && Vector2.Distance(new(q.X, q.Z), new(hub.X, hub.Z)) < R * .82f + br) { free = false; break; }
                    foreach (var q in pts) { var o = q.T.P - hub; float l = MathF.Sqrt(o.X * o.X + o.Z * o.Z); if (MathF.Abs(o.Y - R * .1f) < .024f && l < R * .95f) { free = false; break; } if (l > R * 2.2f || o.Y is < -.12f or > .30f || l < R * .8f && o.Y < 0) continue; tw.Add(q.T); quad |= 1 << (int)((MathF.Atan2(o.Z, o.X) + MathF.PI) / MathF.Tau * 3.999f); if (o.Y > .02f) above++; }
                    if (!free || above < 3 || tw.Count < 6 || BitOperations.PopCount((uint)quad) < 3) continue; var pick = tw.OrderBy(_ => rnd.Next()).Take(15).ToArray(); var tie = new[] { pick[0], pick.MaxBy(t => Vector3.Distance(t.P, pick[0].P)), default }; tie[2] = pick.MaxBy(t => Vector3.Cross(t.P - tie[0].P, tie[1].P - tie[0].P).LengthSquared()); int cut = Cut(hub, Vector3.UnitY, R * .9f); if (cut > 6) continue; got++; found.Add((Seen(hub, Vector3.UnitY) - cut * .05f + MathF.Min(1.3f, c.SunAt(hub) * 3.5f) + (h < .8f ? .3f : 0) + U(0, .5f), WebKind.Linyphia, tie, hub, Vector3.UnitY, root, R, [.. pick.Select(t => t.P)]));
                }
        }
        var left = new Dictionary<WebKind, int> { [WebKind.Metellina] = meta, [WebKind.Araneus] = arane, [WebKind.Linyphia] = liny }; float apart = s == Season.Autumn ? 1.9f : 4.5f; foreach (var w in found.OrderByDescending(w => w.V)) if (left[w.K] > 0 && All.All(o => Vector3.Distance(o.Hub, w.Hub) > (o.Kind == w.K ? apart * 1.6f : apart * .5f))) { left[w.K]--; All.Add(new(w.K, w.T, w.Hub, w.N, w.Root, w.R, dew, w.Twigs, rnd.Next())); }
    }
    /// <summary>Point du sentier le plus proche d'un arbuste, et la direction de la marche à cet endroit.</summary>
    static (Vector3 P, Vector3 D) Look(Relief r, in Plant p) { float bd = 1e9f; int k = 0; for (int i = 0; i < r.TrailLine.Length; i++) { float d = Vector2.DistanceSquared(r.TrailLine[i], new(p.X, p.Z)); if (d < bd) { bd = d; k = i; } } var a = r.TrailLine[k]; var b = Vector2.Normalize(r.TrailLine[(k + 1) % r.TrailLine.Length] - a); return (new(a.X, 0, a.Y), new(b.X, 0, b.Y)); }
    /// <summary>Le corps du promeneur est debout : seule compte sa distance à plat, à hauteur d'homme.</summary>
    public void Step(float dt) { foreach (var w in All) w.Step(dt, Alone ? new(9999, 0, 0) : Walker with { Y = Math.Clamp(w.Hub.Y, Walker.Y - 1.6f, Walker.Y) }, WalkerSpeed); }
}
