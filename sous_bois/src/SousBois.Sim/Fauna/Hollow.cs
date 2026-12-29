using System.Numerics;
namespace SousBois.Sim;

/// <summary>La loge du pic noir : une entrée ovale dans le fût d'un gros hêtre, haut et sans branche. Elle reste là toute l'année ; au printemps, le couple s'y relaie sur les œufs.</summary>
public sealed class Hollow
{
    /// <summary>Demi-largeur et demi-hauteur de l'entrée, en mètres.</summary>
    public const float Wide = .045f, Tall = .062f;
    public readonly Aviary A; public readonly Stem T; public readonly Aviary.Bole B; public readonly float H, Az; public readonly Vector3 P, N; public readonly List<Bird> Pair = []; public Bird? In; public int Swaps; readonly Random R = new(5); float _shift; bool _eggs;
    Hollow(Aviary a, Stem t, float h, float az) { A = a; T = t; H = h; Az = az; N = new(MathF.Cos(az), 0, MathF.Sin(az)); P = t.Axis(h) + N * t.Bark(h, az); B = new(t.T, t.M, h - 1, h + 1, t.T.R); }
    float Rnd(float a, float b) => a + (b - a) * R.NextSingle();
    public Spot Door => new(P, Vector3.UnitY, N, T.SwayAt(H), T.M.TrunkPhase, new(T.T.X, T.T.Y, T.T.Z)); /* l'arrivant s'accroche sous l'entrée */ public Spot Porch => A.OnBark(B, H - .42f, Az, 0);

    /// <summary>L'arbre et la face d'où le trou se voit le mieux en marchant : un gros hêtre à 8-17 m du sentier, sans branche jusqu'au-dessus de la loge.</summary>
    public static IEnumerable<(Plant T, float H, float Az, float Score)> Sites(Aviary a)
    {
        var f = a.F; var line = f.Relief.TrailLine; foreach (var t in f.Forest.Trees)
        {
            if (t.Kind != Species.Beech || t.R is < .21f or > .42f || !Relief.Inside(t.X, t.Z, 20) || f.Relief.TrailAt(t.X, t.Z) is < 8 or > 17) continue; var s = f.Canopy.Of(t); float bare = s.Boughs.Length > 0 ? s.Boughs.Min(b => b.H) : s.Top; for (float h = 6; h < MathF.Min(11, bare - .8f); h += .75f)
            {
                if (s.Radius(h) < .185f) break; for (int k = 0; k < 16; k++)
                {
                    float az = k * MathF.Tau / 16, w = 0; var n = new Vector3(MathF.Cos(az), 0, MathF.Sin(az)); var p = s.Axis(h) + n * (s.Bark(h, az) + .12f); for (int i = 0; i < line.Length; i += 4) { var eye = new Vector3(line[i].X, f.Relief.Height(line[i].X, line[i].Y) + 1.62f, line[i].Y); var to = eye - p; float d = to.Length(), face = Vector3.Dot(to, n) / d; if (d > 24 || face < .30f) continue; w += Relief.Smoothstep(.08f, .5f, f.Vista.Clear(p, eye)) * MathF.Min(1, face * 1.5f) * MathF.Min(1, 13 / d); } if (w > 0) yield return (t, h, az, w);
                }
            }
        }
    }
    /// <summary>Retenu une fois pour toutes parmi ces sites : un hêtre de 78 cm, à 11 m du sentier, dont la face vue prend le soleil du matin. La loge ne change pas d'arbre avec la saison.</summary>
    static readonly (float X, float Z, float H, float Az) Place = (63, -58, 7.6f, 5.62f);
    public static Hollow? Settle(Aviary a)
    {
        foreach (var t in a.F.Forest.TreesNear(Place.X, Place.Z)) if (t.Kind == Species.Beech && Vector2.Distance(new(t.X, t.Z), new(Place.X, Place.Z)) < .3f) return new(a, a.F.Canopy.Of(t), Place.H, Place.Az);
        var s = Sites(a).OrderByDescending(s => s.Score).FirstOrDefault(); return s.Score > 0 ? new(a, a.F.Canopy.Of(s.T), s.H, s.Az) : null;
    }

    // ---- les relèves : 20 à 45 minutes, une estimation, aucune source ne donne leur durée
    public void Brood(Random r) { if (Pair.Count < 2) return; _eggs = true; In = Pair[r.Next(2)]; In.Nestle(); _shift = 60 + 2100 * r.NextSingle(); }
    public bool Due => _eggs && (_shift <= 0 || In == null);
    /// <summary>Le couple ne montre pas la loge : personne au pied de l'arbre, sauf un promeneur immobile depuis un moment.</summary>
    public bool Safe { get { var w = A.F.Walker; return !w.Present || w.Still > 45 || Vector3.Distance(w.P, P) > 17; } }
    public void Step(float dt) => _shift -= dt;
    public void Enter(Bird b) { In = b; Swaps++; _shift = Rnd(1200, 2700); }
}
