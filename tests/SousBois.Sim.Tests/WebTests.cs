using System.Numerics; using SousBois.Sim; using Xunit;

/// <summary>Les toiles : tendues entre de vraies branches, aux mesures de docs/ethogrammes/araignees.md, et habitées.</summary>
public class WebTests
{
    static Webs Of(Season s, int seed = 5) { var f = Site.Of(s).Morning(seed); var (day, hour) = s switch { Season.Spring => (125f, 8.35f), Season.Summer => (185f, 8.1f), Season.Autumn => (298f, 9.9f), _ => (15f, 10.4f) }; return new(f.Relief, f.Forest, f.Cover, s, SunPosition.At(day, hour), seed); }
    static float Tilt(Web w) => MathF.Acos(MathF.Min(1, MathF.Abs(w.N.Y))) * 57.3f;
    static void Run(Webs s, float seconds, Action? each = null) { for (float t = 0; t < seconds; t += 1 / 30f) { s.Step(1 / 30f); each?.Invoke(); } }

    [Fact] public void Les_saisons_ont_chacune_leurs_toiles()
    {
        Assert.Empty(Of(Season.Winter).All); Assert.All(Of(Season.Summer).All, w => Assert.Equal(WebKind.Metellina, w.Kind)); var p = Of(Season.Spring).All; Assert.InRange(p.Count, 24, 30); Assert.All(p, w => Assert.Equal(WebKind.Metellina, w.Kind)); var a = Of(Season.Autumn).All; Assert.InRange(a.Count(w => w.Kind == WebKind.Araneus), 18, 26); Assert.InRange(a.Count(w => w.Kind == WebKind.Linyphia), 20, 30);
    }
    [Fact] public void Inclinaison_et_rayons_suivent_les_mesures_publiees()
    {
        var p = Of(Season.Spring).All.Select(Tilt).ToArray(); Assert.All(p, t => Assert.InRange(t, 30, 75)); Assert.InRange(p.Average(), 43, 60); foreach (var w in Of(Season.Autumn).All.Where(w => w.Kind == WebKind.Araneus)) { Assert.True(Tilt(w) > 70); Assert.InRange(w.Spokes, 25, 30); Assert.InRange(w.R, .10f, .175f); }
    }
    [Theory, InlineData(Season.Spring), InlineData(Season.Autumn)] public void Chaque_toile_tient_a_de_vraies_branches_et_rien_ne_la_traverse(Season s)
    {
        var f = Site.Of(s).Morning(5); var stems = f.Forest.Shrubs.Select(q => (q, new Vector3(q.X, q.Y, q.Z))).ToArray(); foreach (var w in Of(s).All)
        {
            var (q, _) = stems.MinBy(o => Vector3.Distance(o.Item2, w.Root)); var st = new Stem(q, f.Forest.ShrubModels[q.Variant]); foreach (var t in w.Ties) Assert.True(st.Boughs.Min(b => { float d = 9; for (float k = 0; k <= b.Length; k += .01f) d = MathF.Min(d, Vector3.Distance(b.At(k), t.P)); return d; }) < .02f, "attache dans le vide");
            for (float h = .05f; h < MathF.Min(st.Top, 2.6f); h += .02f) { var o = st.Axis(h) - w.Hub; float off = Vector3.Dot(o, w.N); if (MathF.Abs(off) < .02f) Assert.True((o - w.N * off).Length() > w.R * .8f, $"tronc en travers d'une toile de {w.Kind}"); }
            Assert.True(f.Relief.TrailAt(w.Hub.X, w.Hub.Z) > w.R + .5f, "toile en travers du sentier"); Assert.All(w.Threads, t => Assert.True(Site.Finite(t.A) && Site.Finite(t.B))); Assert.True(w.Threads.Min(t => MathF.Min(t.A.Y - f.Relief.Height(t.A.X, t.A.Z), t.B.Y - f.Relief.Height(t.B.X, t.B.Z))) > 0, "fil sous terre");
        }
    }
    [Fact] public void Une_proie_est_sentie_attrapee_emballee_puis_mangee_au_centre()
    {
        foreach (var k in new[] { WebKind.Araneus, WebKind.Linyphia })
        {
            var s = Of(Season.Autumn); s.Alone = true; var w = s.All.First(w => w.Kind == k); Run(s, 1); w.Lure(); var seen = new List<string>(); float jump = 0; var last = w.At; Run(s, 320, () => { if (seen.Count == 0 || seen[^1] != w.Doing) seen.Add(w.Doing); jump = MathF.Max(jump, Vector2.Distance(last, w.At)); last = w.At; }); string story = string.Join(" > ", seen);
            Assert.Contains("sent vibrer un fil > court sur la proie > emballe la proie > revient au centre > mange au centre", story); Assert.True(jump < .006f, $"saut de {jump * 1000:0} mm"); Assert.True(w.At.Length() < .01f && !w.Caught, story);
        }
    }
    [Fact] public void L_araignee_file_au_bord_quand_on_approche_puis_revient()
    {
        var s = Of(Season.Spring); var w = s.All[0]; Run(s, 3); Assert.True(w.At.Length() < .01f); s.Walker = w.Hub + new Vector3(.2f, .3f, .1f); s.WalkerSpeed = .8f; Run(s, 3); Assert.True(w.Startled); Assert.True(w.At.Length() > w.R * .7f, w.Doing); s.Walker = w.Hub + new Vector3(20, 0, 0); s.WalkerSpeed = 0; Run(s, 140); Assert.True(w.At.Length() < .01f, w.Doing);
        // à deux mètres, elle ne bouge pas
        var o = s.All[1]; s.Walker = o.Hub + new Vector3(1.6f, .5f, 1); s.WalkerSpeed = 1.3f; bool fled = false; Run(s, 20, () => fled |= o.Doing == "file à l'abri"); Assert.False(fled);
    }
    [Fact] public void Le_vent_de_la_toile_est_celui_de_ses_branches()
    {
        var w = Of(Season.Spring).All[0]; var wind = new Wind([.. Enumerable.Repeat((byte)170, 64)], 8) { Force = 1, T = 12.3f }; for (int i = 0; i < 3; i++) { var h = w.Hold(w.Ties[i].P); var o = w.Drift(wind, w.Ties[i].P); var b = wind.At(w.Ties[i].P, w.Root, w.Ties[i].Sway, w.Ties[i].Phase, w.Ties[i].Sway * 1.2f); Assert.True(Vector3.Distance(o, b) < .004f + h.W * .02f, "l'attache quitte sa branche"); }
    }
}
