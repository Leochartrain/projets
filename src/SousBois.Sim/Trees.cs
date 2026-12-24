using System.Numerics;
using System.Text.Json;
namespace SousBois.Sim;

public enum Species { Oak, Beech, Hornbeam, Birch, Pine, Hazel, Holly }

/// <summary>Feuilles et rameaux d'une espèce, décrits par tools/feuillage.py.</summary>
public sealed class Foliage
{
    public float Leaf; public (Vector2 O, Vector2 S, Vector2[] Profile)[] Leaves = []; public (float Size, Vector2[] Hull)[] Sprays = [];
    public static Foliage Read(string json)
    {
        using var d = JsonDocument.Parse(json); var r = d.RootElement; static float F(JsonElement e, string k) => e.GetProperty(k).GetSingle();
        static Vector2[] V(JsonElement e) => [.. e.EnumerateArray().Select(a => new Vector2(a[0].GetSingle(), a[1].GetSingle()))];
        return new() { Leaf = F(r, "feuille"), Leaves = [.. r.GetProperty("feuilles").EnumerateArray().Select(a => (new Vector2(F(a, "x"), F(a, "y")), new Vector2(F(a, "w"), F(a, "h")), V(a.GetProperty("profil"))))], Sprays = [.. r.GetProperty("rameaux").EnumerateArray().Select(a => (F(a, "cote"), V(a.GetProperty("contour"))))] };
    }
}

/// <summary>Allure d'une espèce. Les angles sont en degrés depuis la verticale.</summary>
public sealed record Habit(float Bole, float Fork, float LowAngle, float TopAngle, float Wander, float Rise, float Droop, float Flat, float Spacing, float SprayGap, float Flare, float BarkW, float BarkH, float TrunkK)
{
    public static readonly Dictionary<Species, Habit> All = new()
    {   //                        fut  fourche bas haut errance montee pend plat  esp.  rameaux empat. ecorce       tronc
        [Species.Oak] = new(.50f, .72f, 72, 34, 15, .055f, .10f, .55f, .95f, .40f, .75f, .85f, .85f, 1.12f),
        [Species.Beech] = new(.44f, .90f, 62, 24, 6, .035f, .12f, .20f, .80f, .36f, 1.05f, 1.1f, 1.1f, 1),
        [Species.Hornbeam] = new(.34f, .84f, 58, 26, 8, .04f, .14f, .25f, .62f, .34f, .9f, 1f, 1f, .9f),
        [Species.Birch] = new(.42f, .97f, 48, 22, 7, -.01f, .42f, .6f, .60f, .34f, .5f, .8f, .8f, .72f),
        [Species.Pine] = new(.62f, .97f, 82, 40, 10, .05f, .05f, .5f, .75f, .36f, .45f, .9f, .9f, .95f),
        [Species.Hazel] = new(.12f, .9f, 34, 16, 9, .01f, .16f, .3f, .42f, .27f, .1f, .5f, .5f, .5f),
        [Species.Holly] = new(.10f, .98f, 74, 34, 5, .02f, .10f, .6f, .24f, .2f, .3f, .6f, .6f, .8f),
    };
}

/// <summary>Un individu : charpente unique tirée d'une graine, puis maillée à trois niveaux de détail.</summary>
public sealed class Tree
{
    sealed class Branch { public List<Vector3> P = []; public float R0, R1; public int Order; public float Phase, Sway0; public bool Dead; }
    public readonly struct Spray(Vector3 at, Vector3 dir, Vector3 up, float size, float phase, float sway, float shade, int kind) { public readonly Vector3 At = at, Dir = dir, Up = up; public readonly float Size = size, Phase = phase, Sway = sway, Shade = shade; public readonly int Kind = kind; }
    readonly List<Branch> _b = []; public readonly List<Spray> Sprays = []; readonly Random _r; readonly Habit _h; public readonly Species Kind; public readonly float Height, Crown, Radius, CrownBase; readonly float[] _lobes; readonly Foliage _f;
    public readonly int Seed;

    public Tree(Species kind, int seed, float height, float crown, Foliage f)
    {
        Kind = kind; Seed = seed; Height = height; Crown = crown; _f = f; _h = Habit.All[kind]; _r = new(seed * 7919 + (int)kind * 131);
        Radius = kind switch { Species.Hazel => .022f + height * .0035f, Species.Holly => .012f + height * .0085f, _ => MathF.Max(.02f, (height * .0085f + crown * .022f - .02f) * _h.TrunkK * U(.88f, 1.14f)) };
        CrownBase = height * _h.Bole * U(.88f, 1.1f); _lobes = [.. Enumerable.Range(0, 5 + _r.Next(3)).Select(k => U(0, 6.283f))];
        if (kind == Species.Hazel) Coppice(); else Grow();
    }
    float U(float a, float b) => a + (b - a) * (float)_r.NextDouble(); float G() => (U(-1, 1) + U(-1, 1) + U(-1, 1)) / 1.7f;
    static Vector3 Rot(Vector3 v, Vector3 axis, float deg) => Vector3.Transform(v, Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), deg * MathF.PI / 180));
    static Vector3 Perp(Vector3 d) => Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > .95f ? Vector3.UnitX : Vector3.UnitY));

    /// <summary>Rayon du houppier à une hauteur donnée (0 à la base, 1 à la cime).</summary>
    float Env(float u) => Kind switch
    {
        Species.Birch => MathF.Pow(MathF.Max(0, 1 - u), .62f) * (.45f + .75f * MathF.Min(1, u * 4)), Species.Holly => MathF.Pow(MathF.Max(0, 1 - u), .75f), Species.Pine => MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((u - .55f) / .58f, 2))),
        _ => MathF.Sqrt(MathF.Max(.02f, 1 - MathF.Pow((u - .42f) / .62f, 2)))
    } * Crown;

    void Grow()
    {
        float top = Height * _h.Fork; var trunk = new Branch { R0 = Radius, R1 = Kind is Species.Oak or Species.Hornbeam ? Radius * .42f : MathF.Max(.006f, Radius * .10f), Phase = U(0, 1) }; float lx = G() * .022f, lz = G() * .022f, a1 = U(0, 6.28f), a2 = U(0, 6.28f), am = Height * (Kind is Species.Hornbeam or Species.Oak ? .010f : .006f);
        float step = MathF.Max(.10f, Height * .022f); int n = Math.Max(6, (int)(top / step));
        for (int i = 0; i <= n; i++) { float y = top * i / n, t = y / Height; float s = MathF.Min(1, y / 3); trunk.P.Add(new((lx * y + am * MathF.Sin(t * 5.2f + a1) * s - am * MathF.Sin(a1) * s) * 1, y, lz * y + am * MathF.Sin(t * 4.1f + a2) * s - am * MathF.Sin(a2) * s)); }
        _b.Add(trunk);
        Vector3 At(float y) { float q = Math.Clamp(y / top, 0, .9999f) * n; int i = (int)q; return Vector3.Lerp(trunk.P[i], trunk.P[i + 1], q - i); }
        float az = U(0, 360), span = Height - CrownBase; int nb = Kind switch { Species.Holly => (int)Math.Clamp(Height / .10f, 9, 40), Species.Pine => 20, Species.Birch => 26, Species.Beech => 22, _ => 18 };
        if (Height < 7 && Kind != Species.Holly) nb = (int)Math.Clamp(Height * 4.2f, 7, 24);
        for (int k = 0; k < nb; k++)
        {
            float u = (k + U(.1f, .9f)) / nb, y = MathF.Min(CrownBase + (top - CrownBase) * u, top * .985f); az += 137.5f + G() * 26; float ang = _h.LowAngle + (_h.TopAngle - _h.LowAngle) * MathF.Pow(u, .8f) + G() * 7;
            float ue = Math.Clamp((y - CrownBase) / span + .10f, 0, .96f), len = MathF.Max(.12f, Env(ue) / MathF.Max(.42f, MathF.Sin(ang * MathF.PI / 180)) * U(.78f, 1.14f)); float tr = trunk.R0 + (trunk.R1 - trunk.R0) * y / top;
            Limb(At(y), Rot(Rot(Vector3.UnitY, Vector3.UnitX, ang), Vector3.UnitY, az), len, MathF.Min(tr * .62f, .008f + len * .0125f), 1, y / Height);
        }
        if (Kind is Species.Oak or Species.Hornbeam) for (int k = 0; k < 4; k++) { az += 90 + G() * 20; Limb(trunk.P[^1], Rot(Rot(Vector3.UnitY, Vector3.UnitX, U(14, 36)), Vector3.UnitY, az), (Height - top) * U(.85f, 1.2f), trunk.R1 * .8f, 1, top / Height); }
        else Leafy(trunk.P[^1], Vector3.Normalize(trunk.P[^1] - trunk.P[^2]), 1, 1, .9f);
        if (Height > 9 && Kind is Species.Oak or Species.Beech or Species.Hornbeam)   // gourmands et chicots le long du fut
        {
            int g = Kind == Species.Oak ? _r.Next(4, 12) : _r.Next(2, 6);
            for (int k = 0; k < g; k++) { float y = U(2.4f, CrownBase); var d = Rot(Rot(Vector3.UnitY, Vector3.UnitX, U(50, 95)), Vector3.UnitY, U(0, 360)); bool dead = _r.NextDouble() < .4; float r = trunk.R0 + (trunk.R1 - trunk.R0) * y / top; if (dead) { var s = new Branch { R0 = U(.012f, .035f), R1 = .006f, Order = 2, Dead = true, Phase = U(0, 1), Sway0 = y / Height }; var p = At(y); for (int i = 0; i < 4; i++) { s.P.Add(p); p += d * U(.12f, .3f); d = Vector3.Normalize(d + new Vector3(G(), G() - .2f, G()) * .3f); } s.P = Soft(s.P, 3); s.R1 = MathF.Max(s.R1, s.R0 * .42f); _b.Add(s); } else Limb(At(y) + d * r * .5f, d, U(.6f, 1.5f), .012f, 2, y / Height); }
        }
    }

    /// <summary>Noisetier : cépée de perches arquées partant de la souche.</summary>
    void Coppice()
    {
        int n = _r.Next(7, 13); float az = U(0, 360);
        for (int k = 0; k < n; k++) { az += 137.5f + G() * 20; float h = Height * U(.55f, 1.05f); Limb(new Vector3(MathF.Cos(az), 0, MathF.Sin(az)) * U(.04f, .22f) - Vector3.UnitY * .08f, Rot(Rot(Vector3.UnitY, Vector3.UnitX, U(6, 26)), Vector3.UnitY, az), h, Radius * U(.7f, 1.2f), 1, .1f, .28f); }
    }

    /// <summary>Rayon du bois jusqu'à 4 cm, rangé de .5 à .8 dans l'alpha : la neige s'amincit avec la branche, et une brindille garde au moins un pixel de large.</summary>
    static float Thick(float r) => .5f + .3f * MathF.Min(1, r / .04f);

    void Limb(Vector3 p, Vector3 d, float len, float r, int order, float sway, float bare = .22f)
    {
        float seg = Math.Clamp(len / 7, .05f, .75f); int n = Math.Max(3, (int)(len / seg)); seg = len / n; var b = new Branch { R0 = MathF.Max(r, .0035f), R1 = MathF.Max(.0025f, r * .16f), Order = order, Phase = U(0, 1), Sway0 = sway }; var side = Perp(d); float w = _h.Wander * MathF.Min(1, len / 3 + .35f);
        for (int i = 0; i <= n; i++)
        {
            b.P.Add(p); p += d * seg; float t = i / (float)n; d = Rot(d, side, G() * w); d = Rot(d, Vector3.Cross(side, d), G() * w); d = Vector3.Normalize(d + Vector3.UnitY * (_h.Rise * 1.6f * (1 - t) - _h.Droop * t * t * .55f) * MathF.Min(1, seg * 2.2f)); side = Perp(d);
        }
        _b.Add(b); int s = _r.Next(2) * 2 - 1; Vector3 At(float q, out Vector3 dir) { q = Math.Clamp(q, 0, .9999f) * n; int i = (int)q; dir = Vector3.Normalize(b.P[i + 1] - b.P[i]); return Vector3.Lerp(b.P[i], b.P[i + 1], q - i); }
        bool divide = order < 2 && len > 1.5f; float gap = divide ? _h.Spacing * Math.Clamp(len / 5, .5f, 1.15f) : _h.SprayGap * Math.Clamp(len / 1.6f, .45f, 1.1f);
        for (float q = MathF.Max(bare * len, gap * .6f); q < len * .985f; q += gap * U(.75f, 1.25f))
        {
            var o = At(q / len, out var dir); var flat = Vector3.Normalize(Vector3.Lerp(Perp(dir), new Vector3(G(), G(), G()), _h.Flat * .7f)); var e = Vector3.Normalize(dir * MathF.Cos(.85f) + flat * s * MathF.Sin(.85f)); s = -s; float rest = len - q;
            if (divide && rest > .9f) Limb(o, e, Math.Clamp(rest * U(.38f, .6f) + .25f, .5f, len * .6f), MathF.Max(.005f, (b.R0 + (b.R1 - b.R0) * q / len) * .55f), order + 1, sway + .12f * q / len, .14f);
            else Leafy(o, e, Math.Clamp(.55f + rest * .35f, .55f, 1.05f), q / len, sway);
        }
        At(.999f, out var end); Leafy(b.P[^1], end, 1, 1, sway);
    }

    void Leafy(Vector3 p, Vector3 d, float size, float along, float sway)
    {
        var u = Vector3.Normalize(Vector3.UnitY + new Vector3(G(), G() * .4f, G()) * (.25f + _h.Flat)); u = Vector3.Normalize(u - d * Vector3.Dot(u, d)); if (!float.IsFinite(u.X)) u = Perp(d);
        float cy = (CrownBase + Height) / 2, dr = new Vector3(p.X / MathF.Max(Crown, .3f), (p.Y - cy) / MathF.Max((Height - CrownBase) / 2, .3f), p.Z / MathF.Max(Crown, .3f)).Length(); float k = Height < 6 ? Math.Clamp(.45f + Height * .09f, .5f, 1) : 1;
        Sprays.Add(new(p, d, u, size * k * U(.86f, 1.14f), U(0, 1), sway + along * .2f, Math.Clamp(.35f + dr * .7f, .4f, 1), _r.Next(4)));
    }

    /// <summary>Endroits où un oiseau peut se poser : dessus d'une branche presque horizontale, loin de la verticale, assez fine pour ses doigts.</summary>
    public readonly record struct Roost(Vector3 P, Vector3 Dir, float R, float Sway, float Phase);
    Roost[]? _roosts; public Roost[] Roosts => _roosts ??= FindRoosts();
    Roost[] FindRoosts()
    {
        var l = new List<Roost>(); for (int k = 0; k < _b.Count; k++) { var b = _b[k]; if (k == 0 && Kind != Species.Hazel) continue; float len = 0, next = .25f; for (int i = 1; i < b.P.Count; i++) len += Vector3.Distance(b.P[i], b.P[i - 1]); float at = 0; for (int i = 1; i < b.P.Count; i++) { var d = b.P[i] - b.P[i - 1]; float s = d.Length(); if (s < 1e-4f) continue; d /= s; at += s; if (at < next || MathF.Abs(d.Y) > .72f) continue; float r = b.R0 + (b.R1 - b.R0) * MathF.Pow(at / len, .8f); if (r < .0022f) continue; next = at + .45f; var up = Vector3.Normalize(Vector3.UnitY - d * d.Y); l.Add(new(b.P[i] + up * r * .92f, d, r, b.Sway0 * b.Sway0, b.Phase)); } }
        return [.. l];
    }
    /// <summary>Charpentières assez grosses pour qu'une bête y coure : points du modèle, rayons, hauteur relative et phase du balancement.</summary>
    public sealed record Limbs(Vector3[] P, float R0, float R1, float Sway, float Phase);
    Limbs[]? _limbs; public Limbs[] Boughs => _limbs ??= [.. _b.Where((b, i) => (i > 0 || Kind == Species.Hazel) && b.Order == 1 && b.P.Count > 2).Select(b => new Limbs([.. b.P], b.R0, b.R1, b.Sway0, b.Phase))]; /* chicots morts et nus le long du fût */ Limbs[]? _stubs; public Limbs[] Stubs => _stubs ??= [.. _b.Where(b => b.Dead).Select(b => new Limbs([.. b.P], b.R0, b.R1, b.Sway0, b.Phase))]; public float TrunkTop => _b[0].P[^1].Y; /* balancement du fût : même phase que son maillage */ public float TrunkPhase => _b[0].Phase;
    /// <summary>Part d'une ligne de vue que laissent passer les rameaux feuillés de cet arbre, entre deux points de son repère.</summary>
    public float Veil(Vector3 a, Vector3 b, float leaf)
    {
        float s = 1; var d = b - a; float l2 = d.LengthSquared(); foreach (var p in Sprays)
        {
            var o = p.At - a; float k = Math.Clamp(Vector3.Dot(o, d) / l2, 0, 1); float size = _f.Sprays[p.Kind].Size * MathF.Max(1, p.Size), h = Math.Clamp(p.Size, .34f, 1) * size; if ((o - d * k).LengthSquared() > h * h) continue; var side = Vector3.Normalize(Vector3.Cross(p.Dir, p.Up)); var n = Vector3.Cross(side, p.Dir); float dn = Vector3.Dot(d, n); if (MathF.Abs(dn) < 1e-5f) continue; float t = Vector3.Dot(o, n) / dn; if (t is < 0 or > 1) continue; var q = d * t - o; float u = Vector3.Dot(q, p.Dir), v = MathF.Abs(Vector3.Dot(q, side)); if (u < 0 || u > h || v > size * .42f * MathF.Sqrt(u / h)) continue; s *= 1 - .75f * leaf; if (s < .02f) return 0;
        }
        return s;
    }
    /// <summary>Distance le long d'une branche où elle sort du tronc ; négative si elle part d'une autre branche.</summary>
    float Exit(Branch b) { var (c, r) = Bole(b.P[0].Y); float off = Vector2.Distance(new(c.X, c.Z), new(b.P[0].X, b.P[0].Z)); if (off > r || b.P.Count < 2) return -1; var d = Vector3.Normalize(b.P[1] - b.P[0]); return (r - off) / MathF.Max(.35f, new Vector2(d.X, d.Z).Length()); }
    /// <summary>Rayon de l'écorce à une hauteur et dans une direction du modèle (0 vers x, un quart de tour vers z). Les anneaux du maillage commencent, eux, vers -z.</summary>
    public float Bark(float y, float a) => Bole(y).R * Flare(y, a + MathF.PI / 2);
    /// <summary>Axe et rayon du tronc à une hauteur donnée.</summary>
    public (Vector3 C, float R) Bole(float y)
    {
        var b = _b[0]; var p = b.P; float top = p[^1].Y; y = Math.Clamp(y, 0, top); for (int i = 1; i < p.Count; i++) if (p[i].Y >= y) return (Vector3.Lerp(p[i - 1], p[i], (y - p[i - 1].Y) / MathF.Max(1e-4f, p[i].Y - p[i - 1].Y)), b.R1 + (b.R0 - b.R1) * MathF.Pow(MathF.Max(0, 1 - y / top), .82f)); return (p[^1], b.R1);
    }

    /// <summary>Rayon de l'empattement : contreforts qui se prolongent en racines.</summary>
    float Flare(float y, float a)
    {
        float s = 0; foreach (var l in _lobes) { float d = MathF.Abs(MathF.IEEERemainder(a - l, 2 * MathF.PI)); s = MathF.Max(s, MathF.Exp(-d * d * 9)); }
        float f = MathF.Exp(-MathF.Max(0, y) / (.16f + Radius * .75f)); return 1 + _h.Flare * f * (.28f + 1.05f * s) + .045f * MathF.Sin(a * 3 + _lobes[0] + y * .35f) + .025f * MathF.Sin(a * 5 - y * .6f);
    }

    /// <summary>Le bois. Détail : 0 de près, 1 à mi-distance, 2 silhouette pour les ombres.</summary>
    public MeshData Wood(int lod)
    {
        var m = new MeshData(); bool first = true;
        foreach (var b in _b)
        {
            bool trunk = first && Kind != Species.Hazel; first = false; if (lod >= 1 && b.Order >= 2 && b.R0 < .012f) continue; if (lod >= 2 && b.Order >= 2 || lod == 3 && b.Order == 1 && b.R0 < .065f) continue;
            int sides = trunk ? (lod == 0 ? 28 : lod == 1 ? 10 : lod == 2 ? 6 : 4) : b.Order <= 1 || b.Dead ? (lod == 0 ? b.Dead || b.R0 > .02f ? 10 : 8 : lod == 1 ? 5 : 3) : lod == 0 ? 5 : 3; var pts = b.P; int n = pts.Count; float len = 0; var l = new float[n]; for (int i = 1; i < n; i++) l[i] = len += Vector3.Distance(pts[i], pts[i - 1]);
            if (trunk)
            {   // anneaux serres pres du sol, et une partie enterree
                var q = new List<Vector3>(); float y = -.55f; float top = pts[^1].Y; while (y < top) { q.Add(y <= 0 ? new(pts[0].X, y, pts[0].Z) : On(pts, y)); y += lod == 0 ? (y < .8f ? .085f : y < 3 ? .3f : MathF.Max(.5f, Height * .022f)) : lod == 1 ? (y < .8f ? .3f : MathF.Max(1.2f, Height * .06f)) : MathF.Max(1.5f, Height * (lod == 2 ? .1f : .2f)); } q.Add(pts[^1]); pts = q; n = q.Count;
                m.Tube(pts, i => Rad(b, MathF.Max(0, pts[i].Y) / top), sides, _h.BarkW, _h.BarkH, i => new(MathF.Pow(MathF.Max(0, pts[i].Y) / Height, 2), b.Phase, 0, 1), (i, a) => Flare(pts[i].Y, a));
            }
            else
            {
                if (lod >= 1 && n > 4) { int st = lod == 1 ? 2 : lod == 2 ? 3 : 6; var q = new List<Vector3>(); var ll = new List<float>(); for (int i = 0; i < n - 1; i += st) { q.Add(pts[i]); ll.Add(l[i]); } q.Add(pts[^1]); ll.Add(l[^1]); pts = q; l = [.. ll]; n = q.Count; }
                if (lod == 0 && Fork(m, b, sides)) continue; var L = l; m.Tube(pts, i => b.R0 + (b.R1 - b.R0) * MathF.Pow(L[i] / len, .8f), sides, MathF.Min(_h.BarkW, .5f), MathF.Min(_h.BarkH, .5f), i => new(MathF.Pow(b.Sway0, 2), b.Phase, b.Dead ? Bare(b) : 0, Thick(b.R0 + (b.R1 - b.R0) * MathF.Pow(L[i] / len, .8f))), null, i => new(L[i] * .35f, b.Phase));
            }
        }
        return m;
        static Vector3 On(List<Vector3> p, float y) { for (int i = 1; i < p.Count; i++) if (p[i].Y >= y) return Vector3.Lerp(p[i - 1], p[i], (y - p[i - 1].Y) / MathF.Max(1e-4f, p[i].Y - p[i - 1].Y)); return p[^1]; }
        static float Rad(Branch b, float t) => b.R1 + (b.R0 - b.R1) * MathF.Pow(MathF.Max(0, 1 - t), .82f);
    }

    /// <summary>Part de bois nu d'un chicot : l'écorce d'une branche morte tombe par plaques.</summary>
    static float Bare(Branch b) { float q = b.Phase * 13; q -= MathF.Floor(q); return .35f + .65f * q; }
    /// <summary>Courbe douce passant par les mêmes points, n fois plus fine.</summary>
    static List<Vector3> Soft(List<Vector3> p, int n)
    {
        var q = new List<Vector3> { p[0] }; for (int i = 0; i < p.Count - 1; i++) { var a = p[Math.Max(0, i - 1)]; var b = p[i]; var c = p[i + 1]; var d = p[Math.Min(p.Count - 1, i + 2)]; for (int k = 1; k <= n; k++) { float t = k / (float)n; q.Add((b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t * t + (b * 3 - a - c * 3 + d) * t * t * t) / 2); } } return q;
    }
    /// <summary>Branche vue de près : raccord fondu dans l'écorce du tronc, petites bosses, et bout cassé en échardes pour un chicot.</summary>
    bool Fork(MeshData m, Branch b, int sides)
    {
        float thick = Bole(b.P[0].Y).R, e = Kind is not (Species.Hazel or Species.Holly) && thick > .09f && b.R0 < thick * .55f ? Exit(b) : -1; if (e < 0 && !b.Dead) return false; sides = Math.Max(sides, 8);
        var p = b.P; int n = p.Count, first = m.P.Count; var l = new float[n]; for (int i = 1; i < n; i++) l[i] = l[i - 1] + Vector3.Distance(p[i], p[i - 1]); float len = l[^1], ph = b.Phase * MathF.Tau; if (e > len * .7f) return true; // resté dans le bois
        Vector3 At(float s) { int i = 1; while (i < n - 1 && l[i] < s) i++; return Vector3.Lerp(p[i - 1], p[i], Math.Clamp((s - l[i - 1]) / MathF.Max(1e-5f, l[i] - l[i - 1]), 0, 1)); }
        float R(float s) => b.R0 + (b.R1 - b.R0) * MathF.Pow(Math.Clamp(s / len, 0, 1), .8f); float Bump(float s, float a) => 1 + MathF.Min(.10f, .0024f / R(s)) * (.6f * MathF.Sin(a * 2 + s * 11 + ph) + .4f * MathF.Sin(a * 3 - s * 27 + ph * 3)); Vector3 Snap(Vector3 q) { var c = Bole(q.Y).C; float az = MathF.Atan2(q.Z - c.Z, q.X - c.X), r = Bark(q.Y, az) - .004f; return new(c.X + MathF.Cos(az) * r, q.Y, c.Z + MathF.Sin(az) * r); }
        var line = new List<Vector3>(); var at = new List<float>(); float[] ts = [0, .2f, .42f, .68f]; int weld = 0; float r0 = R(MathF.Max(0, e)), s1 = 0, dn = 1, wide = r0 * (b.Dead ? 2.3f : 1.9f); Vector3 h = default, d = default, side = default;
        if (e >= 0) // du plat de l'écorce au rond de la branche, en un seul congé
        {
            h = At(e); d = Vector3.Normalize(At(MathF.Min(len, e + r0)) - At(MathF.Max(0, e - r0))); var c = Bole(h.Y).C; side = Vector3.Normalize(new(h.X - c.X, 0, h.Z - c.Z)); dn = MathF.Max(.38f, Vector3.Dot(d, side)); s1 = e + r0 * (MathF.Sqrt(MathF.Max(0, 1 - dn * dn)) / dn + 1.1f); if (s1 > len * .8f) s1 = e + (len - e) * .5f; weld = 4; foreach (float t in ts) { at.Add(e + (s1 - e) * .9f * t); line.Add(h + d * (at[^1] - e)); }
        }
        at.Add(s1); line.Add(At(s1)); for (int i = 0; i < n; i++) if (l[i] > s1 + .012f && l[i] < len - (b.Dead ? b.R1 * 1.6f + .01f : .001f)) { at.Add(l[i]); line.Add(p[i]); } if (b.Dead) { at.Add(len - b.R1 * 1.3f); line.Add(At(at[^1])); } at.Add(len); line.Add(p[^1]); int last = line.Count - 1; var end = Vector3.Normalize(p[^1] - p[^2]);
        Vector3 On(Vector3 o, float r) => h + o * r + d * Math.Clamp(-r * Vector3.Dot(o, side) / dn, -2.2f * r, 2.2f * r); float Rag(int k) => Noise.Rnd(k * 31 + (int)(b.Phase * 9999), 5);
        m.Tube(line, i => R(at[i]), sides, MathF.Min(_h.BarkW, .5f), MathF.Min(_h.BarkH, .5f), i => new(MathF.Pow(b.Sway0, 2), b.Phase, b.Dead ? Bare(b) * MathF.Min(1, i / 4f + (weld == 0 ? 1 : 0)) : 0, Thick(R(at[i]))), (i, a) => Bump(at[i], a), i => new(at[i] * .35f, b.Phase), 0, (i, k, o, q) =>
        {
            if (i < weld) { float t = ts[i]; var foot = Snap(On(o, wide)); var knee = Snap(On(o, r0)); var arm = line[weld] + o * (R(s1) * Bump(s1, k * MathF.Tau / sides)); return foot * ((1 - t) * (1 - t)) + knee * (2 * t * (1 - t)) + arm * (t * t); }
            if (!b.Dead || i < last - 1) return q; float g = Rag(k); return i == last ? q + end * (b.R1 * (-1.0f + 3.6f * g * g)) - o * (b.R1 * .45f * g) : q + end * (b.R1 * .5f * (Rag(k + 50) - .5f));
        });
        for (int i = 0; i < Math.Min(2, weld); i++) for (int k = 0; k <= sides; k++) { int j = first + i * (sides + 1) + k; var c = Bole(m.P[j].Y).C; var bark = Vector3.Normalize(new(m.P[j].X - c.X, 0, m.P[j].Z - c.Z)); m.N[j] = Vector3.Normalize(Vector3.Lerp(bark, m.N[j], i * .5f)); } // même éclairage que l'écorce du tronc au bord du raccord
        if (b.Dead) // le bois cassé, clair et creux au milieu
        {
            int ring = first + last * (sides + 1), own = m.P.Count; var col = new Vector4(MathF.Pow(b.Sway0, 2), b.Phase, 1, .1f); for (int k = 0; k <= sides; k++) m.Add(m.P[ring + k], Vector3.Normalize(end + (line[^1] - m.P[ring + k]) * .4f / b.R1), m.T[ring + k], new(k / (float)sides, 0), col); int mid = m.Add(line[^1] - end * (b.R1 * .8f), end, new(Vector3.Normalize(Vector3.Cross(end, MathF.Abs(end.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)), 1), new(.5f, .3f), col); for (int k = 0; k < sides; k++) m.Tri(own + k, own + k + 1, mid);
        }
        return true;
    }

    /// <summary>Rameaux plats découpés au contour. Chaque carte porte un rang (UV2.y) : en s'éloignant, les derniers rangs rétrécissent
    /// pendant que les autres grandissent. keep : ne garde que les rangs sous cette valeur.</summary>
    public MeshData Cards(float keep = 1, bool quad = false)
    {
        var m = new MeshData(); var centre = new Vector3(0, CrownBase + (Height - CrownBase) * .4f, 0);
        foreach (var s in Sprays)
        {
            if (s.Phase > keep) continue; var (size, hull) = _f.Sprays[s.Kind]; var side = Vector3.Normalize(Vector3.Cross(s.Dir, s.Up)); var nrm = Vector3.Cross(side, s.Dir); var soft = Vector3.Normalize(Vector3.Normalize(s.At - centre) * .45f + nrm * .9f);
            // un petit rameau est le bout d'un grand : les feuilles gardent leur vraie taille
            float cut = Math.Clamp(s.Size, .34f, 1), scale = MathF.Max(1, s.Size); var poly = Clip(hull, cut); if (poly.Count < 3) continue; if (quad) { Vector2 lo = new(9, 9), hi = new(-9, -9); foreach (var h in poly) { lo = Vector2.Min(lo, h); hi = Vector2.Max(hi, h); } bool cw = Turn(poly) < 0; poly = [lo, new(hi.X, lo.Y), hi, new(lo.X, hi.Y)]; if (cw) poly.Reverse(); } var foot = new Vector2(.5f, cut); float droop = _h.Droop * .28f + .03f;
            var cell = new Vector2(s.Kind % 2, s.Kind / 2) * .5f; int f = m.P.Count;
            foreach (var h in poly) { float t = cut - h.Y; var o = side * ((h.X - foot.X) * size * scale) + s.Dir * (t * size * scale) - Vector3.UnitY * (droop * size * t * t); m.Add(s.At + o, soft, new(side, 1), cell + h * .5f, new(MathF.Min(1, s.Sway * s.Sway), s.Phase, t, s.Shade), new(t * size, s.Phase)); m.O.Add(o); }
            for (int i = 1; i < poly.Count - 1; i++) m.Tri(f, f + i + 1, f + i);
        }
        return m;
        static float Turn(List<Vector2> p) { float s = 0; for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; s += a.X * b.Y - b.X * a.Y; } return s; }
        static List<Vector2> Clip(Vector2[] h, float y) { var o = new List<Vector2>(); for (int i = 0; i < h.Length; i++) { var a = h[i]; var b = h[(i + 1) % h.Length]; bool ia = a.Y <= y, ib = b.Y <= y; if (ia) o.Add(a); if (ia != ib) o.Add(Vector2.Lerp(a, b, (y - a.Y) / (b.Y - a.Y))); } return o; }
    }

    /// <summary>Vraies feuilles en relief, pour les jeunes arbres vus de tout près : chaque feuille suit son contour.</summary>
    /// <param name="lines">Si présent : rien n'est maillé, on y range la nervure (base, pointe) et la largeur (bord, bord) de chaque feuille.</param>
    public MeshData Leaves(float density = 1, float maxHeight = 99, List<Vector3>? lines = null)
    {
        var m = new MeshData(); var r = new Random(Seed + 5); float V(float a, float b) => a + (b - a) * (float)r.NextDouble(); float step = Kind switch { Species.Oak => .046f, Species.Hazel => .046f, Species.Holly => .022f, _ => .026f } / density; var wood = m;
        foreach (var s in Sprays)
        {
            if (s.At.Y > maxHeight) continue; float len = _f.Sprays[s.Kind].Size * s.Size * .8f; var side = Vector3.Normalize(Vector3.Cross(s.Dir, s.Up)); int alt = r.Next(2) * 2 - 1; float gap = .062f;
            void Twig(Vector3 o, Vector3 d, float l, float t0)
            {
                int sg = r.Next(2) * 2 - 1; var sd = Vector3.Normalize(Vector3.Cross(d, s.Up)); for (float q = step; q < l; q += step * V(.8f, 1.25f)) { Leaf(o + d * q - Vector3.UnitY * (_h.Droop * q * q * .5f), Vector3.Normalize(d * .52f + sd * sg * .85f), t0 + q); sg = -sg; } Leaf(o + d * l, d, t0 + l);
            }
            void Leaf(Vector3 p, Vector3 d, float t)
            {
                float g = _f.Leaf * V(.72f, 1.15f) * (Height < 4 ? .92f : 1); var up = Vector3.Normalize(s.Up + new Vector3(V(-1, 1), V(-.3f, .3f), V(-1, 1)) * (Kind == Species.Holly ? .7f : .38f)); d = Vector3.Normalize(d + new Vector3(0, V(-.45f, .12f), 0)); up = Vector3.Normalize(up - d * Vector3.Dot(up, d)); var sd = Vector3.Cross(d, up); var (uo, us, pr) = _f.Leaves[r.Next(4)]; float asp = us.X / us.Y, id = V(0, .96f), fold = V(.10f, .32f), curl = V(-.15f, .5f); int f = m.P.Count; if (lines != null) { var q = p + d * (.62f * g) - up * (curl * .19f * g); lines.Add(p); lines.Add(p + d * g - up * (curl * .5f * g)); lines.Add(q - sd * (asp * g * .45f)); lines.Add(q + sd * (asp * g * .45f)); return; }  var col = new Vector4(s.Sway * s.Sway, s.Phase, 1, s.Shade);
                foreach (int i in stackalloc[] { 0, 1, 3, 5 })
                {
                    float y = i == 0 ? .02f : i == 1 ? .22f : i == 3 ? .62f : .985f, c = curl * y * y; var mid = p + d * (y * g) - up * (c * g * .5f);
                    foreach (int e in stackalloc[] { 0, 1, 2 }) { float half = MathF.Max(i is 0 or 5 ? .13f : 0, (pr[i].Y - pr[i].X) * .5f * (i is 1 or 3 ? 1.20f : 1.05f) + .02f), mx = (pr[i].X + pr[i].Y) * .5f, x = e == 0 ? MathF.Max(0, mx - half) : e == 2 ? MathF.Min(1, mx + half) : .5f; float w = (x - .5f) * asp * g; var n = Vector3.Normalize(up + d * (c * .9f) - sd * (e - 1) * fold * -1); m.Add(mid + sd * w + up * (MathF.Abs(w) * fold), n, new(sd, 1), uo + new Vector2(x * us.X, (1 - y) * us.Y), new(col.X, id, 1, col.W), new(t + y * g, s.Phase)); }
                    if (i > 0) { int b = m.P.Count - 3, a = b - 3; m.Tri(a, b, a + 1); m.Tri(a + 1, b, b + 1); m.Tri(a + 1, b + 1, a + 2); m.Tri(a + 2, b + 1, b + 2); }
                }
            }
            for (float q = gap; q < len; q += gap * V(.8f, 1.25f)) { var o = s.At + s.Dir * q - Vector3.UnitY * (_h.Droop * q * q * .3f); Twig(o, Vector3.Normalize(s.Dir * .62f + side * alt * .78f + s.Up * V(-.12f, .12f)), len * .42f * (1 - .78f * q / len) * V(.75f, 1.15f), q); alt = -alt; }
            Twig(s.At + s.Dir * len * .4f, s.Dir, len * .6f, len * .4f);
        }
        return m;
    }

    /// <summary>Brindilles qui portent les vraies feuilles (elles sont dessinées sur les cartes à distance).</summary>
    public MeshData Twigs(float maxHeight = 99)
    {
        var m = new MeshData(); foreach (var s in Sprays) { if (s.At.Y > maxHeight) continue; float len = _f.Sprays[s.Kind].Size * s.Size * .8f; var p = new List<Vector3>(); for (int i = 0; i <= 3; i++) { float q = len * i / 3; p.Add(s.At + s.Dir * q - Vector3.UnitY * (_h.Droop * q * q * .3f)); } m.Tube(p, i => .0026f * (1.25f - i * .3f), 3, .3f, .3f, i => new(s.Sway * s.Sway, s.Phase, 0, Thick(.0026f * (1.25f - i * .3f))), null, i => new(len * i / 3, s.Phase)); if (Kind is not (Species.Pine or Species.Holly)) Buds(s, p); }
        return m;
        // rameaux courts, un de chaque côté tour à tour, chacun fini par son bourgeon : c'est ce qu'on voit d'un jeune hêtre en hiver
        void Buds(Spray s, List<Vector3> p)
        {
            var r = new Random(Seed * 31 + m.P.Count); float V(float a, float b) => a + (b - a) * (float)r.NextDouble(); var side = Vector3.Normalize(Vector3.Cross(s.Dir, s.Up)); int sg = r.Next(2) * 2 - 1; float full = Vector3.Distance(p[0], p[3]), bud = Kind switch { Species.Beech => .017f, Species.Hornbeam => .008f, _ => .006f }; var bark = new Vector4(s.Sway * s.Sway, s.Phase, 0, Thick(.0013f));
            void Bud(Vector3 at, Vector3 d) => m.Tube([at, at + d * (bud * .45f), at + d * bud], i => i == 0 ? .0011f : i == 1 ? .0019f : .0003f, 3, .3f, .3f, i => bark, null, i => new(full, s.Phase)); Bud(p[3], Vector3.Normalize(p[3] - p[2]));
            for (float q = full * V(.15f, .3f); q < full * .95f; q += full * V(.13f, .22f)) { float u = q / full * 3; int i = Math.Min(2, (int)u); var at = Vector3.Lerp(p[i], p[i + 1], u - i); var d = Vector3.Normalize(s.Dir * V(.6f, .95f) + side * (sg * V(.7f, 1)) + s.Up * V(-.1f, .3f)); sg = -sg; float l = full * V(.10f, .30f) * (1.15f - q / full * .6f); var e = at + d * l + s.Dir * (l * .12f); m.Tube([at, Vector3.Lerp(at, e, .5f) + side * (sg * l * .04f), e], i => .0013f - i * .0003f, 3, .3f, .3f, i => bark, null, i => new(q, s.Phase)); Bud(e, Vector3.Normalize(e - at)); }
        }
    }
}
