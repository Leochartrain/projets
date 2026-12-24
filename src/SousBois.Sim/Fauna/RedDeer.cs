using System.Numerics;
namespace SousBois.Sim;

/// <summary>Cerf au brame : il garde sa place et ses biches, marche peu, mange à peine, et rée debout ou couché. Le museau se lève, le cou se tend, puis vient la voix.
/// Un bruit encore lointain le fait répondre plus vite, comme à un rival ; plus près, il se tait, regarde, puis emmène la harde.</summary>
public sealed class Stag : Mammal
{
    public static readonly Senses S = new(52, 150, 80, 130, Trail: .50f); enum A { Stand, Bell, Walk, Court, Rest, Watch, Leave, Flee } A _a = A.Stand, _back = A.Stand; float _t, _gap, _said = 99; bool _sent; Phrase? _say; Roe? _hind; readonly Vector2 _home; readonly Voice? _voice; public readonly List<Roe> Hinds = [];
    public override string? Speaks => "cerf";
    public Stag(Fauna f, BeastModel m, Vector2 home, int seed) : base(f, "cerf", m, Species4.Stag, S, home, seed, seed) { _home = home; _voice = f.Bank.Lend("cerf", "cri"); _t = Rnd(10, 40); _gap = Rnd(12, 45); Accel = 1.2f; Wide = .5f; Turn = 1.9f; }
    protected override void OnCry(Cry c) { float d = Vector3.Distance(c.P, Pos); if (c.Call == "fuite" && d < 60) { Mind.Alarm(.75f, c.P); Hear(c.P, 5); } else if (c.Call == "alarme" && d < 45) { Mind.Alarm(.34f, c.P); Hear(c.P, 4); } }
    protected override void Think(float dt)
    {
        _t -= dt; _gap -= dt; Listening(dt); var mood = Mind.Mood; float far = F.Walker.Present ? Vector3.Distance(F.Walker.P, Pos) : 999; if (mood is Mood.Vigilant && far > 48) _gap -= dt * 2; Q.Breath = MathF.Max(.24f, Q.Breath - dt * .012f);
        if (mood == Mood.Flee && _a != A.Flee) { Quiet(); _a = A.Flee; Mind.Fled(Pos, F.T); Go(To(2, 60, 105), Rnd(7.5f, 9), 4); Q.Breath = 1.3f; F.Emit(this, "cerf", "fuite", Pos, .9f); }
        else if (mood == Mood.Avoid && _a is not (A.Flee or A.Leave)) { Quiet(); _a = A.Leave; Go(To(1, 30, 55), 2.1f, 1.5f); }
        else if (mood == Mood.Alert && _a is not (A.Flee or A.Leave or A.Watch)) { if (_a != A.Bell || _said < 0) { Quiet(); _a = A.Watch; _t = Rnd(8, 18); Halt(); } }
        bool sing = _voice != null && _gap <= 0 && mood <= Mood.Vigilant;
        switch (_a)
        {
            case A.Flee: Doing = "fuite"; Pose(0, 1); Watch(null); if (!Moving) { _a = A.Watch; _t = Rnd(30, 70); } break;
            case A.Leave: Doing = "évitement"; Pose(0, .7f); Watch(_t % 5 < 1.6f ? Mind.Threat : null); if (!Moving) { _a = A.Watch; _t = Rnd(20, 45); } break;
            case A.Watch: Doing = "vigilance"; Pose(0, 1); Watch(Mind.Danger > .1f || Mind.Arousal > .35f ? Mind.Threat + new Vector3(0, .8f, 0) : null); if (Mind.Arousal < .3f) Scan(dt, 2.5f); if (_t <= 0 && mood <= Mood.Vigilant) { _a = A.Walk; _t = Rnd(20, 60); _gap = Rnd(10, 40); Go(Around(_home, 2, 9), 1.2f, 1.2f); } break;
            case A.Stand: Doing = "garde ses biches"; Pose(0, .12f); Scan(dt, 2.8f); if (sing) Bell(A.Stand); else if (_t <= 0) Next(); break;
            case A.Walk: Doing = "marche"; Pose(0, 0); Scan(dt, 3.5f); if (sing && Speed < 1.5f) { Halt(); Bell(A.Stand); } else if (!Moving || _t < -30) { _a = A.Stand; _t = Rnd(12, 45); } break;
            case A.Court: Doing = "suit une biche"; Pose(0, 0); Q.Bell = .38f; if (_hind is { } h) { Watch(h.Pos + new Vector3(0, .8f, 0)); if (Dist(h.P) > 3.4f) Go(h.P - Quadruped.Dir(h.Yaw) * 2.2f, MathF.Min(1.7f, .8f + Dist(h.P) * .08f), 1.4f); } if (_t <= 0) { Q.Bell = 0; _a = A.Stand; _t = Rnd(10, 30); _gap = MathF.Min(_gap, Rnd(2, 10)); } break;
            case A.Rest: Doing = "couché"; Pose(1, 0); Scan(dt, 5); Q.Chew = Clock % 50 < 24; if (sing) Bell(A.Rest); else if (_t <= 0) { _a = A.Stand; _t = Rnd(15, 40); } break;
            case A.Bell:
                Doing = "brame"; Pose(_back == A.Rest ? 1 : 0, 0); Q.Chew = false; Watch(null); _said += dt; Q.Bell = _said < (_say?.Length ?? 0) + .25f ? 1 : 0; Q.Mouth = _say?.Open(_said) is > .02f and var o ? .35f + .65f * o : 0;
                if (_said >= 0 && !_sent) { _sent = true; Q.Breath = .5f; F.Emit(this, "cerf", "brame", Muzzle, 1, _say); } if (_said > (_say?.Length ?? 0) + 1.3f) { Q.Bell = Q.Mouth = 0; _a = _back; _t = MathF.Max(_t, Rnd(6, 20)); } break;
        }
    }
    /// <summary>Le refuge de la harde, ou le sien s'il est seul.</summary>
    Vector2 To(int level, float min, float max) { Vector2 Pick() => Refuge(Mind.Threat, min, max); return Hinds.Count > 0 ? Around(Hinds[0].Herd.Rally(F.T, P, level, Pick), 3, 8) : Pick(); }
    void Bell(A back) { _say = _voice!.Next("cri", R); _back = back; _a = A.Bell; _said = -1.15f; _sent = false; _gap = (_say?.Length ?? 5) + (R.NextSingle() < .3f ? Rnd(4, 9) : Rnd(24, 85)); }
    void Next() { float r = R.NextSingle(); if (r < .30f && Hinds.Count > 0) { _hind = Hinds[R.Next(Hinds.Count)]; _a = A.Court; _t = Rnd(12, 28); } else if (r < .62f) { _a = A.Walk; _t = Rnd(12, 30); var c = Hinds.Count > 0 ? Hinds[0].P : _home; Go(Around(Vector2.Lerp(c, _home, .4f), 5, 15), Rnd(1.0f, 1.35f), 1.2f); } else if (r < .78f) { Halt(); _a = A.Rest; _t = Rnd(120, 320); } else _t = Rnd(15, 45); }
    void Quiet() { if (_a == A.Bell && _sent) F.Hush(this); Q.Bell = Q.Mouth = 0; _gap = Rnd(40, 90); }
    void Pose(float lie, float alert) { Q.Graze = 0; Q.Lie = lie; Q.Alert = alert; if (lie == 0) Q.Chew = false; }
}
