using System.Numerics; using SousBois.Sim; using Xunit;

/// <summary>Les fourmis rousses : un nid au soleil, trois pistes vers de vrais arbres, et des ouvrières qui obéissent aux mesures de docs/ethogrammes/fourmis.md.</summary>
public class AntTests
{
    static Vector3 Sun(Season s) { var (day, hour) = s switch { Season.Spring => (125f, 8.35f), Season.Summer => (185f, 8.1f), Season.Autumn => (298f, 9.9f), _ => (15f, 10.4f) }; return SunPosition.At(day, hour); }
    static (Colony C, World W) Of(Season s, int seed = 5) { var w = Site.Of(s); var p = new Props(w.Relief, new Ground(w.Relief, w.Forest), w.Cover, w.Forest); return (new(w.Relief, w.Forest, p.Solid.Select(q => (new Vector2(q.X, q.Z), q.Radius)), s, Sun(s), seed), w); }
    static void Run(Colony c, float seconds, Action<float>? each = null) { for (float t = 0; t < seconds; t += 1 / 30f) { c.Step(1 / 30f); each?.Invoke(t); } }
    static Vector3 At(Colony c, in Ant a) { c.Pose(a, out var p, out _, out _); return p; }

    [Fact] public void Le_nid_est_au_soleil_du_matin_pres_du_sentier_et_loin_des_troncs()
    {
        var (c, w) = Of(Season.Spring); Assert.InRange(w.Relief.TrailAt(Colony.Site.X, Colony.Site.Y), 2.2f, 3.6f); Assert.DoesNotContain(w.Forest.Trees, t => Vector2.Distance(new(t.X, t.Z), Colony.Site) < t.R + 3); Assert.Contains(w.Forest.Trees, t => t.Kind == Species.Pine && Vector2.Distance(new(t.X, t.Z), Colony.Site) < 10);
        foreach (var s in new[] { Season.Spring, Season.Summer }) { var v = Of(s).W.Cover; float sum = 0; for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12, x = Colony.Site.X + MathF.Cos(a) * .4f, z = Colony.Site.Y + MathF.Sin(a) * .4f; sum += v.SunAt(new(x, c.Top(x, z) + .05f, z)) / 12; } Assert.True(sum > .15f, $"{s} : {sum:0.00} de soleil"); }
        Assert.InRange(c.Top(Colony.Site.X, Colony.Site.Y) - w.Relief.Height(Colony.Site.X, Colony.Site.Y), .35f, .62f); Assert.InRange(c.Holes.Count, 18, 22);
    }
    [Fact] public void Trois_pistes_menent_a_de_vrais_troncs_sans_rien_traverser()
    {
        var (c, w) = Of(Season.Spring); Assert.Equal(3, c.Roads.Count); Assert.Contains(c.Roads, r => r.Tree.T.Kind == Species.Pine); Assert.Contains(c.Roads, r => r.Line.Min(p => w.Relief.TrailAt(p.X, p.Y)) < .15f); foreach (var r in c.Roads)
        {
            Assert.InRange(Colony.Ring(r.Line[0]), .9f, 1.05f); Assert.InRange(Vector2.Distance(r.Line[^1], r.Tree.At), r.Tree.Bark(r.Foot, r.Az) - .03f, r.Tree.Bark(r.Foot, r.Az) + .03f); Assert.InRange(r.Floor, 3, 20); for (int i = 0; i < r.Line.Length; i++)
            {
                var p = r.Line[i]; if (i > 0) Assert.InRange(Vector2.Distance(p, r.Line[i - 1]), .015f, Road.Step + .021f); Assert.True(Vector2.Distance(p, c.Stump) > .5f, "piste à travers la souche"); Assert.True(w.Relief.StreamAt(p.X, p.Y) > 1, "piste dans le ruisseau"); if (i < r.Line.Length - 12) foreach (var t in w.Forest.TreesNear(p.X, p.Y)) Assert.True(Vector2.Distance(p, new(t.X, t.Z)) > t.R, "piste à travers un tronc");
            }
        }
        // d'une saison à l'autre, ce sont les mêmes
        var o = Of(Season.Autumn).C; for (int k = 0; k < 3; k++) Assert.Equal(c.Roads[k].Line[5], o.Roads[k].Line[5]);
        var (far, lo, size) = c.Map(1024); foreach (var r in c.Roads) foreach (var p in r.Line) { var q = (p - lo) / size * 1024; Assert.InRange(far[(int)q.Y * 1024 + (int)q.X], 0, 22); } Assert.InRange(far.Count(b => b == 255) / (1024f * 1024), .5f, .98f);
        foreach (var r in c.Roads) { var p = r.Line[r.Line.Length / 2]; Assert.Equal(0, c.Keep(Herb.Leaves, p.X, p.Y)); } Assert.Equal(0, c.Keep(Herb.Fern, Colony.Site.X, Colony.Site.Y)); Assert.Equal(1, c.Keep(Herb.Leaves, Colony.Site.X + 40, Colony.Site.Y));
    }
    [Theory, InlineData(Season.Spring), InlineData(Season.Summer), InlineData(Season.Autumn)] public void Chacune_marche_sur_une_surface_sans_sauter_ni_s_evanouir(Season s)
    {
        var (c, w) = Of(s); c.Alone = true; int out0 = c.All.Count(a => !a.Hidden), wood = 0, seen = 0; var was = c.All.Select(a => (a.Hidden, a.S, P: At(c, a))).ToArray(); Run(c, 100, t =>
        {
            for (int i = 0; i < c.All.Length; i++)
            {
                ref var a = ref c.All[i]; var (hid, st, p0) = was[i]; if (a.Hidden) { if (!hid) Assert.True(a.S == AntState.Crown ? a.At >= c.Roads[a.Road].Length : a.Sink >= 1 && Hole(a.Q) < .012f, $"disparue en {st}"); was[i] = (true, a.S, p0); continue; }
                c.Pose(a, out var p, out var n, out var f); Assert.True(Site.Finite(p) && Site.Finite(n) && Site.Finite(f)); Assert.InRange(MathF.Abs(Vector3.Dot(n, f)), 0, .02f); if (hid) Assert.True(st == AntState.Crown ? a.At > c.Roads[a.Road].Length - .05f : a.Sink > .8f, "apparue à découvert"); else Assert.True(Vector3.Distance(p, p0) < .010f, $"saut de {Vector3.Distance(p, p0) * 1000:0} mm, {st} puis {a.S}");
                if (!a.OnRoad || a.At < c.Roads[a.Road].Floor) { float up = p.Y - c.Top(p.X, p.Z); Assert.True(up > (a.Sink > 0 ? -.018f : -.004f) && up < .004f, $"{up * 1000:0.0} mm du sol, {a.S}, piste {a.Road} à {(a.OnRoad ? a.At - c.Roads[a.Road].Floor : 0) * 100:0.0} cm du tronc, écart {a.Off * 100:0.0} cm"); } if (!a.OnRoad) { seen++; if (c.Barred(a.Q)) wood++; } was[i] = (false, a.S, p);
            }
        }); float Hole(Vector2 q) => c.Holes.Min(h => Vector2.Distance(h.P, q));
        Assert.InRange(c.All.Count(a => !a.Hidden), out0 * .75f, out0 * 1.25f); Assert.True(wood < seen * .0005f, $"{wood} places sur {seen} dans la souche");
    }
    [Fact] public void Le_pas_suit_la_distance_et_la_charge_ralentit()
    {
        var (c, _) = Of(Season.Summer); c.Alone = true; Run(c, 5); var sum = new Dictionary<AntLoad, (float V, int N)>(); float worst = 0; int slips = 0, all = 0; for (int k = 0; k < 400; k++)
        {
            var old = c.All.Select(a => (a.Phase, a.At, a.Q, a.S, P: At(c, a))).ToArray(); c.Step(1 / 60f); for (int i = 0; i < old.Length; i++) { ref var a = ref c.All[i]; if (a.S != AntState.March || old[i].S != AntState.March || a.At > c.Roads[a.Road].Floor - .1f || a.At < .1f || a.V < .008f) continue; float d = Vector3.Distance(At(c, a), old[i].P), step = (a.Phase - old[i].Phase) * Colony.Stride(a.V, a.Long); all++; if (MathF.Abs(d - step) > .00025f + d * .25f) slips++; worst = MathF.Max(worst, MathF.Abs(d - step)); if (a.Alarm < .01f && a.V > .7f * .0699f * .3f) { sum.TryGetValue(a.Load, out var s); sum[a.Load] = (s.V + a.V / Base(a), s.N + 1); } }
        }
        Assert.True(slips < all * .02f, $"{slips} pas glissés sur {all}, au pire {worst * 1000:0.0} mm"); float free = Mean(AntLoad.None); Assert.InRange(Mean(AntLoad.Honey) / free, .60f, .78f); Assert.InRange(Mean(AntLoad.Prey) / free, .49f, .66f); Assert.InRange(Colony.Stride(.0699f, .0089f), .0098f, .0106f);
        float Mean(AntLoad l) => sum[l].V / sum[l].N; static float Base(in Ant a) => float.Lerp(.86f, 1.1f, (a.Long - .0050f) / .0038f);
    }
    [Fact] public void Au_printemps_elles_se_chauffent_du_cote_du_soleil_l_hiver_il_n_y_a_personne()
    {
        var (c, _) = Of(Season.Spring); var to = Vector2.Normalize(new(Sun(Season.Spring).X, Sun(Season.Spring).Z)); Assert.NotEmpty(c.Heaps); Assert.All(c.Heaps, h => Assert.True(Vector2.Dot(h.P - Colony.Site, to) > .05f)); Run(c, 30); var bask = c.All.Where(a => a.S == AntState.Bask).ToArray(); Assert.InRange(bask.Length, 600, 900); Assert.True(bask.Count(a => Vector2.Dot(a.Q - Colony.Site, to) > 0) > bask.Length * .97f); Assert.True(bask.Count(a => a.V == 0) > bask.Length * .8f, "trop d'agitation au soleil");
        Assert.DoesNotContain(Of(Season.Winter).C.All, a => !a.Hidden); int autumn = Of(Season.Autumn).C.All.Count(a => !a.Hidden), summer = Of(Season.Summer).C.All.Count(a => !a.Hidden); Assert.True(autumn * 6 < summer, $"{autumn} en automne, {summer} en été");
    }
    [Fact] public void Un_pas_trop_pres_les_alarme_puis_tout_se_calme()
    {
        var (c, w) = Of(Season.Spring); var by = Colony.Site - c.Back * 2.4f; c.Walker = new(by.X, 0, by.Y); c.WalkerSpeed = 1.2f; Run(c, 5); Assert.Equal(0, c.All.Count(a => a.Alarm > .05f && !a.OnRoad)); by = Colony.Site - c.Back * .85f; c.Walker = new(by.X, 0, by.Y); int up = 0; Run(c, 3, _ => up = Math.Max(up, c.All.Count(a => a.Rear > .8f))); int hot = c.All.Count(a => !a.Hidden && a.Alarm > .3f); Assert.InRange(hot, 40, 900); Assert.True(up > 8, $"{up} fourmis dressées");
        c.WalkerSpeed = 0; Run(c, 90); Assert.True(c.All.Count(a => a.Alarm > .1f) < hot * .05f, "elles restent en alarme"); Assert.Equal(0, c.All.Count(a => a.Rear > .1f)); Run(c, 60); Assert.True(c.All.Count(a => a.S == AntState.Bask) > 500, "elles ne reviennent pas au soleil");
    }
}
