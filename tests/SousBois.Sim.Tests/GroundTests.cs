using System.Numerics; using SousBois.Sim; using Xunit;

/// <summary>Les oiseaux qui cherchent au sol : pas de demi-tour en une image, pas de sautillement à travers les ronces.</summary>
public class GroundTests
{
    [Fact] public void Au_sol_un_oiseau_pivote_au_lieu_de_se_retourner_d_un_coup()
    {
        const float dt = 1 / 60f; var f = Site.Of(Season.Spring).Morning(3); foreach (var k in new[] { BirdKind.Robin, BirdKind.Blackbird, BirdKind.Thrush, BirdKind.Chaffinch, BirdKind.Green })
        {
            var b = f.Birds.Birds.First(b => b.K == k && !b.Child); Vector3 last = default; bool was = false; float worst = 0, seen = 0; for (int i = 0; i < 60 * 240 && seen < 40; i++)
            {
                f.Eye = b.Pos + new Vector3(4, 1.5f, 0); f.Step(dt); bool now = b.Doing is "cherche au sol" or "sonde le sol"; if (now) seen += dt; if (now && was) worst = MathF.Max(worst, MathF.Abs(MathF.IEEERemainder(MathF.Atan2(-b.Fwd.X, -b.Fwd.Z) - MathF.Atan2(-last.X, -last.Z), MathF.Tau))); last = b.Fwd; was = now;
            }
            Assert.True(worst < .6f, $"{b.Skin} : {worst * 57.3f:0}° en une image");
        }
    }
    [Fact] public void Personne_ne_sautille_dans_l_epais_des_ronces()
    {
        var f = Site.Of(Season.Summer).Morning(2); var l = f.Birds.Birds.Where(b => b.K.Ground > .2f && b.K != BirdKind.Wren).ToArray(); float n = 0, bush = 0; Site.Live(f, 600, each: t => { foreach (var b in l) if (b.Doing is "cherche au sol" or "sonde le sol") { n++; if (f.Vista.Bush(new(b.Pos.X, b.Pos.Z)) > .3f) bush++; } }); Assert.True(n > 5000); Assert.True(bush / n < .08f, $"{bush / n:0%} du temps dans l'épais");
    }
    [Fact] public void Une_becquee_en_bec_loin_du_nid_ne_plante_rien()
    {
        var f = Site.Of(Season.Spring).Morning(5); var b = f.Birds.Band!.Flock[0]; for (int k = 0; k < 4; k++) { b.Food = true; b.Go(f.Birds.OnGround(new(b.Pos.X + 1, b.Pos.Z + 1), 0), "s'enfuit"); for (int i = 0; i < 1500; i++) { f.Eye = b.Pos; f.Step(1 / 30f); Assert.True(Site.Finite(b.Pos)); } }
    }
}
