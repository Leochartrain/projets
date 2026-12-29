using System.Numerics;
using SousBois.Sim;
using Xunit;

/// <summary>L'écureuil : un corps qui épouse le tronc et la branche, des sauts sans à-coup, une fuite derrière le tronc.</summary>
public class SquirrelTests
{
    [Theory, InlineData(Season.Spring), InlineData(Season.Summer), InlineData(Season.Autumn), InlineData(Season.Winter)]
    public void Le_corps_reste_entier_et_hors_du_bois(Season s)
    {
        var f = Site.Of(s).Morning(41); const float dt = 1 / 60f; var l = f.Mammals.OfType<Squirrel>().ToList(); Assert.NotEmpty(l); var was = l.Select(_ => (Vector3?)null).ToArray(); var on = l.Select(q => q.On).ToArray(); float jump = 0, stretch = 0, deep = 0, torso = 0; string back = ""; string at = "", bone = "", wood = ""; int trunk = 0, limb = 0, air = 0;
        for (int i = 0; i < 60 * 100; i++)
        {
            f.Eye = l[i / 900 % l.Count].Pos + new Vector3(3, 1, 0); if (i is 1500 or 4200) foreach (var q in l) q.Mind.Alarm(1, q.Pos + new Vector3(6, 0, 2)); f.Step(dt); if (i < 30) continue; for (int k = 0; k < l.Count; k++)
            {
                var q = l[k]; if (q.Gone || Vector3.Distance(q.Pos, f.Eye) > 55) { was[k] = null; continue; } foreach (var p in q.Q.Pos) Assert.True(Site.Finite(p), $"{q.Skin} {q.On} {q.Doing}"); foreach (var r in q.Q.Rot) Assert.True(MathF.Abs(r.Length() - 1) < .01f, $"rotation invalide : {q.Skin} {q.On} {q.Doing}"); { var (x, y) = (q.Q.M.Joint[Bone.Chest], q.Q.M.Joint[Bone.Loin]); float e = MathF.Abs(Vector3.Distance(q.Q.Pos[Bone.Chest], q.Q.Pos[Bone.Loin]) / (Vector3.Distance(x, y) * q.Q.M.Scale) - 1); if (e > torso) { torso = e; back = $"{q.Skin} {q.On} {q.Doing}, à {q.Up:0.0} m"; } } var c = q.Q.Pos[Bone.Loin]; if (was[k] is { } w && Vector3.Distance(w, c) is var d && d > jump) { jump = d; at = $"{q.Skin} {on[k]} -> {q.On}, {q.Doing}, à {i * dt:0.0} s"; } was[k] = c; on[k] = q.On;
                if (q.On == Squirrel.Where.Air) { air++; continue; } if (q.On == Squirrel.Where.Trunk) trunk++; if (q.On == Squirrel.Where.Bough) limb++;
                for (int g = 0; g < 4; g++) { int b = Bone.Leg(g); for (int j = 1; j < 4; j++) { float a0 = Vector3.Distance(q.Q.M.Joint[b + j], q.Q.M.Joint[b + j + 1]) * q.Q.M.Scale, a = Vector3.Distance(q.Q.Pos[b + j], q.Q.Pos[b + j + 1]), e = MathF.Abs(a / a0 - 1); if (e > stretch) { stretch = e; bone = $"{q.Skin} {q.On} {q.Doing}, patte {g} os {j}"; } } }
                if (q.On == Squirrel.Where.Trunk && q.Tree is { } t) foreach (int b in new[] { Bone.Pelvis, Bone.Loin, Bone.Chest, Bone.Head }) { var p = q.Q.Pos[b]; float h = p.Y - t.T.Y; var x = t.Axis(h); var o = new Vector2(p.X - x.X, p.Z - x.Z); float into = t.Bark(h, MathF.Atan2(o.Y, o.X)) - o.Length(); if (into > deep) { deep = into; wood = $"{q.Skin} {q.Doing}, os {b}"; } }
            }
        }
        Assert.True(jump < .13f, $"{s} : le corps saute de {jump * 100:0} cm en une image ({at})"); Assert.True(stretch < .22f, $"{s} : os étiré de {stretch * 100:0} % ({bone})"); Assert.True(torso < .13f, $"{s} : dos étiré de {torso * 100:0} % ({back})"); Assert.True(deep < .004f, $"{s} : corps enfoncé de {deep * 1000:0} mm dans l'écorce ({wood})"); Assert.True(trunk + limb > 300, $"{s} : {trunk} images au tronc, {limb} sur une branche, {air} en l'air");
    }
    [Fact] public void Un_saut_relie_les_deux_surfaces()
    {
        var f = Site.Of(Season.Spring).Morning(41); int gaps = 0; foreach (var t in f.Canopy.Around(new(0, 0), 60).Take(60)) foreach (var g in f.Canopy.Gaps(f.Canopy.Of(t))) { gaps++; Assert.InRange(g.Length, .3f, Canopy.Far); } Assert.True(gaps > 10, $"{gaps} passages d'arbre en arbre");
        var a = new Vector3(0, 5, 0); var b = new Vector3(1.8f, 4.6f, .3f); var qa = Quaternion.CreateFromAxisAngle(Vector3.UnitY, .4f); var qb = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.4f); var h = new LeapHold(a, qa, b, qb, 4); h.U = 0; Assert.True(Vector3.Distance(h.Place, a) < 1e-4f); Assert.True(MathF.Abs(Quaternion.Dot(h.Frame(default), qa)) > .9999f); h.U = 1; Assert.True(Vector3.Distance(h.Place, b) < 1e-4f); Assert.True(MathF.Abs(Quaternion.Dot(h.Frame(default), qb)) > .9999f); Assert.InRange(h.Time, .3f, .7f);
    }
    /// <summary>Un marcheur sort du sentier et vient droit sur lui : il monte, met le tronc entre eux, puis reprend sa vie une fois seul.</summary>
    [Theory, InlineData(9), InlineData(23)] public void Il_se_cache_derriere_le_tronc_puis_se_calme(int seed)
    {
        var f = Site.Of(Season.Autumn).Morning(seed); const float dt = 1 / 30f; var m = f.Mammals.OfType<Squirrel>().First(); for (int i = 0; i < 9000 && m.On != Squirrel.Where.Ground; i++) f.Step(dt); Assert.Equal(Squirrel.Where.Ground, m.On); var from = m.P + new Vector2(26, 0); bool hid = false, behind = false; float up = 0; Vector2 at = from;
        for (float t = 0; t < 40; t += dt) { var to = m.P - at; float d = to.Length(), v = d > 7 ? 1.3f : 0; at += to / MathF.Max(d, .01f) * v * dt; f.Walker = new() { Present = true, P = new(at.X, f.Relief.Height(at.X, at.Y) + 1.65f, at.Y), Speed = v, Noise = f.StepNoise(at, v, false), Still = v > 0 ? 0 : 5 }; f.Eye = f.Walker.P; f.Step(dt); if (m.Hidden) { hid = true; up = MathF.Max(up, m.Up); if (m.On == Squirrel.Where.Trunk && m.Tree is { } tr) { var o = Vector3.Normalize(m.Pos - tr.Axis(m.Pos.Y - tr.T.Y)); behind |= Vector2.Dot(new(o.X, o.Z), Vector2.Normalize(at - tr.At)) < -.5f; } } }
        Assert.True(hid, $"pas caché : {m.On}, {m.Doing}, peur {m.Mind.Arousal:0.00}"); Assert.True(up > 2, $"monté à {up:0.0} m seulement"); Assert.True(behind, "resté du côté du marcheur"); f.Walker = default; for (float t = 0; t < 240 && m.Hidden; t += dt) f.Step(dt); Assert.False(m.Hidden, "toujours caché quatre minutes après");
    }
    [Fact] public void Les_ecureuils_suivent_les_saisons()
    {
        (int, int, int) N(Season s) { var l = Site.Of(s).Morning(5).Mammals; return (l.Count(m => m.Skin == "ecureuil"), l.Count(m => m.Skin == "ecureuil_hiver"), l.Count(m => m.Skin == "ecureuillon")); }
        Assert.Equal((1, 0, 3), N(Season.Spring)); Assert.Equal((1, 0, 0), N(Season.Summer)); Assert.Equal((0, 2, 0), N(Season.Autumn)); Assert.Equal((0, 3, 0), N(Season.Winter));
    }
    [Fact] public void Les_petits_se_poursuivent_et_rentrent_au_nid_quand_l_un_a_peur()
    {
        var f = Site.Of(Season.Spring).Morning(5); var k = f.Litter!; int chase = 0; const float dt = 1 / 30f; for (int i = 0; i < 30 * 240; i++) { f.Eye = k.Nest.P; f.Step(dt); var go = k.Kits.Where(q => !q.Gone && q.Speed > .6f).ToList(); if (go.Count > 1 && go.Any(a => go.Any(b => a != b && Vector3.Distance(a.Pos, b.Pos) < 1.2f))) chase++; } Assert.True(chase > 150, $"{chase * dt:0} s de poursuite en quatre minutes");
        k.Alarm(); for (int i = 0; i < 30 * 20; i++) f.Step(dt); Assert.True(k.Kits.Count(q => q.Gone) >= 2, $"{k.Kits.Count(q => q.Gone)} petits au nid : {string.Join(", ", k.Kits.Select(q => q.Doing))}"); for (int i = 0; i < 30 * 400; i++) f.Step(dt); Assert.True(k.Kits.Count(q => !q.Gone) >= 1, "aucun petit n'est ressorti");
    }
}
