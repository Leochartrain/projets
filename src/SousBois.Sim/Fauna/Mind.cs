using System.Numerics;
namespace SousBois.Sim;

/// <summary>Le promeneur tel que les bêtes le perçoivent.</summary>
public struct Walker { public Vector3 P; public float Speed; public bool Low; /* 1 : sur le sentier, là où les bêtes ont l'habitude des marcheurs */ public float OnTrail; /* bruit des pas, de 0 à 1 */ public float Noise; /* secondes sans bouger */ public float Still; public bool Present; /* 0 : il marche, 1 : il court */ public readonly float Rush => Present ? Relief.Smoothstep(1.9f, 3f, Speed) : 0; }
/// <summary>Un cri ou un bruit dans la forêt : qui, où, et ce qu'il signifie.</summary>
public readonly record struct Cry(object Who, string Kind, string Call, Vector3 P, float Loud, Phrase? Say = null);
/// <summary>Degrés de réaction, du repos à la fuite.</summary>
public enum Mood { Calm, Vigilant, Alert, Avoid, Flee }
/// <summary>Ce qu'une espèce perçoit : distances en mètres.</summary>
/// <param name="Trail">Habitude des marcheurs qui restent sur le sentier : le cerf les ignore presque, mais fuit toujours celui qui en sort (Kellerwald-Edersee, 2018).</param>
public sealed record Senses(float Flight, float Sight, float Hearing, float Smell, float Calm = 45, float Recover = 160, float Trail = 0);

/// <summary>Vigilance d'une bête : monte d'un coup, redescend lentement, retient les lieux dérangés et s'habitue à une présence immobile.</summary>
public sealed class Mind(Senses s)
{
    public readonly Senses S = s; public float Arousal, Habit, SinceFlight = 1e6f; public Vector3 Threat; public float Danger; readonly List<(Vector3 P, float T)> _bad = [];
    public Mood Mood => Arousal > .88f ? Mood.Flee : Arousal > .66f ? Mood.Avoid : Arousal > .42f ? Mood.Alert : Arousal > .2f ? Mood.Vigilant : Mood.Calm;
    public void Sense(Fauna f, Vector3 me, float dt)
    {
        SinceFlight += dt; var w = f.Walker; float d = 0; if (w.Present)
        {
            var to = w.P - me; float l = to.Length(); float still = Relief.Smoothstep(20, 240, w.Still), used = 1 - S.Trail * w.OnTrail * (w.Speed < 2 ? 1 : .3f), flight = S.Flight * used * (1 + 1.2f * w.Rush), move = w.Speed > .15f ? .72f + .28f * Relief.Smoothstep(1.2f, 3, w.Speed) : .62f - .38f * still; if (w.Low) move *= .72f; move *= 1 - .45f * Habit;
            float seen = l < S.Sight ? f.Free(me, w.P) * f.Cover.Through(me, w.P) : 0; float see = l < S.Sight ? MathF.Min(1, seen * 2.2f) * Relief.Smoothstep(flight * 2.6f, flight * .75f, l) * move * 1.25f : 0;
            float ear = S.Hearing * (.12f + w.Noise), hear = Relief.Smoothstep(ear, ear * .25f, l) * (.35f + .65f * w.Noise) * (1 - .4f * Habit) * (w.Noise > .02f ? 1 : 0); float smell = 0; if (S.Smell > 0) { var g = f.Wind; float along = -(to.X * g.X + to.Z * g.Y), side = MathF.Abs(to.X * g.Y - to.Z * g.X); smell = along > 0 ? Relief.Smoothstep(S.Smell, S.Smell * .3f, l) * MathF.Exp(-side * side / (2 * MathF.Pow(3 + along * .22f, 2))) * .8f : 0; }
            d = MathF.Max(see, MathF.Max(hear * (.8f + .3f * w.Rush), smell) * used); if (d > .15f) Threat = w.P; if (d > .1f && w.Still > 60 && l < 40) Habit = MathF.Min(1, Habit + dt / 420);
        }
        foreach (var (p, t) in _bad) if (f.T - t < 1200 && Vector3.Distance(p, me) < 14) d = MathF.Max(d, .22f); Danger = d;
        if (d > Arousal) Arousal += (d - Arousal) * (1 - MathF.Exp(-dt * 2.6f)); else Arousal = MathF.Max(d, Arousal - dt / (SinceFlight < 400 ? S.Recover : S.Calm));
    }
    /// <summary>Alarme entendue d'un voisin, ou dérangement direct.</summary>
    public void Alarm(float level, Vector3 from) { if (level > Arousal) { Arousal = MathF.Min(level, 1.2f); Threat = from; } }
    public void Fled(Vector3 at, float t) { if (SinceFlight > 5) { _bad.Add((at, t)); if (_bad.Count > 12) _bad.RemoveAt(0); } SinceFlight = 0; }
}
