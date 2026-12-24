using System.Numerics;
using SousBois.Sim;
using Xunit;

public class InsectTests
{
    static Insects Make(Season s) { var w = Site.Of(s); return new(w.Relief, w.Forest, w.Cover, new HerbMap(w.Relief, w.Ground, w.Cover, w.Forest), s, 1) { Sun = SunPosition.At(s == Season.Spring ? 125 : 15, 9) }; }
    [Fact] public void Aucun_insecte_en_hiver() => Assert.Empty(Make(Season.Winter).All);
    [Fact] public void Les_bourdons_se_posent_sur_de_vraies_fleurs()
    {
        var i = Make(Season.Spring); int landed = 0; for (int k = 0; k < 60 * 60; k++) { i.Step(1 / 60f); foreach (var b in i.All) { Assert.True(Site.Finite(b.Pos)); if (b is { Kind: InsectKind.Bumblebee, Flying: false, Flower: { } f }) { landed++; Assert.True(Vector3.Distance(b.Pos, f.P) < .07f, $"{Vector3.Distance(b.Pos, f.P):0.000} m de la fleur"); } } }
        Assert.True(landed > 300);
    }
    [Fact] public void Le_tircis_reste_pres_de_sa_tache_de_soleil() { var i = Make(Season.Spring); var home = i.All.Where(b => b.Kind == InsectKind.SpeckledWood).ToDictionary(b => b, b => b.Pos); for (int k = 0; k < 60 * 120; k++) i.Step(1 / 60f); Assert.True(home.Count(h => Vector3.Distance(h.Key.Pos, h.Value) < 16) >= home.Count * 3 / 4); }
}
