using System.Numerics;
namespace SousBois.Sim;

/// <summary>Une harde fuit vers un même refuge : le premier inquiet donne la direction, les autres le suivent.</summary>
public sealed class Herd
{
    Vector2 _to; float _t = -99; int _level;
    public Vector2 Rally(float now, Vector2 me, int level, Func<Vector2> pick) { if (now - _t > 14 || level > _level || Vector2.Distance(_to, me) < 12) { _to = pick(); _t = now; _level = level; } return _to; }
}

/// <summary>Chevrette ou brocard : brouter en marchant, relever la tête, ruminer couché ; la chevrette allaite son faon deux ou trois fois dans la matinée.</summary>
public sealed class Roe : Mammal
{
    public static readonly Senses S = new(32, 110, 62, 95, Trail: .36f); static readonly Senses SR = new(46, 140, 78, 120, Trail: .50f); public Fawn? Young; public readonly Vector2 Home; readonly bool _buck;
    /// <summary>Biche : la meneuse choisit, les autres restent près d'elle et fuient avec elle.</summary>
    public readonly Roe? Lead; public readonly Herd Herd; public readonly bool Red; Vector2 Base => Lead is { } l ? l.P : Home;
    enum A { Graze, Move, Rest, Nurse, Rub, Watch, Leave, Flee } A _a = A.Graze; float _t, _head, _bite, _nurse; Vector2 _spot;
    public Roe(Fauna f, BeastModel m, bool buck, Vector2 home, int seed, Roe? lead = null, bool red = false) : base(f, red ? "biche" : buck ? "brocard" : "chevrette", m, red ? Species4.Hind : Species4.Roe, red ? SR : S, home, seed, seed) { Lead = lead; Herd = lead?.Herd ?? new(); Red = red; if (red) { Wide = .36f; Turn = 2.1f; } _buck = buck; Home = home; _t = Rnd(30, 90); _nurse = Rnd(150, 420); _spot = home; Accel = 1.4f; }
    protected override void OnCry(Cry c)
    {
        float d = Vector3.Distance(c.P, Pos); if (c.Call == "alarme" && d < 55) { Mind.Alarm(.46f, c.P); Hear(c.P, 6); } else if (c.Call == "fuite" && d < 70) { Mind.Alarm(Red && c.Kind == "cerf" ? .93f : .7f, c.P); Hear(c.P, 5); } else if (d < 25 && R.NextSingle() < .3f) Hear(c.P, 2);
    }
    protected override void Think(float dt)
    {
        _t -= dt; _nurse -= dt; Listening(dt); var mood = Mind.Mood; Q.Breath = _a == A.Flee ? 1.3f : MathF.Max(.28f, Q.Breath - dt * .01f);
        if (mood == Mood.Flee && _a != A.Flee) { _a = A.Flee; _t = Rnd(5, 9); Mind.Fled(Pos, F.T); { var to = Herd.Rally(F.T, P, 2, () => Refuge(Mind.Threat, 55, 95)); Go(Red ? Around(to, 1.5f, 7) : to, Rnd(7.5f, 9.5f), 3); } Q.Breath = 1.6f; F.Emit(this, Red ? "cerf" : "chevreuil", "fuite", Pos, .7f); }
        else if (mood == Mood.Avoid && _a is not (A.Flee or A.Leave)) { _a = A.Leave; _t = Rnd(8, 14); var to = Herd.Rally(F.T, P, 1, () => Refuge(Mind.Threat, 25, 45)); Go(Red ? Around(to, 1.5f, 6) : to, 1.7f, 1); }
        else if (mood is Mood.Alert or Mood.Vigilant && _a is not (A.Flee or A.Leave or A.Watch)) { _a = A.Watch; _t = Rnd(6, 16); Halt(); }
        switch (_a)
        {
            case A.Flee: Doing = "fuite"; Pose(0, 0, 1); Watch(null); if (!Moving) { _a = A.Watch; _t = Rnd(25, 60); } break;
            case A.Leave: Doing = "évitement"; Pose(0, 0, .8f); Watch(_t % 4 < 1.6f ? Mind.Threat : null); if (!Moving) { _a = A.Watch; _t = Rnd(15, 30); } break;
            case A.Watch: Doing = "vigilance"; Pose(0, 0, 1); Watch(Mind.Danger > .12f || Mind.Arousal > .4f ? Mind.Threat + new Vector3(0, .6f, 0) : null); if (Mind.Danger > .12f || Mind.Arousal > .4f) { if (_t < 3) Face(new(Mind.Threat.X, Mind.Threat.Z), .8f, dt); } else Scan(dt, 2); if (_t <= 0 && mood == Mood.Calm) { _a = A.Graze; _t = Rnd(40, 120); _spot = Around(P, 3, 9); } break;
            case A.Graze:
                Doing = "broute"; _head -= dt; _bite -= dt; bool up = _head < 0; if (_head < -Rnd(2.5f, 7)) _head = Rnd(9, 24); Pose(up ? 0 : 1, 0, 0); Q.Chew = true; if (up) Scan(dt, 1.6f); else { Watch(null); if (_bite <= 0) { _bite = Rnd(5, 12); Go(Around(P + Quadruped.Dir(Yaw) * .8f, .3f, 1.3f), .42f, .1f); } }
                if (!_buck && _nurse <= 0 && Young is { Gone: false } y && F.Season == Season.Spring) { _a = A.Nurse; _t = 260; Q.Chew = false; }
                else if (Lead != null && Dist(Lead.P) > 15) { _a = A.Move; _t = Rnd(10, 20); Q.Chew = false; Go(Around(Lead.P, 3, 8), Dist(Lead.P) > 30 ? 2.4f : 1.25f, 1); }
                else if (_t <= 0) { float r = R.NextSingle(); if (r < .22f) { _a = A.Rest; _t = Rnd(240, 620); Halt(); } else if (_buck && r < .55f) { _a = A.Rub; _t = Rnd(7, 14); Go(F.Trunk(P, 25), .9f, .75f); } else { _a = A.Move; _t = Rnd(12, 40); Go(Lead != null ? Around(Base, 3, 11) : Around(Home, 4, Red ? 22 : _buck ? 60 : 34), Rnd(.8f, 1.2f), 1); } }
                break;
            case A.Move: Doing = "marche"; Pose(0, 0, .15f); Q.Chew = false; Scan(dt, 3); if (!Moving || _t < -20) { _a = A.Graze; _t = Rnd(60, 190); } break;
            case A.Rub: Doing = "marque"; if (Moving) { Pose(0, 0, .1f); if (_t < -25) { _a = A.Graze; _t = 60; Halt(); } } else { Pose(.42f + .10f * MathF.Sin(Clock * 5), 0, 0); Watch(null); if (_t <= 0) { _a = A.Graze; _t = Rnd(60, 140); } } break;
            case A.Rest: Doing = "rumine"; Pose(0, 1, 0); Q.Chew = Clock % 55 < 46; Scan(dt, 5); if (_t <= 0) { _a = A.Graze; _t = Rnd(80, 200); } break;
            case A.Nurse:
                var fawn = Young!; Doing = "allaite"; Pose(0, 0, .1f); if (_t > 40 && Dist(fawn.P) > 2.3f && !fawn.Suckling) { if (!Moving) Go(fawn.P + Vector2.Normalize(P - fawn.P) * 1.7f, 1.1f, .4f); Scan(dt, 2.2f); }
                else if (!fawn.Suckling && _t > 40) { Halt(); Watch(fawn.Pos + new Vector3(0, .35f, 0)); fawn.Call(this); if (_t > 95) _t = 95; } else if (_t > 0) { Halt(); Watch(fawn.Pos + new Vector3(0, .3f, 0)); Pose(.10f + .05f * MathF.Sin(Clock * 2.2f), 0, 0); if (_t < 12) fawn.Weaned(); } else { fawn.Weaned(); _nurse = Rnd(700, 1300); _a = A.Move; _t = Rnd(15, 35); Go(Around(Home, 4, 30), 1.0f, 1); }
                break;
        }
    }
    void Pose(float graze, float lie, float alert) { Q.Graze = graze; Q.Lie = lie; Q.Alert = alert; if (graze == 0 && _a is not (A.Rest or A.Graze)) Q.Chew = false; }
}

/// <summary>Le faon. Au printemps il reste tapi, tête au sol si on approche, et se lève pour téter ; en été il suit sa mère et joue.</summary>
public sealed class Fawn : Mammal
{
    public readonly Roe Mother; public bool Suckling; bool _called; public Vector2 Bed; float _t, _look; bool _play; readonly bool _follows; float _phase;
    public Fawn(Fauna f, BeastModel m, Roe mother, Vector2 bed, bool follows, int seed) : base(f, mother.Red ? "faon_biche" : "faon", m, Species4.Fawn, new(follows ? 26 : 1.1f, 60, follows ? 45 : 10, follows ? 60 : 0, Trail: follows ? .4f : 0), bed, seed, seed) { Mother = mother; mother.Young = this; Bed = bed; _follows = follows; Accel = 2; Wide = .16f; if (!follows) { Q.Lie = 1; Q.Curl = 1; Q.Teleport(bed, Yaw); } }
    public void Call(Roe m) { if (!_called) { _called = true; _t = Rnd(1.5f, 4); } } public void Weaned() { if (_called || Suckling) { Suckling = _called = false; _t = Rnd(4, 9); _play = R.NextSingle() < .6f; } }
    protected override void Think(float dt)
    {
        _t -= dt; Listening(dt); _phase += dt; Q.Crouch = 0; Q.Chew = false; float threat = Vector3.Distance(F.Walker.P, Pos); bool close = F.Walker.Present && threat < 11 && !Suckling;
        if (_follows) { Follow(dt); return; }
        if (Mind.Mood == Mood.Flee && F.Walker.Present && threat < 2) { Suckling = _called = false; Mind.Fled(Pos, F.T); Q.Lie = 0; Q.Curl = 0; Doing = "fuite"; Bed = Refuge(F.Walker.P, 12, 22); Go(Bed, 5, .5f); return; }
        if (_called && !close)
        {
            Q.Curl = 0; Q.Lie = 0; Q.Alert = .4f; if (_t > 0) { Doing = "se lève"; Watch(Mother.EyeAt); return; } var side = Quadruped.Dir(Mother.Yaw); var right = new Vector2(-side.Y, side.X); var at = Mother.P - side * .02f + right * .36f; if (Dist(at) > .16f && !Suckling) { Doing = "rejoint sa mère"; if (Q.Lie < .1f) Go(at, .9f, .1f); Watch(Mother.Pos + new Vector3(0, .45f, 0)); return; }
            if (!Suckling) { Halt(); Suckling = true; } Doing = "tète"; Halt(); var udder = Mother.P - side * .20f; Face(udder, 2.5f, dt); Q.Alert = 0; Watch(new(udder.X, Pos.Y + .42f, udder.Y)); Q.Crouch = .35f + .35f * MathF.Max(0, MathF.Sin(_phase * 5.2f)) * MathF.Max(0, MathF.Sin(_phase * .9f)); return;
        }
        if (Dist(Bed) > .45f && !Suckling) { if (_play && _t > 0) { Doing = "gambade"; if (!Moving) Go(Around(Mother.P, 1.2f, 4), Rnd(2.2f, 4), .4f); Q.Alert = .5f; return; } Doing = "regagne son gîte"; if (!Moving) Go(Bed, .8f, .15f); Watch(null); return; }
        Halt(); Doing = close ? "tapi, immobile" : "couché"; Q.Lie = 1; Q.Alert = 0; Q.Curl = 1; Q.Breath = close ? .16f : .42f; if (close) { Watch(null); Ears(null); Q.Alert = -.2f; } else { _look -= dt; if (_look < 0) { _look = Rnd(4, 14); if (R.NextSingle() < .45f) Q.Curl = .4f; } if (_look % 9 < 4 && _look < 9) { Q.Curl = .5f; Scan(dt, 2); } else Watch(null); }
    }
    void Follow(float dt)
    {
        Q.Lie = 0; Q.Curl = 0; var m = Mother; float d = Dist(m.P); bool run = m.Speed > 2.5f; if (run) { Doing = "fuit avec sa mère"; Go(m.P - Quadruped.Dir(m.Yaw) * 2.5f, MathF.Max(4, m.Speed * 1.02f), 1); Q.Graze = 0; Q.Alert = 1; return; }
        if (m.Doing == "rumine" && d < 3.5f && !Moving) { Doing = "couché"; Q.Lie = 1; Scan(dt, 4); return; } if (Mind.Arousal > .3f || m.Doing == "vigilance") { Halt(); Doing = "vigilance"; Q.Graze = 0; Q.Alert = 1; Watch(m.Mind.Danger > .1f ? m.Mind.Threat : m.EyeAt); return; }
        Q.Alert = 0; if (d > 7 && !Moving) { Go(Around(m.P, 1.5f, 3), d > 14 ? 2.6f : 1.1f, .5f); Q.Graze = 0; } else if (_t <= 0) { _t = Rnd(6, 20); if (R.NextSingle() < .22f) { _play = true; Go(Around(m.P, 3, 9), Rnd(3.5f, 5.5f), .6f); } else { _play = false; Go(Around(P, .4f, 2), .5f, .2f); } } Doing = Moving && _play ? "gambade" : Moving ? "marche" : "broute"; Q.Graze = Moving && Speed > .7f || _t % 9 < 2.5f ? 0 : 1; Q.Chew = Q.Graze > 0; if (Q.Graze == 0) Scan(dt); else Watch(null);
    }
}

/// <summary>Terrier de renard : l'entrée, et la famille qui y rentre à la moindre alerte.</summary>
public sealed class Den
{
    public Vector2 P; public float Yaw; public Vector2 Mouth; public List<Cub> Cubs = []; public Vixen? Mother;
    /// <summary>Rythme de la portée : temps de jeu restant s'il est positif, de sommeil sous terre s'il est négatif (secondes).</summary>
    public float Play = 400;
    public void Tick(float dt, Func<float, float, float> rnd) { if (Play > 0) { Play -= dt; if (Play <= 0) Play = -rnd(480, 1080); } else { Play += dt; if (Play >= 0) Play = rnd(300, 720); } }
}

/// <summary>Renarde : chasse au loin presque toute la matinée, revient ravitailler ses petits quelques minutes, veille, se toilette et repart à couvert ; son glapissement renvoie les petits sous terre.</summary>
public sealed class Vixen : Mammal
{
    public static readonly Senses S = new(30, 100, 66, 110, 60, 220, .34f); readonly Den _d; int _left; float _next = 60; readonly Voice? _voice;
    /// <summary>En janvier, saison du rut, le renard aboie par courtes séries.</summary>
    public override string? Speaks => F.Season == Season.Winter ? "renard" : null;
    enum A { Guard, Groom, Hunt, Return, Alert, Slip } A _a = A.Guard; float _t; Vector2 _seat; float _bark;
    public Vixen(Fauna f, BeastModel m, Den d, int seed) : base(f, "renarde", m, Species4.Fox, S, d.P, seed, seed) { _d = d; if (f.Season == Season.Winter) _voice = f.Bank.Lend("renard", "alarme"); _next = Rnd(30, 150); d.Mother = this; d.Play = R.NextSingle() < .55f ? -Rnd(60, 900) : Rnd(60, 700); _seat = Around(d.P, 2.2f, 4.5f); P = _seat; Yaw = YawTo(d.P - P); Q.Teleport(P, Yaw); _t = Rnd(40, 120); Accel = 2.2f; Wide = .18f; Turn = 3.4f; if (f.Season == Season.Spring ? R.NextSingle() < .88f : R.NextSingle() < .7f) { Gone = true; _hide = Hidden(); P = _hide; _t = f.Season == Season.Spring ? Rnd(180, 1100) : Rnd(150, 420); } }
    /// <summary>Un coin d'où l'on part et revient sans être vu du sentier.</summary>
    Vector2 Hidden() { var best = Around(_d.P, 34, 60); float low = 9; for (int k = 0; k < 12; k++) { var p = Around(_d.P, 34, 60); var m = (p + _d.P) * .5f; float v = F.Vista.At(p) + F.Vista.At(m) + MathF.Max(0, 34 - F.Relief.TrailAt(p.X, p.Y)) * .05f + MathF.Max(0, 20 - F.Relief.TrailAt(m.X, m.Y)) * .05f; if (v < low) (best, low) = (p, v); } return best; }
    protected override void OnCry(Cry c) { float d = Vector3.Distance(c.P, Pos); if (c.Call == "alarme" && d < 40) { Mind.Alarm(.45f, c.P); Hear(c.P, 5); } else if (d < 20) Hear(c.P, 1.5f); }
    protected override void Think(float dt)
    {
        _t -= dt; _bark -= dt; Listening(dt); var mood = Mind.Mood; if (_voice != null && !Gone && mood <= Mood.Vigilant && (_next -= dt) <= 0) { if (_left == 0) _left = R.Next(3, 7); var p = _voice.Next("alarme", R); Doing = "aboie"; F.Emit(this, "renard", "aboiement", Muzzle, .8f, p); _next = --_left > 0 ? Rnd(2.2f, 5) : Rnd(200, 520); }
        if (Gone) { if (_t <= 0) { Gone = false; P = _hide; _a = A.Return; Go(_seat, 1.9f, .5f); } return; }
        if (mood >= Mood.Alert && _a is not (A.Alert or A.Slip)) { bool home = Dist(_d.P) < 14; _a = mood >= Mood.Avoid ? A.Slip : A.Alert; _t = Rnd(8, 18); Halt(); if (home && _bark <= 0) { _bark = 14; F.Emit(this, "renard", "alarme", EyeAt, .8f); foreach (var c in _d.Cubs) c.Alarm(); } if (_a == A.Slip) Go(Refuge(Mind.Threat, 30, 55), mood == Mood.Flee ? 8 : 3, 2); }
        switch (_a)
        {
            case A.Alert: Doing = "vigilance"; Pose(0, 0, 1); Watch(Mind.Threat + new Vector3(0, .5f, 0)); if (mood >= Mood.Avoid) { _a = A.Slip; Go(Refuge(Mind.Threat, 30, 55), 4, 2); } else if (_t <= 0 && mood < Mood.Alert) { _a = A.Return; Go(_seat, 1.6f, .5f); } break;
            case A.Slip: Doing = "s'éclipse"; Pose(0, 0, .5f); Watch(null); if (!Moving) { Pose(0, 0, 1); Doing = "observe de loin"; Watch(Mind.Threat); if (mood == Mood.Calm) { _a = A.Return; Go(_seat, 1.7f, .5f); } } break;
            case A.Guard: Doing = "veille"; Pose(0, 1, .2f); Scan(dt, 3); if (_t <= 0) { float r = R.NextSingle(); if (r < .25f) { _a = A.Groom; _t = Rnd(15, 45); } else if (r < (F.Season == Season.Spring ? .92f : .72f)) { _a = A.Hunt; _t = Rnd(30, 60); Go(Hidden(), 1.8f, 1); } else _t = Rnd(40, 120); } break;
            case A.Groom: Doing = "se toilette"; Pose(0, 1, 0); { var s = Quadruped.Dir(Yaw + 2.5f); Watch(Pos + new Vector3(s.X * .4f, .12f + .05f * MathF.Sin(Clock * 6), s.Y * .4f)); } if (_t <= 0) { _a = A.Guard; _t = Rnd(30, 90); } break;
            case A.Hunt: Doing = "part chasser"; Pose(0, 0, 0); Scan(dt, 3); if (!Moving) { if (F.Unseen(Pos)) { Gone = true; _hide = P; _t = F.Season == Season.Spring ? Rnd(600, 1500) : Rnd(260, 700); } else Go(Around(P, 15, 30), 1.8f, 1); } break;
            case A.Return: Doing = "revient"; Pose(0, 0, 0); Watch(_d.Cubs.Count > 0 ? _d.Cubs[0].Pos : null); if (!Moving) { if (Dist(_seat) > 2) Go(_seat, 1.6f, .5f); else { _a = A.Guard; _t = Rnd(60, 160); _d.Play = MathF.Max(_d.Play, 150); /* son retour les fait sortir */ foreach (var c in _d.Cubs) c.Greet(this); } } break;
        }
    }
    Vector2 _hide; void Pose(float g, float l, float a) { Q.Graze = g; Q.Lie = l; Q.Alert = a; }
}

/// <summary>Renardeau de six semaines : poursuites, bonds, luttes, siestes, et le terrier au premier cri de la mère.</summary>
public sealed class Cub : Mammal
{
    readonly Den _d; enum A { Under, Out, Explore, Chase, Stalk, Pounce, Wrestle, Nap, Dive, Follow, Bed } A _a; float _t; Cub? _mate; Vixen? _ma; float _yaw0;
    public Cub(Fauna f, BeastModel m, Den d, int seed) : base(f, "renardeau", m, Species4.Cub, new(12, 45, 24, 18, 40, 200, .30f), d.P, seed, seed) { _d = d; d.Cubs.Add(this); Accel = 5; Turn = 6; Wide = .1f; bool under = d.Play < 0 || R.NextSingle() < .2f; if (under) { _a = A.Under; Gone = true; _t = Rnd(4, 40); } else { P = Around(d.P, .8f, 3); _a = A.Explore; _t = Rnd(3, 12); Q.Teleport(P, Yaw); } }
    public void Alarm() { if (!Gone && _a != A.Dive) { _a = A.Dive; _t = R.NextSingle() * .5f; } } public void Greet(Vixen v) { if (Gone) { if (Mind.Arousal < .2f) _t = Rnd(1, 9); } else if (_a is not A.Dive) { _a = A.Follow; _ma = v; _t = Rnd(8, 20); } }
    protected override void OnCry(Cry c) { if (c.Call == "alarme" && Vector3.Distance(c.P, Pos) < 14) { Mind.Alarm(.4f, c.P); Hear(c.P, 3); } }
    protected override void Think(float dt)
    {
        _t -= dt; Listening(dt); if (_d.Cubs[0] == this) _d.Tick(dt, Rnd); Q.Leap = 0; Q.Crouch = 0; Q.Graze = 0; Q.Lie = 0; Q.Curl = 0; Q.Alert = 0; Q.Breath = .7f; if (Gone) { if (_t <= 0 && _d.Play > 0 && Mind.Arousal < .2f && _d.Cubs.All(c => c == this || !c.Gone || c._t > _t - 3)) { Gone = false; P = _d.Mouth; Yaw = _d.Yaw; _a = A.Out; _t = Rnd(2, 6); Q.Teleport(P, Yaw); Go(_d.P + Quadruped.Dir(_d.Yaw) * Rnd(.5f, 1.2f), .4f, .15f); } return; }
        if (_d.Play < 0 && _a is A.Explore or A.Nap or A.Out) { _a = A.Bed; _t = 40; }
        if (Mind.Mood >= Mood.Alert && _a != A.Dive) { _a = A.Dive; _t = Rnd(0, .4f); if (_d.Mother is null or { Gone: true }) foreach (var c in _d.Cubs) if (c != this) c.Alarm(); }
        switch (_a)
        {
            case A.Dive: Doing = "file au terrier"; Q.Alert = 1; if (_t > 0) { Halt(); Watch(Mind.Threat); break; } Go(_d.Mouth, 3.6f, .16f); Watch(null); if (Dist(_d.Mouth) < .3f) { Gone = true; Halt(); Speed = 0; _a = A.Under; _t = Rnd(110, 320); Doing = "sous terre"; } break;
            case A.Bed: Doing = "rentre dormir"; Watch(null); if (!Moving || _t % 5 < dt) Go(_d.Mouth, .75f, .16f); if (Dist(_d.Mouth) < .3f) { Gone = true; Halt(); Speed = 0; _a = A.Under; _t = Rnd(2, 30); Doing = "sous terre"; } break;
            case A.Out: Doing = "sort, hésite"; Q.Alert = .8f; Scan(dt, 1.2f); if (_t <= 0) Next(); break;
            case A.Explore: Doing = "explore"; if (!Moving) { Q.Graze = _t % 5 < 2.4f ? 1 : 0; Watch(null); if (R.NextSingle() < dt * .35f) Go(Around(_d.P, .6f, 4.2f), Rnd(.35f, .9f), .15f); } else Scan(dt, 1.5f); if (_t <= 0) Next(); break;
            case A.Chase:
                if (_mate is null or { Gone: true } || _t <= 0) { Next(); break; } Doing = "poursuite"; if (_yaw0 > 0) { if (!Moving) Go(Around(_d.P, 1.2f, 5.5f), Rnd(2.2f, 3.6f), .3f); } else { Go(_mate.P, Rnd(2.3f, 3.7f), .2f); Watch(_mate.Pos); if (Dist(_mate.P) < .42f && R.NextSingle() < dt * 3) { _a = A.Wrestle; _t = Rnd(4, 11); _mate._a = A.Wrestle; _mate._mate = this; _mate._t = _t; } } break;
            case A.Stalk: if (_mate is null or { Gone: true }) { Next(); break; } Doing = "s'aplatit"; Halt(); Face(_mate.P, 4, dt); Q.Crouch = 1; Watch(_mate.EyeAt); if (_t <= 0) { _a = A.Pounce; _t = .52f; _yaw0 = MathF.Min(1.5f, MathF.Max(.4f, Dist(_mate.P) - .2f)); } break;
            case A.Pounce: Doing = "bondit"; Q.Leap = Math.Clamp(1 - _t / .52f, .01f, 1); P += Quadruped.Dir(Yaw) * (_yaw0 / .52f * dt); if (_t <= 0) { Q.Leap = 0; if (_mate != null && Dist(_mate.P) < .55f) { _a = A.Wrestle; _t = Rnd(4, 10); _mate._a = A.Wrestle; _mate._mate = this; _mate._t = _t; _mate.Halt(); } else { _a = A.Chase; _yaw0 = 0; _t = Rnd(3, 8); } } break;
            case A.Wrestle:
                if (_mate is null or { Gone: true } || _t <= 0) { Next(); break; } Doing = "lutte"; Halt(); { float d = Dist(_mate.P), w = MathF.Sin(Clock * 1.7f + _yaw0); if (d > .30f) P += Vector2.Normalize(_mate.P - P) * MathF.Min(dt * .8f, d - .30f); Face(_mate.P, 5, dt); var side = Quadruped.Dir(Yaw + 1.57f); P += side * (dt * .18f * MathF.Sin(Clock * .9f)); Q.Crouch = MathF.Max(0, w); Q.Lie = w < -.55f ? .55f : 0; Watch(_mate.Q.Nose + new Vector3(0, .06f * MathF.Sin(Clock * 9), 0)); Q.Chew = true; } break;
            case A.Nap: Doing = "somnole"; Halt(); Q.Lie = 1; Q.Curl = 1; Q.Breath = .5f; Watch(null); if (_t <= 0) Next(); break;
            case A.Follow: Doing = "accueille sa mère"; if (_ma is null or { Gone: true } || _t <= 0) { Next(); break; } if (Dist(_ma.P) > .6f) Go(_ma.P + new Vector2(Rnd(-.4f, .4f), Rnd(-.4f, .4f)), 1.6f, .35f); else { Watch(_ma.Q.Nose); Q.Crouch = .5f + .5f * MathF.Sin(Clock * 6); } break;
        }
        if (_a != A.Wrestle) Q.Chew = false;
    }
    void Next()
    {
        Halt(); var free = _d.Cubs.Where(c => c != this && !c.Gone && c._a is A.Explore or A.Nap && c != this && !c.Gone).ToList(); float r = R.NextSingle(); if (free.Count > 0 && r < .62f) { _mate = free[R.Next(free.Count)]; if (r < .30f) { _a = A.Stalk; _t = Rnd(.9f, 2.6f); } else { _a = A.Chase; _yaw0 = 0; _t = Rnd(5, 13); _mate._a = A.Chase; _mate._mate = this; _mate._yaw0 = 1; _mate._t = _t; } } else if (r < .86f) { _a = A.Explore; _t = Rnd(6, 24); } else { _a = A.Nap; _t = Rnd(30, 110); }
    }
}

/// <summary>Laie : fouille le sol humide, avance lentement, veille ; souffle et emmène la compagnie si elle sent le promeneur.</summary>
public sealed class Sow : Mammal
{
    public static readonly Senses S = new(56, 72, 84, 170, 60, 200, .56f); public readonly List<Piglet> Young = []; readonly Vector2 _home; enum A { Root, Move, Rest, Watch, Flee } A _a = A.Root; float _t, _step; Vector2 _spot;
    public Sow(Fauna f, BeastModel m, Vector2 home, int seed) : base(f, "laie", m, Species4.Boar, S, home, seed, seed) { _home = _spot = home; _t = Rnd(60, 160); Wide = .34f; Accel = 1.5f; }
    protected override void OnCry(Cry c) { float d = Vector3.Distance(c.P, Pos); if (c.Call is "alarme" or "fuite" && d < 40) { Mind.Alarm(.43f, c.P); Hear(c.P, 5); } }
    protected override void Think(float dt)
    {
        _t -= dt; _step -= dt; Listening(dt); var mood = Mind.Mood; if (mood >= Mood.Avoid && _a != A.Flee) { _a = A.Flee; Mind.Fled(Pos, F.T); Go(Refuge(Mind.Threat, 50, 90), mood == Mood.Flee ? 6.5f : 3, 3); F.Emit(this, "sanglier", "fuite", Pos, .8f); } else if (mood == Mood.Alert && _a is not (A.Flee or A.Watch)) { _a = A.Watch; _t = Rnd(5, 12); Halt(); }
        Q.Chew = false; Q.Lie = 0; Q.Alert = 0; Q.Graze = 0; switch (_a)
        {
            case A.Flee: Doing = "fuite"; Q.Alert = .5f; Watch(null); if (!Moving) { _a = A.Watch; _t = Rnd(20, 50); } break;
            case A.Watch: Doing = "hume le vent"; Q.Alert = 1; Watch(Mind.Threat); if (_t <= 0 && mood < Mood.Alert) { _a = A.Move; _t = 40; Go(Around(_home, 5, 40), 1.1f, 1.5f); } break;
            case A.Move: Doing = "marche"; Scan(dt, 4); if (!Moving) { _a = A.Root; _t = Rnd(60, 200); } break;
            case A.Rest: Doing = "allaite couchée"; Q.Lie = 1; Scan(dt, 7); if (_t <= 0) { _a = A.Root; _t = Rnd(60, 150); } break;
            case A.Root: Doing = "vermille"; Q.Graze = 1; Q.Chew = Clock % 7 < 3; Watch(null); if (_step <= 0) { _step = Rnd(3, 9); var d = Quadruped.Dir(Yaw + Rnd(-.7f, .7f)); Go(P + d * Rnd(.3f, .9f), .38f, .08f); } if (_t <= 0) { float r = R.NextSingle(); if (r < .28f) { _a = A.Rest; _t = Rnd(120, 260); Halt(); } else { _a = A.Move; Go(Around(_home, 5, 45), Rnd(.8f, 1.2f), 1.5f); } } break;
        }
    }
    public bool Resting => _a == A.Rest && Q.Lie > .5f; public bool Fleeing => _a == A.Flee;
}

/// <summary>Marcassin : trottine autour de la laie, fouille, joue, tète quand elle se couche, la suit en file quand elle fuit.</summary>
public sealed class Piglet : Mammal
{
    readonly Sow _m; readonly int _k; float _t; bool _run;
    public Piglet(Fauna f, BeastModel m, Sow sow, int k, int seed) : base(f, "marcassin", m, Species4.Piglet, new(22, 40, 40, 70, 40, 160), sow.P, seed, seed) { _m = sow; _k = k; sow.Young.Add(this); P = Around(sow.P, .8f, 2.6f); Q.Teleport(P, Yaw); Accel = 5; Turn = 5.5f; Wide = .12f; }
    protected override void Think(float dt)
    {
        // chacun garde sa place : on se bouscule, on ne se traverse pas
        if (!_m.Resting) { foreach (var s in _m.Young) if (s != this && Dist(s.P) is var e && e < .44f) P += (e > .01f ? (P - s.P) / e : Quadruped.Dir(_k)) * MathF.Min(.44f - e, .9f * dt); var ax = Quadruped.Dir(_m.Yaw); var rel = P - _m.P; float al = Math.Clamp(Vector2.Dot(rel, ax), -.55f, .75f); var off = rel - ax * al; if (off.Length() is var o && o < .42f) P += (o > .01f ? off / o : new(-ax.Y, ax.X)) * MathF.Min(.42f - o, 1.4f * dt); }
        _t -= dt; Q.Lie = 0; Q.Graze = 0; Q.Alert = 0; Q.Breath = .8f; float d = Dist(_m.P); if (_m.Fleeing) { Doing = "suit en file"; Go(_m.P - Quadruped.Dir(_m.Yaw) * (.9f + .45f * _k), MathF.Max(2.5f, _m.Speed * 1.05f), .2f); Watch(null); return; }
        if (_m.Doing == "hume le vent") { Doing = "se fige"; Halt(); Q.Alert = 1; Watch(_m.EyeAt); return; }
        if (_m.Resting) { var f = Quadruped.Dir(_m.Yaw); var r = new Vector2(-f.Y, f.X); var at = _m.P + r * .46f + f * (.30f - _k * .15f); Doing = "tète"; if (Dist(at) > .12f) { Go(at, .9f, .06f); Watch(null); } else { Halt(); Face(at - r, 4, dt); Q.Lie = .5f; Watch(new(at.X - r.X * .3f, Pos.Y + .12f, at.Y - r.Y * .3f)); Q.Chew = true; } return; }
        Q.Chew = false; if (d > 4.5f) { if (!Moving || _t < 0) { _t = 1; Go(Around(_m.P, .7f, 1.8f), d > 9 ? 2.8f : 1.5f, .3f); } Doing = "trottine"; }
        else if (_t <= 0) { _t = Rnd(2, 9); float r = R.NextSingle(); if (r < .28f) { _run = true; Go(Around(_m.P, 1, 4), Rnd(2, 3.4f), .3f); } else if (r < .7f) { _run = false; Go(Around(_m.P, .6f, 2.6f), Rnd(.4f, .8f), .1f); } } Doing = Moving ? _run ? "galope" : "trottine" : "fouille"; if (!Moving) { Q.Graze = _t % 6 < 4.5f ? 1 : 0; Watch(null); if (Q.Graze == 0) Scan(dt, 1.2f); } else Watch(null);
    }
}
