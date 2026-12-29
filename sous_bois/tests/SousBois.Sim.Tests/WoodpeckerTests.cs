using System.Numerics; using SousBois.Sim; using Xunit;

/// <summary>Pic noir et pic vert, comparés à leurs fiches.</summary>
public class WoodpeckerTests
{
    static Bird Get(Fauna f, string skin) => f.Birds.Birds.First(b => b.Skin == skin);

    [Fact] public void Le_pic_noir_parcourt_la_foret_de_tronc_en_tronc()
    {
        foreach (var s in new[] { Season.Summer, Season.Winter })
        {
            var f = Site.Of(s).Morning(9); var b = Get(f, "picnoir"); var p = b.Pos; float far = 0, bark = 0, n = 0; var from = b.Pos; Site.Live(f, 900, each: t =>
            {
                f.Eye = b.Pos; // de loin, un oiseau n'est recalculé que neuf fois par seconde
                Assert.True(Site.Finite(b.Pos) && Site.Finite(b.Fwd) && Site.Finite(b.Up)); Assert.True(Vector3.Distance(p, b.Pos) < .9f, $"saut de {Vector3.Distance(p, b.Pos):0.00} m à {t:0} s ({b.Doing})"); p = b.Pos; far = MathF.Max(far, Vector3.Distance(from, p)); n++; if (b.OnBark) bark++; Assert.True(p.Y > f.Relief.Height(p.X, p.Z) + .2f, $"au sol ({b.Doing})");
            }); Assert.True(far > 45, $"{s} : reste à moins de {far:0} m"); Assert.True(bark / n > .75f, $"{s} : sur l'écorce {bark / n:0%} du temps");
        }
    }
    [Fact] public void Le_couple_se_releve_sur_les_oeufs()
    {
        var f = Site.Of(Season.Spring).Morning(3); var l = f.Birds.Hollow!; Assert.Equal(2, l.Pair.Count); Assert.NotNull(l.In); float empty = 0, longest = 0; var turn = new HashSet<Bird>(); var last = l.Pair.ToDictionary(b => b, b => b.Pos); f.Eye = l.P; Site.Live(f, 5400, each: t =>
        {
            if (l.In == null) { empty += 1 / 30f; longest = MathF.Max(longest, empty); } else { empty = 0; turn.Add(l.In); } foreach (var b in l.Pair) { Assert.True(Site.Finite(b.Pos), b.Doing); float d = Vector3.Distance(last[b], b.Pos); Assert.True(d < .9f || b.Deep || Vector3.Distance(b.Pos, f.Eye) > 50, $"{b.Skin} saute de {d:0.00} m ({b.Doing})"); last[b] = b.Pos; }
        }); Assert.True(l.Swaps is >= 2 and <= 6, $"{l.Swaps} relèves en une heure et demie"); Assert.Equal(2, turn.Count); Assert.True(longest < 12, $"œufs seuls {longest:0} s");
    }
    [Fact] public void La_tete_sort_quand_on_passe_et_jamais_a_travers_le_bois()
    {
        var f = Site.Of(Season.Spring).Morning(4); var l = f.Birds.Hollow!; float s = Relief.Nearest(f.Relief.TrailLine, l.T.At) * f.Relief.TrailLength / f.Relief.TrailLine.Length; bool seen = false; Site.Live(f, 45, s - 28, 1.2f, 0, t =>
        {
            var b = l.In; if (b == null || b.Deep || b.Doing != "regarde de la loge") return; var e = b.EyeAt - l.P; float outside = Vector3.Dot(e, l.N), side = MathF.Abs(Vector3.Dot(e, new(-l.N.Z, 0, l.N.X))); if (outside > .02f) { seen = true; Assert.True(side < .05f && MathF.Abs(e.Y) < .09f, $"tête à côté du trou : {side * 100:0} cm de côté, {e.Y * 100:0} cm de haut"); }
        }); Assert.True(seen, "personne à l'entrée"); Assert.True(l.In != null, "la loge s'est vidée");
    }
    [Fact] public void Au_printemps_la_loge_ne_change_jamais_d_arbre() { var at = Enum.GetValues<Season>().Select(s => Site.Of(s).Morning(5).Birds.Hollow!).Select(h => (h.T.At, h.H)).Distinct().ToArray(); Assert.Single(at); }
    [Fact] public void Chacun_n_a_que_les_cris_de_son_espece_et_de_son_sexe()
    {
        var said = new HashSet<string>(); foreach (var (s, seed) in new[] { (Season.Spring, 12), (Season.Spring, 13), (Season.Winter, 12) }) { var f = Site.Of(s).Morning(seed); f.Heard += c => { if (c.Who is Bird { K.Pic: true } b && c.Say != null) { said.Add($"{b.Skin} {c.Call}"); Assert.StartsWith(b.K.Name, c.Say.File); } }; Site.Live(f, 1300); }
        Assert.Contains("picnoir chant", said); Assert.Contains("picnoire tambour", said); Assert.Contains("picvert chant", said); Assert.DoesNotContain("picnoir tambour", said); Assert.DoesNotContain("picverte chant", said); Assert.DoesNotContain("picvert tambour", said); Assert.Contains("picnoir cri", said);
    }
    [Fact] public void Le_pic_vert_fouille_un_sol_degage_puis_file_derriere_un_tronc()
    {
        float ground = 0, dig = 0, n = 0, bush = 0; int fled = 0; foreach (int seed in new[] { 7, 8, 6 })
        {
            var f = Site.Of(Season.Summer).Morning(seed); var b = Get(f, "picvert"); Site.Live(f, 600, each: t => { n++; if (b.Doing is "cherche au sol" or "sonde le sol") { ground++; bush += f.Vista.Bush(new(b.Pos.X, b.Pos.Z)); if (b.Doing == "sonde le sol") dig++; } });
            // un marcheur vient droit sur lui ; s'il part de lui-même entre-temps, la matinée ne compte pas
            for (int i = 0; i < 9000 && b.Doing is not ("cherche au sol" or "sonde le sol"); i++) f.Step(1 / 30f); var to = b.Pos; var a = to + Vector3.Normalize(new(1, 0, .4f)) * 45; float left = 99; for (float t = 0; t < 45 && left > 90; t += 1 / 30f) { var p = Vector3.Lerp(a, to, MathF.Min(1, t * 1.2f / 45)); p.Y = f.Relief.Height(p.X, p.Z) + 1.65f; f.Walker = new() { Present = true, P = p, Speed = 1.2f, Noise = f.StepNoise(new(p.X, p.Z), 1.2f, false) }; f.Step(1 / 30f); if (b.Flying && b.Doing == "s'enfuit") left = Vector3.Distance(p, b.Pos); else Assert.True(b.OnBark || b.Flying || Vector3.Distance(p, b.Pos) > 7, $"matinée {seed} : il se laisse approcher à {Vector3.Distance(p, b.Pos):0} m ({b.Doing})"); }
            if (left > 90) continue; fled++; Assert.InRange(left, 9, 48); for (int i = 0; i < 600 && b.Flying; i++) f.Step(1 / 30f); Assert.True(b.OnBark, $"posé ailleurs que sur un tronc ({b.Doing})");
        }
        Assert.True(fled >= 2, $"{fled} fuites sur 3"); Assert.InRange(ground / n, .25f, .95f); Assert.True(dig / ground > .25f, $"sonde {dig / ground:0%}"); Assert.True(bush / ground < .12f, $"dans les ronces ({bush / ground:0.00})");
    }
    [Fact] public void Un_pic_inquiet_tourne_derriere_son_tronc()
    {
        int hidden = 0, all = 0; foreach (int seed in new[] { 5, 8 }) { var f = Site.Of(Season.Winter).Morning(seed); foreach (var name in new[] { "picnoir", "picvert", "epeiche" }) { var b = Get(f, name); bool worried = false; for (int i = 0; i < 20000 && !(b.OnBark && b.Doing == "grimpe"); i++) f.Step(1 / 30f); if (!b.OnBark) continue; var w = b.Pos + b.Up * (b.K.Flight * 1.35f); w.Y = f.Relief.Height(w.X, w.Z) + 1.65f; for (int i = 0; i < 360 && b.OnBark; i++) { f.Walker = new() { Present = true, P = w, Speed = .5f, Noise = .4f }; f.Step(1 / 30f); worried |= b.Mind.Mood >= Mood.Vigilant; } f.Walker = default; if (!b.OnBark || !worried) continue; all++; if (Vector3.Dot(Vector3.Normalize(w - b.Pos), b.Up) < .35f) hidden++; } } Assert.True(all >= 2 && hidden == all, $"{hidden} cachés sur {all}");
    }
}
