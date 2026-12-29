using System.Numerics;
namespace SousBois.Sim;

public enum AntLoad : byte { None, Needle, Prey, Honey }
public enum AntState : byte { Inside, Out, Roam, Haul, Enter, Join, March, Crown, Bask, Settle }

/// <summary>Une ouvrière. Sur le dôme : place Q et cap Yaw. Sur une piste : abscisse At, écart Off à l'axe, cap Yaw compté depuis l'axe.</summary>
public struct Ant
{
    public AntState S; public AntLoad Load; public int Road; public Vector2 Q; public float At, Off, Dir, Yaw; /* longueur du corps, vitesse (m/s), pas accomplis */ public float Long, V, Phase; /* disparition dans une entrée, dressée, inquiétude, 0 à 1 */ public float Sink, Rear, Alarm; public float Id, Yolk;
    internal float Base, T, Rest, Turn, Lane; internal int Hole, Met; internal Vector2 Spot; /* se chauffe au soleil quand rien ne presse */ internal bool Sunny;
    public readonly bool Hidden => S is AntState.Inside or AntState.Crown; public readonly bool OnRoad => S == AntState.March;
}

/// <summary>Une piste : du pied du dôme à un arbre, puis le long de son tronc.</summary>
public sealed class Road
{
    public const float Step = .05f, Up = 4.6f; public readonly Vector2[] Line; public readonly Stem Tree; public readonly float Az, Foot, Floor; public float Length => Floor + Up;
    internal const float Side = .01f; readonly float[] _rise; readonly Vector2 _in; /* hauteur où l'écorce sort de terre, tous les centimètres de part et d'autre de l'axe */
    internal Road(Vector2[] line, Stem tree, float az, float[] rise) { (Line, Tree, Az, _rise, Foot) = (line, tree, az, rise, rise[rise.Length / 2]); Floor = (line.Length - 1) * Step; _in = -new Vector2(MathF.Cos(az), MathF.Sin(az)); }
    /// <summary>Point de l'axe et sens de la marche. Les derniers centimètres abordent le tronc de face, pour que toute la largeur de la piste y monte ensemble.</summary>
    public Vector2 Flat(float s, out Vector2 d) { float u = MathF.Max(0, s) / Step; int i = Math.Clamp((int)u, 0, Line.Length - 2); u = MathF.Min(1, u - i); var a = Line[i]; var b = Line[i + 1]; d = Vector2.Normalize(Vector2.Lerp(b - Line[Math.Max(0, i - 1)], Line[Math.Min(Line.Length - 1, i + 2)] - a, u)); float z = Relief.Smoothstep(Floor - .30f, Floor, s); if (z > 0) d = Vector2.Normalize(Vector2.Lerp(d, _in, z)); return Vector2.Lerp(a, b, u); }
    /// <summary>Hauteur du tronc, comptée depuis sa base, à h mètres de montée et `off` de l'axe : au pied, on part du sol tel qu'il est de ce côté.</summary>
    internal float Climb(float h, float off) { float u = Math.Clamp(off / Side + _rise.Length / 2, 0, _rise.Length - 1.001f); int i = (int)u; return Foot + h + (float.Lerp(_rise[i], _rise[i + 1], u - i) - Foot) * (1 - Relief.Smoothstep(0, .40f, h)); }
    Vector2 _lo, _hi; /// <summary>Distance à l'axe de la piste, au sol ; 99 quand elle dépasse `reach`.</summary>
    public float From(Vector2 p, float reach = 99) { if (_lo == _hi) { (_lo, _hi) = (Line[0], Line[0]); foreach (var q in Line) (_lo, _hi) = (Vector2.Min(_lo, q), Vector2.Max(_hi, q)); } if (p.X < _lo.X - reach || p.Y < _lo.Y - reach || p.X > _hi.X + reach || p.Y > _hi.Y + reach) return 99; float m = 9801; for (int i = 0; i < Line.Length - 1; i += 2) { var a = Line[i]; var ab = Line[Math.Min(Line.Length - 1, i + 2)] - a; float t = Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0, 1); m = MathF.Min(m, Vector2.DistanceSquared(p, a + ab * t)); } return MathF.Sqrt(m); }
}

/// <summary>Le nid de fourmis rousses : un dôme d'aiguilles contre une vieille souche, ses entrées, ses pistes et ses ouvrières.</summary>
public sealed class Colony
{
    /// <summary>Emplacement retenu parmi 2 071 points du bord du sentier : face éclairée tournée vers le sentier, aucun tronc entre lui et le soleil du matin, pin à 8 m, pente douce.</summary>
    public static readonly Vector2 Site = new(52.9f, -25.6f); public const float R = .74f, Tall = .50f;
    public readonly Season Season; public readonly List<Road> Roads = []; public readonly List<(Vector2 P, float R)> Holes = []; public readonly List<(Vector2 P, float R)> Heaps = []; /* vieille souche, derrière le dôme, un peu de côté */ public readonly Vector2 Stump, Back; public const float StumpSize = .64f;
    public readonly Ant[] All; public Vector3 Walker = new(9999, 0, 0); public float WalkerSpeed; /// <summary>Pour les captures : personne n'approche.</summary>
    public bool Alone; /* rapprochement de la visée */ public float Zoom = 1; readonly Relief _r; readonly Random _rnd; /* mailles du dôme : l'écran dessine exactement les mêmes triangles */ public const int N = 146; public const float Pas = .018f; readonly float[] _top = new float[N * N]; public ReadOnlySpan<float> Skin => _top; public static Vector2 Knot(int i, int j) => new(Site.X - Half + i * Pas, Site.Y - Half + j * Pas); readonly bool[] _wood = new bool[N * N]; static readonly float Half = (N - 1) * Pas / 2; readonly int[][] _bin; float _acc; int _tick;
    float U(float a, float b) => a + (b - a) * _rnd.NextSingle(); float G() => U(-1, 1) + U(-1, 1); static Vector2 Dir(float a) => new(MathF.Cos(a), MathF.Sin(a));

    public Colony(Relief r, Forest f, IEnumerable<(Vector2 P, float R)> wood, Season s, Vector3 sun, int seed)
    {
        (_r, Season) = (r, s); _rnd = new(907); var (o, _) = r.OnTrail(Relief.Nearest(r.TrailLine, Site) * r.TrailLength / r.TrailLine.Length); Back = Vector2.Normalize(Site - o); Stump = Site + (Back * .60f + new Vector2(-Back.Y, Back.X) * .80f) * .62f; Settle();
        // ---- les mêmes entrées et les mêmes pistes d'une saison à l'autre
        for (int i = 0; i < 4000 && Holes.Count < 22; i++) { var d = Dir(U(0, MathF.Tau)) * MathF.Sqrt(U(.01f, .62f)) * R; var p = Site + d; if (Enumerable.Range(0, 8).Any(k => Barred(p + Dir(k * MathF.Tau / 8) * .05f)) || Holes.Any(h => Vector2.Distance(h.P, p) < .085f)) continue; Holes.Add((p, U(.0055f, .0100f))); }
        var solid = wood.Where(w => Vector2.Distance(w.P, Site) < 20).Append((Stump, .72f)).ToArray(); var trees = f.Trees.Where(t => t.R > .13f && t.Kind != Species.Hazel && Relief.Inside(t.X, t.Z, 6)).Select(t => (T: t, D: Vector2.Distance(new(t.X, t.Z), Site))).Where(t => t.D is > 4.2f and < 16).OrderBy(t => t.T.Kind == Species.Pine ? t.D - 5 : t.D).ToArray(); bool Over(Plant t) => Vector2.Dot(new Vector2(t.X, t.Z) - o, Back) < -.8f;
        void Try(Func<Plant, bool> want) { foreach (var (t, _) in trees) if (want(t) && Roads.All(q => Turned(q, t) > .75f) && Plan(f, solid, t) is { } road) { Roads.Add(road); return; } } float Turned(Road q, Plant t) { var a = q.Tree.At - Site; var b = new Vector2(t.X, t.Z) - Site; return MathF.Abs(MathF.IEEERemainder(MathF.Atan2(a.Y, a.X) - MathF.Atan2(b.Y, b.X), MathF.Tau)); }
        Try(t => Over(t)); Try(t => t.Kind == Species.Pine); Try(t => !Over(t)); if (Roads.Count < 3) Try(_ => true); _bin = [.. Roads.Select(q => new int[(int)(q.Length / Bin) + 2])];
        // ---- la population visible, déjà au travail
        _rnd = new(seed * 31 + 5); var (roam, bask, march) = s switch { Season.Spring => (230, 900, 120), Season.Summer => (620, 0, 270), Season.Autumn => (70, 0, 15), _ => (0, 0, 0) }; var l = new List<Ant>(); float mild = s switch { Season.Spring => .52f, Season.Summer => .74f, _ => .34f };
        Ant New(int road) { float big = Math.Clamp(.5f + G() * .28f, 0, 1); return new() { Road = road, Long = float.Lerp(.0050f, .0088f, big), Base = mild * Math.Clamp(.0699f + G() * .012f, .030f, .105f) * float.Lerp(.86f, 1.1f, big), Id = _rnd.NextSingle(), Phase = U(0, 1), Yaw = U(0, MathF.Tau), Dir = 1, T = U(.5f, 9), Met = -1 }; }
        for (int i = 0; i < roam; i++) { var a = New(-1); a.S = AntState.Roam; do a.Q = Site + Dir(U(0, MathF.Tau)) * (MathF.Sqrt(U(0, .95f)) * R); while (Barred(a.Q)); if (U(0, 1) < .16f) { a.S = AntState.Haul; a.Load = AntLoad.Needle; a.Spot = Near(a.Q); } l.Add(a); }
        for (int k = 0; k < Roads.Count; k++) for (int i = 0; i < march; i++) { var a = New(k); a.S = AntState.March; a.At = U(0, Roads[k].Length); a.Lane = a.Off = G() * .010f; a.Yaw = 0; if (U(0, 1) < .5f) { a.Dir = -1; Fill(ref a); } l.Add(a); }
        // bains de soleil : des paquets serrés sur la face éclairée, à mi-pente
        if (bask > 0)
        {
            var to = Vector2.Normalize(new(sun.X, sun.Z)); float az = MathF.Atan2(to.Y, to.X); (float A, float D, float W, float K)[] c = [(0, .36f, .098f, .46f), (.52f, .27f, .066f, .22f), (-.55f, .40f, .070f, .20f), (.18f, .17f, .050f, .12f)]; foreach (var (a, d, w, k) in c) { var p = Site + Dir(az + a) * (d * R / .74f); if (!Barred(p)) Heaps.Add((p, w)); }
            if (Heaps.Count > 0) for (int i = 0; i < bask; i++) { float q = U(0, 1); int h = 0; foreach (var x in c) { if (q < x.K || h == Heaps.Count - 1) break; q -= x.K; h++; } var a = New(-1); a.S = AntState.Bask; a.Sunny = true; a.Spot = Heap(h); a.Q = a.Spot; a.T = U(0, 14); l.Add(a); }
        }
        All = [.. l];
    }
    Vector2 Heap(int h) { float a = U(0, MathF.Tau); return Heaps[h].P + Dir(a) * (Heaps[h].R * MathF.Pow(U(0, 1), .62f) * (1 + .22f * MathF.Sin(a * 3 + h * 2))); }
    void Fill(ref Ant a) { float q = U(0, 1); a.Load = q < .58f ? AntLoad.Honey : q < (Season == Season.Summer ? .76f : .68f) ? AntLoad.Prey : q < .84f ? AntLoad.Needle : AntLoad.None; a.Yolk = a.Load == AntLoad.Honey ? U(.55f, 1) : 0; }

    // ---------- le dôme
    public static float Rim(float a) => R * (1 + .06f * MathF.Sin(a * 2 + 1.1f) + .045f * MathF.Sin(a * 3 + 4) + .03f * MathF.Sin(a * 5 + 2));
    /// <summary>Épaisseur du tas d'aiguilles au-dessus du sol.</summary>
    public static float Swell(float x, float z)
    {
        x -= Site.X; z -= Site.Y; float l = MathF.Sqrt(x * x + z * z), u = l / Rim(MathF.Atan2(z, x)); if (u > 1.3f) return 0; float cone = MathF.Sqrt(MathF.Pow(MathF.Max(0, 1 - u), 2) + .012f) - .11f * MathF.Min(1, u), bell = 1 - Relief.Smoothstep(0, 1.12f, u), env = Relief.Smoothstep(1.22f, .75f, u);
        return MathF.Max(0, Tall * (.36f * cone + .66f * bell) + ((Noise.Fbm(x * 7 + 3, z * 7, 3, 41) - .5f) * .075f + (Noise.Fbm(x * 26, z * 26 + 9, 2, 43) - .5f) * .020f) * env) * Relief.Smoothstep(1.28f, 1.05f, u);
    }
    void Settle() { for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { float x = Site.X - Half + i * Pas, z = Site.Y - Half + j * Pas; float s = Swell(x, z); _top[j * N + i] = _r.Height(x, z) + s; _wood[j * N + i] = Wood(Vector2.Distance(new(x, z), Stump)) > s - .004f; } }
    /// <summary>Hauteur de la souche au-dessus du sol selon la distance à son axe, relevée sur le modèle ; négative au-delà.</summary>
    static float Wood(float d) { d /= StumpSize; ReadOnlySpan<(float D, float H)> t = [(0, .53f), (.19f, .53f), (.33f, .37f), (.42f, .29f), (.53f, .21f), (.77f, .05f), (.90f, -.05f)]; for (int i = 1; i < t.Length; i++) if (d < t[i].D) return float.Lerp(t[i - 1].H, t[i].H, (d - t[i - 1].D) / (t[i].D - t[i - 1].D)) * StumpSize - .04f; return -1; }
    /// <summary>Surface sur laquelle on marche : le dôme, ou le sol autour.</summary>
    public float Top(float x, float z) => On(_top, x, z) is var h && float.IsNaN(h) ? _r.Height(x, z) : h;
    /// <summary>Valeur d'un tableau de nœuds sur le triangle affiché à cet endroit ; NaN hors du carré du nid.</summary>
    public static float On(ReadOnlySpan<float> t, float x, float z) { float u = (x - Site.X + Half) / Pas, v = (z - Site.Y + Half) / Pas; if (!(u >= 0 && v >= 0 && u < N - 1 && v < N - 1)) return float.NaN; int i = (int)u, j = (int)v, k = j * N + i; u -= i; v -= j; return u + v < 1 ? t[k] * (1 - u - v) + t[k + 1] * u + t[k + N] * v : t[k + N + 1] * (u + v - 1) + t[k + 1] * (1 - v) + t[k + N] * (1 - u); }
    public Vector3 Normal(float x, float z, float e = .014f) => Vector3.Normalize(new(Top(x - e, z) - Top(x + e, z), 2 * e, Top(x, z - e) - Top(x, z + e))); public static float Ring(Vector2 p) { var d = p - Site; return d.Length() / Rim(MathF.Atan2(d.Y, d.X)); }
    /// <summary>Alentours du nid : terre et débris, peu de plantes, et un obstacle que l'on contourne.</summary>
    public void Clear(Relief r, Ground g, List<(Vector2 P, float R)> bare) { g.Scrape(Site, 1.5f, .9f, 0); bare.Add((Site, 1.25f)); r.Lumps.Add((Site, R + .14f)); r.Lumps.Add((Stump, .52f)); }
    /// <summary>Là où la souche dépasse du tas : ni fourmi, ni aiguille, ni entrée.</summary>
    public bool Barred(Vector2 p) { int i = (int)MathF.Round((p.X - Site.X + Half) / Pas), j = (int)MathF.Round((p.Y - Site.Y + Half) / Pas); return i >= 0 && j >= 0 && i < N && j < N ? _wood[j * N + i] : Vector2.DistanceSquared(p, Stump) < .20f; }
    /// <summary>Part des plantes et des feuilles mortes qui restent : rien sur le dôme, une bande balayée sur les pistes.</summary>
    public float Keep(Herb k, float x, float z)
    {
        var p = new Vector2(x, z); float d = Vector2.DistanceSquared(p, Site); if (d > 400) return 1; if (d < 1.4f) { float u = Ring(p); if (u < 1.12f) return 0; } float w = k is Herb.Leaves or Herb.Twigs ? .058f : .035f; foreach (var q in Roads) if (q.From(p, w) < w) return 0; return 1;
    }

    // ---------- les pistes
    Road? Plan(Forest f, (Vector2 P, float R)[] wood, Plant t)
    {
        var tree = new Stem(t, f.TreeModels[t.Variant]); var to = Site - tree.At; float az = MathF.Atan2(to.Y, to.X); float Meet(float a) { float h = .05f; for (int i = 0; i < 12; i++) { var e = Axis(tree, h) + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * tree.Bark(h, a); h += Top(e.X, e.Z) - e.Y; } return h; } float foot = Meet(az), rad = tree.Bark(foot, az); float[] rise = [.. Enumerable.Range(-12, 25).Select(k => Meet(az - k * Road.Side / rad))]; var ax = Axis(tree, foot); var end = new Vector2(ax.X, ax.Z) + Dir(az) * rad; var way = Vector2.Normalize(end - Site); float w = MathF.Atan2(way.Y, way.X); var start = Site + way * (Rim(w) * .97f); if (Vector2.Distance(start, Stump) < .56f) return null; float len = Vector2.Distance(start, end); var side = new Vector2(-way.Y, way.X); Vector2[]? best = null; float cost = 1e9f;
        for (int k = 0; k < 60; k++)
        {
            float bend = G() * .16f * len * MathF.Min(1, k / 12f), seed = U(0, 99), wob = U(.5f, 1); var l = new List<Vector2>(); int n = (int)(len / .1f); bool ok = true; for (int i = 0; i <= n && ok; i++) { float q = i / (float)n, e = MathF.Sin(MathF.PI * q); var p = Vector2.Lerp(start, end, q) + side * (bend * e + ((Noise.Fbm(q * len * .55f, seed, 3, 7) - .5f) * 1.5f + (Noise.Fbm(q * len * 2.1f, seed, 2, 9) - .5f) * .28f) * wob * MathF.Min(1, e * 2.2f)); l.Add(p); ok = _r.StreamAt(p.X, p.Y) > 1.2f; if (i > n - 3) continue; foreach (var a in f.TreesNear(p.X, p.Y)) if (Vector2.Distance(p, new(a.X, a.Z)) < a.R * 1.35f + .10f) ok = false; foreach (var (c, r) in wood) if (Vector2.Distance(c, p) < r * .75f) ok = false; if (i > 9) foreach (var o in Roads) if (o.From(p, .3f) < .30f) ok = false; } if (!ok || MathF.Abs(bend) > cost) continue; cost = MathF.Abs(bend); best = [.. l];
        }
        if (best == null) return null; var line = new List<Vector2> { best[0] }; float left = Road.Step; for (int i = 1; i < best.Length; i++) { var a = best[i - 1]; float d = Vector2.Distance(a, best[i]); while (d >= left) { a = Vector2.Lerp(a, best[i], left / d); line.Add(a); d -= left; left = Road.Step; } left -= d; } if (Vector2.Distance(line[^1], end) > .02f) line.Add(end); return new Road([.. line], tree, az, rise);
    }
    /// <summary>Carte des pistes, vue de dessus : écart à l'axe le plus proche, de 0 à 25 cm.</summary>
    public (byte[] Far, Vector2 At, float Size) Map(int n)
    {
        var (lo, hi) = (new Vector2(1e9f), new Vector2(-1e9f)); foreach (var q in Roads) foreach (var p in q.Line) (lo, hi) = (Vector2.Min(lo, p), Vector2.Max(hi, p)); lo -= new Vector2(.4f); hi += new Vector2(.4f); float size = MathF.Max(hi.X - lo.X, hi.Y - lo.Y), k = n / size; var d = new float[n * n]; Array.Fill(d, .25f);
        foreach (var q in Roads) for (int s = 0; s < q.Line.Length - 1; s++) { var a = (q.Line[s] - lo) * k; var ab = (q.Line[s + 1] - lo) * k - a; float r = .25f * k; for (int y = Math.Max(0, (int)(a.Y - r)); y < Math.Min(n, a.Y + r + ab.Length()); y++) for (int x = Math.Max(0, (int)(a.X - r)); x < Math.Min(n, a.X + r + ab.Length()); x++) { var c = new Vector2(x + .5f, y + .5f); float t = Math.Clamp(Vector2.Dot(c - a, ab) / ab.LengthSquared(), 0, 1), e = Vector2.Distance(c, a + ab * t) / k; ref float m = ref d[y * n + x]; if (e < m) m = e; } }
        return ([.. d.Select(x => (byte)MathF.Round(x * 4 * 255))], lo, size);
    }
    /// <summary>Place, normale et sens de la marche d'une ouvrière, pour l'écran et les essais.</summary>
    public void Pose(in Ant a, out Vector3 p, out Vector3 n, out Vector3 f)
    {
        if (!a.OnRoad) { n = Normal(a.Q.X, a.Q.Y); p = new Vector3(a.Q.X, Top(a.Q.X, a.Q.Y), a.Q.Y) - n * (a.Sink * a.Long * .9f); var d = Dir(a.Yaw); f = Along(new(d.X, 0, d.Y), n); return; }
        var q = Roads[a.Road]; float c = MathF.Cos(a.Yaw), s = MathF.Sin(a.Yaw), h = a.At - q.Floor; if (h < 0) { var e = q.Flat(a.At, out var t); var side = new Vector2(-t.Y, t.X); e += side * a.Off; var w = (t * c + side * s) * a.Dir; if (a.Dir < 0) w = -t * c + side * s; n = Normal(e.X, e.Y, .03f); p = new(e.X, Top(e.X, e.Y), e.Y); f = Along(new(w.X, 0, w.Y), n); if (h > -.02f) { float k = .5f + h / .04f; Bark(q, 0, a.Off, out var p2, out var n2, out var u2); p = Vector3.Lerp(p, p2, k); n = Vector3.Normalize(Vector3.Lerp(n, n2, k)); f = Along(Vector3.Lerp(f, u2 * a.Dir, k), n); } return; }
        Bark(q, h, a.Off, out p, out n, out var up); var x = Vector3.Cross(up, n); f = Along(up * (c * a.Dir) + x * s, n); if (h < .02f) { float k = .5f + h / .04f; var e = q.Flat(q.Floor, out var t); e += new Vector2(-t.Y, t.X) * a.Off; var n1 = Normal(e.X, e.Y, .03f); p = Vector3.Lerp(new(e.X, Top(e.X, e.Y), e.Y), p, k); n = Vector3.Normalize(Vector3.Lerp(n1, n, k)); f = Along(Vector3.Lerp(new Vector3(t.X, 0, t.Y) * a.Dir, f, k), n); }
    }
    public static Vector3 Along(Vector3 f, Vector3 n) { f -= n * Vector3.Dot(f, n); return f.LengthSquared() < 1e-8f ? Vector3.Normalize(Vector3.Cross(n, Vector3.UnitX)) : Vector3.Normalize(f); }
    /* du côté aval, le tronc descend plus bas que sa base */ static Vector3 Axis(Stem t, float h) { var a = t.Axis(h); if (h < 0) a.Y += h; return a; }
    static void Bark(Road q, float h, float off, out Vector3 p, out Vector3 n, out Vector3 up) { h = q.Climb(h, off); float r = q.Tree.Bark(h, q.Az), az = q.Az - off / r; Vector3 P(float h, float az) => Axis(q.Tree, h) + new Vector3(MathF.Cos(az), 0, MathF.Sin(az)) * q.Tree.Bark(h, az); p = P(h, az); up = Vector3.Normalize(P(h + .02f, az) - P(h - .01f, az)); n = Vector3.Normalize(Vector3.Cross(P(h, az + .02f / r) - P(h, az - .02f / r), up)); if (n.X * MathF.Cos(az) + n.Z * MathF.Sin(az) < 0) n = -n; }

    // ---------- la vie des ouvrières
    const float Bin = .02f; /// <summary>Longueur d'un pas complet (m) selon la vitesse (m/s) : loi mesurée sur Formica rufa, sur de grandes ouvrières ; les petites font des pas plus courts.</summary>
    public static float Stride(float v, float size) => (.00440f + .0846f * v) * MathF.Pow(size / .0089f, .8f); /// <summary>Part du pas où le pied est posé.</summary>
    public const float Stance = .55f; static float Laden(AntLoad l) => l switch { AntLoad.Honey => .69f, AntLoad.None => 1, _ => .575f };
    /// <summary>Distance du promeneur au plus proche du nid ou d'une piste.</summary>
    public float Near(Vector3 w) { var p = new Vector2(w.X, w.Z); float d = MathF.Max(0, Vector2.Distance(p, Site) - R); if (d > 60) return d; foreach (var q in Roads) d = MathF.Min(d, q.From(p)); return d; }
    public void Step(float dt)
    {
        if (All.Length == 0) return; _acc += dt; float near = Alone ? 0 : Near(Walker), far = near / Zoom; if (++_tick % (far < 10 ? 1 : far < 30 ? 6 : 24) != 0) return; dt = MathF.Min(_acc, .5f); _acc = 0;
        foreach (var b in _bin) Array.Clear(b); for (int i = 0; i < All.Length; i++) if (All[i].OnRoad) _bin[All[i].Road][Math.Clamp((int)(All[i].At / Bin), 0, _bin[All[i].Road].Length - 1)] = i + 1; var foot = new Vector2(Walker.X, Walker.Z); bool close = !Alone && near < 1.2f, step = close && WalkerSpeed > .15f; float calm = MathF.Exp(-dt / 20);
        for (int i = 0; i < All.Length; i++)
        {
            ref var a = ref All[i]; if (a.Hidden) { if ((a.T -= dt) > 0) continue; if (a.S == AntState.Crown) { a.S = AntState.March; a.At = Roads[a.Road].Length; a.Dir = -1; a.Yaw = 0; Fill(ref a); } else { a.S = AntState.Out; a.Hole = _rnd.Next(Holes.Count); a.Q = Holes[a.Hole].P; a.Sink = 1; a.Yaw = U(0, MathF.Tau); a.T = U(.5f, .9f); } a.V = 0; continue; }
            if (a.Alarm > .01f) a.Alarm *= calm; else a.Alarm = 0; if (close) { float d = Vector2.Distance(a.OnRoad ? a.At < Roads[a.Road].Floor ? Roads[a.Road].Flat(a.At, out _) : Roads[a.Road].Tree.At : a.Q, foot); if (step && d < .62f && U(0, 1) < dt * 5 * (1 - d / .7f)) { if (a.Alarm < .3f && U(0, 1) < .45f) { a.Rest = U(1.2f, 4.5f); a.Rear = .01f; } a.Alarm = MathF.Max(a.Alarm, U(.6f, 1)); } }
            // dressée face au danger, l'abdomen ramené vers l'avant ; sinon, simple arrêt ou rencontre
            if (a.Rest > 0) { a.Rest -= dt; a.V = 0; bool up = a.Rear > 0; if (up) { a.Rear = Math.Clamp(a.Rear + dt * (a.Rest > .5f ? 4 : -3), .001f, 1); if (a.Rest <= 0) a.Rear = 0; if (!a.OnRoad && close) { var d = foot - a.Q; a.Yaw += Math.Clamp(MathF.IEEERemainder(MathF.Atan2(d.Y, d.X) - a.Yaw, MathF.Tau), -dt * 5, dt * 5); } } continue; }
            float v = a.Base * Laden(a.Load) * (1 + 1.1f * a.Alarm); switch (a.S)
            {
                case AntState.Out: a.Sink = MathF.Max(0, a.Sink - dt * 2.2f); Go(ref a, v * .6f, dt); if ((a.T -= dt) < 0 && a.Sink <= 0) { a.S = a.Road >= 0 ? AntState.Join : a.Sunny ? AntState.Settle : AntState.Roam; a.T = U(2, 20); if (a.Road >= 0) { a.Lane = G() * .010f; } } break;
                case AntState.Join: { var q = Roads[a.Road]; q.Flat(.012f, out var d); var side = new Vector2(-d.Y, d.X); if (To(ref a, q.Line[0] + d * .012f + side * a.Lane, v, dt, .010f)) { a.S = AntState.March; a.Dir = 1; var e = a.Q - q.Line[0]; a.At = MathF.Max(.0015f, Vector2.Dot(e, d)); a.Off = Vector2.Dot(e, side); a.Yaw = MathF.IEEERemainder(a.Yaw - MathF.Atan2(d.Y, d.X), MathF.Tau); a.T = U(2, 14); } break; }
                case AntState.March: March(ref a, i, v, dt, foot, close); break;
                case AntState.Enter: if (To(ref a, Holes[a.Hole].P, v * (1 - .5f * a.Sink), dt, .004f) || a.Sink > 0) { a.Sink += dt * 2.4f; if (a.Sink >= 1) { a.S = AntState.Inside; a.Load = AntLoad.None; a.T = a.Road >= 0 ? U(15, 90) : U(15, 80); a.Yolk = 0; a.Sink = 1; } } break;
                case AntState.Haul: if (To(ref a, a.Spot, v, dt, .012f)) { a.Load = AntLoad.None; a.Rest = U(.3f, 1.2f); if (a.Road >= 0) Home(ref a); else { a.S = AntState.Roam; a.T = U(5, 40); } } else if (U(0, 1) < dt * .25f) a.Rest = U(.2f, .9f); break;
                case AntState.Settle: if (To(ref a, a.Spot, v, dt, .010f)) { a.S = AntState.Bask; a.T = U(1, 12); } break;
                case AntState.Bask: Bask(ref a, v, dt); break;
                default: Roam(ref a, v, dt); break;
            }
        }
    }
    void Go(ref Ant a, float v, float dt)
    {
        a.V += (v - a.V) * MathF.Min(1, dt * 9); float d = a.V * dt; var to = a.Q + Dir(a.Yaw) * d; if (Barred(to) && !Barred(a.Q)) { var e = a.Q - Stump; a.V = 0; a.Yaw += Math.Clamp(MathF.IEEERemainder(MathF.Atan2(e.Y, e.X) - a.Yaw, MathF.Tau), -dt * 12, dt * 12); return; } /* nez contre la souche : elle se détourne */
        a.Q = to; a.Phase += d / Stride(a.V, a.Long); if (a.Phase > 4096) a.Phase -= 4096;
    }
    /// <summary>Avance vers un point, sans jamais marcher droit. Vrai une fois arrivée.</summary>
    bool To(ref Ant a, Vector2 to, float v, float dt, float near)
    {
        var d = to - a.Q; float l = d.Length(); if (l < near) return true; if (Barred(a.Q + Dir(a.Yaw) * .03f)) { var e = a.Q - Stump; float side = e.X * d.Y - e.Y * d.X > 0 ? 1 : -1; d = e / MathF.Max(.01f, e.Length()) * .4f + new Vector2(-e.Y, e.X) * (side * 3); }
        if ((a.T -= dt) < 0) { a.T = U(.25f, .9f); a.Turn = G() * .55f; } float err = MathF.IEEERemainder(MathF.Atan2(d.Y, d.X) + a.Turn * MathF.Min(1, l * 14) - a.Yaw, MathF.Tau); a.Yaw += Math.Clamp(err, -dt * 9, dt * 9); Go(ref a, v * MathF.Max(.12f, MathF.Cos(MathF.Min(1.5f, MathF.Abs(err)))), dt); return false;
    }
    void Home(ref Ant a) { a.S = AntState.Enter; float best = 9; a.Hole = 0; for (int k = 0; k < Holes.Count; k++) { float d = Vector2.Distance(Holes[k].P, a.Q) + U(0, .35f); if (d < best) { best = d; a.Hole = k; } } a.T = 0; }
    Vector2 Near(Vector2 q) { for (int i = 0; i < 30; i++) { var p = Vector2.Lerp(q, Site, U(-.1f, .6f)) + Dir(U(0, MathF.Tau)) * U(.03f, .22f); if (Ring(p) < .92f && !Barred(p)) return p; } return Site; }
    void Roam(ref Ant a, float v, float dt)
    {
        if ((a.T -= dt) < 0) { float q = U(0, 1); a.T = U(3, 26); if (a.Sunny && a.Alarm < .1f) { a.S = AntState.Settle; return; } if (q < .22f) { a.S = AntState.Haul; a.Load = AntLoad.Needle; a.Spot = Near(a.Q); a.Rest = U(.4f, 1.6f); return; } if (q < .29f) { Home(ref a); return; } a.Rest = U(.2f, 2.2f); }
        if (U(0, 1) < dt * 3.2f) a.Turn = G() * (2.6f + 5 * a.Alarm); var d = a.Q - Site; float u = Ring(a.Q); if (u > .90f || Barred(a.Q + Dir(a.Yaw) * .04f)) { var to = u > .90f ? -d : a.Q - Stump; a.Yaw += Math.Clamp(MathF.IEEERemainder(MathF.Atan2(to.Y, to.X) - a.Yaw, MathF.Tau), -dt * 8, dt * 8); } else a.Yaw += a.Turn * dt; Go(ref a, v, dt);
    }
    /// <summary>Au soleil : presque immobile, se tourne, se pousse d'un centimètre ; de temps en temps, une ouvrière chaude rentre.</summary>
    void Bask(ref Ant a, float v, float dt)
    {
        if (a.Alarm > .4f) { a.S = AntState.Roam; a.T = U(25, 60); return; } if ((a.T -= dt) > 0) { if (a.T < .35f && a.Turn != 0) { a.Yaw += a.Turn * dt; Go(ref a, v * .45f, dt); } else a.V = 0; return; }
        if (U(0, 1) < .014f) { Home(ref a); return; } var d = a.Spot - a.Q; a.T = U(1.2f, 13); a.Turn = d.Length() > .012f ? MathF.IEEERemainder(MathF.Atan2(d.Y, d.X) - a.Yaw, MathF.Tau) * 2.5f : G() * 2.4f;
    }
    void March(ref Ant a, int me, float v, float dt, Vector2 foot, bool close)
    {
        var q = Roads[a.Road]; if ((a.T -= dt) < 0) { a.T = U(2, 15); a.Lane = G() * (a.At > q.Floor ? .034f : .013f); if (U(0, 1) < .34f) { a.Rest = U(.15f, 1.1f); return; } if (a.Dir < 0 && a.Load == AntLoad.None && a.At < q.Floor * .8f && U(0, 1) < .18f) { a.Load = AntLoad.Needle; a.Rest = U(.5f, 1.5f); return; } }
        // celle qui arrive en face : on se touche des antennes, ou on s'écarte
        var bin = _bin[a.Road]; int b = (int)((a.At + a.Dir * .011f) / Bin); if (b >= 0 && b < bin.Length && bin[b] - 1 is var o and >= 0 && o != me && o != a.Met) { ref var e = ref All[o]; if (e.Dir * a.Dir < 0 && e.Rest <= 0 && MathF.Abs(e.Off - a.Off) < .007f && MathF.Abs(e.At - a.At) < .017f) { a.Met = o; e.Met = me; if (a.Alarm < .3f && U(0, 1) < .34f) { a.Rest = e.Rest = U(.22f, .7f); } else { float s = a.Off > e.Off ? 1 : -1; a.Lane = a.Off + s * .007f; e.Lane = e.Off - s * .007f; } } }
        float lane = a.Lane; if (close && a.At < q.Floor) { var p = q.Flat(a.At + a.Dir * .06f, out var t); float along = Vector2.Dot(foot - p, t), side = Vector2.Dot(foot - p, new(-t.Y, t.X)); if (MathF.Abs(along) < .20f && MathF.Abs(side) < .17f) lane = side > a.Off ? side - .19f : side + .19f; } if (a.Alarm > .2f && U(0, 1) < dt * 3) a.Lane = G() * .05f;
        float want = Math.Clamp((lane - a.Off) * 26, -.75f, .75f) + .20f * MathF.Sin(a.Phase * .55f + a.Id * 40); a.Yaw += Math.Clamp(MathF.IEEERemainder(want - a.Yaw, MathF.Tau), -dt * 8, dt * 8); a.V += (v * (a.At > q.Floor ? .86f : 1) - a.V) * MathF.Min(1, dt * 9); float d = a.V * dt; a.At += a.Dir * d * MathF.Cos(a.Yaw); a.Off += d * MathF.Sin(a.Yaw); a.Phase += d / Stride(a.V, a.Long); if (a.Phase > 4096) a.Phase -= 4096;
        if (a.At >= q.Length) { a.S = AntState.Crown; a.T = U(50, 240); return; } if (a.At > 0) return; var end = q.Flat(0, out var u); a.Q = end + new Vector2(-u.Y, u.X) * a.Off; a.Yaw = MathF.Atan2(-u.Y, -u.X) - a.Yaw; if (a.Load == AntLoad.Needle) { a.S = AntState.Haul; a.Spot = Near(a.Q); a.T = 0; } else Home(ref a);
    }
}
