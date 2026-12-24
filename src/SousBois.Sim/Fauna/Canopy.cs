using System.Numerics;
namespace SousBois.Sim;

/// <summary>Nid d'écureuil : une boule de brindilles et de feuilles mortes contre le tronc, sur le départ d'une branche.</summary>
public sealed class Drey
{
    public const float R = .17f; public readonly Bough G; public readonly float H, Az; public readonly Vector3 P; public Stem T => G.T;
    public Drey(Bough g) { G = g; H = g.H + .20f + g.R0; Az = g.Az; P = T.Axis(H) + new Vector3(MathF.Cos(Az), 0, MathF.Sin(Az)) * (T.Bark(H, Az) + R * .70f); }
}
/// <summary>Passage d'une branche à l'arbre voisin : sur son tronc (G nul : hauteur A, azimut B) ou sur une de ses branches (abscisse A).</summary>
public readonly record struct Gap(Bough From, float S, Stem To, Bough? G, float A, float B, float Length);

/// <summary>Les arbres où courent les écureuils, préparés à la demande, et les sauts possibles de l'un à l'autre.</summary>
public sealed class Canopy(Fauna f)
{
    readonly Dictionary<(float, float), Stem> _s = []; readonly Dictionary<Stem, Gap[]> _g = [];
    public Stem Of(in Plant p) { var k = (p.X, p.Z); if (!_s.TryGetValue(k, out var t)) _s[k] = t = new(p, f.Forest.TreeModels[p.Variant]); return t; }
    /// <summary>Troncs assez gros pour y grimper, à moins de r mètres.</summary>
    public IEnumerable<Plant> Around(Vector2 p, float r) { foreach (var t in f.Forest.Trees) { float x = t.X - p.X, z = t.Z - p.Y; if (x * x + z * z < r * r && t.R > .085f && t.Kind != Species.Hazel && Relief.Inside(t.X, t.Z, 14)) yield return t; } }
    public const float Far = 2.2f;
    /// <summary>Sauts de deux mètres environ, plutôt vers le bas : le plus court de chaque branche vers chaque voisin.</summary>
    public Gap[] Gaps(Stem a)
    {
        if (_g.TryGetValue(a, out var known)) return known; var l = new List<Gap>(); var near = Around(a.At, 11).Where(p => p.X != a.T.X || p.Z != a.T.Z).Select(p => Of(p)).ToArray();
        foreach (var b in a.Boughs)
        {
            if (b.H is < 3.5f or > 20 || b.Length < 1) continue; float firm = b.Thin; foreach (var c in near)
            {
                Gap? best = null; float top = Far; var mates = c.Boughs.Where(g => g.Near(b, Far)).ToArray(); for (float s = .6f; s < firm; s += .22f)
                {
                    var p = b.At(s); if (Vector2.Distance(new(p.X, p.Z), c.At) > 7.5f) continue; float h = p.Y - c.T.Y - .22f; if (h > 2 && h < c.Top - 1.5f) { var x = c.Axis(h); float d = Vector2.Distance(new(p.X, p.Z), new(x.X, x.Z)) - c.Radius(h); if (d > .35f && d < top) { top = d; best = new(b, s, c, null, h, MathF.Atan2(p.Z - x.Z, p.X - x.X), d); } }
                    foreach (var g in mates) { float gf = g.Thin; for (float q = .5f; q < gf; q += .3f) { var e = g.At(q); float dy = e.Y - p.Y; if (dy is > .30f or < -1.4f) continue; float d = Vector3.Distance(e, p); if (d > .35f && d < top) { top = d; best = new(b, s, c, g, q, 0, d); } } }
                }
                if (best is { } k) l.Add(k);
            }
        }
        return _g[a] = [.. l];
    }
}
