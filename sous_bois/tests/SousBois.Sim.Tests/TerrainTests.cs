using System.Numerics;
using SousBois.Sim;
using Xunit;

public class TerrainTests
{
    readonly World _w = Site.Of(Season.Spring);
    [Fact] public void Le_sentier_est_une_boucle_de_500_a_600_m() { Assert.InRange(_w.Relief.TrailLength, 500, 600); var (a, _) = _w.Relief.OnTrail(0); var (b, _) = _w.Relief.OnTrail(_w.Relief.TrailLength - .01f); Assert.True(Vector2.Distance(a, b) < .5f); }
    [Fact] public void Aucun_tronc_sur_le_sentier() { for (float s = 0; s < _w.Relief.TrailLength; s += .5f) { var (p, _) = _w.Relief.OnTrail(s); foreach (var t in _w.Forest.TreesNear(p.X, p.Y)) Assert.True(Vector2.Distance(p, new(t.X, t.Z)) > t.R + .30f, $"arbre à {Vector2.Distance(p, new(t.X, t.Z)):0.00} m du sentier, au point {s:0} m"); } }
    [Fact] public void Le_sentier_se_marche() { for (float s = 0; s < _w.Relief.TrailLength; s += 1) { var (a, _) = _w.Relief.OnTrail(s); var (b, _) = _w.Relief.OnTrail(s + 2); float up = MathF.Abs(_w.Relief.Height(b.X, b.Y) - _w.Relief.Height(a.X, a.Y)) / 2; Assert.True(up < .45f, $"pente de {up * 100:0} % à {s:0} m"); var q = _w.Relief.Block(a.X, a.Y, _w.Forest); Assert.True(MathF.Abs(q.X - a.X) + MathF.Abs(q.Y - a.Y) < .15f, $"promeneur bloqué à {s:0} m"); } }
    [Fact] public void Les_troncs_sortent_du_sol() { foreach (var t in _w.Forest.Trees) { Assert.True(float.IsFinite(t.H) && t.H > 0); Assert.True(t.R is > 0 and < 1.2f); } Assert.True(_w.Forest.Trees.Count > 500); }
    [Fact] public void Au_moins_six_individus_par_espece_dominante() { foreach (var g in _w.Forest.TreeModels.GroupBy(t => t.Kind)) if (g.Key is Species.Oak or Species.Beech) Assert.True(g.Count() >= 6, $"{g.Key} : {g.Count()} modèles"); }
}
