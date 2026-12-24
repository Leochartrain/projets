using System.Numerics;
using SousBois.Sim;
using Xunit;

/// <summary>La vie au terrier : la mère passe peu, les petits alternent jeu et sommeil.</summary>
public class DenTests
{
    [Fact] public void Les_renardeaux_jouent_puis_dorment_et_leur_mere_passe_peu()
    {
        int n = 0, played = 0, slept = 0, home = 0, outs = 0; for (int seed = 3; seed < 5; seed++)
        {
            var f = Site.Of(Season.Spring).Morning(seed); var cubs = f.Mammals.Where(m => m.Skin == "renardeau").ToArray(); var ma = f.Mammals.Single(m => m.Skin == "renarde"); bool was = false;
            for (int k = 0; k < 40 * 60; k++) { Site.Live(f, 1); int up = cubs.Count(c => !c.Gone); n++; if (up >= 3) played++; if (up == 0) slept++; bool near = !ma.Gone && Vector2.Distance(ma.P, cubs[0].P) < 14; if (near) home++; if (up > 0 && !was) outs++; was = up > 0; foreach (var c in cubs) if (!c.Gone) Assert.True(Vector2.Distance(c.P, f.Den.P) < 9, $"{c.Doing} à {Vector2.Distance(c.P, f.Den.P):0.0} m du terrier"); }
        }
        Assert.InRange((float)played / n, .20f, .75f); Assert.InRange((float)slept / n, .20f, .75f); Assert.InRange((float)home / n, .02f, .35f); Assert.True(outs >= 3, $"{outs} sorties en deux matinées");
    }
}
