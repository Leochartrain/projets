using System.Numerics; using SousBois.Sim; using Xunit;

/// <summary>Bande de mésanges à longue queue, grimpereau, roitelet et corneille, comparés à leurs fiches.</summary>
public class FlockTests
{
    [Fact] public void L_ecorce_des_pattes_est_celle_du_maillage()
    {
        var f = Site.Of(Season.Spring).Morning(1); foreach (var kind in new[] { Species.Oak, Species.Beech, Species.Pine }) { var t = f.Forest.Trees.First(t => t.Kind == kind && t.R > .3f); var m = f.Forest.TreeModels[t.Variant]; var w = m.Wood(0); float worst = 0; for (int i = 0; i < 29 * 24; i++) { var p = w.P[i]; if (p.Y is < .3f or > 6) continue; var c = m.Bole(p.Y).C; float x = p.X - c.X, z = p.Z - c.Z; worst = MathF.Max(worst, MathF.Abs(MathF.Sqrt(x * x + z * z) - m.Bark(p.Y, MathF.Atan2(z, x)))); } Assert.True(worst < .012f, $"{kind} : {worst * 1000:0} mm entre l'écorce calculée et l'image"); }
    }
    [Fact] public void Dans_une_pente_aucun_grimpeur_ne_part_sous_terre()
    {
        foreach (int seed in new[] { 3, 9 }) { var f = Site.Of(Season.Winter).Morning(seed); var l = f.Birds.Birds.Where(b => b.K.Creep || b.K.Pic || b.K == BirdKind.Nuthatch).ToArray(); Site.Live(f, 300, each: t => { foreach (var b in l) if (b.OnBark) Assert.True(b.Pos.Y > f.Relief.Height(b.Pos.X, b.Pos.Z) + .08f, $"{b.Skin} à {b.Pos.Y - f.Relief.Height(b.Pos.X, b.Pos.Z):0.00} m du sol ({b.Doing})"); }); }
    }
    [Fact] public void La_nichee_tient_serree_sur_sa_branche_et_tous_mangent()
    {
        var f = Site.Of(Season.Spring).Morning(5); var b = f.Birds.Band!; Assert.Equal(7, b.Young.Count); Assert.Equal(3, b.Flock.Count); Assert.True(b.Rails[0].View > 1, "personne ne la verrait du sentier"); float row = 0, gap = 0, n = 0, all = 0; var rails = new HashSet<Rail>(); f.Eye = b.Rail!.P; Site.Live(f, 1500, each: t =>
        {
            f.Eye = b.Rail!.P; rails.Add(b.Rail); all++; var l = b.Line.Where(o => o.InRow).ToArray(); if (l.Length == 7) row++; for (int i = 1; i < l.Length; i++) { gap += Vector3.Distance(l[i].Pos, l[i - 1].Pos); n++; } foreach (var y in b.Young) Assert.True(Site.Finite(y.Pos) && y.Pos.Y > f.Relief.Height(y.Pos.X, y.Pos.Z) + .3f, $"jeune à terre ({y.Doing})");
        }); Assert.True(row / all > .7f, $"rangée complète {row / all:0%} du temps"); Assert.InRange(gap / n, .030f, .055f); Assert.True(rails.Count > 1, "toujours sur la même branche"); foreach (var y in b.Young) Assert.True(b.Clock - y.Fed < 1300, "un jeune n'a rien reçu");
    }
    [Fact] public void La_bande_fait_le_tour_du_lieu_sans_se_perdre()
    {
        foreach (var (s, count) in new[] { (Season.Summer, 9), (Season.Winter, 11) })
        {
            var f = Site.Of(s).Morning(4); var b = f.Birds.Band!; Assert.Equal(count, b.Flock.Count); float path = 0, far = 0, n = 0, hang = 0; var last = b.At; var p = b.Flock.ToDictionary(o => o, o => (P: o.Pos, T: 0f)); Site.Live(f, 900, each: t =>
            {
                f.Eye = new(b.At.X, f.Relief.Height(b.At.X, b.At.Y) + 3, b.At.Y); path += Vector2.Distance(last, b.At); last = b.At; if (t < 30) return; foreach (var o in b.Flock) { Assert.True(Site.Finite(o.Pos) && Site.Finite(o.Fwd)); n++; far += Vector2.Distance(new(o.Pos.X, o.Pos.Z), b.At); if (o.Up.Y < -.4f && !o.Flying) hang++; Assert.True(o.Pos.Y > f.Relief.Height(o.Pos.X, o.Pos.Z) + (o.Flying ? .01f : .4f), $"à terre ({o.Doing})"); }
            }); Assert.True(path > 90, $"{s} : {path:0} m de chemin"); Assert.True(far / n < 9, $"{s} : dispersée ({far / n:0.0} m)"); Assert.True(hang / n > .08f, $"{s} : pendues {hang / n:0%} du temps");
        }
    }
    [Fact] public void Le_grimpereau_monte_toujours_la_tete_en_haut()
    {
        var f = Site.Of(Season.Spring).Morning(6); foreach (var b in f.Birds.Birds.Where(b => b.K == BirdKind.Treecreeper).Take(2).ToArray())
        {
            float bark = 0, n = 0, y = 0; int trees = 0; bool was = false; Site.Live(f, 500, each: t => { f.Eye = b.Pos; n++; bool on = b.OnBark; float h = b.Pos.Y - b.At.Root.Y; if (on) { bark++; Assert.True(b.Fwd.Y > .5f, "tête en bas"); if (!was) { trees++; Assert.True(h < 1.6f || b.Doing == "s'enfuit" || t < 1, $"abordé à {h:0.0} m"); } else Assert.True(h > y - .02f, $"redescend de {y:0.00} à {h:0.00} m"); y = h; } was = on; }); Assert.True(bark / n > .8f, $"sur l'écorce {bark / n:0%}"); Assert.True(trees >= 3, $"{trees} arbres en huit minutes");
        }
    }
    [Fact] public void Le_roitelet_ne_tient_pas_en_place_et_vole_sur_place()
    {
        var f = Site.Of(Season.Spring).Morning(7); var b = f.Birds.Birds.First(b => b.Skin == "roiteline"); int hovers = 0, moves = 0; string was = ""; float ground = 0; Site.Live(f, 600, each: t => { f.Eye = b.Pos; Assert.True(Site.Finite(b.Pos)); if (b.Doing != was) { if (b.Doing == "vole sur place") hovers++; if (b.Flying) moves++; } was = b.Doing; if (b.At.Dir == Vector3.Zero && !b.Flying) ground++; }); Assert.True(hovers >= 5, $"{hovers} vols sur place"); Assert.True(moves > 60, $"{moves} vols en dix minutes"); Assert.True(ground < 60);
    }
    [Fact] public void La_corneille_reste_aux_cimes_et_fuit_de_loin()
    {
        var f = Site.Of(Season.Winter).Morning(3); var pair = f.Birds.Birds.Where(b => b.K == BirdKind.Crow).ToArray(); Assert.Equal(2, pair.Length); Assert.All(pair, b => Assert.NotNull(b.Voice)); Assert.NotSame(pair[0].Voice, pair[1].Voice); int calls = 0; f.Heard += c => { if (c.Kind == "corneille" && c.Say != null) calls++; }; Site.Live(f, 900, each: t => { foreach (var b in pair) { f.Eye = pair[0].Pos; Assert.True(b.Pos.Y - f.Relief.Height(b.Pos.X, b.Pos.Z) > 12, $"corneille à {b.Pos.Y - f.Relief.Height(b.Pos.X, b.Pos.Z):0} m ({b.Doing})"); } }); Assert.InRange(calls, 8, 120);
        // un marcheur vient de 60 m jusque sous son arbre : elle part avant qu'il y soit
        var c = pair[0]; for (int a = 0; a < 3; a++)
        {
            for (int i = 0; i < 3000 && c.Flying; i++) f.Step(1 / 30f); var to = c.Pos; var from = to + new Vector3(MathF.Cos(a * 2.1f), 0, MathF.Sin(a * 2.1f)) * 60; bool left = false; float at = 0; for (float t = 0; t < 50 && !left; t += 1 / 30f) { var p = Vector3.Lerp(from, to, t / 50); p.Y = f.Relief.Height(p.X, p.Z) + 1.65f; at = Vector2.Distance(new(p.X, p.Z), new(c.Pos.X, c.Pos.Z)); f.Walker = new() { Present = true, P = p, Speed = 1.2f, Noise = f.StepNoise(new(p.X, p.Z), 1.2f, false) }; f.Step(1 / 30f); left = c.Flying; }
            Assert.True(left, $"approche {a} : la corneille laisse venir le marcheur sous son arbre (à {at:0} m)"); f.Walker = default; Site.Live(f, 60);
        }
    }
    [Fact] public void Deux_orites_seulement_crient_chacune_avec_sa_voix()
    {
        var f = Site.Of(Season.Autumn).Morning(8); var who = new HashSet<object>(); f.Heard += c => { if (c.Kind == "longuequeue" && c.Say != null) { who.Add(c.Who!); Assert.StartsWith("longuequeue", c.Say.File); Assert.Same(((Bird)c.Who!).Voice!.Calls[c.Call].First(p => p == c.Say), c.Say); } }; Site.Live(f, 240); Assert.Equal(2, who.Count);
    }
    [Theory, InlineData(Season.Spring), InlineData(Season.Winter)] public void Un_enregistrement_n_appartient_qu_a_un_seul_oiseau(Season s)
    {
        var f = Site.Of(s).Morning(6); var who = new Dictionary<string, object>(); int alarms = 0; f.Heard += c => { if (c.Say == null || c.Who == null) return; if (c.Call == "alarme") alarms++; if (who.TryGetValue(c.Say.File, out var o)) Assert.True(ReferenceEquals(o, c.Who), $"{c.Say.File} ({c.Call}) sert à deux oiseaux"); else who[c.Say.File] = c.Who; }; Site.Live(f, 300, 430, 1.1f); Assert.True(who.Count > 12, $"{who.Count} voix seulement"); Assert.True(alarms > 0, "plus aucune alarme");
    }
    [Fact] public void Un_cri_d_alarme_n_est_plus_coupe_par_l_envol()
    {
        var f = Site.Of(Season.Spring).Morning(2); var b = f.Birds.Birds.First(b => b.K == BirdKind.Blackbird && b.Voice != null); bool cut = false; f.Hushed += w => cut |= ReferenceEquals(w, b); for (int i = 0; i < 2000 && b.Flying; i++) f.Step(1 / 30f); while (b.Singing) f.Step(1 / 30f); cut = false; b.Alarm(); b.Go(b.At with { P = b.Pos + new Vector3(6, 1, 2) }, "s'enfuit"); Assert.False(cut);
    }
}
