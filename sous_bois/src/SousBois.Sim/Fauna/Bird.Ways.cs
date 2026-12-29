using System.Numerics;
namespace SousBois.Sim;

/// <summary>Manières propres à quelques espèces : la bande de mésanges à longue queue et sa nichée, le grimpereau, le roitelet, la corneille.</summary>
public sealed partial class Bird
{
    // ---- la bande : suivre, glaner, nourrir
    public Band? Band; /* retard sur la bande, tourné à l'envers des autres, heure du dernier repas */ public float Slack; public bool Back; public float Fed; Rail? _rail; Bird? _ward; float _s1, _nap; public bool InRow => _rail != null && _s is S.Row or S.Beg or S.Preen; S Rest => _rail != null ? S.Row : S.Perch;
    /// <summary>Déjà en place au début de la matinée.</summary>
    public void Alight() { _rail = Band!.Rail; _s1 = Band.Slot(this); Sit(_rail!.At(_s1)); Fwd = Vector3.Normalize((Back ? -1 : 1) * _rail.Front + At.Dir * Rnd(-.25f, .25f)); Fwd = Vector3.Normalize(Fwd - Up * Vector3.Dot(Fwd, Up)); _yaw = MathF.Atan2(-Fwd.X, -Fwd.Z); _s = S.Row; _t = Rnd(1, 16); Fed = -Rnd(0, 200); _bole = null; }
    public void Put(Spot s) { Sit(s); _s = S.Perch; _t = Rnd(.3f, 3); _yaw = MathF.Atan2(-Fwd.X, -Fwd.Z); _feedAt = Rnd(5, 110); }
    void Flocking()
    {
        var b = Band!; bool brood = b.Rail != null; if (Child && brood) { if (Mind.Mood >= Mood.Alert) { _t = Rnd(2, 5); return; } var seat = b.Join(this); Go(seat, "rejoint les autres", true); _rail = b.Rail; _then = S.Row; return; }
        if (brood && Food) { if (b.Feeder == null && b.Safe && _quiet <= 0 && b.Ward() is { } w) { _ward = w; var seat = b.Join(this, w); Go(seat, "porte la becquée", true); _rail = b.Rail; _then = S.Feed; } else _t = Rnd(.6f, 1.8f); return; }
        if (brood && _clock > _feedAt && At.Dir != Vector3.Zero) { _feedAt = _clock + Rnd(60, 150); Food = true; _peck = .36f; _t = Rnd(.6f, 1.4f); return; } if (R.NextSingle() < .02f) { _s = S.Preen; _t = Rnd(3, 11); return; }
        var c = b.Place(this); float far = Vector2.Distance(c, Flat); if (far < 5 && MathF.Abs(Up.Y) > .5f && R.NextSingle() < .2f) { TurnAbout(); _t = Rnd(.5f, 1.8f); return; }
        Go((far < 5.5f && R.NextSingle() < .6f ? A.Perch(this, Flat, 1.6f, K.Low, K.High) : null) ?? A.Perch(this, c, brood ? 9 : far > 12 ? 3.5f : 5, K.Low, K.High) ?? At, far > 9 ? "suit la bande" : "glane");
    }
    /// <summary>Dans la rangée : gonflé, ventre sur la branche, il somnole, regarde passer le monde, se toilette, se serre quand la place s'ouvre.</summary>
    void Row(float dt, ref float pitch, ref float puff, ref float tail)
    {
        var b = Band!; Doing = "serré contre les autres"; puff = 1.0f; pitch = .02f; tail = -.06f; if (b.Rail != _rail) { if (_nap >= 0) { _nap = -1; _t = Rnd(.2f, 7); } if (_t <= 0) { _nap = 0; _rail = null; Flocking(); } return; }
        if (b.Feeder is { Food: true } f && Vector3.Distance(f.Pos, Pos) < 5) { Parent = f; _s = S.Beg; _t = 12; _nap = 0; return; } if (_turn <= 0 && Vector3.Dot(Fwd, _rail!.Front) * (Back ? -1 : 1) < -.2f && R.NextSingle() < dt * 1.5f) TurnAbout();
        if (_nap > 0) { _nap -= dt; Doing = "somnole"; _hy *= .97f; _hp = -.12f; _head = MathF.Max(_head, .2f); if (_nap <= 0) _t = Rnd(1, 6); return; } if (_t > 0) return; float r = R.NextSingle(); _t = Rnd(3, 14); if (r < .4f) _nap = Rnd(4, 26); else if (r < .62f) { _s = S.Preen; _t = Rnd(3, 9); } else if (r < .72f) _flick = 1; else if (r < .80f) Back = !Back;
    }
    /// <summary>Se rapproche de sa place le long de la branche, à petits pas.</summary>
    void Slide(float dt) { if (_rail == null || Band!.Rail != _rail || _s is not (S.Row or S.Beg or S.Preen or S.Feed or S.Freeze)) return; float to = Band.Slot(this) - _s1; if (MathF.Abs(to) < .0008f) return; _s1 += Math.Clamp(to, -.085f * dt, .085f * dt); At = _rail.At(_s1); Crouch = MathF.Max(0, Crouch - dt * .02f); }
    /// <summary>L'adulte, posé contre un jeune : un regard, la becquée bec à bec, un regard autour, départ.</summary>
    void Nurse(ref float pitch, float dt)
    {
        Doing = "nourrit la nichée"; _turnIn += dt; if (_ward is { InRow: true } w) { float k = Sm(.35f, .6f, _turnIn) * Sm(1.2f, .95f, _turnIn); if (_turnIn < 1.3f) { _look = w.EyeAt + w.Up * .002f; _head = .1f; } pitch = .05f + .10f * k; if (_turnIn > .8f && Food) { Food = false; w.Fed = Band!.Clock; w._nap = 0; } } else if (_turnIn > .5f) _t = MathF.Min(_t, .1f); if (_t <= 0) { _ward = null; Band!.Leave(this); _rail = null; _s = S.Perch; _t = 0; Go(A.Perch(this, Flat, 7, K.Low, K.High) ?? A.Perch(this, Home, 12, K.Low, K.High) ?? At, "repart chasser"); }
    }
    /// <summary>Un coup de bec dans les feuilles ou sous le rameau, au-dessus, en dessous, de côté.</summary>
    void Glean(float dt, ref float pitch)
    {
        if (_peck <= 0) { if (K.Glean > 0 && At.Dir != Vector3.Zero && Mind.Mood == Mood.Calm && _say == null && R.NextSingle() < dt * K.Glean) { _peck = .36f; _look = null; _hy = Rnd(-1.1f, 1.1f); _dig = Rnd(-.6f, .55f); _head = .5f; } return; }
        _peck -= dt; float w = MathF.Sin(MathF.PI * Math.Clamp(1 - _peck / .36f, 0, 1)); pitch += _dig * .7f * w; _hp = _dig * w; _head = MathF.Max(_head, .12f); if (_peck <= 0) _dig = 0;
    }

    // ---- le grimpereau : toujours vers le haut, en spirale, puis le pied de l'arbre suivant
    float _spin; void Creep(float dt, ref float pitch, ref float tail)
    {
        if (_bole is not { } b) { _s = S.Perch; return; } Doing = "grimpe"; pitch = .02f; tail = -.18f; if (_hopT >= 0) return; if (_say is { Call: "chant" }) { Doing = "chante"; _hp = .12f; _head = MathF.Max(_head, .1f); return; }
        if (Mind.Mood >= Mood.Vigilant && A.F.Walker.Present && Walk < K.Flight * 1.8f) { Doing = "aplati sur l'écorce"; _peck = 0; pitch = .10f; _hop = MathF.Max(_hop, .5f); } // il compte sur sa couleur
        if (_peck > 0) { _peck -= dt; float w = .5f + .5f * MathF.Sin(_clock * 6.2f); _look = null; Strike(.07f * w, .22f * w); _hy = .30f * MathF.Sin(_clock * 1.9f); _head = .2f; pitch = Pitch; Doing = "sonde l'écorce"; return; }
        if ((_hop -= dt) > 0) return; if (Male && Voice != null && _gap <= 0 && _quiet <= 0 && Mind.Arousal < .3f && R.NextSingle() < K.Song[(int)A.F.Season]) { if (A.Rival(this) || !Say(Tune, 1)) _gap = Rnd(1, 4); else { _gap = _say!.Length + Rnd(K.GapLow, K.GapHigh); return; } } else if (_gap <= 0) _gap = Rnd(4, 20);
        if (_hops <= 0) { _hops = R.Next(3, 9); if (R.NextSingle() < .55f) { _peck = Rnd(.5f, 2.6f); _hop = .1f; return; } _bh = _spin * Rnd(.30f, .75f); } float y = _by + MathF.Cos(_bh) * K.Hop, az = _baz + MathF.Sin(_bh) * K.Hop / MathF.Max(.05f, b.R); y = MathF.Max(y, A.Foot(b.T, az) + .2f); _hops--; if (y > b.Top || _t <= 0 && _hops <= 0 && y > 2) { _s = S.Perch; _t = 0; Next(); return; }
        _by = y; _baz = az; var s = A.OnBark(b, y, az, _bh); _from = Pos; _to = s.P; _goal = s; _hopT = 0; Up = s.Up; Fwd = s.Dir; At = s; _hop = _hops > 0 ? Rnd(.03f, .10f) : Rnd(.2f, 1.3f);
    }

    // ---- le roitelet : quelques battements d'ailes sur place devant une feuille
    bool ToLeaf() { if (A.Perch(this, Vector2.Lerp(Home, Flat, .7f), 5, K.Low, K.High) is not { } s) return false; var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, s.Dir) + new Vector3(1e-4f, 0, 0)) * (R.Next(2) * 2 - 1); _leafAt = s.P; Go(new(s.P + side * .13f + s.Dir * Rnd(-.1f, .1f) - Vector3.UnitY * .03f, Vector3.UnitY, s.Dir), "vole vers une feuille"); _then = S.Hover; return true; } Vector3 _leafAt;
    void Hovering(float dt)
    {
        Doing = "vole sur place"; _t -= dt; _flapPh += dt * K.Flap * 1.25f; Beat = false; float s = MathF.Sin(_flapPh * MathF.Tau), c = MathF.Cos(_flapPh * MathF.Tau); Flap = .15f + 1.0f * s; Hand = -.5f * c; Fold = Ease(Fold, .10f + .25f * MathF.Max(0, c), 34, dt); Air = Ease(Air, 1, 18, dt); Tuck = Ease(Tuck, .45f, 9, dt); Fan = Ease(Fan, .8f, 9, dt); var d = _leafAt - _goal.P; d.Y = 0; d = Vector3.Normalize(d); Fwd = Vector3.Normalize(d + Vector3.UnitY * .75f); Up = Vector3.Normalize(Vector3.UnitY - Fwd * Fwd.Y); _yaw = MathF.Atan2(-d.X, -d.Z); Bank = Ease(Bank, 0, 9, dt);
        Pos = _goal.P + new Vector3(MathF.Sin(_clock * 7.3f), MathF.Sin(_clock * 9.1f) * .7f, MathF.Cos(_clock * 6.1f)) * .012f + d * (.05f * Sm(.35f, .2f, _t) * Sm(.05f, .2f, _t)); Pitch = Ease(Pitch, -.35f, 9, dt); HeadPitch = Ease(HeadPitch, -.25f, 12, dt); HeadYaw = Ease(HeadYaw, 0, 9, dt); HeadRoll = Ease(HeadRoll, 0, 9, dt); if (_t <= 0) { Go(A.Perch(this, Flat, 3.5f, K.Low, K.High) ?? A.Perch(this, Home, 12, K.Low, K.High) ?? At, "glane"); _v = .6f; }
    }

    // ---- la corneille : longues haltes à la cime, séries de cris bien en vue, vols directs au-dessus des houppiers
    void Crow()
    {
        var mate = A.Birds.FirstOrDefault(b => b.K == K && b != this); float r = R.NextSingle(); if (mate is { Flying: false } && Vector3.Distance(mate.Pos, Pos) > 32 && R.NextSingle() < (Male ? .35f : .9f)) { if (A.Treetop(this, mate.Flat, 16) is { } by) { Go(by, "rejoint l'autre"); return; } }
        if (r < .34f && Voice != null && _quiet <= 0 && Mind.Arousal < .3f) { _s = S.Sing; _t = Rnd(14, 60); _gap = Rnd(.4f, 3); return; } if (r < .62f) { _s = S.Preen; _t = Rnd(8, 26); return; } if (!Male && r < .85f) { _t = Rnd(12, 45); return; }
        float a = Rnd(0, MathF.Tau); if (A.Treetop(this, Home + new Vector2(MathF.Cos(a), MathF.Sin(a)) * Rnd(5, K.Territory * .8f), 26) is { } to) Go(to, "survole la futaie"); else _t = 3;
    }
}
