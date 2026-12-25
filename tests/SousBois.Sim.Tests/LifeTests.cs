using System.Numerics;
using SousBois.Sim;
using Xunit;

/// <summary>Ce que le brief promet : des animaux présents, avec leur voix à eux, qui réagissent au promeneur.</summary>
public class LifeTests
{
    [Theory, InlineData(Season.Spring), InlineData(Season.Summer), InlineData(Season.Autumn), InlineData(Season.Winter)]
    public void Cinq_minutes_sans_anomalie(Season s)
    {
        var f = Site.Of(s).Morning(77); var far = new List<string>(); int cries = 0; f.Heard += c =>
        {
            cries++; Vector3? at = c.Who switch { Bird b => b.Pos, Mammal m => m.Pos, Owl o => o.Pos, _ => null }; if (at is { } a && Vector3.Distance(a, c.P) > 1.5f) far.Add($"{c.Kind} {c.Call} à {Vector3.Distance(a, c.P):0.0} m"); if (c.Who is Bird x && !f.Birds.Birds.Contains(x) && f.Birds.Nest?.Chicks.Contains(x) != true) far.Add($"{c.Kind} : oiseau absent");
        };
        Site.Live(f, 300, each: t => { if ((int)(t * 30) % 90 != 0) return; foreach (var b in f.Birds.Birds) { Assert.True(Site.Finite(b.Pos), b.Skin); Assert.True(b.Pos.Y > f.Relief.Height(b.Pos.X, b.Pos.Z) - .1f, $"{b.Skin} sous terre ({b.Doing})"); } foreach (var m in f.Mammals) { Assert.True(float.IsFinite(m.P.X + m.P.Y), m.Skin); Assert.True(m.Gone || Relief.Inside(m.P.X, m.P.Y, 0), $"{m.Skin} hors de la forêt"); } });
        Assert.True(cries > 5, $"{cries} cris en cinq minutes"); Assert.True(far.Count == 0, string.Join(" ; ", far.Distinct().Take(6)));
    }
    [Fact] public void Deux_oiseaux_n_ont_jamais_la_meme_voix() { foreach (var s in Enum.GetValues<Season>()) { var f = Site.Of(s).Morning(5); var g = f.Birds.Birds.Where(b => b.Voice != null).GroupBy(b => b.Voice).Where(x => x.Count() > 1).Select(x => $"{x.Key!.Id} : {string.Join(", ", x.Select(b => b.Skin))}").ToList(); Assert.True(g.Count == 0, $"{s} : {string.Join(" ; ", g)}"); } }
    [Fact] public void Chaque_voix_est_celle_de_l_espece() { var f = Site.Of(Season.Spring).Morning(5); foreach (var b in f.Birds.Birds) if (b.Voice is { } v) Assert.StartsWith(b.K.Name, v.Id); }
    [Fact] public void Quand_on_court_la_foret_se_vide()
    {
        // le même tronçon, une fois en marchant, une fois en courant, sur trois matinées : une seule peut tromper
        float Near(float speed) { double n = 0; int k = 0; foreach (int seed in new[] { 31, 32, 33 }) { var f = Site.Of(Season.Spring).Morning(seed); Site.Live(f, 40); Site.Live(f, 110 / speed, 40, speed, 0, t => { if (t * speed < 12) return; k++; n += f.Birds.Birds.Count(b => b.Brood == null && Vector3.Distance(b.Pos, f.Walker.P) < 14 && b.Pos.Y < f.Walker.P.Y + 6); }); } return (float)(n / k); }
        float walk = Near(1.2f), run = Near(3.4f); Assert.True(run < walk * .6f, $"oiseaux proches : {walk:0.00} en marchant, {run:0.00} en courant");
    }
    [Fact] public void Le_chevreuil_fuit_le_coureur()
    {
        var f = Site.Of(Season.Spring).Morning(12); Site.Live(f, 40); var m = f.Mammals.First(x => x.Skin is "chevrette" or "brocard"); var p0 = m.P; bool fled = false; const float dt = 1 / 30f;
        for (float t = 0; t < 40 && !fled; t += dt) { var dir = Vector2.Normalize(m.P - (p0 + new Vector2(60, 0))); var p = p0 + new Vector2(60, 0) + dir * 3.4f * t; f.Walker = new() { Present = true, P = new(p.X, f.Relief.Height(p.X, p.Y) + 1.65f, p.Y), Speed = 3.4f, Noise = f.StepNoise(p, 3.4f, false) }; f.Step(dt); fled = m.Mind.Mood >= Mood.Avoid; }
        Assert.True(fled); Assert.True(Vector2.Distance(m.P, new(f.Walker.P.X, f.Walker.P.Z)) > 8, "fuite trop tardive");
    }
    /// <summary>Un marcheur à découvert, à la même distance : ignoré sur le sentier, évité hors du sentier.</summary>
    [Theory, InlineData(Season.Spring, "chevrette", 36), InlineData(Season.Autumn, "cerf", 44), InlineData(Season.Winter, "laie", 36)]
    public void Sur_le_sentier_on_inquiete_moins(Season s, string skin, float at)
    {
        var f = Site.Of(s).Morning(12); f.Wind = new(1, 0); var m = f.Mammals.First(x => x.Skin == skin); float Fear(float trail) { var mind = new Mind(m.Mind.S); float top = 0; for (int k = 0; k < 16; k++) { float a = k * MathF.Tau / 16; var p = m.EyeAt + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * at; f.Walker = new() { Present = true, P = p, Speed = 1.3f, Noise = .3f, OnTrail = trail }; mind = new(m.Mind.S); for (int i = 0; i < 25; i++) mind.Sense(f, m.EyeAt, .2f); top = MathF.Max(top, mind.Arousal); } return top; }
        float on = Fear(1), off = Fear(0); f.Walker = default; Assert.True(on < off * .8f, $"{skin} : {on:0.00} sur le sentier, {off:0.00} en dehors"); Assert.True(on < .88f, $"{skin} fuit un marcheur sur le sentier à {at} m");
    }
    /// <summary>Chaque saison, au moins une grande bête vit là où un marcheur peut l'apercevoir.</summary>
    [Fact] public void Les_betes_vivent_en_vue_du_sentier()
    {
        foreach (var s in Enum.GetValues<Season>()) for (int seed = 1; seed < 6; seed++) { var f = Site.Of(s).Morning(seed * 31); var see = f.Mammals.Where(m => m.Skin is "chevrette" or "brocard" or "biche").Max(m => f.Vista.Around(m is Roe r ? r.Home : m.P, 8)); Assert.True(see > .22f, $"{s}, matinée {seed} : vue {see:0.00}"); }
    }
    [Fact] public void Les_merles_nourrissent_leur_nichee() { var f = Site.Of(Season.Spring).Morning(3); Assert.NotNull(f.Birds.Nest); Site.Live(f, 900); Assert.True(f.Birds.Nest!.Fed >= 4, $"{f.Birds.Nest.Fed} becquées en un quart d'heure"); }
    [Fact] public void Le_cerf_brame_la_gueule_ouverte_et_le_museau_leve()
    {
        var f = Site.Of(Season.Autumn).Morning(9); var s = f.Mammals.OfType<Stag>().Single(); Assert.Equal(4, s.Hinds.Count); int bells = 0; float level = 0, up = 0, open = 0, shut = 1; f.Heard += c => { if (c.Call == "brame") { bells++; Assert.Same(s, c.Who); Assert.NotNull(c.Say); Assert.True(Vector3.Distance(c.P, s.Q.Nose) < .6f, "la voix ne sort pas du museau"); } };
        Site.Live(f, 600, each: _ => { f.Eye = s.Pos + new Vector3(8, 1.6f, 0); if (s.Doing == "brame") { up = MathF.Max(up, s.Q.Nose.Y - s.Pos.Y); open = MathF.Max(open, s.Q.Mouth); } else if (s.Doing == "garde ses biches") { level = MathF.Max(level, s.Q.Nose.Y - s.Pos.Y); shut = MathF.Min(shut, s.Q.Mouth); } });
        Assert.InRange(bells, 4, 40); Assert.True(open > .8f, $"gueule ouverte à {open:0.00}"); Assert.Equal(0, shut); Assert.True(up > 1.2f, $"museau à {up:0.00} m du sol, {level:0.00} m au repos");
    }
    [Fact] public void La_harde_fuit_ensemble()
    {
        var f = Site.Of(Season.Autumn).Morning(9); Site.Live(f, 60); var s = f.Mammals.OfType<Stag>().Single(); var p0 = s.P; const float dt = 1 / 30f; bool fled = false; int left = 0;
        for (float t = 0; t < 60; t += dt) { var dir = Vector2.Normalize(p0 - (p0 + new Vector2(-70, 20))); var p = p0 + new Vector2(-70, 20) + dir * MathF.Min(3.4f * t, 60); f.Walker = new() { Present = true, P = new(p.X, f.Relief.Height(p.X, p.Y) + 1.65f, p.Y), Speed = t < 17 ? 3.4f : 0, Noise = t < 17 ? f.StepNoise(p, 3.4f, false) : 0 }; f.Step(dt); fled |= s.Mind.Mood >= Mood.Avoid; }
        left = s.Hinds.Count(h => Vector2.Distance(h.P, new(f.Walker.P.X, f.Walker.P.Z)) > 30); Assert.True(fled); Assert.True(left >= 3, $"{left} biches parties sur 4"); var c = new Vector2(s.Hinds.Average(h => h.P.X), s.Hinds.Average(h => h.P.Y)); Assert.True(s.Hinds.All(h => Vector2.Distance(h.P, c) < 45), "harde éparpillée");
    }
    [Fact] public void Les_cerfs_suivent_les_saisons() { int N(Season s, string k) => Site.Of(s).Morning(5).Mammals.Count(m => m.Skin == k); Assert.Equal((0, 0), (N(Season.Spring, "cerf"), N(Season.Spring, "biche"))); Assert.Equal((1, 1), (N(Season.Summer, "biche"), N(Season.Summer, "faon_biche"))); Assert.Equal((1, 4), (N(Season.Autumn, "cerf"), N(Season.Autumn, "biche"))); Assert.Equal((0, 4), (N(Season.Winter, "cerf"), N(Season.Winter, "biche"))); }
    [Fact] public void Le_renard_aboie_en_janvier() { var f = Site.Of(Season.Winter).Morning(21); int n = 0; f.Heard += c => { if (c is { Kind: "renard", Call: "aboiement" }) { n++; Assert.NotNull(c.Say); } }; Site.Live(f, 900); Assert.True(n >= 3, $"{n} aboiements en un quart d'heure"); }
    [Fact] public void Les_jeunes_hulottes_dorment_le_jour_et_s_eveillent_a_notre_approche()
    {
        var f = Site.Of(Season.Spring).Morning(5); var o = f.Birds.Owl!; int asleep = 0, n = 0; for (int i = 0; i < 1500 * 10; i++) { o.Step(.1f); foreach (var y in o.Young) { n++; if (y.Doing == "somnole") asleep++; } }
        Assert.InRange(asleep / (float)n, .5f, .95f); f.Walker = new() { Present = true, P = o.Pos + new Vector3(8, -3, 0) }; for (int i = 0; i < 70; i++) o.Step(.1f); /* un jeune éveillé garde sa pose jusqu'à 6 s */ Assert.All(o.Young, y => Assert.Equal("observe", y.Doing));
    }
    [Fact] public void Des_petits_au_printemps_et_pas_en_hiver() { var s = Site.Of(Season.Spring).Morning(5); Assert.Contains(s.Mammals, m => m.Skin == "faon"); Assert.Contains(s.Mammals, m => m.Skin == "marcassin"); Assert.Contains(s.Mammals, m => m.Skin == "renardeau"); Assert.NotEmpty(s.Birds.Nest!.Chicks); Assert.NotEmpty(s.Birds.Owl!.Young); var w = Site.Of(Season.Winter).Morning(5); Assert.DoesNotContain(w.Mammals, m => m.Skin is "faon" or "renardeau"); Assert.Empty(w.Birds.Nest?.Chicks ?? []); }
}
