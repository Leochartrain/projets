using System.Numerics;
namespace SousBois.Sim;

/// <summary>Écureuil roux : par bonds au sol, tête en haut ou en bas sur les troncs, dans les charpentières et d'un arbre à l'autre.
/// Ses envies suivent la saison ; un danger l'envoie au tronc le plus proche, puis derrière lui.</summary>
public sealed class Squirrel : Mammal
{
    public enum Where { Ground, Trunk, Bough, Air } public enum Act { Watch, Sniff, Dig, Tamp, Eat, Buds, Groom, Rest, Hide, Cling, Flick, Tussle }
    static readonly Senses S = new(15, 48, 34, 0, 20, 70, .38f), SK = new(8, 34, 24, 0, 22, 60, .30f); /* les jeunes sont bien moins farouches (LPO Rhône, 2020) */
    public Where On { get; private set; } public readonly Vector2 Home; public readonly bool Kit; public Drey? Nest; public Litter? Litter; public Squirrel? Lead; public int Rank; /* femelle poursuivie par ses prétendants */ public bool Chased { get; private set; }
    readonly Canopy C; BarkHold? _bark; BoughHold? _bough; LeapHold? _leap; Action? _land; float _in;
    public Squirrel(Fauna f, string skin, BeastModel m, Vector2 home, int seed, bool kit = false) : base(f, skin, m, Species4.Squirrel, kit ? SK : S, home, seed, seed) { C = f.Canopy; Home = home; Kit = kit; Accel = 7; Turn = 9; Wide = .06f; _act = Act.Watch; _t = Rnd(1, 4); _tree = Rnd(40, 160); }

    // ---- où il est
    public Stem? Tree => On switch { Where.Trunk => _bark!.T, Where.Bough => _bough!.B.T, _ => null }; public Hold? Surface => On switch { Where.Trunk => _bark, Where.Bough => _bough, Where.Air => _leap, _ => null };
    public override Vector3 Pos => On switch { Where.Trunk => _bark!.Point(L(_bark.At)), Where.Bough => _bough!.Point(L(_bough.At)), Where.Air => _leap!.Place, _ => base.Pos };
    Vector3 Out => On switch { Where.Trunk => new(MathF.Cos(_bark!.Az), 0, MathF.Sin(_bark.Az)), _ => Vector3.UnitY }; public override Vector3 EyeAt => Pos + Out * (Q.Leg * (Q.Sit > .5f ? 2.2f : 1.1f)); public float Up => On == Where.Ground ? 0 : Pos.Y - F.Relief.Height(P.X, P.Y);
    static Vector3 L(Vector2 p) => new(p.X, 0, p.Y); static Quaternion Y(float a) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, a);
    (Vector3, Quaternion) Stance => On switch { Where.Trunk => (Pos, _bark!.Frame(L(_bark.At)) * Y(Yaw)), Where.Bough => (Pos, _bough!.Frame(L(_bough.At)) * Y(Yaw)), _ => (base.Pos, Y(Yaw)) };

    // ---- déplacements
    bool _run, _flow; float _ta, _tb, _tv; float? _face; /* _flow : passe le point sans ralentir */
    protected override void Place()
    {
        var h = Surface; var at = On switch { Where.Trunk => _bark!.At, Where.Bough => _bough!.At, Where.Air => Vector2.Zero, _ => P }; float yaw = On == Where.Air ? 0 : Yaw; if (h != Q.On) Q.Take(h, at, yaw); else { Q.At = at; Q.Yaw = yaw; } Q.Speed = Speed; Q.Leap = On == Where.Air ? Math.Clamp(_leap!.U, .01f, .99f) : 0;
    }
    protected override void Drive(float dt)
    {
        if (On == Where.Ground) { base.Drive(dt); return; }
        if (On == Where.Air) { _leap!.U += dt / _leap.Time; if (_leap.U >= 1) { var l = _land!; _land = null; l(); } }
        else if (On == Where.Trunk)
        {
            var b = _bark!; float want = 0; if (_run)
            {
                float dz = _ta - b.H, dx = Wrap(_tb - b.Az) * b.R, l = MathF.Sqrt(dz * dz + dx * dx); if (l < (_flow ? .14f : .035f) + Speed * .03f) { _run = false; if (_flow) want = _tv; }
                else { float e = Wrap(MathF.Atan2(dx, dz) - Yaw); Yaw = Wrap(Yaw + Math.Clamp(e, -11 * dt, 11 * dt)); want = (_flow ? _tv : MathF.Min(_tv, .3f + 6 * l)) * (1 - .92f * Relief.Smoothstep(.45f, 1.5f, MathF.Abs(e))); }
            }
            else if (_face is { } f && Wrap(f - Yaw) is var e && MathF.Abs(e) > .02f) Yaw = Wrap(Yaw + Math.Clamp(e, -5 * dt, 5 * dt));
            Speed += Math.Clamp(want - Speed, -18 * dt, 10 * dt); if (Speed > .01f) b.Move(Yaw, Speed * dt); else Speed = 0;
        }
        else
        {
            var b = _bough!; float want = 0; if (_run) { float e = _ta - b.S; if (MathF.Abs(e) < .03f + Speed * .02f) { _run = false; if (_flow) want = _tv; } else { float d = Wrap((e > 0 ? 0 : MathF.PI) - Yaw); Yaw = Wrap(Yaw + Math.Clamp(d, -10 * dt, 10 * dt)); if (MathF.Abs(d) < .6f) want = _flow ? _tv : MathF.Min(_tv, .25f + 5 * MathF.Abs(e)); } }
            Speed += Math.Clamp(want - Speed, -18 * dt, 8 * dt); if (Speed > .01f) b.S = Math.Clamp(b.S + MathF.Cos(Yaw) * Speed * dt, .14f, b.B.Length - .06f); else Speed = 0;
        }
        var p = Pos; P = new(p.X, p.Z);
    }
    /// <summary>Vers l'avant et vers l'extérieur, pour les prises de vue.</summary>
    public (Vector3 Fwd, Vector3 Up) Axes { get { var q = Stance.Item2; return (Vector3.Transform(-Vector3.UnitZ, q), Vector3.Transform(Vector3.UnitY, q)); } }
    void Fly(Vector3 a, Quaternion qa, Vector3 b, Quaternion qb, float v, Action land, Hold? to = null) { _leap = new(a, qa, b, qb, v) { From = Surface, To = to }; _land = land; On = Where.Air; _run = false; Mark(); }
    void ToBark(BarkHold h, float yaw, float v = 3.4f) { var (a, qa) = Stance; var l = L(h.At); Fly(a, qa, h.Point(l), h.Frame(l) * Y(yaw), v, () => { _bark = h; On = Where.Trunk; Yaw = yaw; Mark(); }, h); }
    void ToLimb(BoughHold h, float yaw, float v = 3.0f) { var (a, qa) = Stance; var l = L(h.At); Fly(a, qa, h.Point(l), h.Frame(l) * Y(yaw), v, () => { _bough = h; On = Where.Bough; Yaw = yaw; Mark(); }, h); }
    void ToSoil(Vector2 p, float yaw, float v = 2.8f) { var (a, qa) = Stance; Fly(a, qa, new(p.X, F.Soil(p.X, p.Y), p.Y), Y(yaw), v, () => { P = p; Yaw = yaw; On = Where.Ground; Speed = MathF.Min(v, 1.6f); Mark(); }); }
    /// <summary>Place l'écureuil sur un tronc sans transition (mise en place du matin).</summary>
    public void Settle(Stem t, float h, float az, float yaw = 0) { _bark = new(t, h, az); On = Where.Trunk; Yaw = yaw; Speed = 0; var p = Pos; P = new(p.X, p.Z); }
    public void Settle(Bough g, float s) { _bough = new(g, s); On = Where.Bough; Yaw = 0; Speed = 0; var p = Pos; P = new(p.X, p.Z); }

    // ---- étapes : une envie devient une suite de gestes simples
    enum K { Walk, Mount, Climb, Out, Along, In, Down, Cross, Stay, Enter } readonly record struct Job(K K, float A = 0, float B = 0, float V = 0, Vector2 To = default, Stem? T = null, Bough? G = null, Act Act = Act.Watch, Gap Gap = default);
    readonly Queue<Job> _q = new(); Job _job; bool _busy, _fresh, _rest; float _t; int _tries; Act _act; Stem? _ps; Bough? _pb; float _tree;
    void Drop() { _q.Clear(); _busy = false; _run = false; _face = null; if (On == Where.Ground) Halt(); } void From() { _ps = Tree; _pb = On == Where.Bough ? _bough!.B : null; }
    void Stay(Act a, float s) => _q.Enqueue(new(K.Stay, s, Act: a));
    void Back(float v) { if (_pb != null) { _q.Enqueue(new(K.Along, .36f, V: v)); _q.Enqueue(new(K.In)); _pb = null; } }
    void Descend(Vector2 toward, float v) { Back(v); if (_ps is not { } t) return; var d = toward - t.At; float az = MathF.Atan2(d.Y, d.X); _q.Enqueue(new(K.Climb, t.Foot(F.Relief, az, t.Radius(.5f) + .3f) + .55f, az, MathF.Min(v, 1.9f))); _q.Enqueue(new(K.Down)); _ps = null; }
    void OnFoot(Vector2 p, float v) { Descend(p, v); _q.Enqueue(new(K.Walk, V: v, To: p)); }
    void Up_(Stem t, float h, float az, float v)
    {
        if (_ps == t) { Back(v); _q.Enqueue(new(K.Climb, h, az, v)); return; } if (_ps != null) Descend(t.At, v); var from = On == Where.Ground ? P : Tree?.At ?? P; var d = from - t.At; d = d.LengthSquared() < .01f ? Vector2.UnitX : Vector2.Normalize(d); _q.Enqueue(new(K.Walk, .22f, V: v, To: t.At + d * (t.Radius(.4f) * 1.25f + .42f))); _q.Enqueue(new(K.Mount, T: t)); _q.Enqueue(new(K.Climb, h, az, v)); _ps = t;
    }
    void Onto(Bough g, float s, float v) { if (_pb == g) { _q.Enqueue(new(K.Along, s, V: v)); return; } Up_(g.T, g.H + .10f, g.Az, v); _q.Enqueue(new(K.Out, G: g)); _q.Enqueue(new(K.Along, s, V: v)); _pb = g; }
    void Jump(in Gap g, float v) { _q.Enqueue(new(K.Along, g.S, V: v)); _q.Enqueue(new(K.Cross, Gap: g)); _ps = g.To; _pb = g.G; }
    void Work(float dt)
    {
        if (!_busy) { if (_q.Count == 0) { From(); Plan(); if (_q.Count == 0) Stay(Act.Watch, 2); } _job = _q.Dequeue(); _busy = _fresh = true; } if (Do(_job, dt)) _busy = false; _fresh = false;
    }
    bool Do(in Job j, float dt)
    {
        switch (j.K)
        {
            case K.Walk:   // des bonds, un arrêt, des bonds : il ne traverse jamais un découvert d'une traite, sauf s'il fuit
                float near = j.A > 0 ? j.A : .20f; if (On != Where.Ground || Dist(j.To) < near + Speed * .05f) { Halt(); return true; } _t -= dt; if (_fresh) { _t = Rnd(.5f, 1.5f); _rest = false; _tries = 0; Go(j.To, j.V, near * .8f); }
                if (j.V < 3.2f && _t <= 0) { _rest = !_rest; if (_rest) { Halt(); _t = Rnd(.25f, 1.3f); _act = Act.Watch; } else { Go(j.To, j.V, near * .8f); _t = Rnd(.4f, 1.3f); } } if (!_rest && !Moving) { if (++_tries > 40) return true; Go(j.To, j.V, near * .8f); } return false;
            case K.Mount: { if (On != Where.Ground || !_fresh) return true; Halt(); var t = j.T!; var d = P - t.At; if (d.Length() > t.Radius(.4f) + 1.8f) return true; float az = MathF.Atan2(d.Y, d.X); ToBark(new(t, t.Foot(F.Relief, az, t.Radius(.4f) + .15f) + .52f, az), 0); return false; }
            case K.Climb: if (On != Where.Trunk) return true; if (_fresh) { _ta = j.A; _tb = j.B; _tv = j.V; _run = true; _flow = j.V > 1.2f && _q.Count > 0 && _q.Peek().K == K.Climb; } return !_run;
            case K.Out: if (On != Where.Trunk || !_fresh) return true; ToLimb(new(j.G!, MathF.Min(.36f, j.G!.Length * .4f)), 0); return false;
            case K.Along: if (On != Where.Bough) return true; if (_fresh) { _ta = Math.Clamp(j.A, .2f, _bough!.B.Length - .1f); _tv = j.V; _run = true; _flow = false; } return !_run;
            case K.In: { if (On != Where.Bough || !_fresh) return true; var g = _bough!.B; ToBark(new(g.T, g.H + .10f + g.R0, g.Az + Rnd(-.4f, .4f)), 0, 2.6f); return false; }
            case K.Down: { if (On != Where.Trunk || !_fresh) return true; var b = _bark!; var o = Vector2.Zero; float az = b.Az; for (int k = 0; k < 9; k++) { az = b.Az + (k % 2 == 0 ? 1 : -1) * k * .22f; o = new Vector2(MathF.Cos(az), MathF.Sin(az)); if (F.Clear(b.T.At.X + o.X * (b.R + .7f), b.T.At.Y + o.Y * (b.R + .7f), .08f) <= 0) break; } ToSoil(b.T.At + o * (b.T.Radius(.4f) * 1.2f + .55f), YawTo(o)); return false; }
            case K.Cross: { if (On != Where.Bough || !_fresh) return true; var g = j.Gap; if (g.G is { } b) { var d = b.At(g.A) - Pos; ToLimb(new(b, g.A), Vector3.Dot(b.Dir(g.A), d) > 0 ? 0 : MathF.PI, 4.2f); } else ToBark(new(g.To, g.A, g.B), 0, 4.2f); return false; }
            case K.Enter: { if (On != Where.Trunk || !_fresh || Nest is not { } n) return true; var (a, qa) = Stance; Fly(a, qa, n.P, qa, 1.6f, () => { Gone = true; _in = Rnd(45, 170); Speed = 0; _busy = false; _q.Clear(); Settle(n.T, n.H, n.Az); }, Surface); Doing = "au nid"; return false; }
            default: if (_fresh) { _act = j.Act; _t = j.A; _step = Rnd(.4f, 1.2f); } Stand(dt); return (_t -= dt) <= 0;
        }
    }
    float _step;
    /// <summary>Petits mouvements sur place pendant une occupation.</summary>
    void Stand(float dt)
    {
        _step -= dt; if (_step > 0) return; _step = Rnd(.7f, 2.4f); if (On == Where.Ground && _act == Act.Sniff) Go(P + Quadruped.Dir(Yaw + Rnd(-1.1f, 1.1f)) * Rnd(.10f, .28f), .5f, .04f); else if (On == Where.Bough && _act == Act.Buds && R.NextSingle() < .22f) { _ta = Math.Clamp(_bough!.S + Rnd(-.35f, .35f), .4f, _bough.B.Firm); _tv = .5f; _run = true; _flow = false; } else if (On == Where.Trunk && _act is Act.Cling or Act.Watch && R.NextSingle() < .25f) _face = R.NextSingle() < .6f ? MathF.PI : 0;
    }

    // ---- envies de saison
    void Plan()
    {
        _state = St.Calm; bool cold = F.Season == Season.Winter, fall = F.Season == Season.Autumn; if (Kit) { Romp(); return; }
        if (Nest != null && Litter is { } l && F.T > _tree) { _tree = F.T + Rnd(300, 620); Up_(Nest.T, Nest.H - .35f, Nest.Az + .5f, 1.6f); Stay(Act.Cling, Rnd(6, 14)); return; }   // la mère passe voir ses petits
        if (cold && Rank == 0 && _chase <= F.T) { Flirt(); return; } Chased = false; if (fall || cold) { if (On == Where.Ground ? R.NextSingle() < (F.T < _tree ? .02f : .30f) : _pb != null || On == Where.Trunk && R.NextSingle() < .5f) { if (On == Where.Ground) { _tree = F.T + Rnd(110, 260); if (Limb(P, 9, 3.2f, 9) is { } g) { Onto(g, Rnd(.5f, 1.3f), 1.9f); Stay(R.NextSingle() < .6f ? Act.Eat : Act.Rest, Rnd(16, 55)); } return; } Forage(cold); return; } if (On == Where.Ground) { Forage(cold); return; } Forage(cold); return; }
        // printemps et été : la vie se passe dans les branches
        if (_pb is { } here && R.NextSingle() < .62f) { float u = R.NextSingle(); if (u < .45f) { _q.Enqueue(new(K.Along, Rnd(.5f, here.Firm), V: Rnd(.7f, 1.6f))); Stay(u < .3f ? Act.Buds : Act.Eat, Rnd(18, 60)); return; } var gaps = C.Gaps(here.T); var mine = gaps.Where(x => x.From == here && x.G != Nest?.G).ToArray(); if (mine.Length > 0 && Vector2.Distance(mine[0].To.At, Home) < 20) { Jump(mine[R.Next(mine.Length)], 1.9f); Stay(Act.Watch, Rnd(1, 4)); return; } Stay(u < .8f ? Act.Groom : Act.Rest, Rnd(8, 40)); return; }
        if (On == Where.Ground && F.T < _tree - 200 && R.NextSingle() < .5f) { Forage(false); return; } if (_ps == null || R.NextSingle() < .8f) { if (Limb(_ps?.At ?? P, _ps == null ? 9 : .5f, 4, 13) is { } g) { Onto(g, Rnd(.6f, g.Firm), 1.8f); Stay(Act.Buds, Rnd(25, 80)); return; } }
        if (R.NextSingle() < (F.Season == Season.Summer ? .35f : .5f)) Forage(false); else if (Limb(Home, 11, 4, 13) is { } far) { Onto(far, Rnd(.6f, far.Firm), 1.8f); Stay(Act.Buds, Rnd(20, 70)); }
    }
    /// <summary>Au sol : flairer, gratter, manger assis ou enterrer plus loin, l'œil toujours levé entre deux.</summary>
    void Forage(bool cold)
    {
        var p = Patch(Vector2.Lerp(P, Home, .3f), 1.3f, 5.5f); OnFoot(p, Rnd(1.3f, 2.1f)); Stay(Act.Sniff, Rnd(1.6f, 5)); float r = R.NextSingle(); if (cold) { if (r < .5f) { Stay(Act.Dig, Rnd(2.5f, 5)); Stay(Act.Eat, Rnd(16, 45)); } else if (r < .7f) Stay(Act.Watch, Rnd(1.5f, 5)); return; }
        if (r < .30f) Stay(Act.Eat, Rnd(12, 38)); else if (r < .66f && F.Season == Season.Autumn) { var q = Patch(p, 1.6f, 5); OnFoot(q, Rnd(1.7f, 2.5f)); Stay(Act.Dig, Rnd(1.8f, 3.6f)); Stay(Act.Tamp, Rnd(1.0f, 2.0f)); Stay(Act.Watch, Rnd(.8f, 2.4f)); } else if (r < .82f) Stay(Act.Watch, Rnd(1.5f, 6));
    }
    Vector2 Patch(Vector2 c, float min, float max) { var best = c; float top = -9; for (int k = 0; k < 8; k++) { var p = Around(c, min, max); float s = Rnd(0, .5f) + MathF.Min(F.Relief.TrailAt(p.X, p.Y), 3) * .3f - (F.Walker.Present ? 3 * Relief.Smoothstep(17, 9, Vector2.Distance(p, new(F.Walker.P.X, F.Walker.P.Z))) : 0) - .02f * Vector2.Distance(p, Home); if (s > top) { top = s; best = p; } } return best; }
    /// <summary>Une charpentière solide dans un arbre proche.</summary>
    Bough? Limb(Vector2 c, float r, float low, float high)
    {
        Bough? best = null; float top = -9; int n = 0; foreach (var p in C.Around(c, r)) { if (++n > 14) break; var t = _ps != null && _ps.T.X == p.X && _ps.T.Z == p.Z ? _ps : C.Of(p); foreach (var g in t.Boughs) { if (g.H < low || g.H > high || g.Length < 1.2f || g.R0 < .016f || Nest?.G == g) continue; float s = Rnd(0, 1.6f) - .08f * Vector2.Distance(t.At, P) - .05f * g.H; if (s > top) { top = s; best = g; } } } return best;
    }

    // ---- poursuites : chacun suit la trace de celui qui le précède
    readonly record struct Pace(float S, Where On, Stem? T, Bough? G, float A, float B, Vector3 P); readonly List<Pace> _trace = []; float _len, _ts, _chase; bool _joined;
    void Mark() { var p = Pos; float d = _trace.Count == 0 ? 0 : Vector3.Distance(p, _trace[^1].P); _len += d; _trace.Add(On switch { Where.Trunk => new(_len, On, _bark!.T, null, _bark.H, _bark.Az, p), Where.Bough => new(_len, On, _bough!.B.T, _bough.B, _bough.S, 0, p), _ => new(_len, On, null, null, 0, 0, p) }); if (_trace.Count > 700) _trace.RemoveRange(0, 200); }
    /// <summary>Course folle : au sol, autour des troncs, dans les branches et retour.</summary>
    void Flirt()
    {
        Chased = true; float v = Rnd(3.0f, 4.0f); int n = R.Next(2, 5); for (int k = 0; k < n; k++)
        {
            Stem? t = null; float top = -9; int c = 0; foreach (var p in C.Around(k == 0 ? P : _ps?.At ?? P, 10)) { if (++c > 16) break; float s = Rnd(0, 1) - .04f * Vector2.Distance(new(p.X, p.Z), Home); if (s > top && (_ps == null || p.X != _ps.T.X)) { top = s; t = C.Of(p); } } if (t == null) break;
            float h = Rnd(2.2f, 5.5f), az = Rnd(0, MathF.Tau); Up_(t, h, az, v); int turns = R.Next(1, 4); for (int i = 0; i < turns; i++) { az += Rnd(1.6f, 3.0f) * (R.Next(2) * 2 - 1); h = Math.Clamp(h + Rnd(-1.6f, 1.6f), 1.2f, 7); _q.Enqueue(new(K.Climb, h, az, v)); }
        }
        if (R.NextSingle() < .5f && _ps is { } last && Limb(last.At, .5f, 3, 9) is { } g) Onto(g, Rnd(.6f, 1.6f), v); Stay(Act.Watch, Rnd(4, 10)); _chase = F.T + Rnd(70, 190);
    }
    /// <summary>Se tient à distance voulue derrière le meneur, sur le chemin exact qu'il a pris.</summary>
    void Follow(Squirrel lead, float gap, float vmax, float dt)
    {
        var l = lead._trace; if (l.Count < 2) { Idle(dt); return; }
        if (!_joined || _ts < l[0].S) { int at = -1; float top = 2.2f; for (int i = l.Count - 1; i >= 0; i--) { float d = Vector3.Distance(l[i].P, Pos); if (l[i].On != Where.Air && d < top) { top = d; at = i; } } if (at >= 0) { _joined = true; _ts = l[at].S; Drop(); } else { if (!_busy && _q.Count == 0) { From(); if (lead.Tree is { } t) { var f = lead.On == Where.Trunk ? lead._bark!.H : lead._bough!.B.H; Up_(t, MathF.Max(1, f - .6f), MathF.Atan2(lead.P.Y - t.At.Y, lead.P.X - t.At.X), vmax * .8f); } else if (lead.On == Where.Ground) OnFoot(lead.P + Vector2.Normalize(P - lead.P + new Vector2(.01f, 0)) * gap, vmax * .8f); else { Idle(dt); return; } } Work(dt); return; } }
        float left = lead._len - _ts - gap, v = Math.Clamp(left * 2.6f, 0, vmax); if (v < .12f || lead.On == Where.Air && left < .4f) { _run = false; if (On == Where.Ground) Halt(); Idle(dt); return; }
        int k = l.FindIndex(m => m.S > _ts + .001f && m.On != Where.Air); if (k < 0) { Idle(dt); return; } while (k < l.Count - 1 && l[k].On != Where.Air && l[k].S < _ts + .16f && Same(l[k + 1])) k++; var n = l[k]; _act = Act.Cling; Doing = "poursuit";
        if (!Same(n)) { _ts = n.S; if (n.On == Where.Ground) { var p = new Vector2(n.P.X, n.P.Z); ToSoil(p, YawTo(p - P)); } else if (n.On == Where.Trunk) ToBark(new(n.T!, n.A, n.B), k + 1 < l.Count && l[k + 1].A < n.A - .02f ? MathF.PI : 0, 3.8f); else ToLimb(new(n.G!, n.A), k + 1 < l.Count && l[k + 1].A < n.A - .02f ? MathF.PI : 0, 3.8f); return; }
        if (On == Where.Ground) { var p = new Vector2(n.P.X, n.P.Z); Go(p, v, .05f); } else { _ta = n.A; _tb = n.B; _tv = v; _run = _flow = true; } if (Vector3.Distance(Pos, n.P) < .12f + Speed * .04f) _ts = n.S;
    }
    bool Same(in Pace m) => m.On == On && (On == Where.Ground || On == Where.Trunk && m.T == _bark!.T || On == Where.Bough && m.G == _bough!.B);
    float _idle; void Idle(float dt) { _idle -= dt; if (_idle <= 0) { _idle = Rnd(1.5f, 6); float r = R.NextSingle(); _act = On == Where.Ground ? r < .35f ? Act.Sniff : r < .6f ? Act.Watch : r < .85f ? Act.Flick : Act.Groom : r < .5f ? Act.Flick : r < .8f ? Act.Cling : Act.Groom; if (On == Where.Trunk) _face = R.NextSingle() < .5f ? 0 : MathF.PI; } Stand(dt); }

    // ---- jeux des petits
    /// <summary>Le meneur de la bande grimpe, redescend, tourne autour du tronc ; il se fatigue vite.</summary>
    void Romp()
    {
        var n = Nest!; float low = n.T.Foot(F.Relief, 0, 1) + 1.3f, high = n.H + 1.4f; if (On != Where.Trunk) { Up_(n.T, n.H - .5f, n.Az + Rnd(-1, 1), 1.4f); return; }
        int c = Litter is { Lead: var l } && l == this ? R.Next(3, 7) : 1; float h = _bark!.H, az = _bark.Az, v = c > 1 ? Rnd(1.5f, 2.7f) : Rnd(.5f, 1.2f); int s = R.Next(2) * 2 - 1; for (int i = 0; i < c; i++) { az += s * Rnd(.5f, 2.3f); if (R.NextSingle() < .3f) s = -s; h = Math.Clamp(h + Rnd(-1.5f, 1.5f) + (4.5f - h) * .10f, low, high); _q.Enqueue(new(K.Climb, h, az, v)); } float r = R.NextSingle(); Stay(r < .45f ? Act.Cling : r < .7f ? Act.Watch : r < .88f ? Act.Groom : Act.Flick, Rnd(1.2f, 7));
    }
    /// <summary>Rentre au nid à toutes pattes.</summary>
    public void Bolt() { if (Gone || _state == St.Escape || Nest is not { } n) return; _state = St.Escape; Lead = null; _joined = false; if (On != Where.Air) Drop(); else { _q.Clear(); } _bolt = true; }
    bool _bolt; public void Inside(float secs) { Gone = true; _in = secs; Settle(Nest!.T, Nest.H, Nest.Az); }

    // ---- peur
    enum St { Calm, Wary, Escape, Hidden } St _state; float _safe; bool _high; public bool Hidden => _state == St.Hidden;
    protected override void OnCry(Cry c) { float d = Vector3.Distance(c.P, Pos); if (c.Call == "epervier" && d < 38) { Mind.Alarm(.5f, c.P); Hear(c.P, 4); } else if (c.Call == "alarme" && d < 36) { Mind.Alarm(.40f, c.P); Hear(c.P, 4); } else if (d < 14) Hear(c.P, 1); }
    Mood Feel() { float a = Mind.Arousal * (Up > 4 ? .60f : 1); return a > .88f ? Mood.Flee : a > .66f ? Mood.Avoid : a > .42f ? Mood.Alert : a > .2f ? Mood.Vigilant : Mood.Calm; }
    /// <summary>Le côté du tronc que la menace ne voit pas.</summary>
    float Far(Stem t) => MathF.Atan2(t.T.Z - Mind.Threat.Z, t.T.X - Mind.Threat.X);
    void React(Mood m, float dt)
    {
        if (Kit) { if (m >= Mood.Alert && _state != St.Escape) Litter?.Alarm(); if (_bolt) { _bolt = false; Drop(); From(); var n = Nest!; Up_(n.T, n.H - .28f, n.Az + .35f, 2.9f); _q.Enqueue(new(K.Enter)); } return; }
        if (_state is St.Calm && m == Mood.Vigilant && On == Where.Ground && !Chased) { _state = St.Wary; Drop(); Stay(Act.Watch, Rnd(3, 7)); }
        else if (_state is St.Calm or St.Wary && m >= Mood.Alert && !(Up > 4 && m == Mood.Alert && Vector3.Distance(F.Walker.P, Pos) > 14 && F.Walker.Present)) Escape(m);
        else if (_state == St.Hidden)
        {
            var t = Tree; if (t == null) { _state = St.Calm; return; } if (m <= Mood.Vigilant) _safe -= dt; if (_safe <= 0) { _state = St.Calm; Drop(); return; } if (m >= Mood.Avoid && !_high) { _high = true; Escape(m); return; }
            if (On == Where.Trunk && !_run && MathF.Abs(Wrap(Far(t) - _bark!.Az)) > .42f) { _ta = _bark.H + Rnd(-.1f, .25f); _tb = Far(t) + Rnd(-.15f, .15f); _tv = 1.1f; _run = true; _flow = false; }   // il garde le tronc entre lui et le marcheur
        }
    }
    void Escape(Mood m)
    {
        _state = St.Escape; Chased = false; Drop(); From(); Mind.Fled(Pos, F.T); var t = _ps; if (t == null) { float top = 1e9f; var w = new Vector2(Mind.Threat.X, Mind.Threat.Z); foreach (var p in C.Around(P, 16)) { var q = new Vector2(p.X, p.Z); float d = Vector2.Distance(q, P), s = d + 5 * MathF.Max(0, Vector2.Dot(Vector2.Normalize(q - P), Vector2.Normalize(w - P))) + (p.R < .13f ? 3 : 0); if (s < top) { top = s; t = C.Of(p); } } } if (t == null) { _state = St.Calm; return; }
        float g = t.Foot(F.Relief, 0, 1), h = MathF.Min(t.Top - 2, MathF.Max(On == Where.Trunk ? _bark!.H + 1.2f : 0, g + (m >= Mood.Flee ? Rnd(6.5f, 10) : m == Mood.Avoid ? Rnd(4.5f, 7) : Rnd(2.6f, 4.5f)))); Up_(t, h, Far(t), m >= Mood.Avoid ? 5.2f : 3.6f); Stay(Act.Hide, .5f); _safe = Rnd(28, 75);
    }

    protected override void Think(float dt)
    {
        Listening(dt); if (Kit && Litter is { } lt && lt.Kits[0] == this) lt.Step(F, dt);
        if (Gone) { if ((_in -= dt) <= 0 && Mind.Arousal < .2f && Nest is { } n && F.T > .5f) { Gone = false; _state = St.Calm; _bolt = false; var qa = _bark!.Frame(L(_bark.At)); var h = new BarkHold(n.T, n.H - .42f, n.Az + Rnd(.3f, .6f) * (R.Next(2) * 2 - 1)); var l = L(h.At); Fly(n.P, qa * Y(MathF.PI), h.Point(l), h.Frame(l) * Y(MathF.PI), 1.2f, () => { _bark = h; On = Where.Trunk; Yaw = MathF.PI; Mark(); }, h); Stay(Act.Cling, Rnd(1, 5)); } else return; }
        if (_trace.Count == 0 || On != Where.Air && Vector3.Distance(Pos, _trace[^1].P) > .05f) Mark(); var m = Feel(); if (On != Where.Air)
        {
            React(m, dt); if (_state is St.Escape && !_busy && _q.Count == 0) { _state = St.Hidden; _act = Act.Hide; } if (_state == St.Hidden) { _act = Act.Hide; _face ??= 0; }
            else if (_state == St.Calm && Lead is { Gone: false } a && (a._state == St.Calm || Kit)) { if (Kit) Follow(a, .30f + .34f * Rank, 3.2f, dt); else if (a.Chased) Follow(a, .55f + .75f * Rank, 5.2f, dt); else Follow(a, 2.2f + 2.4f * Rank, 1.7f, dt); } else { _joined = false; Work(dt); }
        }
        Attitude(dt, m);
    }

    /// <summary>Posture du moment.</summary>
    void Attitude(float dt, Mood m)
    {
        Q.Graze = Q.Lie = Q.Curl = Q.Sit = Q.Hands = Q.Plume = Q.Jerk = Q.Dig = Q.Alert = Q.Crouch = 0; Q.Chew = false; Q.Breath = 1.7f; Q.Cling = On == Where.Trunk ? 1 : 0; Q.Down = On == Where.Trunk ? Relief.Smoothstep(.15f, .75f, -MathF.Cos(Yaw)) : 0; bool go = Speed > .12f; if (On == Where.Air) { Watch(null); Doing = "saute"; return; }
        if (go) { Watch(null); Doing = _state == St.Escape ? "file à l'abri" : Lead != null || Chased || Kit ? "poursuite" : On == Where.Ground ? "bondit" : On == Where.Trunk ? "grimpe" : "court sur une branche"; return; }
        bool fear = m >= Mood.Vigilant && Mind.Danger > .08f; var threat = Mind.Threat; switch (_act)
        {
            case Act.Hide: Doing = "se cache derrière le tronc"; Q.Alert = .6f; Q.Breath = 2.2f; if (_safe % 13 < 1.1f) Q.Jerk = 1; Watch(null); break;
            case Act.Watch: Doing = fear ? "guette" : "observe"; Q.Alert = 1; Q.Plume = .45f; if (On != Where.Trunk) Q.Sit = .85f; if (fear) { Watch(threat); if (On == Where.Ground) Face(new(threat.X, threat.Z), 3, dt); } else Scan(dt, 1.1f); break;
            case Act.Sniff: Doing = "flaire"; Q.Graze = 1; Q.Plume = .12f; Watch(null); break;
            case Act.Dig: Doing = F.Season == Season.Autumn ? "enterre" : "déterre"; Q.Graze = .9f; Q.Dig = 1; Q.Plume = .2f; Watch(null); break;
            case Act.Tamp: Doing = "tasse la terre"; Q.Graze = .75f; Q.Dig = -1; Q.Plume = .2f; Watch(null); break;
            case Act.Eat: Doing = "grignote"; Q.Sit = 1; Q.Hands = 1; Q.Chew = true; Q.Plume = 1; if (Clock % 7 < 1.3f) Scan(dt, 1); else Watch(null); break;
            case Act.Buds: Doing = "mange des bourgeons"; { bool reach = Clock % 11 < 4; Q.Sit = reach ? .35f : 1; Q.Hands = reach ? .2f : 1; Q.Chew = !reach; Q.Plume = reach ? .5f : 1; if (reach) Scan(dt, 1.4f); else Watch(null); } break;
            case Act.Groom: Doing = "se toilette"; Q.Sit = .9f; Q.Hands = .72f + .28f * MathF.Sin(Clock * 13); Q.Plume = .9f; Watch(null); if (On == Where.Trunk) { Q.Sit = 0; Q.Alert = .3f; } break;
            case Act.Rest: Doing = "se repose"; Q.Lie = .75f; Q.Plume = 1; Q.Breath = .9f; Scan(dt, 4); break;
            case Act.Flick: Doing = "bat de la queue"; Q.Alert = .8f; Q.Plume = .5f; Q.Jerk = Clock % 1.6f < .7f ? 1 : 0; if (Lead is { } l) Watch(l.EyeAt); else Scan(dt, 1.4f); break;
            case Act.Tussle: Doing = "se chamaille"; Q.Jerk = .7f; Q.Crouch = .5f + .5f * MathF.Sin(Clock * 9); if (Lead is { } k) Watch(k.EyeAt); break;
            default: Doing = "accroché au tronc"; Q.Alert = .7f; if (fear) Watch(threat); else Scan(dt, 1.5f); break;
        }
    }
}

/// <summary>Une portée : les jeux ont un meneur, les autres suivent à la queue leu leu, puis tout le monde souffle.</summary>
public sealed class Litter(Drey n)
{
    public readonly Drey Nest = n; public readonly List<Squirrel> Kits = []; public Squirrel? Lead; float _t = 4; public int Alarms;
    /// <summary>Un seul a peur, tous rentrent.</summary>
    public void Alarm() { Alarms++; Lead = null; foreach (var k in Kits) k.Bolt(); }
    public void Step(Fauna f, float dt)
    {
        if ((_t -= dt) > 0) return; var o = Kits.Where(k => !k.Gone && k.Mind.Arousal < .3f).ToList(); if (Lead != null || o.Count < 2) { Lead = null; foreach (var k in Kits) k.Lead = null; _t = f.Rnd.NextSingle() * 9 + 3; return; }
        Lead = o[f.Rnd.Next(o.Count)]; Lead.Lead = null; int r = 0; foreach (var k in o) if (k != Lead) { k.Lead = Lead; k.Rank = ++r; } _t = f.Rnd.NextSingle() * 16 + 9;
    }
}
