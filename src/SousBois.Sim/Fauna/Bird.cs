using System.Numerics;
namespace SousBois.Sim;

/// <summary>Un endroit où se tenir : branche, écorce ou sol.</summary>
public readonly record struct Spot(Vector3 P, Vector3 Up, Vector3 Dir, float Sway = 0, float Phase = 0, Vector3 Root = default);

/// <summary>Un oiseau : ce qu'il veut, ce qu'il perçoit, et sa tenue à chaque instant.</summary>
public sealed class Bird
{
    public readonly Aviary A; public readonly BirdKind K; public readonly string Skin; public readonly Mind Mind; public readonly bool Male, Child; public readonly BirdModel M; public Bird? Parent; public Voice? Voice; public Vector2 Home; public float Size = 1; readonly Random R;
    // ---- tenue, lue par l'affichage
    public Vector3 Pos, Up = Vector3.UnitY, Fwd = -Vector3.UnitZ; public float HeadYaw, HeadPitch, HeadRoll, Beak, TailPitch, TailYaw, Fan, Droop, Pitch, Crouch, Puff, Air, Bank, Flap, Hand, Fold = 1, Tuck, Blink, Stride; public Spot At; public bool Flying => _s == S.Fly; public float Late, Watch; public string Doing = "perché"; /* pied posé, battement entendu */ public bool Landed, Beat; /* becquée au bout du bec, et couvée à nourrir */ public bool Food; public Nest? Brood; float _feedAt = 45; /* avance de l'image sur le son : le bec attend */ public static float Lag = .08f;
    enum S { Perch, Sing, Preen, Ground, Climb, Fly, Freeze, Beg, Mob, Nest, Hole, Porch } S _s = S.Perch; float _t, _clock, _head, _hy, _hp, _hr, _sense, _quiet, _gap, _food, _hop, _hopT = -1, _peck, _bob, _flick, _alarmGap, _flapPh, _dist, _len, _v, _yaw, _blink, _call, _turn, _dig, _out, _want, _in, _wait; Vector3 _p0, _p1, _p2, _p3, _from, _to, _last; Spot _goal; S _then; int _hops; Vector3? _look; Phrase? _say; float _sayT; Aviary.Bole? _bole; float _by, _baz, _bh; int _mobs;
    public Bird(Aviary a, BirdKind k, string skin, BirdModel m, bool male, bool child, Vector2 home, int seed) { A = a; K = k; Skin = skin; M = m; Male = male; Child = child; Home = home; R = new(seed); Mind = new(new(k.Flight * (child ? .55f : 1), k.Flight * 3.5f, k.Hearing, 0, 22, 70)); _clock = Rnd(0, 50); _gap = Rnd(1, 20); _food = Rnd(0, 1); _t = Rnd(2, 12); if (k == BirdKind.Hawk) _t = Rnd(200, 1800); Sit(a.Perch(this, Home, 10, k.Low, k.High) ?? a.OnGround(Home, Rnd(0, 6.28f))); _yaw = MathF.Atan2(-Fwd.X, -Fwd.Z); if (k.Pic && a.Trunk(this) is { } b) { Board(b); Sit(A.OnBark(b.B, b.Y, b.Az, 0)); _s = S.Climb; _t = Rnd(10, 60); } }
    float Rnd(float a, float b) => a + (b - a) * R.NextSingle(); static float Sm(float a, float b, float x) => Relief.Smoothstep(a, b, x); static float Ease(float v, float to, float rate, float dt) => v + (to - v) * (1 - MathF.Exp(-rate * dt));
    public Vector3 EyeAt => _s == S.Hole ? _skull : Pos + Up * (M.Head.Y * .9f); Vector2 Flat => new(Pos.X, Pos.Z); public bool Singing => _say != null && _say.Call is "chant" or "tambour"; /* le signal de territoire de cet oiseau ; accroché à une écorce */ string Tune => Male ? K.Cock : K.Hen; public bool OnBark => _bole != null && MathF.Abs(Up.Y) < .5f && _s != S.Fly; /* un pic s'appuie sur sa queue */ public bool Props => K.Pic && OnBark; float _cling; public bool Busy => _s is S.Fly or S.Freeze or S.Mob; public float QuietFor => _quiet; float Walk => A.F.Walker.Present ? Vector3.Distance(A.F.Walker.P, Pos) : 999;

    // ---- déplacements
    void Sit(Spot s)
    {
        At = s; Pos = s.P; Up = s.Up; Crouch = .012f * K.Hop / .11f; Landed = true; if (_bole is not null && MathF.Abs(s.Up.Y) < .5f) { Fwd = s.Dir; return; } var side = Vector3.Cross(Vector3.UnitY, s.Dir); if (side.LengthSquared() < .01f) side = Vector3.UnitX; side = Vector3.Normalize(side); if (Vector3.Dot(side, Fwd) < 0) side = -side; Fwd = s.Dir == Vector3.Zero ? Vector3.Normalize(new(Fwd.X, 0, Fwd.Z)) : Vector3.Normalize(side + s.Dir * Rnd(-.35f, .35f)); Fwd = Vector3.Normalize(Fwd - Up * Vector3.Dot(Fwd, Up));
    }
    void Board((Aviary.Bole B, float Y, float Az) b) { _bole = b.B; _by = b.Y; _baz = b.Az; _bh = K == BirdKind.Nuthatch ? Rnd(-3, 3) : 0; _hops = 0; _peck = 0; }
    public void Go(Spot to, string why = "vole") { StopSong(); var from = OnBark ? Up : default; _goal = to; _p0 = Pos; _p3 = to.P; float l = Vector3.Distance(_p0, _p3); if (l < .02f) { Sit(to); return; } (_p1, _p2) = A.Path(_p0, _p3, l, K, R, from, MathF.Abs(to.Up.Y) < .5f ? to.Up : default); _len = 0; var q = _p0; for (int k = 1; k <= 12; k++) { var b = Bez(k / 12f); _len += Vector3.Distance(b, q); q = b; } _dist = 0; _v = 1.6f; _then = MathF.Abs(to.Up.Y) < .5f ? S.Climb : to.Dir == Vector3.Zero ? S.Ground : S.Perch; if (_then != S.Climb) _bole = null; _s = S.Fly; Doing = why; _last = Pos; _flapPh = 0; if (_mobs == 0) _t = 9; if (K == BirdKind.Pigeon && Walk < 60) A.F.Emit(this, K.Name, "envol", Pos, .8f); else if (Walk < 14) A.F.Emit(this, K.Name, "ailes", Pos, .15f); }
    Vector3 Bez(float u) { float v = 1 - u; return _p0 * (v * v * v) + _p1 * (3 * v * v * u) + _p2 * (3 * v * u * u) + _p3 * (u * u * u); }
    void Fly(float dt)
    {
        float left = _len - _dist; float want = MathF.Min(K.Speed, 1.4f + left * 5.5f); _v = want < _v ? want : MathF.Min(want, _v + dt * 26); _dist += _v * dt; if (_dist >= _len - .01f || left < .015f) { Land(); return; }
        float u = _dist / _len, env = Sm(.8f, 2.5f, _dist) * Sm(1.2f, 3.5f, left), ph = _dist / (K.Speed * .46f) * MathF.Tau; var p = Bez(u) + new Vector3(0, K.Bounce * MathF.Sin(ph) * env * .5f, 0); p.Y = MathF.Max(p.Y, A.F.Relief.Height(p.X, p.Z) + .015f); var d = p - _last; _last = p; Pos = p; if (d.LengthSquared() > 1e-8f) { var f = Vector3.Normalize(d); float y = MathF.Atan2(-f.X, -f.Z), t = MathF.IEEERemainder(y - _yaw, MathF.Tau); Bank = Ease(Bank, Math.Clamp(t / MathF.Max(dt, .001f) * .10f, -.9f, .9f), 8, dt); _yaw = y; float brake = Sm(1.1f, .15f, left), climb = MathF.Asin(Math.Clamp(f.Y, -1, 1)); climb = climb * (.55f - .3f * brake) + brake * (MathF.Abs(_goal.Up.Y) < .5f ? 1.25f : .75f) + .10f; Fwd = Vector3.Normalize(new(-MathF.Sin(y) * MathF.Cos(climb), MathF.Sin(climb), -MathF.Cos(y) * MathF.Cos(climb))); Up = Vector3.Normalize(Vector3.UnitY - Fwd * Fwd.Y); }
        bool closed = K.Bounce > .05f && MathF.Cos(ph) < -.25f && env > .6f || K.Glide > 0 && env > .7f && MathF.Sin(_dist * .35f) > 1 - 2 * K.Glide; bool glide = closed && K.Glide > 0; if (!closed) { float f0 = K.Flap * (1 + .3f * Sm(1.2f, .2f, left) + .25f * Sm(1, .2f, _dist)); float b = _flapPh; _flapPh += dt * f0; Beat = MathF.Floor(b) != MathF.Floor(_flapPh); } float s = MathF.Sin(_flapPh * MathF.Tau), c = MathF.Cos(_flapPh * MathF.Tau); Flap = glide ? Ease(Flap, .12f, 10, dt) : .12f + K.Stroke * s; Hand = glide ? Ease(Hand, 0, 10, dt) : -.55f * c * K.Stroke; Fold = Ease(Fold, glide ? .12f : closed ? 1 : .10f + .28f * MathF.Max(0, c), closed ? 26 : 34, dt); Air = Ease(Air, 1, 18, dt); Tuck = Ease(Tuck, Sm(.7f, .25f, left) > .5f ? .15f : 1, 9, dt); Fan = Ease(Fan, Sm(1.6f, .3f, left), 10, dt); Pitch = Ease(Pitch, -.50f * (1 - .5f * Sm(1, .2f, left)), 9, dt); HeadPitch = Ease(HeadPitch, .30f, 9, dt); HeadYaw = Ease(HeadYaw, 0, 9, dt); HeadRoll = Ease(HeadRoll, 0, 9, dt); Crouch = Ease(Crouch, 0, 24, dt); _cling = 0; TailPitch = Ease(TailPitch, -.12f, 6, dt);
    }
    void Land() { _s = _then; Sit(_goal); Fan = .5f; _yaw = MathF.Atan2(-Fwd.X, -Fwd.Z); _hopT = -1; _hops = 0; _head = 0; if (K.TailUp > 0) _flick = 1; if (_then == S.Ground) _t = K.Probe > 0 ? Rnd(70, 260) : Rnd(15, 60); else if (_then == S.Climb) _t = !K.Roams ? Rnd(20, 80) : _way ? Rnd(4, 11) : Rnd(50, 260); else if (_then == S.Porch) _t = 25; else if (_then == S.Sing && OnBark) _t = Rnd(50, 200); else if (_then == S.Nest) { _t = Rnd(6, 10); var f = Brood!.P - Pos; Fwd = Vector3.Normalize(new(f.X, 0, f.Z)); _yaw = MathF.Atan2(-Fwd.X, -Fwd.Z); } else _t = Rnd(3, 14); if (K == BirdKind.Hawk) _t = _raid > 0 ? Rnd(.1f, 1.2f) : Rnd(800, 2400); if (_mobs > 0) { _s = S.Mob; _t = Rnd(3, 8); } /* le pic noir crie presque toujours une fois posé */ if (K.Roams && _s == S.Climb && R.NextSingle() < .7f) _call = Rnd(.7f, 2.6f); }

    // ---- perception
    public void Hear(Cry c)
    {
        if (c.Who == this) return; float d = Vector3.Distance(c.P, Pos); if (_s == S.Hole) { if (c.Call == "epervier" && d < 75) { _want = 0; _t = Rnd(60, 200); } else if (c.Kind == K.Name && d < 70 && _want < 1) { _want = 1; _t = Rnd(8, 25); } return; } if (c.Call == "epervier" && d < 75) { if (_s != S.Freeze) { StopSong(); _s = _s == S.Fly ? S.Fly : S.Freeze; } _quiet = Rnd(35, 160); _gap = _quiet + Rnd(0, 40); return; }
        if (c.Call is "alarme" or "fuite" && d < 38) { Mind.Alarm(d < 12 ? .48f : .30f, c.P); _look = c.P; _head = .8f; _gap = MathF.Max(_gap, Rnd(5, 18)); } else if (c.Call == "houspille" && K.Mobs && !Child && d < 48 && _mobs == 0 && A.Owl != null && R.NextSingle() < .5f && _quiet <= 0) { _mobs = R.Next(3, 9); _t = Rnd(.5f, 6); }
        else if (c.Call is "chant" && c.Kind == K.Name && Male && d < 95) { _gap = MathF.Max(_gap, (c.Say?.Length ?? 2) + Rnd(.3f, 1.4f)); if (d < 18 && R.NextSingle() < .3f) _look = c.P; }
    }
    void Danger(float dt)
    {
        if (_s == S.Nest && A.F.Walker is { Present: true, Still: < 20 } && Walk < 6) { Food = false; }
        _sense -= dt; if (_sense > 0) return; _sense = Walk < 40 ? .2f : .5f; Mind.Sense(A.F, EyeAt, _sense); _alarmGap -= _sense; var m = Mind.Mood; if (_s == S.Hole) { if (m >= Mood.Vigilant && Mind.Danger > .1f && _want < 1) { _want = 1; _t = Rnd(8, 30); } return; } if (m == Mood.Calm || _s == S.Fly || !A.F.Walker.Present) return; var w = Mind.Threat; float l = Vector3.Distance(w, Pos); if (A.F.Walker.Noise > .75f) { _gap = MathF.Max(_gap, Rnd(25, 110)); if (Singing) StopSong(); }
        if (m >= Mood.Avoid) { bool panic = m == Mood.Flee || l < K.Flight * .7f; Mind.Fled(Pos, A.F.T); if (panic && K.Alarmist > R.NextSingle()) Alarm(); var h = new Vector2(Pos.X - w.X, Pos.Z - w.Z); h = h.LengthSquared() < .01f ? Vector2.UnitX : Vector2.Normalize(h); var to = Flat + h * Rnd(10, 20) * (Child ? .5f : 1); _way = false; if (K.Pic && A.Trunk(this) is { } tr) { Board(tr); Go(A.OnBark(tr.B, tr.Y, tr.Az, 0), "s'enfuit"); } else Go(A.Perch(this, to, 7, K.Low + 1.5f, K.High + 4) ?? A.OnGround(to, 0), "s'enfuit"); Mind.Arousal = .55f; }
        else if (m == Mood.Alert && _alarmGap <= 0 && R.NextSingle() < K.Alarmist * .25f) { _alarmGap = Rnd(4, 14); Alarm(); }
    }
    public void Alarm() => Say("alarme", .8f);
    bool Say(string call, float loud) { var v = Voice != null && Voice.Has(call) ? Voice : call is "chant" or "tambour" ? null : A.Bank.Any(K.Name, call); var p = v?.Next(call, R); if (p == null) { if (call != "chant") A.F.Emit(this, K.Name, call, EyeAt, loud * .5f); return false; } _say = p; _sayT = -Lag; A.F.Emit(this, K.Name, call, EyeAt, loud, p); return true; }
    void StopSong() { if (_say != null) { A.F.Hush(this); _say = null; } }

    // ---- vie
    public void Step(float dt)
    {
        Landed = Beat = false; _clock += dt; _quiet -= dt; _food += dt / 420; if (_say != null) { _sayT += dt; if (_sayT >= _say.Length) _say = null; } Danger(dt); if (_s == S.Fly) { Fly(dt); Mouth(dt); Lids(dt); return; } if (_s == S.Hole) { Inside(dt); return; } _struck = false;
        Air = Ease(Air, 0, 22, dt); Fold = Ease(Fold, 1, 22, dt); Tuck = Ease(Tuck, 0, 16, dt); Fan = Ease(Fan, 0, 5, dt); Bank = 0; _t -= dt; _gap -= dt; float pitch = K.Pitch, puff = .0f, droop = 0, tail = K.TailUp * .2f; if (Child) puff = .5f;
        if (_mobs > 0 && _s != S.Mob && _s != S.Freeze && _t <= 0 && A.Owl != null) { _mobs--; Go(A.Perch(this, new(A.Owl.Pos.X, A.Owl.Pos.Z), 4.5f, A.Owl.Pos.Y - A.F.Relief.Height(A.Owl.Pos.X, A.Owl.Pos.Z) - 2, A.Owl.Pos.Y - A.F.Relief.Height(A.Owl.Pos.X, A.Owl.Pos.Z) + 2.5f) ?? At, "houspille"); if (_mobs == 0) _t = 4; return; }
        switch (_s)
        {
            case S.Freeze: Doing = "figé"; Crouch = Ease(Crouch, M.Hip.Y * .55f, 6, dt); puff = -.4f; _look = null; if (_quiet <= 0) { _s = S.Perch; _t = Rnd(2, 8); } break;
            case S.Mob: Doing = "houspille"; if (A.Owl != null) _look = A.Owl.Pos + new Vector3(0, .25f, 0); _head = 1; Face(_look!.Value, dt, 6); if (_flick <= 0 && R.NextSingle() < dt * 2.5f) _flick = 1; if (_bob <= 0 && R.NextSingle() < dt * 1.5f) _bob = 1; if (_say == null && R.NextSingle() < dt * .9f) Say(Voice != null && Voice.Has("alarme") || A.Bank.Any(K.Name, "alarme") != null ? "alarme" : "cri", .7f); if (_t <= 0) { _s = S.Perch; _t = 0; if (_mobs <= 1) { _mobs = 0; _t = Rnd(1, 4); } } break;
            case S.Beg: { Doing = "quémande"; var p = Parent!; _look = p.EyeAt; _head = 1; Face(p.Pos, dt, 7); pitch = .28f; droop = .35f + .16f * MathF.Sin(_clock * 70); if (_say == null && R.NextSingle() < dt * 3) Say("jeune", .6f); if (Vector3.Distance(p.Pos, Pos) > 5 || _t < 0) { _s = S.Perch; _t = Rnd(4, 10); } } break;
            case S.Sing:
                Doing = "chante"; pitch = .22f + K.Pitch; tail = -.10f; puff = .25f; if (OnBark) { pitch = Tune == "tambour" ? -.10f : .05f; tail = -.18f; } if (_say != null) { HeadPitchTo(.34f + .08f * MathF.Sin(_clock * 5)); _head = MathF.Max(_head, .15f); tail += .03f * MathF.Sin(_clock * 38) * Beak; } else if (_gap <= 0) { if (A.Rival(this) || !Say(Tune, 1)) _gap = Rnd(1, 4); else _gap = _say!.Length + Rnd(K.GapLow, K.GapHigh); } else if (_turn <= 0 && !OnBark && R.NextSingle() < dt * .05f) TurnAbout(); if (_t <= 0 && _say == null) { _s = S.Perch; _t = Rnd(2, 10); } break;
            case S.Preen: Doing = "se toilette"; { float c = _clock * .9f, side = MathF.Sin(MathF.Floor(c / 3) * 2.4f) > 0 ? 1 : -1; bool under = MathF.Sin(MathF.Floor(c / 5) * 4.1f) > .3f; _hy = under ? side * .5f : side * 2.35f; _hp = under ? -.95f : -.35f; _hy += .10f * MathF.Sin(_clock * 19); _hp += .10f * MathF.Sin(_clock * 23); Snap(dt, 9); puff = .6f; droop = under ? 0 : .12f; Beak = .10f + .10f * MathF.Sin(_clock * 21); } if (_t <= 0) { _s = S.Perch; _t = Rnd(2, 8); _flick = 1; Puff = 1.4f; } Settle(dt, pitch, puff, droop, tail); Lids(dt); return;
            case S.Nest: // un regard dans la coupe, la becquée au plus affamé, un regard alentour, départ
                Doing = "nourrit la nichée"; { var c = Brood!.Hungriest(); float u = _t; _head = 1; if (Food && c != null && u < 8.5f) { _turnIn += dt; var l = c.EyeAt - EyeAt; _look = null; float k = Sm(.5f, .75f, _turnIn) * Sm(1.35f, 1.1f, _turnIn); _hy = Math.Clamp(MathF.Atan2(-Vector3.Dot(l, Vector3.Cross(Fwd, Up)), Vector3.Dot(l, Fwd)), -.7f, .7f); pitch = -.35f - .55f * k; _hp = -.25f - .55f * k; if (_turnIn > .95f) { Food = false; Brood.Feed(c); } } else { _turnIn = 0; pitch = -.25f; _hp = -.35f; } } if (_t <= 0) { _s = S.Perch; _t = 0; Food = false; Go(A.Perch(this, Home, 12, K.Low, K.High) ?? A.OnGround(A.Feeding(this), 0), "quitte le nid"); } break;
            case S.Ground: Forage(dt, ref pitch, ref tail); if (Brood != null && _peck > 0 && _clock > _feedAt - 40) Food = true; if (Food && Brood!.Safe && _hopT < 0 && _peck <= 0 && _clock > _feedAt) { ToNest(); return; } break;
            case S.Climb: Clamber(dt, ref pitch, ref tail); break;
            case S.Porch: if (Relieve(dt)) return; pitch = -.06f; tail = -.18f; break;
            default: Doing = "perché"; if (Child && Parent is { } pa && Vector3.Distance(pa.Pos, Pos) < 3 && !pa.Flying) { _s = S.Beg; _t = 9; break; } if (_t <= 0) Next(); break;
        }
        Hopping(dt); Glance(dt); Settle(dt, pitch, puff, droop, tail); Mouth(dt); Lids(dt);
        if (_say == null && _s is S.Perch or S.Ground or S.Climb && _quiet <= 0 && (_call -= dt) < 0) { _call = Rnd(14, 70); if (Mind.Arousal < .3f && (K.Roams || R.NextSingle() < .7f)) Say("cri", .5f); }
    }
    float _turnIn; void ToNest() { _feedAt = _clock + Rnd(170, 330); Food = true; _turnIn = 0; Go(Brood!.Rim(this), "porte la becquée"); _then = S.Nest; }
    int _raid; /// <summary>L'épervier reste longtemps à l'affût, puis traverse la futaie bas et vite, d'arbre en arbre.</summary>
    void Raid()
    {
        if (_raid <= 0) _raid = R.Next(3, 6); _raid--; var r = A.F.Relief; float s = Relief.Nearest(r.TrailLine, Flat) * r.TrailLength / r.TrailLine.Length; var (p, d) = r.OnTrail((s + Rnd(28, 60) * (R.NextSingle() < .5f ? 1 : -1) + r.TrailLength) % r.TrailLength); p += new Vector2(-d.Y, d.X) * Rnd(-12, 12); Go(A.Perch(this, p, 9, _raid > 0 ? 2.5f : K.Low, _raid > 0 ? 6 : K.High) ?? At, "chasse");
    }
    void Next()
    {
        if (K == BirdKind.Hawk) { Raid(); return; }
        if (Loge != null && ToLoge()) return; int s = (int)A.F.Season; float song = Tune != "" && !Child && Voice != null && Voice.Has(Tune) && _quiet <= 0 && Mind.Arousal < .3f ? K.Song[s] : 0; float r = R.NextSingle();
        if (Child) { if (R.NextSingle() < .3f) { _s = S.Preen; _t = Rnd(5, 14); } else if (Parent != null && Vector3.Distance(Parent.Pos, Pos) > 14 || R.NextSingle() < .25f) Go(A.Perch(this, new(Parent!.Pos.X, Parent.Pos.Z), 6, .3f, 3.5f) ?? At, "suit"); else _t = Rnd(4, 15); return; }
        if (Brood is { Chicks.Count: > 0 } && _clock > _feedAt && Brood.Safe && _quiet <= 0) { if (Food) ToNest(); else Go(A.OnGround(A.Feeding(this), 0), "cherche des vers"); return; } if (A.Hungry(this) is { } child && r < .5f) { Go(A.Beside(child, R), "nourrit"); _then = S.Perch; _food = .2f; return; }
        if (r < song * .62f && _food < 1.1f) { float h = Pos.Y - A.F.Relief.Height(Pos.X, Pos.Z); if (At.Dir != Vector3.Zero && (K.Pic ? OnBark : MathF.Abs(Up.Y) > .5f) && h > K.PostLow * .8f && R.NextSingle() < .8f) { _s = S.Sing; _t = Rnd(60, 240); _gap = MathF.Min(_gap, Rnd(.5f, 3)); } else if (K.Pic) { if (A.Trunk(this, true) is { } top) { Board(top); Go(A.OnBark(top.B, top.Y, top.Az, 0), "gagne son poste"); _then = S.Sing; _gap = MathF.Min(_gap, Rnd(2, 9)); } else _t = 3; } else if (A.Perch(this, Home, K.Territory * .7f, K.PostLow, K.PostHigh, true) is { } post) { Go(post, "gagne son poste"); _t = 0; _then = S.Sing; } else _t = 3; return; }
        if (r > .9f) { _s = S.Preen; _t = Rnd(8, 30); return; } _food *= .5f; float q = R.NextSingle(); if (q < K.Trunk && A.Trunk(this) is { } b) { Board(b); Go(A.OnBark(b.B, b.Y, b.Az, _bh), "vole au tronc"); return; }
        if (q < K.Trunk + K.Ground) { var g = A.Feeding(this); Go(A.OnGround(g, Rnd(0, 6.28f)), "descend"); return; }
        if (R.NextSingle() < .35f && _s == S.Perch && !OnBark) { TurnAbout(); _t = Rnd(3, 10); return; } var c = Vector2.Lerp(Home, Flat, .55f); Go(A.Perch(this, c, MathF.Min(K.Territory * .5f, 14), K.Low, K.High) ?? At, "change de perchoir");
    }
    void TurnAbout() { _turn = .18f; Fwd = Vector3.Normalize(-Fwd + At.Dir * Rnd(-.3f, .3f)); Fwd = Vector3.Normalize(Fwd - Up * Vector3.Dot(Fwd, Up)); _yaw = MathF.Atan2(-Fwd.X, -Fwd.Z); HeadYaw = Math.Clamp(-HeadYaw, -1, 1); Crouch = -.01f; }
    void Face(Vector3 p, float dt, float rate) { if (MathF.Abs(Up.Y) < .5f) return; var d = p - Pos; d -= Up * Vector3.Dot(d, Up); if (d.LengthSquared() < 1e-4f) return; d = Vector3.Normalize(d); float c = Vector3.Dot(d, Fwd); if (c > .8f) return; if (At.Dir != Vector3.Zero) { if (c < -.1f && _turn <= 0) TurnAbout(); return; } Fwd = Vector3.Normalize(Vector3.Lerp(Fwd, d, 1 - MathF.Exp(-rate * dt)) + Vector3.Cross(Up, Fwd) * .001f); }

    /// <summary>Au sol : quelques sauts ou une course, un arrêt, un regard, un coup de bec.</summary>
    void Forage(float dt, ref float pitch, ref float tail)
    {
        Doing = "cherche au sol"; if (_hopT >= 0) return; if (_dig > 0) // le pic vert enfonce le bec dans la fourmilière, s'arrête, écoute, recommence
        {
            _dig -= dt; Doing = "sonde le sol"; float beat = Sm(-.3f, .6f, MathF.Sin(_clock * .55f + Home.X)), w = MathF.Max(0, MathF.Sin(_clock * 15)) * beat; pitch = -.86f - .10f * w; _hp = -.62f - .34f * w; _hy = .22f * MathF.Sin(_clock * .8f); _look = null; tail = .16f; if (_dig <= 0 || Mind.Mood >= Mood.Vigilant) { _dig = 0; _hop = Rnd(1.2f, 4); } return;
        } if (_peck > 0) { _peck -= dt; float u = 1 - _peck / .42f; pitch = -1.05f * MathF.Sin(MathF.PI * MathF.Min(1, u * 1.05f)); _hp = -.55f; _hy = 0; if (_peck <= 0 && R.NextSingle() < .35f) _peck = .42f; tail = -pitch * .25f; return; }
        _hop -= dt; if (_hop > 0) { if (K.Run > 0) { pitch = .30f; if (_hop > .5f && R.NextSingle() < dt * .8f) { _hr = Rnd(-.55f, .55f); _hy = Rnd(-.6f, .6f); } } else if (K.Probe > 0) pitch = .24f; if (_hop < .45f && _hop + dt >= .45f && R.NextSingle() < .55f) { if (K.Probe > 0 && Mind.Mood < Mood.Vigilant) _dig = Rnd(6, K.Probe); else _peck = .42f; } return; }
        if (_hops <= 0) { _hops = R.Next(1, 5); float a = Rnd(-1.2f, 1.2f); var g = A.F.Relief; var h = new Vector2(Home.X - Pos.X, Home.Y - Pos.Z); if (h.Length() > K.Territory * .6f) a = 0; Fwd = Vector3.Normalize(Vector3.Transform(h.Length() > K.Territory * .6f ? Vector3.Normalize(new(h.X, 0, h.Y)) : Fwd, Quaternion.CreateFromAxisAngle(Vector3.UnitY, a))); }
        var to = Pos + Fwd * K.Hop * Rnd(.8f, 1.3f) * (K.Run > 0 ? 1.1f : 1); if (A.F.Clear(to.X, to.Z, .05f) > 0 || A.F.Relief.StreamAt(to.X, to.Z) < 1) { _hops = 0; _hop = .3f; Fwd = -Fwd; return; } to.Y = A.F.Relief.Height(to.X, to.Z) + .004f; _from = Pos; _to = to; _hopT = 0; _hops--; if (_hops <= 0) _hop = K.Run > 0 ? Rnd(.9f, 3.2f) : Rnd(.4f, 2); else _hop = K.Run > R.NextSingle() ? .005f : Rnd(.03f, .12f); if (_t <= 0 && _hops <= 0) { _s = S.Perch; _t = 0; }
    }
    /// <summary>Sur l'écorce : le pic monte en spirale, la sittelle va dans tous les sens, tête en bas comprise.</summary>
    void Clamber(float dt, ref float pitch, ref float tail)
    {
        if (_bole is not { } b) { _s = S.Perch; return; } Doing = "grimpe"; bool nut = K == BirdKind.Nuthatch; pitch = nut ? -.32f : -.10f; tail = nut ? 0 : -.18f; if (_hopT >= 0) return; bool shy = K.Pic && Mind.Mood >= Mood.Vigilant && A.F.Walker.Present && Walk < K.Flight * 2.4f; if (shy) _peck = 0; if (_peck > 0 && K.Peck < 20) // grands coups espacés : l'élan vient de tout le corps
        {
            _peck -= dt; float e = _clock * K.Peck / MathF.Tau; e -= MathF.Floor(e); float up = Sm(0, .55f, e) * (1 - Sm(.66f, .74f, e)); Strike(.34f * up, .55f * up); pitch = Pitch; _hy *= .8f; _hr *= .8f; _look = null; if (e >= .74f && _clock - _last.X > .3f) { _last.X = _clock; if (Walk < 130) A.F.Emit(this, K.Name, "tape", EyeAt, .5f); } return;
        }
        if (_peck > 0) { _peck -= dt; float w = MathF.Sin(_clock * (nut ? 26 : 34)); _hp = -.25f - .32f * MathF.Max(0, w); if (nut) { pitch += -.12f * MathF.Max(0, w); HeadPitch = _hp; } else { float up = 1 - MathF.Max(0, w); Strike(.13f * up, .30f * up); pitch = Pitch; _look = null; } if (w > .9f && _clock - _last.X > .12f) { _last.X = _clock; if (Walk < 45) A.F.Emit(this, K.Name, "tape", EyeAt, .35f); } return; }
        _hop -= dt; if (_hop > 0) return; if (shy) // tourne pour garder le tronc entre lui et ce qu'il surveille
        {
            Doing = "derrière le tronc"; float off = MathF.IEEERemainder(MathF.Atan2(b.T.Z - Mind.Threat.Z, b.T.X - Mind.Threat.X) - _baz, MathF.Tau); if (MathF.Abs(off) < .75f) { _hops = 0; _hop = Rnd(.8f, 3); if (_t <= 0) { _s = S.Perch; Next(); } return; } _hops = 2; _bh = MathF.Sign(off) * 1.25f; if (_by > b.Top - .5f || _by < b.Low + .5f) _bh = MathF.Sign(off) * MathF.PI / 2;
        }
        else if (_hops <= 0) { _hops = R.Next(1, 6); if (nut) _bh += Rnd(-1.1f, 1.1f); else _bh = Rnd(-.5f, .5f); if (R.NextSingle() < (K.Roams ? .72f : .4f)) { _peck = K.Roams ? Rnd(2, 9) : Rnd(.5f, 1.8f); _hop = K.Roams ? Rnd(.3f, 2) : .2f; return; } if (_by > b.Top - 1) _bh = nut ? MathF.PI : 0; if (_by < b.Low + 1) _bh = 0; }
        float y = _by + MathF.Cos(_bh) * K.Hop, r = MathF.Max(.05f, b.R); float az = _baz + MathF.Sin(_bh) * K.Hop / r; _hops--; if (y > b.Top || y < b.Low || _t <= 0 && _hops <= 0) { _s = S.Perch; _t = 0; Next(); return; } _by = y; _baz = az; var s = A.OnBark(b, y, az, _bh); _from = Pos; _to = s.P; _goal = s; _hopT = 0; Up = s.Up; Fwd = s.Dir; At = s; _hop = _hops > 0 ? Rnd(.05f, .2f) : Rnd(.4f, 2.6f);
    }
    /// <summary>Le bec au contact du bois quand les deux élans sont nuls ; la queue reste plaquée pendant que le corps se balance.</summary>
    void Strike(float swing, float nod) { Pitch = M.Strike + swing; HeadPitch = BirdModel.Blow + nod; _hp = HeadPitch + Pitch; _struck = true; } bool _struck;
    void Hopping(float dt)
    {
        _turn -= dt; if (_hopT < 0) return; float l = Vector3.Distance(_from, _to), d = K.Run > 0 && _hops > 0 ? .085f : .11f + l * .35f; _hopT += dt / d; float u = MathF.Min(1, _hopT); float h = (MathF.Abs(Up.Y) < .5f ? .12f : K.Run > 0 && _hops > 0 ? .10f : .32f) * l; Pos = Vector3.Lerp(_from, _to, u) + Up * (4 * u * (1 - u) * h); Stride = MathF.Sin(u * MathF.PI) * (_hops % 2 == 0 ? 1 : -1) * (K.Run > 0 ? 1 : .15f); if (u >= 1) { _hopT = -1; Pos = _to; Landed = true; Crouch = MathF.Max(Crouch, K.Hop * .06f); Stride = 0; if (_s == S.Ground) At = new(Pos, Vector3.UnitY, Vector3.Zero); }
    }

    // ---- la loge du pic noir : l'un couve au fond, l'autre vient le relever
    public Hollow? Loge; /* au fond du trou, rien ne dépasse */ public bool Deep; bool _way; Vector3 _skull;
    /// <summary>Au fond de la loge : la tête remonte à l'entrée de temps en temps, ou quand il entend marcher.</summary>
    public void Nestle() { var l = Loge!; _s = S.Hole; _bole = null; _way = false; _out = _want = _in = 0; _wait = -1; Deep = true; _t = Rnd(15, 150); At = l.Door; Fwd = l.N; Up = Vector3.UnitY; Pitch = -.15f; HeadPitch = .15f; Fold = 1; Air = Tuck = Bank = Crouch = Droop = Fan = 0; Pos = l.P - l.N * .2f - Up * .3f; _skull = l.P - l.N * .17f - Up * .3f; }
    public void Relieved() { if (_wait < 0) { _wait = Rnd(.9f, 2.8f); _want = MathF.Max(_want, 1); _t = 20; } }
    /// <summary>Centre du crâne dans le repère du modèle, avec les mêmes rotations que le shader.</summary>
    Vector3 Skull(float pitch, float head) { static Vector3 Rx(Vector3 v, float a) { float c = MathF.Cos(a), s = MathF.Sin(a); return new(v.X, v.Y * c - v.Z * s, v.Y * s + v.Z * c); } return M.Hip + Rx(M.Neck + Rx(M.Head - M.Neck, head) - M.Hip, pitch); }
    void Inside(float dt)
    {
        var l = Loge!; _t -= dt; if (_wait > 0 && _out >= 1 && (_wait -= dt) <= 0) _want = 2; if (_want < 1 && _t <= 0) { _want = 1; _t = Rnd(7, 40); _head = 0; } else if (_want == 1 && _wait < 0 && _t <= 0) { if (Mind.Mood >= Mood.Vigilant && Mind.Danger > .1f) _t = Rnd(4, 12); else { _want = 0; _t = Rnd(50, 260); } }
        float step = dt * (_want > 1 ? 3.4f : _want > _out ? .95f : 1.5f); _out = _out < _want ? MathF.Min(_want, _out + step) : MathF.Max(_want, _out - step); Deep = _out < .02f; Doing = Deep ? "couve" : _want > 1 ? "quitte la loge" : "regarde de la loge"; if (_out >= 2) { l.In = null; _wait = -1; Deep = false; Up = l.N; if (A.Trunk(this) is not { } b) { _out = _want = 1; Up = Vector3.UnitY; return; } _bole = l.B; Go(A.OnBark(b.B, b.Y, b.Az, 0), "quitte la loge"); Board(b); _v = 3; return; }
        Glance(dt); float up = Sm(0, .55f, _out), go = Sm(.50f, 1, _out), away = Sm(1, 2, _out); Pitch = -.15f - .38f * go + .20f * away; HeadPitch = Math.Clamp(_hp, -.9f, .45f) * go - Pitch; HeadYaw *= go; HeadRoll *= go; Fwd = l.N; Up = Vector3.UnitY; Puff = .2f; TailPitch = -.35f; Fold = 1; Crouch = 0; var q = Skull(Pitch, -Pitch); var to = l.P + l.N * (-.17f + .200f * go + .33f * away) - Up * (.30f * (1 - up) - .014f * go - .02f * away); _skull = to; Pos = to - (Up * q.Y - Fwd * q.Z) * Size; Lids(dt); Mouth(dt);
    }
    /// <summary>Rentre par étapes, de tronc en tronc, crie en approchant, puis se pose sous l'entrée.</summary>
    bool ToLoge()
    {
        var l = Loge!; if (!l.Due || l.In == this || !l.Safe || _quiet > 0) { _way = false; return false; } float d = Vector3.Distance(Pos, l.P); if (_way && d < 34) { _bole = l.B; _by = l.H - .42f; _baz = l.Az; _bh = 0; var p = l.Porch; Go(p, "rentre à la loge"); _bole = l.B; _then = S.Porch; _in = 0; return true; }
        if (A.Trunk(this, false, l.P + l.N * 8, 20) is not { } b) return false; Board(b); Go(A.OnBark(b.B, b.Y, b.Az, 0), "rentre à la loge"); _way = true; return true;
    }
    /// <summary>Accroché sous l'entrée : attend que l'autre sorte, puis se glisse dedans tête la première. Vrai quand la tenue est déjà réglée.</summary>
    bool Relieve(float dt)
    {
        var l = Loge!; Doing = "relève"; _look = l.P + l.N * .05f; if (l.In is { } mate && mate != this) { mate.Relieved(); if (_t <= 0) { _way = false; _s = S.Climb; _t = 5; } return false; }
        _in += dt / 1.0f; float hop = Sm(.05f, .32f, _in), turn = Sm(.38f, .92f, _in) * MathF.PI / 2, go = Sm(.38f, 1, _in); var foot = Vector3.Lerp(At.P, A.OnBark(l.B, l.H - .20f, l.Az, 0).P, hop) + l.N * (.05f * MathF.Sin(MathF.PI * hop)); Fwd = Vector3.UnitY * MathF.Cos(turn) - l.N * MathF.Sin(turn); Up = l.N * MathF.Cos(turn) + Vector3.UnitY * MathF.Sin(turn); var hip = M.Hip with { X = 0 }; var a = foot + (l.N * hip.Y - Vector3.UnitY * hip.Z) * Size; var c = Vector3.Lerp(a, l.P - l.N * .30f - Vector3.UnitY * .02f, go);
        Pos = c - (Up * hip.Y - Fwd * hip.Z) * Size; Pitch = Ease(Pitch, 0, 12, dt); HeadPitch = Ease(HeadPitch, 0, 12, dt); HeadYaw = Ease(HeadYaw, 0, 12, dt); HeadRoll = Ease(HeadRoll, 0, 12, dt); TailPitch = Ease(TailPitch, 0, 8, dt); Crouch = Ease(Crouch, 0, 8, dt); _cling = 0; Lids(dt); if (_in < 1) return true; l.Enter(this); Nestle(); _t = Rnd(4, 13); return true;
    }

    // ---- tenue fine
    void HeadPitchTo(float v) => _hp = v;
    /// <summary>Les oiseaux bougent la tête par à-coups, puis la gardent parfaitement fixe.</summary>
    void Glance(float dt)
    {
        _head -= dt; if (_head <= 0) { _head = Rnd(.25f, 1.6f) * (Mind.Mood >= Mood.Alert ? .6f : 1); if (Mind.Mood >= Mood.Vigilant && Mind.Danger > .08f && R.NextSingle() < .7f) _look = Mind.Threat; else if (R.NextSingle() < .75f) _look = null; if (_look == null && _s != S.Sing) { _hy = Rnd(-1.25f, 1.25f); _hp = Rnd(-.30f, .30f); _hr = R.NextSingle() < .25f ? Rnd(-.45f, .45f) : 0; } else if (_look == null) { _hy = Rnd(-.6f, .6f); _hr = 0; } }
        if (_look is { } p) { var d = p - EyeAt; var right = Vector3.Cross(Fwd, Up); float x = Vector3.Dot(d, right), y = Vector3.Dot(d, Up), z = Vector3.Dot(d, Fwd); float a = MathF.Atan2(-x, z); _hy = Math.Clamp(a + (MathF.Abs(a) < 1.2f && _s is not (S.Beg or S.Mob) ? .55f * (MathF.Sin(_clock * .4f) > 0 ? 1 : -1) : 0), -1.9f, 1.9f); _hp = Math.Clamp(MathF.Atan2(y, MathF.Sqrt(x * x + z * z)), -.8f, .8f); }
        Snap(dt, 20);
    }
    void Snap(float dt, float rate) { HeadYaw = Ease(HeadYaw, _hy, rate, dt); if (!_struck) HeadPitch = Ease(HeadPitch, _hp - Pitch * _cling, rate, dt); HeadRoll = Ease(HeadRoll, _hr, rate, dt); }
    void Settle(float dt, float pitch, float puff, float droop, float tail)
    {
        if (_bob > 0) { _bob -= dt / .28f; Crouch = MathF.Sin(MathF.PI * Math.Clamp(_bob, 0, 1)) * M.Hip.Y * .5f; } else { if (_s is S.Perch or S.Ground && K.Bob > 0 && R.NextSingle() < dt * K.Bob * (Mind.Mood >= Mood.Alert ? .9f : .10f)) { _bob = 1; _flick = 1; } Crouch = Ease(Crouch, _s == S.Freeze ? M.Hip.Y * .55f : Props ? M.Flex : 0, 11, dt); }
        if (_flick > 0) _flick -= dt / .3f; else if (K.Flick > 0 && _s is S.Perch or S.Ground && R.NextSingle() < dt * K.Flick * (Mind.Mood >= Mood.Alert ? 1 : .22f)) _flick = 1; float f = MathF.Max(0, MathF.Sin(MathF.PI * Math.Clamp(_flick, 0, 1))); _cling = Props ? Ease(_cling, 1, 9, dt) : 0; if (Props && !_struck) pitch += BirdModel.Lean + .10f; TailPitch = Ease(TailPitch, tail + f * (.35f + K.TailUp), 24, dt); if (_cling > 0) droop += MathF.Max(0, -TailPitch * .45f) * _cling; Droop = Ease(Droop, droop + f * .22f, 26, dt); if (!_struck) Pitch = Ease(Pitch, pitch + (Mind.Mood >= Mood.Alert && _s == S.Perch ? .18f : 0) - (_hopT >= 0 ? Props ? .04f : .15f : 0), 13, dt); if (_cling > 0) TailPitch = float.Lerp(TailPitch, M.Prop(Pitch, Crouch), _cling); Puff = Ease(Puff, puff + (A.F.Season == Season.Winter ? .8f : 0), 2.5f, dt); TailYaw = Ease(TailYaw, 0, 6, dt); Flap = .1f; Hand = 0; if (_turn > 0) Pos = At.P + Up * (.02f * MathF.Sin(MathF.PI * _turn / .18f)); else if (_hopT < 0 && _s != S.Ground) Pos = At.P;
    }
    /// <summary>Bec ouvert exactement comme l'enveloppe du son qu'on entend.</summary>
    void Mouth(float dt) { float to = _say == null ? _s == S.Beg ? .55f + .12f * MathF.Sin(_clock * 30) : 0 : _say.Call == "tambour" ? 0 : MathF.Pow(_say.Open(_sayT), .6f) * (K == BirdKind.Pigeon || K == BirdKind.Cuckoo ? .12f : .52f); Beak = to > Beak ? Ease(Beak, to, 60, dt) : Ease(Beak, to, 28, dt); if (_say != null) { Puff = MathF.Max(Puff, .25f + to * .5f); if (_say.Call == "tambour") { if (Props && _sayT > -.05f) { Strike(.02f, .15f * (.5f - .5f * MathF.Sin(_sayT * 110))); TailPitch = M.Prop(Pitch, Crouch); } else HeadPitch = -.30f - .20f * MathF.Max(0, MathF.Sin(_sayT * 110)); } } }
    void Lids(float dt) { _blink -= dt; if (_blink < -.09f) _blink = Rnd(1, 6); Blink = _blink < 0 ? 1 : 0; }
}
