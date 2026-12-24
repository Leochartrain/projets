using System.Numerics;
namespace SousBois.Sim;

/// <summary>Un bout de branche presque horizontal, bien en vue du sentier, où une nichée tient serrée.</summary>
public sealed class Rail(Bough g, float s, float view, Vector3 front)
{
    public readonly Bough G = g; /* milieu de la rangée, qualité de la vue, côté dégagé */ public readonly float S = s, View = view; public readonly Vector3 Front = front; readonly Vector3 _root = new(g.T.T.X, g.T.T.Y, g.T.T.Z); public Vector3 P => At(S).P;
    public Spot At(float s) { s = Math.Clamp(s, .03f, G.Length - .02f); var d = G.Dir(s); var up = Vector3.Normalize(Vector3.UnitY - d * d.Y); return new(G.At(s) + up * (G.R(s) * .92f), up, d, G.Sway * G.Sway, G.Phase, _root); }
}

/// <summary>La bande de mésanges à longue queue. Elle fait le tour du lieu, d'arbre en arbre, les oiseaux l'un derrière l'autre. Au printemps, sa nichée tout juste sortie se serre sur une branche basse et les adultes la ravitaillent.</summary>
public sealed class Band
{
    /// <summary>Place d'un jeune serré contre ses voisins, et d'un adulte qui se glisse dans la rangée.</summary>
    public const float Gap = .035f, Wide = .044f; public readonly Aviary A; public readonly List<Bird> Flock = [], Young = [], Line = []; public readonly List<Rail> Rails = []; public Rail? Rail; public Bird? Feeder; public float Clock; readonly Random R; Vector2 _at, _from; float _moved = -99, _stay, _s, _o; readonly int _way;
    float Rnd(float a, float b) => a + (b - a) * R.NextSingle(); Fauna F => A.F; public Vector2 At => _at;

    public Band(Aviary a, int seed) { A = a; R = new(seed); _way = R.Next(2) * 2 - 1; _s = Rnd(0, F.Relief.TrailLength); _o = Rnd(-14, 14); _at = _from = Point(_s, _o); _stay = Rnd(5, 40); if (F.Season == Season.Spring) _stay = Rnd(420, 800); }
    Vector2 Point(float s, float o) { float l = F.Relief.TrailLength; var (p, d) = F.Relief.OnTrail((s % l + l) % l); return p + new Vector2(-d.Y, d.X) * o; }

    /// <summary>Où se tient la bande pour cet oiseau : chacun a son retard, ils passent d'un arbre à l'autre en file.</summary>
    public Vector2 Place(Bird b) => Rail != null || Clock - _moved > b.Slack ? _at : _from;
    public void Step(float dt)
    {
        Clock += dt; if (Feeder is { } f && !Line.Contains(f)) Feeder = null; if (Rail != null) { _at = new(Rail.P.X, Rail.P.Z); if ((_stay -= dt) <= 0 && Feeder == null && Rails.Count > 1) { Shift(); _stay = Rail == Rails[0] ? Rnd(480, 900) : Rnd(120, 260); } return; } if ((_stay -= dt) > 0) return;
        // l'arbre suivant, à une dizaine de mètres : le long de la boucle, tantôt d'un côté du sentier, tantôt de l'autre
        float best = -1e9f, s1 = _s, o1 = _o; for (int k = 0; k < 14; k++) { float s = _s + _way * Rnd(6, 14), o = Math.Clamp(_o + Rnd(-10, 10), -25, 25); var p = Point(s, o); if (!Relief.Inside(p.X, p.Y, 18) || F.Relief.TrailAt(p.X, p.Y) > 30) continue; float v = Rnd(0, 1) + 1.4f * MathF.Min(1, A.Room(p, K.Low, K.High) / 40f) - (F.Walker.Present && Vector2.Distance(p, new(F.Walker.P.X, F.Walker.P.Z)) < 5 ? 2 : 0); if (v > best) { best = v; s1 = s; o1 = o; } }
        _s = s1; _o = o1; _from = _at; _at = Point(_s, _o); _moved = Clock; _stay = Rnd(18, 70);
    }
    static BirdKind K => BirdKind.LongTail; /* la nichée change de branche, les jeunes un par un */ void Shift() { Rail = Rail == Rails[0] ? Rails[1 + R.Next(Rails.Count - 1)] : Rails[0]; Line.Clear(); }

    // ---- la rangée : chacun tient sa place, elle s'ouvre pour laisser entrer un adulte
    public float Slot(Bird b) { float w = 0, me = 0; foreach (var o in Line) { float h = o.Child ? Gap : Wide; if (o == b) me = w + h / 2; w += h; } return Rail!.S + me - w / 2; }
    /// <summary>Un jeune se serre à un bout, ou force le passage ; un adulte se pose contre celui qu'il vient nourrir.</summary>
    public Spot Join(Bird b, Bird? ward = null) { Line.Remove(b); int n = Line.Count, k = ward != null ? Line.IndexOf(ward) + R.Next(2) : R.NextSingle() < .3f ? R.Next(n + 1) : R.Next(2) * n; Line.Insert(k, b); if (ward != null) Feeder = b; return Rail!.At(Slot(b)); }
    public void Leave(Bird b) { Line.Remove(b); if (Feeder == b) Feeder = null; }
    /// <summary>Le plus affamé des jeunes en place.</summary>
    public Bird? Ward() { Bird? w = null; float top = -1; foreach (var c in Line) if (c.InRow && Clock - c.Fed + Rnd(0, 40) is var h && h > top) { top = h; w = c; } return w; }
    public bool Safe => !F.Walker.Present || F.Walker.Still > 20 || Vector3.Distance(F.Walker.P, Rail!.P) > 3.2f;

    /// <summary>Les branches où une nichée de n jeunes peut tenir : sept fois la largeur d'un oiseau, presque à plat, ni trop grosse ni trop fine. La première est la mieux vue, les autres sont à portée d'aile.</summary>
    public static List<Rail> Seats(Fauna f, int n)
    {
        var l = new List<Rail>(); var r = f.Relief; float half = n * Gap / 2 + .03f; var line = r.TrailLine; int by = Math.Max(1, (int)(3 * line.Length / r.TrailLength)); foreach (var (plants, models) in new[] { (f.Forest.Trees, f.Forest.TreeModels), (f.Forest.Shrubs, f.Forest.ShrubModels) }) foreach (var p in plants)
            {
                if (r.TrailAt(p.X, p.Z) is < 2 or > 11 || !Relief.Inside(p.X, p.Z, 14)) continue; var st = new Stem(p, models[p.Variant]); Rail? best = null; foreach (var b in st.Boughs.Concat(st.M.Stubs.Select((x, i) => new Bough(st, x, 1000 + i))))
                {
                    var out0 = b.P[1] - b.P[0]; float exit = st.Radius(b.H) / MathF.Max(.35f, new Vector2(out0.X, out0.Z).Length() / out0.Length()) + 2 * b.R0; if (b.Length < 2 * half + exit) continue; for (float s = half + exit; s < b.Length - half; s += .05f)
                    {
                        var q = b.At(s); float h = q.Y - r.Height(q.X, q.Z); if (h is < 1.3f or > 6.6f || b.R(s - half) > .024f || b.R(s + half) < .0032f) continue; var e0 = b.At(s - half); var e1 = b.At(s + half); var d = Vector3.Normalize(e1 - e0); if (MathF.Abs(d.Y) > .32f || Vector3.Distance(q, (e0 + e1) / 2) > .025f) continue;
                        var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, d)); int t = Relief.Nearest(line, new(q.X, q.Z)); float a0 = 0, a1 = 0; void Look(bool leaves) { a0 = a1 = 0; for (int k = -6; k <= 6; k++) { var g = line[((t + k * by) % line.Length + line.Length) % line.Length]; var eye = new Vector3(g.X, r.Height(g.X, g.Y) + 1.62f, g.Y); float dist = Vector3.Distance(eye, q); if (dist is < 2.4f or > 13) continue; var to = (eye - q) / dist; float face = Vector3.Dot(to, side), w = f.Vista.Clear(q + Vector3.UnitY * .03f, eye) * MathF.Abs(face) * MathF.Min(1, 4.5f / dist); if (leaves && w > .02f) w *= st.M.Veil(st.Local(q + Vector3.UnitY * .03f), st.Local(eye), .85f); if (face > 0) a0 += w; else a1 += w; } } Look(false); float hope = MathF.Max(a0, a1) * Relief.Smoothstep(7.6f, 3.4f, h); if (hope < .25f || best != null && hope <= best.View) continue; Look(true);
                        float v = MathF.Max(a0, a1) * Relief.Smoothstep(7.6f, 3.4f, h); if (v > .25f && (best == null || v > best.View)) best = new(b, s, v, a0 > a1 ? side : -side);
                    }
                }
                if (best != null) l.Add(best);
            }
        if (l.Count == 0) return l; List<Rail> Around(Rail a) => [.. l.Where(b => b != a && Vector3.Distance(a.P, b.P) < 30).OrderByDescending(b => b.View).Take(3)]; var main = l.MaxBy(a => a.View + .45f * Around(a).Take(2).Sum(b => b.View))!; return [main, .. Around(main)];
    }
}
