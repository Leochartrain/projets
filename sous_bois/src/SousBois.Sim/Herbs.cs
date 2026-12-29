using System.Numerics;
namespace SousBois.Sim;

/// <summary>Plantes basses et litière en relief.</summary>
public enum Herb { Leaves, Bluebell, Anemone, Stitchwort, Lily, Woodruff, Fern, Bramble, Ivy, Sedge, Seedling, Twigs, Sorrel, Mushroom }

/// <summary>Modèles des plantes basses. Couleur de sommet : teinte linéaire et translucidité ; UV2 : hauteur au-dessus du sol, tirage propre à la plante ; O : écart à la racine.</summary>
public sealed class HerbMesh
{
    readonly MeshData _m = new(); Random _r; readonly int _seed; int _variant; Vector3 _root; float _id; readonly int _lod; readonly Foliage? _f; /* planche lointaine : taille d'un pixel en mètres, rien n'y est dessiné plus fin */ float _px;
    HerbMesh(int seed, int lod, Foliage? f) { _seed = seed * 991 + 17; _r = new(_seed); _lod = lod; _f = f; }
    /// <summary>Le même tirage à tous les niveaux : une plante garde sa forme quand on s'en approche.</summary>
    void Same(int k) => _r = new(_seed * 31 + k * 7919);
    /// <summary>Valeur selon le niveau : -1 à portée de main, 0 de près, 1 et 2 de loin.</summary>
    T By<T>(T hand, T near, T mid, T far) => _lod switch { < 0 => hand, 0 => near, 1 => mid, _ => far }; bool Hand => _lod < 0;
    float U(float a, float b) => a + (b - a) * (float)_r.NextDouble(); static float Rad(float d) => d * MathF.PI / 180;
    static Vector3 Dir(float az, float el) => new(MathF.Cos(az) * MathF.Cos(el), MathF.Sin(el), MathF.Sin(az) * MathF.Cos(el));
    /* sans coordonnée de texture : une tige, marquée (-1, -1) pour le shader */ int V(Vector3 p, Vector3 n, Vector4 c, Vector2? uv = null, Vector3? tan = null) { int i = _m.Add(p, n, new(tan ?? Vector3.UnitX, 1), uv ?? new(-1, -1), c, new(MathF.Max(0, p.Y), _id)); _m.O.Add(p - _root); return i; }
    static Vector4 C(float r, float g, float b, float t = .6f) => new(r, g, b, t);

    /// <summary>Feuille en lanière, pliée en gouttière, qui s'arque sous son poids.</summary>
    void Blade(Vector3 p, float az, float el, float len, float w, float bend, int seg, Vector4 a, Vector4 b, float keel = .3f, float wide = .35f, float twist = 0, float foot = .6f, float acute = 0)
    {
        w = MathF.Max(w, _px * .42f); var side = new Vector3(-MathF.Sin(az), 0, MathF.Cos(az)); int prev = -1; float[] cut = _lod > 0 ? [-1, 1] : Hand && w > .012f ? [-1, -.55f, 0, .55f, 1] : [-1, 0, 1]; twist *= MathF.Sin(az * 9.1f + len * 40);
        for (int i = 0; i <= seg; i++)
        {
            /* pente prise au milieu de chaque segment : la même courbe à tous les niveaux */ float t = i / (float)seg, m = (i - .5f) / seg, e = el - bend * t * t; var d = Dir(az, e); if (i > 0) p += Dir(az, el - bend * m * m) * (len / seg); float ww = i == seg ? w * .05f : w * (t < wide ? foot + (1 - foot) * MathF.Sin(MathF.PI / 2 * t / wide) : MathF.Pow(MathF.Max(0, 1 - MathF.Pow((t - wide) / (1.02f - wide), 2)), .5f + .5f * acute)); var n = Vector3.Normalize(Vector3.Cross(side, d)); if (n.Y < 0 && el < 1.5f) n = -n; var c = Vector4.Lerp(a, b, t);
            float tw = twist * t * t; var sd = side * MathF.Cos(tw) + n * MathF.Sin(tw); var up = n * MathF.Cos(tw) - side * MathF.Sin(tw); int k = _m.P.Count, s = cut.Length - 1; foreach (float x in cut) V(p + sd * (x * ww) - (_lod > 0 ? default : up * (ww * keel * (1 - x * x))), Vector3.Normalize(up - sd * (x * keel)), c * (x == 0 ? new Vector4(.86f, .9f, .86f, 1) : Vector4.One), new(x * .5f + .5f, t), sd);
            if (prev >= 0) for (int j = 0; j < s; j++) { _m.Tri(prev + j, k + j, prev + j + 1); _m.Tri(prev + j + 1, k + j, k + j + 1); } prev = k;
        }
    }
    /// <summary>Foliole au bord découpé : demi-largeurs le long de la nervure, repliée le long de celle-ci.</summary>
    void Lobed(Vector3 p, Vector3 d, Vector3 up, float len, float w, (float Y, float X, float Mid)[] edge, Vector4 c, float fold, float droop)
    {
        up = Vector3.Normalize(up - d * Vector3.Dot(up, d)); var sd = Vector3.Cross(d, up); int prev = -1; foreach (var (y, x, mid) in edge)
        {
            Vector3 At(float s, float v) => p + d * (v * len) + sd * (s * x * w) + up * (MathF.Abs(s * x * w) * fold - droop * v * v * len); float g = .90f + .16f * y; int k = V(At(-1, y), Vector3.Normalize(up + sd * fold + d * droop), c * new Vector4(g, g, g, 1), new(0, y), sd); V(At(0, mid), Vector3.Normalize(up + d * droop), c * new Vector4(.84f, .88f, .80f, 1), new(.5f, mid), sd); V(At(1, y), Vector3.Normalize(up - sd * fold + d * droop), c * new Vector4(g, g, g, 1), new(1, y), sd);
            if (prev >= 0) for (int j = 0; j < 2; j++) { _m.Tri(prev + j, k + j, prev + j + 1); _m.Tri(prev + j + 1, k + j, k + j + 1); } prev = k;
        }
    }
    void Stem(IReadOnlyList<Vector3> p, float r0, float r1, Vector4 c, int sides = 0, Vector4? top = null)
    {
        var foot = c; r0 = MathF.Max(r0, _px * .3f); r1 = MathF.Max(r1, _px * .3f); int n = sides > 0 ? sides : By(7, 4, 2, 2); int prev = -1; for (int i = 0; i < p.Count; i++) { if (top is { } end) c = Vector4.Lerp(foot, end, Smooth(.45f, .95f, i / (p.Count - 1f))); var d = Vector3.Normalize(p[Math.Min(p.Count - 1, i + 1)] - p[Math.Max(0, i - 1)]); var s = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var u = Vector3.Cross(s, d); float r = r0 + (r1 - r0) * i / (p.Count - 1f); int k = _m.P.Count; for (int j = 0; j < n; j++) { float a = j * 2 * MathF.PI / n; var o = s * MathF.Cos(a) + u * MathF.Sin(a); V(p[i] + o * r, o, c); } if (prev >= 0) for (int j = 0; j < (n == 2 ? 1 : n); j++) { int q = (j + 1) % n; _m.Tri(prev + j, k + j, prev + q); _m.Tri(prev + q, k + j, k + q); } prev = k; }
    }
    /// <summary>Clochette : corolle étroite aux bords retroussés.</summary>
    void Bell(Vector3 p, Vector3 d, float len, float r, Vector4 a, Vector4 b, float flare)
    {
        _spots.Add((_root, p + d * len, d, _id)); if (Hand) { Corolla(p, d, len, r, a, b, flare); return; } float big = MathF.Max(1, _px * .55f / r); r *= big; len *= MathF.Pow(big, .7f); var s = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var u = Vector3.Cross(s, d); int n = _lod == 0 ? 5 : 3; if (_lod == 2) { int o0 = V(p - d * (len * .22f), d, a); for (int j = 0; j < 3; j++) { float an = j * 2.0944f; var o = s * MathF.Cos(an) + u * MathF.Sin(an); V(p + d * len + o * (1.3f * r), Vector3.Normalize(o - d * .3f), b); } for (int j = 0; j < 3; j++) _m.Tri(o0, o0 + 1 + j, o0 + 1 + (j + 1) % 3); return; } (float t, float r)[] ring = _lod == 0 ? [(0, .45f), (.42f, 1.0f), (.96f, 1.14f + flare * .75f)] : [(0, .5f), (1, 1.25f)]; int prev = -1;
        foreach (var (t, rr) in ring) { int k = _m.P.Count; for (int j = 0; j < n; j++) { float an = j * 2 * MathF.PI / n; var o = s * MathF.Cos(an) + u * MathF.Sin(an); V(p + d * (t * len) + o * (rr * r), Vector3.Normalize(o + d * (t > .9f ? -.5f : .1f)), Vector4.Lerp(a, b, t)); } if (prev >= 0) for (int j = 0; j < n; j++) { int q = (j + 1) % n; _m.Tri(prev + j, k + j, prev + q); _m.Tri(prev + q, k + j, k + q); } prev = k; }
    }
    /// <summary>Corolle à portée de main : six pièces soudées en tube, nervure foncée, pointes claires enroulées vers l'arrière, anthères crème au fond. Coordonnée de texture : 2 au bord d'une pièce, 2,5 sur sa nervure.</summary>
    void Corolla(Vector3 p, Vector3 d, float len, float r, Vector4 a, Vector4 b, float flare)
    {
        var s = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var u = Vector3.Cross(s, d); bool tube = flare > .4f; const int n = 12; (float T, float R, float Lean)[] ring = tube ? [(0, .30f, -1.4f), (.10f, .84f, -.45f), (.40f, 1.0f, -.03f), (.76f, 1.02f, .02f)] : [(0, .28f, -1.6f), (.16f, .82f, -.6f), (.50f, 1.08f, 0), (.84f, .92f, .25f)]; int prev = -1; Vector3 O(float an) => s * MathF.Cos(an) + u * MathF.Sin(an);
        foreach (var (t, rr, lean) in ring) { int k = _m.P.Count; for (int j = 0; j < n; j++) { bool rib = j % 2 == 0; var o = O(j * MathF.Tau / n); V(p + d * (t * len) + o * (rr * r * (rib ? 1.05f : .93f)), Vector3.Normalize(o + d * lean), Vector4.Lerp(a, b, t) * (rib ? new Vector4(.92f, .96f, 1.02f, 1) : new Vector4(1.10f, 1.06f, 1.02f, 1)), new(rib ? 2.5f : 2, t)); } if (prev >= 0) for (int j = 0; j < n; j++) { int q = (j + 1) % n; _m.Tri(prev + j, k + j, prev + q); _m.Tri(prev + q, k + j, k + q); } prev = k; }
        var pale = b * (tube ? new Vector4(1.55f, 1.85f, 1.28f, 1) : Vector4.One); (float T, float R, float W, float Turn)[] lip = tube ? [(.93f, 1.32f, .44f, .35f), (1.0f, 1.86f, .30f, 1.1f), (.90f, 2.22f, 0, 1.9f)] : [(.95f, 1.02f, .40f, .5f), (.98f, 1.30f, .24f, 1.2f), (.90f, 1.46f, 0, 1.8f)];
        for (int q = 0; q < 6; q++)
        {
            float an = q * 2 * MathF.Tau / n; var o = O(an); var side = O(an + MathF.PI / 2); int l = prev + (q * 2 + n - 1) % n, m = prev + q * 2, e = prev + (q * 2 + 1) % n; for (int i = 0; i < 3; i++)
            {
                var (t, rr, w, turn) = lip[i]; var c = p + d * (t * len) + o * (rr * r); var nn = o * MathF.Cos(turn) - d * MathF.Sin(turn); var col = Vector4.Lerp(b, pale, (i + 1) / 3f); if (i == 2) { int tip = V(c, nn, pale, new(2.4f, 1)); _m.Tri(l, tip, m); _m.Tri(m, tip, e); break; }
                int k = V(c - side * (w * r), Vector3.Normalize(nn - side * .3f), col, new(2, t)); V(c - nn * (.06f * r), nn, col, new(2.5f, t)); V(c + side * (w * r), Vector3.Normalize(nn + side * .3f), col, new(2, t)); _m.Tri(l, k, m); _m.Tri(m, k, k + 1); _m.Tri(m, k + 1, e); _m.Tri(e, k + 1, k + 2); (l, m, e) = (k, k + 1, k + 2);
            }
        }
        int h = V(p + d * (len * .62f), d, C(.50f, .44f, .30f, .5f), new(-1, -1)); for (int j = 0; j < 6; j++) V(p + d * (len * (j % 2 == 0 ? .74f : .66f)) + O(j * MathF.Tau / 6) * (r * .62f), d, C(.62f, .57f, .42f, .5f), new(-1, -1)); for (int j = 0; j < 6; j++) _m.Tri(h, h + 1 + j, h + 1 + (j + 1) % 6);
    }
    /// <summary>Fleur ouverte à portée de main : pétales bombés et veinés, fendus ou non, étamines autour d'un cœur vert.</summary>
    void Open(Vector3 p, Vector3 nrm, float r, int petals, float width, float cup, Vector4 c, Vector4 heart, bool split, float a0, Vector3 s, Vector3 u)
    {
        (float T, float W)[] form = split ? [(.04f, .16f), (.34f, .62f), (.66f, .90f), (.90f, .70f), (1, .10f)] : [(.04f, .20f), (.28f, .78f), (.58f, 1), (.86f, .70f), (1, .12f)];
        for (int k = 0; k < petals; k++)
        {
            float a = a0 + k * MathF.Tau / petals, wob = 1 + .10f * MathF.Sin(k * 2.7f + a0 * 5), lift = cup * (1 + .5f * MathF.Sin(k * 1.9f + a0 * 3)); var d = s * MathF.Cos(a) + u * MathF.Sin(a); var w = Vector3.Cross(nrm, d);
            for (int half = 0; half < (split ? 2 : 1); half++)
            {
                int prev = -1; float sgn = half * 2 - 1; foreach (var (t, q) in form)
                {
                    float hw = r * width * q * (split ? .48f : 1), off = split ? sgn * r * width * (.16f + .62f * t * t) : 0; var at = p + d * (r * t * wob) + w * off + nrm * (r * lift * MathF.Pow(t, 1.5f) + (k % 2) * r * .02f); var nn = Vector3.Normalize(nrm - d * (1.5f * lift * MathF.Sqrt(t))); var col = c * new Vector4(1, 1, 1, 1) * (.90f + .10f * t); int v = V(at - w * hw + nrm * (hw * .22f), Vector3.Normalize(nn + w * .35f), col, new(2, t)); V(at, nn, col * new Vector4(.93f, .94f, .95f, 1), new(2.5f, t)); V(at + w * hw + nrm * (hw * .22f), Vector3.Normalize(nn - w * .35f), col, new(2, t));
                    if (prev >= 0) for (int j = 0; j < 2; j++) { _m.Tri(prev + j, v + j, prev + j + 1); _m.Tri(prev + j + 1, v + j, v + j + 1); } prev = v;
                }
            }
        }
        var green = C(.20f, .30f, .08f, .4f); int top = V(p + nrm * (r * .20f), nrm, green); for (int j = 0; j < 6; j++) { var o = s * MathF.Cos(j * MathF.Tau / 6) + u * MathF.Sin(j * MathF.Tau / 6); V(p + o * (r * .13f) + nrm * (r * .05f), Vector3.Normalize(o + nrm * .4f), green * new Vector4(.7f, .7f, .7f, 1)); } for (int j = 0; j < 6; j++) _m.Tri(top, top + 1 + j, top + 1 + (j + 1) % 6);
        int st = petals > 5 ? 16 : 10; for (int j = 0; j < st; j++) { float a = a0 + j * MathF.Tau / st + .2f * MathF.Sin(j * 5.1f), l = r * (.30f + .10f * MathF.Sin(j * 3.3f + a0)); var o = s * MathF.Cos(a) + u * MathF.Sin(a); var w = Vector3.Cross(nrm, o); var q = p + o * l + nrm * (r * (.24f + .06f * MathF.Cos(j * 2.3f))); float h = r * .055f; int f = V(p + o * (r * .10f) + nrm * (r * .04f), nrm, C(.62f, .64f, .50f, .5f)); V(q - w * (h * .28f), nrm, C(.66f, .66f, .52f, .5f)); V(q + w * (h * .28f), nrm, C(.66f, .66f, .52f, .5f)); _m.Tri(f, f + 1, f + 2); int g = V(q - w * h, Vector3.Normalize(nrm - w * .5f), heart); V(q - o * (h * .8f) + nrm * (h * .5f), nrm, heart); V(q + w * h, Vector3.Normalize(nrm + w * .5f), heart); V(q + o * (h * .8f) + nrm * (h * .5f), nrm, heart); _m.Tri(g, g + 1, g + 2); _m.Tri(g, g + 2, g + 3); }
    }
    /// <summary>Fleur en étoile : pétales légèrement creusés, coeur jaune.</summary>
    void Star(Vector3 p, Vector3 nrm, float r, int petals, float width, float cup, Vector4 c, Vector4 heart, bool split = false)
    {
        _spots.Add((_root, p, nrm, _id)); r = MathF.Max(r, _px * .65f); var s = Vector3.Normalize(Vector3.Cross(nrm, MathF.Abs(nrm.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var u = Vector3.Cross(s, nrm); float a0 = U(0, 6.28f); if (Hand) { Open(p, nrm, r, petals, width, cup, c, heart, split, a0, s, u); return; }
        for (int k = 0; k < petals; k++)
        {
            float a = a0 + k * 2 * MathF.PI / petals; var d = s * MathF.Cos(a) + u * MathF.Sin(a); var w = Vector3.Cross(nrm, d); var tip = p + d * r + nrm * (cup * r); var mid = p + d * (r * .6f) + nrm * (cup * r * .3f); int o = V(p, nrm, c); int m1 = V(mid - w * (r * width), nrm, c), m2 = V(mid + w * (r * width), nrm, c);
            if (_lod == 0 && split) { int t1 = V(tip - w * (r * width * .55f), nrm, c), t2 = V(tip + w * (r * width * .55f), nrm, c), n = V(p + d * r * .62f + nrm * (cup * r * .3f), nrm, c); _m.Tri(o, m1, n); _m.Tri(o, n, m2); _m.Tri(m1, t1, n); _m.Tri(n, t2, m2); } else { int t = V(tip, nrm, c); _m.Tri(o, m1, m2); _m.Tri(m1, t, m2); }
        }
        if (_lod == 0) { int o = V(p + nrm * (r * .22f), nrm, heart); int[] h = new int[5]; for (int k = 0; k < 5; k++) { float a = k * 1.2566f; h[k] = V(p + (s * MathF.Cos(a) + u * MathF.Sin(a)) * (r * .2f) + nrm * (r * .1f), nrm, heart); } for (int k = 0; k < 5; k++) _m.Tri(o, h[k], h[(k + 1) % 5]); }
    }
    /// <summary>Foliole découpée dans la planche de feuilles, pliée sur sa nervure.</summary>
    void Leaflet(Vector3 p, Vector3 d, Vector3 up, float len, Vector4 tint, int pick = -1, float fold = .22f, float curl = .25f, float widen = 1)
    {
        var (uo, us, pr) = _f!.Leaves[pick >= 0 ? pick : _r.Next(_f.Leaves.Length)]; up = Vector3.Normalize(up - d * Vector3.Dot(up, d)); var sd = Vector3.Cross(d, up); float asp = us.X / us.Y * widen; int[] rows = _lod == 0 ? [0, 1, 3, 5] : [0, 2, 5]; int prev = -1;
        foreach (int i in rows) { float y = i == 0 ? .02f : i == 5 ? .985f : i * .2f + .02f, c = curl * y * y; var mid = p + d * (y * len * (1 - curl * .15f)) - up * (c * len * .5f); var n = Vector3.Normalize(up + d * (c * .9f)); int k = _m.P.Count; for (int e = 0; e < 3; e++) { float x = e == 0 ? pr[i].X : e == 2 ? pr[i].Y : .5f, w = (x - .5f) * asp * len; V(mid + sd * w + up * (MathF.Abs(w) * fold), Vector3.Normalize(n + sd * ((1 - e) * fold)), tint, uo + new Vector2(x * us.X, (1 - y) * us.Y), sd); } if (prev >= 0) { _m.Tri(prev, k, prev + 1); _m.Tri(prev + 1, k, k + 1); _m.Tri(prev + 1, k + 1, prev + 2); _m.Tri(prev + 2, k + 1, k + 2); } prev = k; }
    }
    List<Vector3> Arc(Vector3 p, float az, float el, float len, float bend, int seg) { var l = new List<Vector3> { p }; for (int i = 1; i <= seg; i++) { float t = (i - .5f) / seg; p += Dir(az, el - bend * t * t) * (len / seg); l.Add(p); } return l; }
    void Begin(float x, float z) { _root = new(x, 0, z); _id = U(0, 1); }

    public static MeshData Make(Herb kind, int variant, int lod, Func<string, Foliage> leaf, float px = 0)
    {
        var h = new HerbMesh(variant * 7 + (int)kind * 101, lod, kind switch { Herb.Leaves => leaf("morte"), Herb.Bramble => leaf("noisetier"), Herb.Ivy => leaf("lierre"), Herb.Seedling => leaf(variant % 3 == 2 ? "charme" : "hetre"), Herb.Fern => leaf("fougere"), _ => null }) { _px = px, _variant = variant };
        switch (kind) { case Herb.Leaves: h.Litter(); break; case Herb.Bluebell: h.Bluebells(); break; case Herb.Anemone: h.Anemones(); break; case Herb.Stitchwort: h.Stitchworts(); break; case Herb.Lily: h.Lilies(); break; case Herb.Woodruff: h.Woodruffs(); break; case Herb.Fern: h.Ferns(); break; case Herb.Bramble: h.Brambles(); break; case Herb.Ivy: h.IvyMat(); break; case Herb.Sedge: h.Sedges(); break; case Herb.Seedling: h.Seedlings(); break; case Herb.Twigs: h.TwigPile(); break; case Herb.Sorrel: h.Sorrels(); break; case Herb.Mushroom: h.Mushrooms(); break; }
        return h._m.Face();
    }

    /// <summary>Fleurs d'une touffe : place et sens de chaque corolle, pour que les insectes visitent celles que l'on voit.</summary>
    readonly List<(Vector3 Root, Vector3 P, Vector3 D, float Id)> _spots = []; static readonly System.Collections.Concurrent.ConcurrentDictionary<(Herb, int), List<(Vector3 Root, Vector3 P, Vector3 D, float Id)>> Known = [];
    public static IReadOnlyList<(Vector3 Root, Vector3 P, Vector3 D, float Id)> Spots(Herb k, int variant) => Known.GetOrAdd((k, variant), q => { var h = new HerbMesh(q.Item2 * 7 + (int)q.Item1 * 101, 0, null); switch (q.Item1) { case Herb.Bluebell: h.Bluebells(); break; case Herb.Stitchwort: h.Stitchworts(); break; case Herb.Anemone: h.Anemones(); break; } return h._spots; });
    /// <summary>Nombre de touffes différentes par plante, le même pour l'affichage et pour la simulation.</summary>
    public static int Variants(Herb k) => k switch { Herb.Bluebell => 5, Herb.Stitchwort => 4, Herb.Anemone => 4, _ => 4 };

    /// <summary>Un mètre carré de feuilles mortes, posées, relevées ou recroquevillées.</summary>
    void Litter()
    {
        int n = _lod == 0 ? 150 : 46; for (int k = 0; k < n; k++)
        {
            Begin(U(-.62f, .62f), U(-.62f, .62f)); float g = _lod == 0 ? U(.045f, .095f) : U(.075f, .115f); int pick = _r.Next(_f!.Leaves.Length); float az = U(0, 6.28f), tilt = MathF.Pow(U(0, 1), 2.2f) * 1.0f * (_r.Next(2) * 2 - 1); var d = Dir(az, tilt); var up = Vector3.Normalize(new Vector3(U(-.5f, .5f), 1, U(-.5f, .5f))); float v = U(.55f, 1.15f), warm = U(0, 1);
            Leaflet(_root + new Vector3(0, .004f + MathF.Abs(tilt) * g * .35f + U(0, .012f), 0) - d * g * .5f, d, up, g, new(v * (1 + .10f * warm), v, v * (1 - .18f * warm), .25f), pick, U(-.5f, .6f), U(-.5f, .9f));
        }
    }
    void Bluebells()
    {
        float big = MathF.Max(1, _px * .55f / .0042f); for (int q = 0; q < 7; q++)
        {
            Same(q * 3); Begin(U(-.36f, .36f), U(-.36f, .36f)); float gt = U(.72f, 1.18f), gw = U(0, 1); var g0 = C(.066f * gt, .118f * gt, .036f * gt, .55f); var g1 = C((.098f + .045f * gw) * gt, .178f * gt, .050f * gt, .8f); int all = _r.Next(4, 7), lv = By(all, all, 4, 3); float a0 = U(0, 6.28f);
            if (big > 1) lv = Math.Max(2, (int)(lv / MathF.Pow(big, .5f)));
            for (int k = 0; k < lv; k++) Blade(_root, a0 + k * 2.4f, U(.75f, 1.2f), U(.18f, .30f), By(.0055f, .0055f, .008f, .0107f) * U(.8f, 1.2f), U(.7f, 1.5f), By(12, 6, 3, 2), g0, g1, .42f, .35f, 1.1f, .55f, .55f);
            Same(q * 3 + 1); if (_r.NextDouble() < .22) continue; float az = U(0, 6.28f), hgt = U(.22f, .36f); var st = Arc(_root, az, 1.52f, hgt, 1.25f, By(14, 8, 4, 3)); Stem(st, By(.0019f, .0020f, .0024f, .0024f), .0013f, C(.052f, .078f, .014f, .3f), 0, C(.052f, .046f, .060f, .3f)); int most = _r.Next(6, 12), nb = By(most, most, 6, 4); if (big > 1) nb = Math.Max(1, (int)(nb / MathF.Pow(big, 1.15f) + .5f)); var ba = C(.060f, .031f, .200f, .75f); var bb = C(.122f, .072f, .312f, .9f); float shade = U(.8f, 1.15f); ba *= new Vector4(shade, shade, shade, 1);
            Same(q * 3 + 2); for (int k = 0; k < nb; k++)
            {
                /* les boutons du bout sont plus petits */ float t = .55f + .45f * k / nb; int i = Math.Min(st.Count - 2, (int)(t * (st.Count - 1))); var p = Vector3.Lerp(st[i], st[i + 1], t * (st.Count - 1) - i); var o = Dir(az + U(-1.1f, 1.1f), U(-.2f, .5f)); float s = By(1, 1, 1.25f, 1.55f) * (1 - .30f * Smooth(.80f, 1, t)); var bp = p + o * .009f; var violet = C(.062f, .040f, .125f, .3f);
                if (Hand) { Stem([p, p + o * .0050f + Vector3.UnitY * .0032f, p + o * .0082f + Vector3.UnitY * .0022f, bp], .0007f, .0009f, violet, 4); for (int e = -1; e <= 1; e += 2) Blade(p, MathF.Atan2(o.Z, o.X) + e * .7f, .75f, .0085f + .003f * (k % 3), .0008f, .9f, 3, violet, C(.110f, .074f, .215f, .5f)); } else if (_lod == 0) Stem([p, bp], .0008f, .0008f, violet, 3);
                Bell(bp, Vector3.Normalize(new Vector3(o.X * .45f, -1, o.Z * .45f)), .016f * s * U(.85f, 1.1f), .0042f * s, ba, bb, .55f);
            }
        }
    }
    /* bord d'une foliole : hauteur, demi-largeur, point de la nervure en face */
    static readonly (float, float, float)[] CutFine = [(0, .05f, 0), (.16f, .14f, .13f), (.32f, .40f, .26f), (.44f, .72f, .34f), (.475f, .48f, .40f), (.51f, .30f, .48f), (.60f, .52f, .55f), (.69f, .66f, .63f), (.72f, .38f, .70f), (.84f, .32f, .81f), (.90f, .16f, .89f), (1, 0, 1)], Cut = [(0, .05f, 0), (.30f, .36f, .25f), (.45f, .70f, .37f), (.52f, .32f, .49f), (.70f, .62f, .65f), (.80f, .28f, .79f), (1, 0, 1)],
        HeartFine = [(0, .06f, 0), (.20f, .30f, .18f), (.42f, .64f, .36f), (.65f, .92f, .54f), (.84f, 1, .68f), (.96f, .84f, .78f), (1, .52f, .83f)], Heart = [(0, .06f, 0), (.35f, .52f, .30f), (.70f, .95f, .58f), (.92f, .96f, .74f), (1, .52f, .83f)];
    void Anemones()
    {
        for (int q = 0; q < 9; q++)
        {
            Same(q); Begin(U(-.3f, .3f), U(-.3f, .3f)); float h = U(.09f, .16f), az = U(0, 6.28f); var st = Arc(_root, az, 1.45f, h, .3f, By(6, 3, 3, 3)); Stem(st, .0013f, .0010f, C(.16f, .12f, .08f, .3f)); var g = C(.078f, .150f, .050f, .7f);
            for (int k = 0; k < 3; k++)
            {
                float a = az + k * 2.09f; var c = st[^1]; var tip = c + Dir(a, .55f) * .005f; if (_lod <= 0) Stem([c, tip], .0008f, .0007f, g * new Vector4(1.2f, .9f, 1, 1), 3); for (int j = -1; j <= 1; j++) { float l = U(.028f, .040f); if (_lod <= 0) Lobed(tip, Dir(a + j * .78f, .34f - .14f * MathF.Abs(j)), Vector3.UnitY - Dir(a, 0) * .25f, l * (j == 0 ? 1.08f : .90f), l * .38f, Hand ? CutFine : Cut, g * new Vector4(1.12f, 1.08f, 1.05f, 1), .25f, .30f); else Blade(c, a + j * .62f, .42f, l, .0085f, .5f, 2, g, g * new Vector4(1.2f, 1.15f, 1.1f, 1), .15f, .5f); }
            }
            if (_r.NextDouble() < .55) { int m0 = _m.U.Count; var f = Arc(st[^1], az + 2, 1.35f, .055f, .5f, By(5, 2, 2, 2)); Stem(f, .0009f, .0009f, C(.16f, .16f, .10f, .3f)); Star(f[^1], Vector3.Normalize(new Vector3(U(-.4f, .4f), 1, U(-.4f, .4f))), U(.014f, .019f), 6, .42f, .22f, C(.80f, .80f, .82f, .8f), C(.62f, .60f, .10f, .3f)); Only(m0, 1); }
        }
    }
    void Stitchworts()
    {
        for (int q = 0; q < 10; q++)
        {
            Same(q * 2); Begin(U(-.28f, .28f), U(-.28f, .28f)); float h = U(.20f, .36f), az = U(0, 6.28f); var st = Arc(_root, az, U(1.1f, 1.45f), h, .35f, 5); Stem(st, .0012f, .0008f, C(.13f, .22f, .08f, .4f)); var g = C(.092f, .172f, .066f, .7f); int seg = By(6, 2, 2, 2);
            if (_lod < 2) for (int i = _px > .012f ? 2 : 1; i < 5; i += _px > .012f ? 3 : 1) { float a = az + i * 1.57f; Blade(st[i], a, .5f, U(.03f, .05f), .0028f, .5f, seg, g, g, .2f, .2f); Blade(st[i], a + 3.14f, .5f, U(.03f, .05f), .0028f, .5f, seg, g, g, .2f, .2f); }
            Same(q * 2 + 1); int m0 = _m.U.Count, nf = _r.Next(1, 4); for (int k = 0; k < nf; k++) { var f = Arc(st[^1], az + k * 2.1f, 1.1f, .035f, .2f, By(4, 2, 2, 2)); Stem(f, .0007f, .0007f, g); Star(f[^1], Vector3.Normalize(new Vector3(U(-.6f, .6f), 1, U(-.6f, .6f))), U(.011f, .014f) * (_lod > 0 ? 1.3f : 1), 5, .36f, .12f, C(.84f, .84f, .84f, .8f), C(.55f, .58f, .18f, .3f), true); } Only(m0, 1);
        }
    }
    void Lilies()
    {
        for (int q = 0; q < 6; q++)
        {
            Same(q * 2); Begin(U(-.3f, .3f), U(-.3f, .3f)); float az = U(0, 6.28f); var a = C(.066f, .130f, .040f, .6f); var b = C(.100f, .195f, .056f, .8f); for (int k = 0; k < 2; k++) Blade(_root, az + k * 2.7f, U(1.1f, 1.35f), U(.15f, .22f), U(.022f, .034f), U(.7f, 1.1f), By(14, 8, 4, 3), a, b, .30f, .48f, .5f, .13f, .7f);
            Same(q * 2 + 1); if (_r.NextDouble() < .6) { var st = Arc(_root, az + 1.2f, 1.4f, U(.13f, .19f), .7f, By(12, 6, 6, 6)); Stem(st, .0013f, .0008f, C(.14f, .25f, .09f, .4f)); int m0 = _m.U.Count, nb = By(8, 8, 4, 4), e = st.Count - 1; for (int k = 0; k < nb; k++) { float t = .5f + .5f * k / 8f; int i = Math.Min(e - 1, (int)(t * e)); var p = Vector3.Lerp(st[i], st[i + 1], t * e - i); var o = Dir(az + 1.2f + (k % 2 * 2 - 1) * .9f, -.1f); var bp = p + o * .009f; if (Hand) Stem([p, p + o * .005f + Vector3.UnitY * .0032f, bp], .0005f, .0005f, C(.20f, .32f, .13f, .4f), 3); Bell(bp, Vector3.Normalize(new Vector3(o.X * .3f, -1, o.Z * .3f)), .0068f, .0040f, C(.82f, .84f, .78f, .8f), C(.86f, .87f, .84f, .8f), .35f); }
                Only(m0, 1); m0 = _m.U.Count; for (int k = 0; k < nb; k++) { float t = .5f + .5f * k / 8f; if (Noise.Rnd(k, q, _variant) < .35f) continue; int i = Math.Min(e - 1, (int)(t * e)); Berry(Vector3.Lerp(st[i], st[i + 1], t * e - i) + Dir(az + 1.2f + (k % 2 * 2 - 1) * .9f, -.25f) * .008f - Vector3.UnitY * .0035f, By(.0036f, .0037f, .0045f, .0055f)); } Only(m0, 2); }
        }
    }
    void Woodruffs()
    {
        for (int q = 0; q < 12; q++)
        {
            Same(q); Begin(U(-.26f, .26f), U(-.26f, .26f)); float h = U(.10f, .18f), az = U(0, 6.28f); var st = Arc(_root, az, 1.45f, h, .2f, 4); Stem(st, .0010f, .0008f, C(.10f, .20f, .06f, .4f)); var g = C(.070f, .152f, .048f, .7f);
            for (int i = 1; i <= 4; i++) { int nl = _lod == 0 ? 7 : 5; for (int k = 0; k < nl; k++) Blade(st[i], k * 6.2832f / nl + i, .15f, .012f + .005f * i, .0030f, .3f, 2, g, g * new Vector4(1.3f, 1.2f, 1.2f, 1), .1f, .6f); } int m0 = _m.U.Count; for (int k = 0; k < 6; k++) Star(st[^1] + new Vector3(U(-.012f, .012f), U(.006f, .016f), U(-.012f, .012f)), Vector3.UnitY, .0042f, 4, .4f, .2f, C(.85f, .85f, .82f, .7f), C(.7f, .7f, .5f, .3f)); Only(m0, 1);
        }
    }
    /// <summary>Touffe de fougère mâle : frondes en entonnoir balancées chacune à sa façon, jeunes frondes encore enroulées du bout, crosses au centre, frondes brunes de l'an passé couchées à la base.</summary>
    void Ferns()
    {
        Begin(0, 0); int n = _r.Next(8, 13), old = _r.Next(1, 4); float size = U(.72f, 1.10f), a0 = U(0, 6.28f), green = U(.95f, 1.22f); var ra = C(.18f, .17f, .065f, .25f);
        var plan = new List<(bool Dead, float Open, float Az, float Len, float Roll, float Tone, float Warm, List<Vector3> St)>();
        for (int k = 0; k < n + old; k++)
        {
            bool dead = k >= n; float open = !dead && k % 3 == 2 ? U(.40f, .85f) : 1, az = a0 + k * 6.2832f / n + U(-.38f, .38f), len = size * U(.72f, 1.12f) * (.50f + .50f * open), sway = U(-.65f, .65f), bend = dead ? U(-.1f, .15f) : open < 1 ? U(.25f, .6f) : U(1.05f, 1.85f), el = dead ? U(.02f, .10f) : open < 1 ? U(1.18f, 1.42f) : U(.86f, 1.26f), roll = U(-.45f, .45f), arch = dead || open < 1 ? 2 : U(1.15f, 1.6f);
            int seg = _lod == 0 ? 26 : _lod == 1 ? 18 : 5; var st = new List<Vector3> { _root + Dir(az, 0) * .03f + new Vector3(0, dead ? .02f : 0, 0) }; for (int i = 1; i <= seg; i++) { float t = i / (float)seg; var q = st[^1] + Dir(az + sway * t * t, el - bend * MathF.Pow(t, arch)) * (len / seg); if (dead) q.Y = Math.Clamp(q.Y, .012f, .05f); st.Add(q); }
            plan.Add((dead, open, az, len, roll, green * U(.84f, 1.14f), U(0, 1), st));
        }
        // ombre portée par les frondes du dessus : le cœur et les étages bas de la touffe restent sombres
        float Under(int own, Vector3 p) { float s = 0; for (int q = 0; q < plan.Count; q++) { if (q == own) continue; var l = plan[q].St; int by = Math.Max(1, l.Count / 9); for (int j = by; j < l.Count; j += by) { float up = l[j].Y - p.Y; if (up < .015f) continue; float dx = l[j].X - p.X, dz = l[j].Z - p.Z, w = .055f + up * .45f; s += MathF.Exp(-(dx * dx + dz * dz) / (w * w)) * MathF.Min(1, up / .06f) * MathF.Min(1, .10f / w); } } return .36f + .64f / (1 + .95f * s); }
        for (int own = 0; own < plan.Count; own++)
        {
            var (dead, open, az, len, roll, tone, warm, st) = plan[own]; int seg = st.Count - 1; var col = dead ? new Vector4(U(1.5f, 2.1f), U(.62f, .80f), U(.60f, .85f), .10f) * new Vector4(tone, tone, tone, 1) : new Vector4(tone * (.92f + .22f * warm), tone, tone * (1.02f - .30f * warm), .62f); if (_lod == 0) Stem(st, .0026f, .0006f, dead ? C(.12f, .070f, .035f, .1f) : ra, 4);
            (Vector3 D, Vector3 S, Vector3 U) Frame(int i) { float t = i / (float)seg; var d = Vector3.Normalize(st[Math.Min(seg, i + 1)] - st[Math.Max(0, i - 1)]); var s = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, d) + Dir(az + 1.5708f, 0) * -.02f); var u = Vector3.Cross(d, s); if (u.Y < 0) u = -u; float a = roll * t; var s2 = s * MathF.Cos(a) + u * MathF.Sin(a); return (d, s2, Vector3.Normalize(u * MathF.Cos(a) - s * MathF.Sin(a))); }
            if (_lod <= 1) for (int i = _lod == 0 ? 3 : 2; i < seg; i++)
            {
                float t = i / (float)seg; var (d, side, up) = Frame(i); float l = len / (.50f + .50f * open) * .185f * MathF.Pow(MathF.Sin(MathF.Pow((t - .08f) / .92f, .62f) * MathF.PI), .8f); float shut = open < 1 ? Smooth(1.02f, .45f, t) : 1; l *= .25f + .75f * shut; if (l < .008f) continue; float dark = dead ? 1 : .52f + .48f * MathF.Min(1, t * 1.9f);
                for (int s = -1; s <= 1; s += 2)
                {
                    if (dead && U(0, 1) < .3f) continue; float g = dark * U(.86f, 1.12f) * Under(own, st[i] + side * (s * l * .5f)), a = .06f + .56f * t + U(-.07f, .07f) + (1 - shut) * .9f; var o = Vector3.Normalize(side * s * MathF.Cos(a) + d * MathF.Sin(a) - up * (dead ? U(-.1f, .25f) : U(.02f, .30f) - (1 - shut) * .9f)); var tint = col * new Vector4(g, g, g, 1); float ll = l * U(.90f, 1.07f); var at = st[i] + d * (s * .16f * len / seg);
                    if (_lod == 0) Leaflet(at, o, up + side * (s * U(-.05f, .30f)), ll, tint, _r.Next(3) is var p && p > 0 ? p + 1 : 0, U(.02f, .16f), dead ? U(.3f, .9f) : U(.10f, .42f), 1); else Flat(at, o, up, ll, tint, _r.Next(3) is var p2 && p2 > 0 ? p2 + 1 : 0);
                }
            }
            else { int prev = -1; var (uo, us, _) = _f!.Leaves[1]; for (int i = 0; i <= seg; i++) { float t = i / (float)seg, g = (dead ? 1 : .62f + .38f * MathF.Min(1, t * 1.9f)) * Under(own, st[i]); var (_, side, up) = Frame(i); float w = len * us.X / us.Y * .5f; var c = col * new Vector4(g, g, g, 1); int q = V(st[i] - side * w, up, c, uo + new Vector2(0, (1 - t) * us.Y), side); V(st[i] + side * w, up, c, uo + new Vector2(us.X, (1 - t) * us.Y), side); if (prev >= 0) { _m.Tri(prev, q, prev + 1); _m.Tri(prev + 1, q, q + 1); } prev = q; } }
            if (open < 1 && _lod <= 1) { var (d, side, _) = Frame(seg); Coil(st[^1], d, side, .012f + .020f * open, .0024f, true); }
        }
        for (int k = 0; k < (_lod == 0 ? 4 : _lod == 1 ? 2 : 0); k++) { float az = U(0, 6.28f), h = U(.08f, .28f); var l = Arc(_root + Dir(az, 0) * U(.01f, .05f), az, 1.5f, h, .15f, 5); Stem(l, .0036f, .0030f, C(.17f, .16f, .055f, .3f), 5); if (_lod == 0) Scales(l, .0036f); Coil(l[^1], Vector3.Normalize(l[^1] - l[^2]), Vector3.Cross(Vector3.UnitY, Dir(az, 0)), U(.011f, .018f), .0032f, false); }
    }
    /// <summary>Écailles rousses et sèches qui couvrent le pied des jeunes frondes.</summary>
    void Scales(List<Vector3> l, float r)
    {
        for (int i = 0; i < 26; i++) { float t = MathF.Pow(U(0, 1), 1.4f) * .95f * (l.Count - 1); int k = Math.Min(l.Count - 2, (int)t); var p = Vector3.Lerp(l[k], l[k + 1], t - k); var d = Vector3.Normalize(l[k + 1] - l[k]); float a = U(0, 6.28f); var o = Vector3.Normalize(Vector3.Cross(d, Dir(a, 0)) + new Vector3(1e-4f, 0, 0)); var s = Vector3.Cross(d, o); float w = U(.0008f, .0016f), h = U(.004f, .009f), g = U(.75f, 1.25f); var c = C(.20f * g, .105f * g, .045f * g, .25f); int q = _m.P.Count; p += o * r * .9f; V(p - s * w, o, c); V(p + s * w, o, c); V(p + d * h * .8f + o * h * .5f, o, c); _m.Tri(q, q + 2, q + 1); }
    }
    static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    /// <summary>Crosse : le bout de la fronde enroulé vers le cœur de la touffe, bordé de pennes repliées et d'écailles rousses.</summary>
    void Coil(Vector3 c, Vector3 d, Vector3 side, float r, float thick, bool leafy)
    {
        side = Vector3.Normalize(side - d * Vector3.Dot(side, d)); var u = Vector3.Cross(side, d); if (Vector3.Dot(u, new(c.X - _root.X, 0, c.Z - _root.Z)) > 0) u = -u; int seg = _lod == 0 ? 26 : 9; float a = 0, turn = 10.5f; var l = new List<Vector3> { c };
        for (int i = 1; i <= seg; i++) { float t = i / (float)seg, rr = r * MathF.Pow(1 - t * .84f, 1.15f); a += turn / seg; c += (d * MathF.Cos(a) + u * MathF.Sin(a)) * (turn / seg * rr); l.Add(c); }
        Stem(l, thick, thick * .42f, leafy ? C(.13f, .17f, .05f, .4f) : C(.15f, .15f, .05f, .3f), _lod == 0 ? 5 : 3); if (_lod > 0) return;
        for (int i = 1; i < seg; i++) { float t = i / (float)seg; var q = Vector3.Normalize(l[i + 1] - l[i - 1]); var o = Vector3.Cross(side, q); if (Vector3.Dot(o, u) > 0 && i < 6) o = -o; for (int s = -1; s <= 1; s += 2) { float g = U(.8f, 1.2f); Leaflet(l[i] + side * (s * thick * .6f), Vector3.Normalize(side * s * .8f + q * .7f), Vector3.Normalize(side * s + o * .3f), r * (.70f - .42f * t), new Vector4(.95f * g, 1.0f * g, .8f * g, .5f), 0, .2f, .8f, 1.5f); } }
    }
    /// <summary>Foliole réduite à un rectangle détouré par la planche : pour les plantes vues à plus de six mètres.</summary>
    void Flat(Vector3 p, Vector3 d, Vector3 up, float len, Vector4 tint, int pick = -1)
    {
        var (uo, us, _) = _f!.Leaves[pick >= 0 ? pick : _r.Next(_f.Leaves.Length)]; up = Vector3.Normalize(up - d * Vector3.Dot(up, d)); var sd = Vector3.Cross(d, up) * (len * us.X / us.Y * .5f); int k = _m.P.Count;
        V(p - sd, up, tint, uo + new Vector2(0, us.Y), sd); V(p + sd, up, tint, uo + us, sd); V(p + d * len - up * (len * .16f) - sd, up, tint, uo, sd); V(p + d * len - up * (len * .16f) + sd, up, tint, uo + new Vector2(us.X, 0), sd); _m.Tri(k, k + 2, k + 1); _m.Tri(k + 1, k + 2, k + 3);
    }
    /// <summary>Ronces : tiges arquées qui retombent, feuilles à trois folioles ; vertes, avec quelques anciennes bronzées par l'hiver.</summary>
    void Brambles()
    {
        int n = _lod == 0 ? 6 : _lod == 1 ? 5 : 4; for (int q = 0; q < n; q++)
        {
            Begin(U(-.35f, .35f), U(-.35f, .35f)); float az = U(0, 6.28f), len = U(.7f, 1.7f); int seg = 9; var st = Arc(_root, az, U(.8f, 1.3f), len, U(1.4f, 2.1f), seg); for (int i = 1; i < st.Count; i++) if (st[i].Y < .03f) st[i] = new(st[i].X, .03f, st[i].Z); if (_lod < 2) Stem(st, .0040f, .0016f, C(.13f, .060f, .045f, .1f), _lod == 0 ? 5 : 3); /* un ruban plat serait vu par la tranche : trois faces au moins */ else Stem([st[0], st[4], st[^1]], .0080f, .0042f, C(.13f, .070f, .050f, .1f), 3);
            for (int i = 1; i <= seg; i += _lod == 2 ? 2 : 1)
            {
                float a = az + (i % 2 * 2 - 1) * U(.8f, 1.5f); var pt = Arc(st[i], a, U(.3f, .8f), U(.04f, .08f), .5f, 2); if (_lod == 0) Stem(pt, .0012f, .0010f, C(.14f, .13f, .05f, .2f), 3);
                float v = U(.62f, 1.0f), y = U(0, 1), young = i > 6 ? 1 : 0; var t = y > .80f ? new Vector4(v * .58f, v * .42f, v * .36f, .10f) : new Vector4(v * (.27f + .12f * y + .16f * young), v * (.50f + .16f * young), v * .44f, .14f + .18f * young); float g = U(.05f, .085f);
                if (_lod == 2) { for (int k = 0; k < 2; k++) Flat(Vector3.Lerp(st[i], pt[^1], .7f), Dir(a + (k - .5f) * 1.7f, U(-.55f, .2f)), new(U(-.75f, .75f), 1, U(-.75f, .75f)), g * 1.35f, t); continue; }
                for (int k = 0; k < 3; k++) { float o = (k - 1) * 1.25f; var d = Dir(a + o, U(-.25f, .2f)); var up = new Vector3(U(-.3f, .3f), 1, U(-.3f, .3f)); if (_lod == 0) Leaflet(pt[^1], d, up, g * (k == 1 ? 1.15f : .92f), t); else Flat(pt[^1], d, up, g * (k == 1 ? 1.2f : .96f), t); }
            }
        }
    }
    void IvyMat()
    {
        int n = _lod == 0 ? 7 : 5; for (int q = 0; q < n; q++) { Begin(U(-.4f, .4f), U(-.4f, .4f)); float az = U(0, 6.28f); var p = _root + new Vector3(0, .012f, 0); int m = _lod == 0 ? 9 : 5; for (int i = 0; i < m; i++) { az += U(-.6f, .6f); p += Dir(az, 0) * (_lod == 0 ? .05f : .09f); p.Y = .012f; _root = new(p.X, 0, p.Z); float a = az + (i % 2 * 2 - 1) * 1.2f, h = U(.02f, .07f); var tip = p + Dir(a, 0) * .02f + Vector3.UnitY * h; if (_lod == 0) Stem([p, tip], .0008f, .0008f, C(.10f, .12f, .04f, .2f), 3); float v = U(.45f, .85f); Leaflet(tip, Dir(a, U(-.2f, .15f)), new(U(-.35f, .35f), 1, U(-.35f, .35f)), U(.035f, .062f) * (_lod == 0 ? 1 : 1.5f), new(v * .9f, v, v * .85f, .35f)); } }
    }
    void Sedges() { int n = By(34, 34, 15, 7); Begin(0, 0); float tone = U(.8f, 1.15f); for (int k = 0; k < n; k++) { var c = C(.092f * tone, .148f * tone, .042f * tone, .6f) * U(.8f, 1.2f); if (_r.NextDouble() < .18) c = C(.26f, .20f, .10f, .5f); Blade(new(U(-.03f, .03f), 0, U(-.03f, .03f)), U(0, 6.28f), U(.75f, 1.35f), U(.16f, .36f), By(.0022f, .0022f, .0040f, .008f), U(1.0f, 2.1f), By(12, 7, 4, 3), c * new Vector4(.8f, .8f, .8f, 1), c, .3f, .15f, 1.2f); } }
    /// <summary>Semis de l'année ou de l'an passé : quelques vraies feuilles sur une tige fine.</summary>
    void Seedlings()
    {
        for (int q = 0; q < 3; q++) { Begin(U(-.5f, .5f), U(-.5f, .5f)); float h = U(.07f, .24f), az = U(0, 6.28f); var st = Arc(_root, az, 1.45f, h, .3f, 4); Stem(st, .0016f, .0010f, C(.13f, .09f, .06f, .1f)); int n = _r.Next(3, 8); for (int k = 0; k < n; k++) { float t = .45f + .55f * k / n; int i = Math.Min(3, (int)(t * 4)); float a = az + k * 2.6f, v = U(.85f, 1.2f); Leaflet(Vector3.Lerp(st[i], st[i + 1], t * 4 - i), Dir(a, U(-.15f, .3f)), new(U(-.25f, .25f), 1, U(-.25f, .25f)), U(.035f, .062f), new(v * 1.05f, v * 1.05f, v * .8f, 1)); } }
    }
    /// <summary>Oxalis des bois : trois folioles en cœur, repliées et tombantes ; fleur blanche solitaire.</summary>
    void Sorrels()
    {
        for (int q = 0; q < 14; q++)
        {
            Same(q); Begin(U(-.25f, .25f), U(-.25f, .25f)); float az = U(0, 6.28f); var st = Arc(_root, az, 1.4f, U(.035f, .08f), .3f, By(5, 2, 2, 2)); var g = C(.112f, .225f, .066f, .9f) * new Vector4(U(.85f, 1.12f), 1, 1, 1); Stem(st, .0007f, .0006f, C(.16f, .12f, .07f, .3f), 3); float drop = U(.05f, .55f), l = U(.013f, .019f); for (int k = 0; k < 3; k++) Lobed(st[^1], Dir(az + k * 2.09f, .15f - drop), Vector3.UnitY, l, l * .58f, Hand ? HeartFine : Heart, g, -.20f - drop * .5f, .15f);
            if (q % 5 == 0) { int m0 = _m.U.Count; var f = Arc(_root + Dir(az + 2, 0) * .012f, az + 2, 1.5f, U(.06f, .09f), .45f, By(6, 3, 3, 3)); Stem(f, .0006f, .0005f, C(.20f, .14f, .09f, .3f), 3); Star(f[^1], Vector3.Normalize(new Vector3(U(-.7f, .7f), 1, U(-.7f, .7f))), U(.010f, .013f), 5, .40f, .45f, C(.80f, .77f, .80f, .8f), C(.80f, .76f, .55f, .3f)); Only(m0, 1); }
        }
    }
    void TwigPile()
    {
        int n = _r.Next(5, 10); for (int q = 0; q < n; q++) { Begin(U(-.5f, .5f), U(-.5f, .5f)); float az = U(0, 6.28f), l = U(.08f, .45f), r = U(.0015f, .005f); var p = _root + new Vector3(0, r + U(0, .012f), 0); var pts = new List<Vector3> { p }; for (int i = 0; i < 5; i++) { az += U(-.35f, .35f); p += Dir(az, U(-.06f, .09f)) * (l / 5); p.Y = MathF.Max(r, p.Y); pts.Add(p); if (i is 1 or 3 && l > .2f) Stem([p, p + Dir(az + (i == 1 ? .9f : -.8f), U(0, .35f)) * (l * .25f)], r * .6f, r * .3f, C(.10f, .085f, .065f, 0), 3); } float v = U(.5f, 1.3f); Stem(pts, r, r * .5f, C(.115f * v, .095f * v, .072f * v, 0), 4); }
    }
    /// <summary>Champignons d'automne, un par variante : cèpe, amanite tue-mouches, hypholomes en touffe, clitocybe nébuleux, trompettes-de-la-mort, mycènes. Pied, dessous du chapeau à tubes ou à lames, bord mince, chapeau teinté du centre au bord.</summary>
    void Mushrooms()
    {
        int kind = Math.Abs(_variant) % 6, n = kind switch { 0 => _r.Next(1, 3), 1 => _r.Next(1, 3), 2 => 17, 3 => _r.Next(3, 6), 4 => _r.Next(7, 13), _ => _r.Next(3, 7) }; for (int q = 0; q < n; q++)
        {
            Same(q + 1); float room = kind switch { 2 => .034f, 0 or 1 => .11f, _ => .15f }, az = U(0, 6.28f); Begin(MathF.Cos(az) * room * MathF.Sqrt(U(0, 1)), MathF.Sin(az) * room * MathF.Sqrt(U(0, 1))); float s = q == 0 ? 1 : U(.45f, .95f), sd = U(0, 6.28f), open = U(0, 1), v = U(.85f, 1.12f); var soil = _root - Vector3.UnitY * .012f;
            /* hauteur, rayon du chapeau, du pied en haut et en bas, bombement */ var (h, r, t, b, dome) = kind switch { 0 => (.085f, .058f, .017f, .026f, .62f), 1 => (.115f, .056f, .0075f, .013f, .30f + .45f * open), 2 => (.075f, .021f, .0026f, .0030f, .42f), 3 => (.066f, .047f, .0095f, .014f, .40f), 4 => (.070f, .026f, .0125f, .0040f, 0), _ => (.060f, .017f, .0021f, .0026f, .55f) }; h *= s; r *= s; t *= s; b *= s;
            var lean = Vector3.Normalize(new Vector3(MathF.Cos(az) * (kind == 2 ? .75f : .16f), 1, MathF.Sin(az) * (kind == 2 ? .75f : .16f))); var up = Vector3.Normalize(lean + Vector3.UnitY * (kind == 2 ? 1.2f : .4f)); var top = soil + lean * (h + .012f); int sides = By(kind is 0 or 1 or 3 ? 30 : 18, 14, 8, 6); Vector4 K(float a, float g, float bl, float f = 1) => C(a * v * f, g * v * f, bl * v * f, .12f);
            if (kind == 4) // trompette : un cornet creux, presque noir dedans, gris cendré dehors
            {
                var ash = K(.105f, .098f, .088f); var ink = K(.030f, .024f, .020f); float fl = U(.8f, 1.15f); Lathe(soil, lean, [(b, 0, ash * .6f), (b * 1.1f, h * .35f, ash * .8f), (t * .62f, h * .68f, ash), (r * .62f * fl, h * .95f, ash * 1.1f), (r * fl, h * 1.02f, ash), (r * 1.04f * fl, h * .97f, ink * 1.5f)], sides, .16f, sd, -2.024f); Lathe(soil, lean, [(r * 1.04f * fl, h * .97f, ink * 1.4f), (r * .92f * fl, h * 1.015f, ink * 1.2f), (r * .52f * fl, h * .93f, ink), (t * .50f, h * .68f, ink * .5f), (.001f, h * .30f, ink * .2f)], sides, .16f, sd, -2.030f); continue;
            }
            var foot = kind switch { 0 => K(.44f, .33f, .20f), 1 => K(.68f, .64f, .54f), 2 => K(.42f, .33f, .080f), 3 => K(.30f, .265f, .21f), _ => K(.42f, .33f, .30f) }; var low = kind switch { 2 => K(.24f, .115f, .035f), 5 => K(.26f, .19f, .16f), _ => foot * .8f };
            Lathe(soil, lean, kind switch { 0 => [(b * .8f, 0, low), (b, (h + .012f) * .28f, foot), ((b + t) * .52f, (h + .012f) * .62f, foot), (t, h + .012f, foot * 1.1f)], 1 => [(b * 1.1f, 0, low), (b * 1.25f, (h + .012f) * .14f, foot), (b * .95f, (h + .012f) * .24f, foot * .86f), (t * 1.1f, (h + .012f) * .32f, foot), (t, h + .012f, foot)], _ => [(b, 0, low), (t, h + .012f, foot)] }, Math.Max(5, sides / 2), .03f, sd, -2.018f);
            if (kind == 1 && _lod <= 0) Lathe(soil, lean, [(t * 1.02f, h * .84f, foot), (r * .36f, h * .79f, foot * 1.05f), (r * .43f, h * .73f, foot * .95f), (r * .34f, h * .765f, foot * .7f), (t * 1.02f, h * .80f, foot * .7f)], sides, .10f, sd + 1, -2.040f); // l'anneau
            /* dessous : tubes serrés du cèpe, lames des autres */ var under = kind switch { 0 => K(.46f, .40f, .20f), 1 => K(.66f, .63f, .54f), 2 => K(.17f, .165f, .055f), 3 => K(.45f, .40f, .30f), _ => K(.44f, .31f, .29f) }; float sag = kind switch { 0 => .10f, 3 => -.12f, 5 => .30f, _ => .06f }, lip = kind == 0 ? -.03f : -.02f; int gills = kind switch { 0 => 0, 1 => 64, 2 => 36, 3 => 80, _ => 24 };
            Lathe(top, up, [(t * .9f, -.02f * r, under * .55f), (r * .50f, (-sag * .5f - .01f) * r, under * .85f), (r * .95f, (lip - sag) * r, under)], sides, .05f, sd, gills > 0 ? -3 - gills * .001f : -2.2f);
            var (rim, mid, core) = kind switch { 0 => (K(.36f, .20f, .085f), K(.175f, .072f, .026f), K(.115f, .046f, .018f)), 1 => (K(.42f, .085f, .020f), K(.34f, .026f, .012f), K(.25f, .016f, .009f)), 2 => (K(.52f, .44f, .085f), K(.50f, .33f, .050f), K(.40f, .155f, .025f)), 3 => (K(.27f, .245f, .205f), K(.185f, .165f, .135f), K(.125f, .110f, .090f)), _ => (K(.60f, .37f, .37f), K(.44f, .235f, .24f), K(.36f, .185f, .185f)) };
            var cap = new List<(float, float, Vector4)> { (r * .95f, (lip - sag) * r, rim * .9f), (r, (-sag + .02f) * r, rim) }; int rows = By(7, 5, 3, 2); for (int i = 1; i <= rows; i++) { float a = i / (float)rows, ang = a * MathF.PI / 2; cap.Add((MathF.Max(.0004f, r * MathF.Cos(ang)), r * (-sag + .02f + (dome + sag) * MathF.Sin(ang) + (kind == 5 ? .10f * MathF.Pow(a, 6) : kind == 3 ? -.20f * MathF.Pow(a, 5) : 0)), Vector4.Lerp(Vector4.Lerp(rim, mid, Smooth(0, .35f, a)), core, Smooth(.45f, 1, a)))); } Lathe(top, up, cap, sides, kind == 3 ? .09f : .05f, sd, kind == 5 ? -5.022f : -5);
            if (kind == 1) // flocons blancs, restes du voile, du plus large au centre au plus petit au bord
            {
                var white = K(.78f, .74f, .62f); var x = Vector3.Normalize(Vector3.Cross(up, Vector3.UnitZ)); var z = Vector3.Cross(x, up); int bits = By(46, 30, 12, 0); for (int i = 0; i < bits; i++) { float a = i * 2.39996f + sd, f = MathF.Sqrt((i + .5f) / bits) * .96f, ang = MathF.Acos(f), w = r * (.085f - .045f * f) * (.7f + .6f * Noise.Rnd(i, q, 5)) * (_lod > 0 ? 1.5f : 1); var o = x * MathF.Cos(a) + z * MathF.Sin(a); var nn = Vector3.Normalize(o * (f * dome) + up * MathF.Sqrt(1.001f - f * f)); var at = top + o * (r * f * (1 + .05f * (MathF.Sin(a * 2 + sd) * .6f + MathF.Sin(a * 3 + sd * 1.7f) * .4f))) + up * (r * (.02f - sag + (dome + sag) * MathF.Sin(ang))); var e1 = Vector3.Normalize(Vector3.Cross(nn, MathF.Abs(nn.X) > .9f ? Vector3.UnitZ : Vector3.UnitX)); var e2 = Vector3.Cross(e1, nn); int c = V(at + nn * (w * .55f), nn, white); for (int k = 0; k < 5; k++) { float aa = k * 1.2566f + i; var d = e1 * MathF.Cos(aa) + e2 * MathF.Sin(aa); V(at + d * (w * (.8f + .4f * Noise.Rnd(i, k, 8))) - nn * (w * .1f), Vector3.Normalize(nn + d), white * .86f); } for (int k = 0; k < 5; k++) _m.Tri(c, c + 1 + k, c + 1 + (k + 1) % 5); }
            }
        }
    }
    /// <summary>Volume tourné autour d'un axe, du bas vers le haut puis vers le centre. Matière : -2 fibres, -3 lames rayonnantes ; les millièmes donnent leur nombre sur le tour.</summary>
    void Lathe(Vector3 at, Vector3 axis, IReadOnlyList<(float R, float Y, Vector4 C)> prof, int sides, float wob, float seed, float kind)
    {
        var s = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.X) > .9f ? Vector3.UnitZ : Vector3.UnitX)); var u = Vector3.Cross(s, axis); int prev = -1; for (int i = 0; i < prof.Count; i++)
        {
            var (r, y, c) = prof[i]; var (ra, ya, _) = prof[Math.Max(0, i - 1)]; var (rb, yb, _) = prof[Math.Min(prof.Count - 1, i + 1)]; int k = _m.P.Count; c.W = .12f; for (int j = 0; j <= sides; j++) { float a = j % sides * MathF.Tau / sides, w = MathF.Sin(a * 2 + seed) * .6f + MathF.Sin(a * 3 + seed * 1.7f) * .4f; var o = s * MathF.Cos(a) + u * MathF.Sin(a); V(at + o * (r * (1 + wob * w)) + axis * (y + wob * r * .6f * MathF.Sin(a * 2 + seed * 2.3f)), Vector3.Normalize(o * (yb - ya) + axis * (ra - rb) + axis * 1e-6f), c, new(kind, j / (float)sides)); }
            if (prev >= 0) for (int j = 0; j < sides; j++) { _m.Tri(prev + j, k + j, prev + j + 1); _m.Tri(prev + j + 1, k + j, k + j + 1); } prev = k;
        }
    }
    /// <summary>Ce qui n'existe qu'en son temps : 1 la fleur, 2 le fruit. Retenu par dizaines dans la coordonnée de texture, et caché par le shader hors saison.</summary>
    void Only(int from, int part) { for (int i = from; i < _m.U.Count; i++) _m.U[i] += new Vector2(0, part * 10); }
    void Berry(Vector3 p, float r) { int n = By(8, 6, 4, 3), m = By(5, 3, 2, 2); var white = new Vector4(1, 1, 1, .35f); var prof = new List<(float, float, Vector4)>(); for (int i = 0; i <= m; i++) { float a = i * MathF.PI / m; prof.Add((MathF.Max(.0002f, r * MathF.Sin(a)), -r * MathF.Cos(a), white)); } Lathe(p, Vector3.UnitY, prof, n, 0, 0, -4); }
}

/// <summary>Densité de chaque plante selon la lumière, l'eau, la pente et le sol. Aucun placement au hasard pur.</summary>
public sealed class HerbMap(Relief r, Ground g, Cover c, Forest f, List<(Vector2 P, float R)>? bare = null, Colony? ants = null)
{
    /// <summary>Places piétinées ou retournées par les bêtes : les plantes y sont rares.</summary>
    float Kept(Herb k, float x, float z) { float m = 1; if (bare != null && k is not Herb.Leaves and not Herb.Twigs) foreach (var (p, w) in bare) { float d = Vector2.Distance(p, new(x, z)); if (d < w * 1.3f) m = MathF.Min(m, .06f + .94f * Relief.Smoothstep(w * .7f, w * 1.3f, d + (Noise.Fbm(x * .8f, z * .8f, 2, 63) - .5f) * w * .5f)); } return m; }
    public const float Cell = 4; public float Height(float x, float z) => r.Height(x, z);
    /// <summary>Exemplaires par mètre carré.</summary>
    public float Density(Herb k, float x, float z) => Natural(k, x, z) * Kept(k, x, z);
    float Natural(Herb k, float x, float z)
    {
        float tr = r.TrailAt(x, z), bed = g.Bed(x, z); if (bed > .45f) return 0; float wet = g.Wet(x, z), mud = g.Mud(x, z), path = g.Path(x, z), sky = c.SkyAt(new(x, r.Height(x, z) + 1, z)), n = Noise.Fbm(x * .06f, z * .06f, 3, 51), n2 = Noise.Fbm(x * .11f + 40, z * .11f, 3, 87), n3 = Noise.Fbm(x * .3f, z * .3f, 2, 13), sl = r.Slope(x, z), oak = g.Oak(x, z); float S(float a, float b, float v) => Relief.Smoothstep(a, b, v); float off = S(.35f, 1.0f, tr);
        return k switch
        {
            Herb.Leaves => 1.05f * (1 - mud * .8f) * (1 - path * .55f) * (1 - S(.5f, .9f, g.Moss(x, z)) * .6f) * (.55f + .9f * n3), Herb.Bluebell => 8f * Carpet(x, z) * (.30f + .70f * S(.24f, .50f, n3 + .12f)) * off * (1 - mud) * (1 - S(.6f, .95f, wet)) * S(.02f, .07f, sky), Herb.Anemone => 2.0f * S(.52f, .64f, n2) * S(.15f, .45f, wet) * off * (1 - mud * .7f), Herb.Stitchwort => 2.6f * S(.50f, .60f, n2) * S(.45f, .8f, tr) * S(4.2f, 1.6f, tr) * S(.08f, .18f, sky) * (1 - mud),
            Herb.Lily => 3.0f * S(.60f, .68f, Noise.Fbm(x * .09f - 20, z * .09f, 3, 29)) * S(.4f, .65f, oak) * (1 - S(.1f, .4f, wet)) * off, Herb.Woodruff => 2.4f * S(.62f, .70f, Noise.Fbm(x * .12f + 9, z * .12f, 3, 61)) * S(.6f, .35f, oak) * off, Herb.Fern => (.85f * S(.50f, .66f, n2 * .7f + wet * .22f + sl * .16f) + .05f) * S(.8f, 1.5f, tr) * S(1.0f, 2.2f, r.StreamAt(x, z)) * S(.02f, .07f, sky) * (.4f + n3), Herb.Bramble => (.75f * S(.55f, .68f, n) * S(.10f, .22f, sky) + 1.7f * Edge(x, z)) * S(1.1f, 2.0f, tr),
            Herb.Ivy => 2.4f * S(.55f, .66f, Noise.Fbm(x * .10f + 70, z * .10f, 3, 19)) * off * (1 - mud) * (.4f + g.Shade(x, z)), Herb.Sedge => (1.2f * S(.52f, .66f, n3 * .5f + n * .5f) * S(.05f, .14f, sky) + 1.6f * S(.35f, .7f, wet) * S(.42f, .6f, n3)) * S(.4f, .9f, tr), Herb.Seedling => .45f * S(.35f, .7f, n3) * off * (1 - mud), Herb.Twigs => .30f * (1 - path * .5f), Herb.Sorrel => 1.9f * S(.55f, .68f, Noise.Fbm(x * .14f - 33, z * .14f, 3, 71)) * off * (g.Moss(x, z) * .7f + .4f), _ => .10f * S(.45f, .7f, n3) * off,
        };
    }
    /// <summary>Nappes de jacinthes : de grandes plages continues, séparées par des clairières de feuilles mortes.</summary>
    static float Carpet(float x, float z) => Relief.Smoothstep(.44f, .55f, Noise.Fbm(x * .021f + 5, z * .021f, 3, 151) * .68f + Noise.Fbm(x * .06f, z * .06f, 3, 51) * .32f);
    /// <summary>Carte vue de loin : jacinthes, verdure basse, ronces et fougères (0 à 1).</summary>
    public byte[] FarMap(int n) { var b = new byte[n * n * 4]; float s = Relief.N * Relief.Pas / n; Parallel.For(0, n, j => { for (int i = 0; i < n; i++) { float x = (i + .5f) * s - Relief.Cx, z = (j + .5f) * s - Relief.Cz; if (!Relief.Inside(x, z, 4)) continue; int o = (j * n + i) * 4; b[o] = U(Density(Herb.Bluebell, x, z) / 8); b[o + 1] = U(Density(Herb.Stitchwort, x, z) * .25f + Density(Herb.Anemone, x, z) * .28f + Density(Herb.Woodruff, x, z) * .28f + Density(Herb.Lily, x, z) * .28f + Density(Herb.Sedge, x, z) * .22f + Density(Herb.Sorrel, x, z) * .18f); b[o + 2] = U(Density(Herb.Bramble, x, z) * .5f + Density(Herb.Fern, x, z) * .5f); b[o + 3] = 255; } }); return b; static byte U(float v) => (byte)(Math.Clamp(v, 0, 1) * 255); }
    /// <summary>Lisières impénétrables : roncier au-delà des limites naturelles de la promenade.</summary>
    public float Edge(float x, float z) { float t = r.TrailAt(x, z); return Relief.Smoothstep(13, 18, t) * Relief.Smoothstep(34, 24, t) * Relief.Smoothstep(.34f, .5f, Noise.Fbm(x * .13f, z * .13f, 2, 44)); }

    /// <summary>Champignon du lieu : amanite tue-mouches près des bouleaux et des pins, hypholomes au pied des arbres, trompettes dans les creux frais ; cèpes, clitocybes et mycènes ailleurs.</summary>
    int Fungus(float x, float z, int v)
    {
        float best = 1e9f; var kind = Species.Beech; foreach (var t in f.TreesNear(x, z)) { float d = MathF.Sqrt((t.X - x) * (t.X - x) + (t.Z - z) * (t.Z - z)) - t.R; if (t.Kind is Species.Birch or Species.Pine) d *= .5f; if (d < best) (best, kind) = (d, t.Kind); }
        if (best < 3.2f && kind is Species.Birch or Species.Pine && v < 4) return 1; if (best < .55f) return 2; if (g.Wet(x, z) > .42f) return v % 2 == 0 ? 4 : 5; return v switch { 1 => 0, 2 => 5, 4 => kind == Species.Oak ? 0 : 4, _ => v };
    }

    /// <summary>Plantes d'une case de 4 m : position, taille, rotation, variante.</summary>
    public List<(float X, float Z, float Yaw, float Scale, int Variant)> Fill(Herb k, int i, int j, int variants)
    {
        var l = new List<(float, float, float, float, int)>(); var rnd = new Random((int)Noise.Hash(i, j, 7 + (int)k)); float R() => (float)rnd.NextDouble(); float max = k switch { Herb.Bluebell => 8f, Herb.Lily => 3, Herb.Stitchwort => 2.6f, Herb.Ivy => 2.8f, Herb.Woodruff => 2.4f, Herb.Sorrel => 2.1f, Herb.Anemone => 2, Herb.Sedge => 2.8f, Herb.Bramble => 2.4f, Herb.Leaves => 1.6f, Herb.Fern => 1.1f, _ => .5f }; int n = (int)(max * Cell * Cell);
        int side = Math.Max(1, (int)MathF.Ceiling(MathF.Sqrt(n))); float s = Cell / side; for (int a = 0; a < side; a++) for (int b = 0; b < side; b++) { float x = i * Cell + (a + R()) * s, z = j * Cell + (b + R()) * s, q = R(), yaw = R() * 6.2832f, sc = .82f + R() * .36f; int v = rnd.Next(variants); if (!Relief.Inside(x, z, 4) || q * max > Density(k, x, z)) continue; bool hit = false; if (k is not Herb.Leaves and not Herb.Twigs) foreach (var t in f.TreesNear(x, z)) if (MathF.Pow(t.X - x, 2) + MathF.Pow(t.Z - z, 2) < t.R * t.R * 2.2f) { hit = true; break; } if (!hit && (ants == null || ants.Keep(k, x, z) > 0)) l.Add((x, z, yaw, sc, k == Herb.Mushroom ? Fungus(x, z, v) : v)); }
        for (int q = l.Count - 1; q > 0; q--) { int w = rnd.Next(q + 1); (l[q], l[w]) = (l[w], l[q]); } return l;
    }
}
