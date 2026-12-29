using System.Numerics;
using SousBois.Sim;
using Xunit;

/// <summary>Le corps des mammifères : des pattes qui ne glissent pas et des os qui ne s'étirent pas.</summary>
public class BodyTests
{
    static BeastModel Model(string n) => new(File.ReadAllBytes(Path.Combine(Site.Root, "game/assets/betes", n + ".bete")));
    static Gait GaitOf(string n) => n switch { "faon" or "faon_biche" => Species4.Fawn, "cerf" => Species4.Stag, "biche" => Species4.Hind, "renarde" => Species4.Fox, "renardeau" => Species4.Cub, "laie" => Species4.Boar, "marcassin" => Species4.Piglet, "ecureuil" or "ecureuil_hiver" or "ecureuillon" => Species4.Squirrel, _ => Species4.Roe };
    public static TheoryData<string, float> Cases() { var d = new TheoryData<string, float>(); foreach (var n in Directory.GetFiles(Path.Combine(Site.Root, "game/assets/betes"), "*.bete").Select(f => Path.GetFileNameWithoutExtension(f)!)) foreach (var u in new[] { .35f, 1.0f, 2.2f }) d.Add(n, u); return d; }

    [Theory, MemberData(nameof(Cases))]
    public void Les_pieds_poses_ne_glissent_pas_et_les_os_gardent_leur_longueur(string name, float pace)
    {
        var r = Site.Of(Season.Spring).Relief; var m = Model(name); var q = new Quadruped(m, GaitOf(name), r.Height, 5); float v = pace * MathF.Sqrt(9.81f * q.Leg); var (p, d) = r.OnTrail(120); float yaw = MathF.Atan2(-d.X, -d.Y); q.Teleport(p, yaw); const float dt = 1 / 60f; float worst = 0, stretch = 0; int down = 0, steps = 0; string bone = "";
        for (int i = 0; i < 60 * 8; i++)
        {
            yaw += .25f * dt * MathF.Sin(i * .01f); p += Quadruped.Dir(yaw) * v * dt; q.At = p; q.Yaw = yaw; q.Speed = v; q.Update(dt); if (i < 30) continue;
            for (int k = 0; k < 4; k++)
            {
                if (q.Grounded(k) && !q.Fell[k]) { down++; worst = MathF.Max(worst, q.Slip[k]); } if (q.Fell[k]) steps++; int b = Bone.Leg(k);
                for (int j = 1; j < 4; j++) { float l = Vector3.Distance(q.Pos[b + j], q.Pos[b + j + 1]), l0 = Vector3.Distance(m.Joint[b + j], m.Joint[b + j + 1]); float e = MathF.Abs(l / l0 - 1); if (e > stretch) { stretch = e; bone = $"patte {k} os {j}"; } }
            }
            foreach (var x in q.Pos) Assert.True(Site.Finite(x));
        }
        Assert.True(steps > 12, $"{steps} pas seulement"); Assert.True(down > 200); Assert.True(worst < .03f, $"glissement de {worst:0.000} m/s"); Assert.True(stretch < .05f, $"{bone} étiré de {stretch * 100:0} %");
    }

    /// <summary>Quand l'image tombe à 12 par seconde, une tête qui change sans cesse de cible doit rester en place : une rotation invalide casserait la bête pour de bon.</summary>
    [Theory, InlineData("ecureuil"), InlineData("renardeau"), InlineData("chevrette")] public void Le_corps_tient_quand_l_image_ralentit(string name)
    {
        var r = Site.Of(Season.Spring).Relief; var q = new Quadruped(Model(name), GaitOf(name), r.Height, 5); var (p, d) = r.OnTrail(150); q.Teleport(p, 1); for (int i = 0; i < 400; i++) { q.Alert = i / 30 % 2; q.Sit = i / 40 % 2; q.Jerk = i / 25 % 2; q.Look = new(p.X + (i / 7 % 2 == 0 ? 9 : -9), 2, p.Y - 3); q.Update(i % 3 == 0 ? .08f : .05f); foreach (var x in q.Pos) Assert.True(Site.Finite(x), $"image {i}"); foreach (var x in q.Rot) Assert.True(MathF.Abs(x.Length() - 1) < .01f, $"rotation invalide à l'image {i}"); }
    }
    [Fact] public void Une_bete_arretee_ne_bouge_plus_les_pieds() { var r = Site.Of(Season.Spring).Relief; var q = new Quadruped(Model("chevrette"), Species4.Roe, r.Height, 3); var (p, d) = r.OnTrail(200); q.Teleport(p, 1); for (int i = 0; i < 120; i++) q.Update(1 / 60f); var f = Enumerable.Range(0, 4).Select(q.Foot).ToArray(); for (int i = 0; i < 240; i++) { q.Look = new(p.X + MathF.Sin(i * .02f) * 9, 2, p.Y - 9); q.Update(1 / 60f); } for (int k = 0; k < 4; k++) Assert.True(Vector3.Distance(f[k], q.Foot(k)) < .001f); }
}
