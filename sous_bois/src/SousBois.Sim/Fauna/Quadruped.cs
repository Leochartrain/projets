using System.Numerics;
namespace SousBois.Sim;

/// <summary>Allure propre à une espèce. Les longueurs sont déduites du modèle.</summary>
public sealed record Gait
{
    /// <summary>Hauteur des pas (part de la patte), flexion du carpe en l'air, souplesse du dos au galop, balancement de la tête.</summary>
    public float Lift = .13f, Fold = 1.25f, Spine = .22f, Nod = .05f;
    /// <summary>Port du cou en marchant (angle vers le bas), au repos éveillé, tête baissée pour manger.</summary>
    public float NeckWalk = .45f, NeckIdle = .12f, NeckAlert = -.06f; public float HeadLevel = .5f;
    /// <summary>Vitesses sans dimension (v / racine de g x patte) du passage au trot et au galop.</summary>
    public float Trot = .72f, Gallop = 1.65f; public float Bound = 1; public float TailRest = 0, TailRun = 0, TailSwing = .1f;
    /// <summary>Petites bêtes sauteuses : foulée plus longue, part de vrai saut dans le galop, extension des pattes en vol, vivacité des gestes (1 : gros gibier).</summary>
    public float Stride = 1, Hop = 0, Stretch = 1, Quick = 1;
    /// <summary>Cou trop court pour atteindre le sol : angle le plus bas de la tête, et de combien l'avant-train s'abaisse.</summary>
    public float NeckLow = 2.7f, Stoop = 0;
}

/// <summary>Un mammifère qui marche : pattes posées qui ne glissent pas, corps porté par les appuis, regard et oreilles.
/// Entrées : position, cap, vitesse et intentions. Sortie : position et rotation de chaque os dans le monde.</summary>
public sealed class Quadruped
{
    public readonly BeastModel M; public readonly Gait G; public readonly float Leg, Size; readonly Func<float, float, float> _land; float _ground(float x, float z) => On is { } h ? h.Ground(x, z) : _land(x, z);
    // ---- commandes, posées par le comportement
    public Vector2 At; public float Yaw, Speed; public Vector3? Look; public Vector3? Hear;
    /// <summary>De 0 à 1 : brouter, être couché, couché en rond, vigilance, ramassé sur soi.</summary>
    public float Graze, Lie, Curl, Alert, Crouch; /* cou tendu et museau levé, gueule ouverte */ public float Bell, Mouth; public bool Chew; public float Breath = .25f; /* saut : avancement de 0 à 1 */ public float Leap;
    /// <summary>Assis sur l'arrière-train, mains à la poitrine (0) ou à la bouche (1), queue relevée, coups de queue, collé au tronc, tête en bas, mains qui grattent (1) ou tassent (-1).</summary>
    public float Sit, Hands, Plume, Jerk, Cling, Down, Dig; float _sit, _hands, _plume, _jerk, _cling, _down, _dig; /* surface qui porte la bête, si ce n'est pas le sol */ public Hold? On { get; private set; }
    // ---- pose calculée
    public readonly Vector3[] Pos = new Vector3[Bone.Count]; public readonly Quaternion[] Rot = new Quaternion[Bone.Count]; public float Puff; public float Blink; public Vector3 Nose, Eye;
    // ---- état interne
    readonly Vector3[] _foot = new Vector3[4], _from = new Vector3[4]; readonly float[] _swing = new float[4], _dur = new float[4]; readonly bool[] _air = new bool[4]; float _phase, _yaw0, _turn, _graze, _lie, _curl, _alert, _crouch, _bell, _mouth, _speed, _pitch, _roll, _y, _breath, _chew, _t, _blinkAt, _height; Vector2 _look, _lookV; readonly Vector2[] _ear = new Vector2[2]; readonly float[] _flick = new float[2]; readonly Vector2[] _tail = new Vector2[3]; Vector2 _at0; bool _started; readonly Random _r;
    readonly Vector3[] _home = new Vector3[4]; readonly float[,] _len = new float[4, 3]; readonly float[] _fold0 = new float[4], _reach0 = new float[4]; readonly Vector3[] _toe = new Vector3[4]; readonly float _keel, _hip;
    /// <summary>Vitesse d'appui de chaque pied au dernier pas de calcul (m/s) : doit rester nulle au sol.</summary>
    public readonly float[] Slip = new float[4]; public bool Grounded(int k) => !_air[k]; public Vector3 Foot(int k) => On is { } h ? h.Point(_foot[k]) : _foot[k];
    /// <summary>Pied qui vient de se poser (pour le bruit des pas).</summary>
    public int Step = -1; public readonly bool[] Fell = new bool[4]; // au trot, deux pieds tombent à la fois

    public Quadruped(BeastModel m, Gait g, Func<float, float, float> ground, int seed)
    {
        M = m; G = g; _land = ground; _r = new(seed); var j = m.Joint; Leg = (j[Bone.FrontR + 1].Y + j[Bone.HindR + 1].Y) / 2; Size = j[Bone.Pelvis].Z - j[Bone.Neck1].Z; _keel = Keel(m, Leg); _hip = j[Bone.HindR + 1].Y;
        for (int k = 0; k < 4; k++) { int b = Bone.Leg(k); _home[k] = m.Tip[b + 4]; _home[k].Y = 0; for (int i = 0; i < 3; i++) _len[k, i] = Vector3.Distance(j[b + 1 + i], j[b + 2 + i]); _toe[k] = m.Tip[b + 4] - j[b + 4]; var u = Vector3.Normalize(j[b + 3] - j[b + 2]); var v = Vector3.Normalize(j[b + 4] - j[b + 3]); _fold0[k] = MathF.Acos(Math.Clamp(Vector3.Dot(u, v), -1, 1)); _reach0[k] = Vector3.Distance(j[b + 1], j[b + 4]); }
    }
    /// <summary>Hauteur du sternum : point le plus bas du tronc (sommets portés par le poitrail et le rein).</summary>
    static float Keel(BeastModel m, float leg)
    {
        var l = m.Levels[Math.Min(1, m.Levels.Length - 1)]; float y = 99; for (int i = 0; i < l.P.Length; i++) { int best = 0; for (int k = 1; k < 4; k++) if (l.W[i * 4 + k] > l.W[i * 4 + best]) best = k; if (l.B[i * 4 + best] is Bone.Chest or Bone.Loin && l.W[i * 4 + best] > .6f) y = MathF.Min(y, l.P[i].Y); }
        return y > 90 ? leg * .55f : y * m.Scale;
    }
    static float S(float a, float b, float v) => Relief.Smoothstep(a, b, v); static Quaternion Q(Vector3 axis, float a) => Quaternion.CreateFromAxisAngle(axis, a);
    static Quaternion Arc(Vector3 a, Vector3 b) { a = Vector3.Normalize(a); b = Vector3.Normalize(b); float d = Vector3.Dot(a, b); if (d > .999999f) return Quaternion.Identity; if (d < -.9999f) return Q(Vector3.UnitX, MathF.PI); var c = Vector3.Cross(a, b); return Quaternion.Normalize(new(c, 1 + d)); }
    static float Ease(float v, float to, float rate, float dt) => v + (to - v) * (1 - MathF.Exp(-rate * dt)); static float Wrap(float a) => MathF.IEEERemainder(a, MathF.Tau);
    static Vector3 Flat(Vector2 p, float y) => new(p.X, y, p.Y);
    /// <summary>Direction du regard pour un cap donné (0 : vers -Z).</summary>
    public static Vector2 Dir(float yaw) => new(-MathF.Sin(yaw), -MathF.Cos(yaw));

    /// <summary>Place la bête d'un coup, les quatre pieds sous elle.</summary>
    public void Teleport(Vector2 at, float yaw) { At = _at0 = at; Yaw = _yaw0 = yaw; for (int k = 0; k < 4; k++) { _foot[k] = Home(k); _air[k] = false; } _speed = 0; _started = true; _graze = Graze; _lie = Lie; _curl = Curl; _alert = Alert; _y = float.NaN; }
    /// <summary>Change de surface : les pieds se reposent sous la bête, les gestes en cours continuent.</summary>
    public void Take(Hold? h, Vector2 at, float yaw) { On = h; At = _at0 = at; Yaw = _yaw0 = yaw; for (int k = 0; k < 4; k++) { _foot[k] = Home(k); _air[k] = false; } _started = true; _y = float.NaN; _pitch = _roll = 0; }
    Vector3 Rest(int k) { var h = _home[k]; h.X *= 1 + .5f * _cling; if (k > 1) h.Z += (.55f * _down - .20f * _sit) * Leg; if (On is { } o) h.X = Math.Clamp(h.X, -o.Wide, o.Wide); return h; }
    Vector3 Home(int k) { var q = Q(Vector3.UnitY, Yaw); var p = Vector3.Transform(Rest(k), q); return Flat(new(At.X + p.X, At.Y + p.Z), _ground(At.X + p.X, At.Y + p.Z)); }

    public void Update(float dt)
    {
        if (!_started) Teleport(At, Yaw); dt = MathF.Min(dt, .05f); _t += dt; Step = -1; Array.Clear(Fell); var vel = dt > 0 ? (At - _at0) / dt : Vector2.Zero; float turn = dt > 0 ? Wrap(Yaw - _yaw0) / dt : 0; _at0 = At; _yaw0 = Yaw; _turn = Ease(_turn, turn, 8, dt); float v = vel.Length(); _speed = Ease(_speed, v, 10, dt);
        _graze = Ease(_graze, Graze, 2.6f, dt); _alert = Ease(_alert, Alert, 5, dt); _curl = Ease(_curl, Curl, 1.2f, dt); _crouch = Ease(_crouch, Crouch, 5, dt); _sit = Ease(_sit, Sit, 9, dt); _hands = Ease(_hands, Hands, 11, dt); _plume = Ease(_plume, Plume, 6, dt); _jerk = Ease(_jerk, Jerk, 14, dt); _cling = Ease(_cling, Cling, 14, dt); _down = Ease(_down, Down, 12, dt); _dig = Ease(_dig, Dig, 16, dt); _lie += Math.Clamp(Lie - _lie, -dt / 1.6f, dt / 2.2f);
        // ---- allure : longueur de foulée d'Alexander, passage du pas au trot puis au galop selon la vitesse réduite
        float u = v / MathF.Sqrt(9.81f * Leg), tr = S(G.Trot * .86f, G.Trot * 1.1f, u), ga = S(G.Gallop * .9f, G.Gallop * 1.12f, u); float stride = Leg * 2.3f * G.Stride * MathF.Pow(MathF.Max(u, .12f), .6f) * (1 + .35f * ga * G.Bound), freq = v / stride, duty = .66f - .10f * S(.2f, .7f, u) - .12f * tr - .16f * ga; bool idle = v < .09f; if (!idle) _phase = (_phase + freq * dt) % 1;
        Span<float> off = [.75f + .25f * tr - (.38f + .08f * G.Hop) * ga, .25f + .25f * tr - .08f * G.Hop * ga, .5f - .40f * ga * G.Bound - .30f * ga * (1 - G.Bound), 0]; float lift = Leg * G.Lift * (.75f + .45f * tr + .9f * ga);
        int moving = 0; for (int k = 0; k < 4; k++) if (_air[k]) moving++;
        for (int k = 0; k < 4; k++)
        {
            if (!_air[k]) _foot[k].Y = _ground(_foot[k].X, _foot[k].Z); var was = _foot[k]; var home = Home(k);
            if (Leap > 0) { float h = 4 * Leap * (1 - Leap) * Leg * .75f, reach = (k < 2 ? .42f : -.42f) * G.Stretch * Leg * MathF.Sin(MathF.PI * MathF.Min(1, Leap * 1.15f)); var d = Dir(Yaw); _foot[k] = home + new Vector3(d.X * reach, h * (k < 2 ? 1.25f : .8f), d.Y * reach); _air[k] = true; _from[k] = _foot[k]; _swing[k] = .9f; _dur[k] = .1f; Slip[k] = 0; continue; }
            if (idle || _lie > .02f)
            {
                if (_air[k]) { _swing[k] += dt / _dur[k]; Fly(k, home, lift * .7f); }
                else { float e = new Vector2(home.X - _foot[k].X, home.Z - _foot[k].Z).Length(); if (_lie > .6f) _foot[k] = home; else if (e > Leg * .13f && (moving == 0 || G.Quick < .6f && moving < 2)) { Lift(k, .34f * G.Quick); moving++; } }
            }
            else
            {
                float p = _phase + off[k]; p -= MathF.Floor(p); bool swing = p > duty;
                if (swing && !_air[k]) Lift(k, 1); if (_air[k]) { float st = duty / freq, sw = (1 - duty) / freq; if (swing) _swing[k] = MathF.Max(_swing[k], (p - duty) / (1 - duty)); else _swing[k] = 1; var to = home + Flat(vel, 0) * (sw * (1 - _swing[k]) + st * .5f); to.Y = _ground(to.X, to.Z); Fly(k, to, lift); }
            }
            Slip[k] = _air[k] || _lie > .02f ? 0 : dt > 0 ? new Vector2(_foot[k].X - was.X, _foot[k].Z - was.Z).Length() / dt : 0;
        }
        Body(dt, u, tr, ga, vel); Neck(dt, u); for (int k = 0; k < 4; k++) Limb(k, tr, ga); Tail(dt, u); Eyelid(dt); if (_lie < .02f && _curl > .5f && Curl < .5f) _curl = 0; if (On != null) Carry(On);
    }
    /// <summary>Reporte la pose calculée à plat sur la surface qui porte la bête.</summary>
    void Carry(Hold h) { Span<float> len = stackalloc float[16]; for (int k = 0; k < 4; k++) for (int j = 0; j < 4; j++) { int b = Bone.Leg(k) + j; len[k * 4 + j] = Vector3.Distance(Pos[b], Pos[b + 1]); } for (int i = 0; i < Bone.Count; i++) { var l = Pos[i]; Pos[i] = h.Point(l); Rot[i] = Quaternion.Normalize(h.Frame(l) * Rot[i]); } Nose = h.Point(Nose); Eye = h.Point(Eye); for (int k = 0; k < 4; k++) for (int j = 0; j < 4; j++) { int b = Bone.Leg(k) + j; var v = Pos[b + 1] - Pos[b]; float l = v.Length(); if (l > 1e-5f) Pos[b + 1] = Pos[b] + v * (len[k * 4 + j] / l); } /* l'arrondi du tronc ne doit pas étirer les pattes */ }
    Vector3 Seen(Vector3 w) => On is { } h ? h.Local(w, Flat(At, Leg)) : w;
    void Lift(int k, float dur) { _air[k] = true; _from[k] = _foot[k]; _swing[k] = 0; _dur[k] = dur; }
    void Fly(int k, Vector3 to, float h) { float s = MathF.Min(_swing[k], 1); if (s >= 1) { _foot[k] = to; _air[k] = false; Step = k; Fell[k] = true; return; } float e = s * s * (3 - 2 * s); var p = Vector3.Lerp(_from[k], to, e); float g = _ground(p.X, p.Z); p.Y = MathF.Max(MathF.Max(p.Y, g), float.Lerp(_from[k].Y, to.Y, e)) + h * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(s, .85f)), 1.2f); _foot[k] = p; }

    Quaternion _body; float _flex;
    void Body(float dt, float u, float tr, float ga, Vector2 vel)
    {
        var f = Dir(Yaw); var r = new Vector2(-f.Y, f.X); float zf = (_home[0].Z + _home[1].Z) / 2, zh = (_home[2].Z + _home[3].Z) / 2, w = _home[0].X; float Gr(Vector2 p) => _ground(p.X, p.Y); var F = At - f * zf; var H = At - f * zh; float gf = (Gr(F + r * w) + Gr(F - r * w)) / 2, gh = (Gr(H + r * w) + Gr(H - r * w)) / 2, gr = Gr(At + r * w), gl = Gr(At - r * w), dz = zh - zf;
        float c = MathF.Tau * _phase, amp = S(.05f, .3f, u); // le corps monte et descend deux fois par foulée au pas et au trot, une fois au galop
        float bob = Leg * amp * ((1 - ga) * (.012f + .022f * tr) * MathF.Cos(2 * c + 1.2f + 1.6f * tr) + ga * (.10f * MathF.Sin(c - 1.9f) + G.Hop * .34f * (.55f + MathF.Sin(c - .85f)))); float rock = ga * .15f * MathF.Sin(c + .35f) + (1 - ga) * amp * .012f * MathF.Sin(2 * c); float sway = (1 - tr) * amp * .035f * MathF.Sin(c + .6f); _flex = Ease(_flex, ga * G.Spine * MathF.Sin(c + 1.0f), 30, dt);
        float slope = MathF.Atan2(gf - gh, dz); float quick = MathF.Sqrt(G.Quick); _pitch = Ease(_pitch, slope * .92f, 7 / quick, dt); _roll = Ease(_roll, MathF.Atan2(gr - gl, 2 * w) * .35f, 6 / quick, dt); float t = -zf / dz; float y = float.Lerp(gf, gh, t); _y = float.IsNaN(_y) ? y : Ease(_y, y, 14 / G.Quick, dt);
        float lie = _lie * _lie * (3 - 2 * _lie); float jump = Leap > 0 && On == null ? 4 * Leap * (1 - Leap) * Leg * .8f : 0; _height = _y + jump + bob - _crouch * Leg * .16f - _cling * Leg * .24f - MathF.Abs(slope) * Leg * .05f - lie * (_keel - Leg * .035f); float kneel = MathF.Sin(MathF.PI * _lie) * .16f * (Lie > .5f ? -1 : 1);
        _body = Quaternion.Normalize(Q(Vector3.UnitY, Yaw) * Q(Vector3.UnitX, _pitch + rock + kneel + (Leap > 0 && On == null ? .5f * MathF.Cos(MathF.PI * Leap) : 0)) * Q(Vector3.UnitZ, _roll + sway + lie * .07f - Math.Clamp(_turn * vel.Length() * .06f, -.2f, .2f)));
        _breath += dt * Breath * MathF.Tau; Puff = MathF.Sin(_breath) * (.010f + .012f * S(.4f, 1.6f, Breath)); var j = M.Joint; var o = Flat(At, _height); if (_sit > .001f) { var hip = (j[Bone.HindR + 1] + j[Bone.HindL + 1]) / 2; var at = o + Vector3.Transform(hip, _body); at.Y -= _sit * _hip * .40f; _body = Quaternion.Normalize(_body * Q(Vector3.UnitX, .95f * _sit)); o = at - Vector3.Transform(hip, _body); } if (_graze * G.Stoop > .001f) { var hip = (j[Bone.HindR + 1] + j[Bone.HindL + 1]) / 2; var at = o + Vector3.Transform(hip, _body); _body = Quaternion.Normalize(_body * Q(Vector3.UnitX, -G.Stoop * _graze * (1 - _sit))); o = at - Vector3.Transform(hip, _body); } Vector3 W(Vector3 p) => o + Vector3.Transform(p, _body);
        float bend = Math.Clamp(_turn * .10f, -.35f, .35f) + _curl * lie * .30f; Rot[Bone.Loin] = _body; Pos[Bone.Loin] = W(j[Bone.Loin]); Rot[Bone.Pelvis] = Quaternion.Normalize(_body * Q(Vector3.UnitY, -bend * .8f) * Q(Vector3.UnitX, _flex + .28f * _sit)); Pos[Bone.Pelvis] = Pos[Bone.Loin] + Vector3.Transform(j[Bone.Pelvis] - j[Bone.Loin], Rot[Bone.Pelvis]);
        Rot[Bone.Chest] = Quaternion.Normalize(_body * Q(Vector3.UnitY, bend) * Q(Vector3.UnitX, -_flex * .7f - .36f * _sit)); Pos[Bone.Chest] = Pos[Bone.Loin] + Vector3.Transform(j[Bone.Chest] - j[Bone.Loin], Quaternion.Slerp(_body, Rot[Bone.Chest], .5f));
    }

    void Neck(float dt, float u)
    {
        var j = M.Joint; var c = Rot[Bone.Chest]; var baseP = Pos[Bone.Chest] + Vector3.Transform(j[Bone.Neck1] - j[Bone.Chest], c); float lie = _lie;
        // regard : écart de cap et de hauteur par rapport au poitrail, réparti sur le cou et la tête
        Vector2 want = Vector2.Zero; if (Look is { } lw) { var l = Seen(lw); var d = Vector3.Transform(l - (baseP + Vector3.Transform(j[Bone.Head] - j[Bone.Neck1], c)), Quaternion.Inverse(c)); float yaw = MathF.Atan2(-d.X, -d.Z), pit = MathF.Atan2(d.Y, MathF.Sqrt(d.X * d.X + d.Z * d.Z)); want = new(Math.Clamp(yaw, -2.0f, 2.0f), Math.Clamp(pit + .55f * _sit, -.9f, .7f)); }
        want *= 1 - .85f * _graze; if (_curl > .1f) want = Vector2.Lerp(want, new(2.35f, -.45f), _curl * lie * (Look == null ? 1 : .55f)); float w = (7 + 7 * _alert) / MathF.Sqrt(G.Quick); /* ressort amorti, solution exacte : stable même quand l'image ralentit */ var off = _look - want; var push = _lookV + off * w; float damp = MathF.Exp(-w * dt); _look = want + (off + push * dt) * damp; _lookV = (_lookV - push * (w * dt)) * damp; float nod = G.Nod * MathF.Sin(MathF.Tau * _phase * 2 + .5f) * S(.05f, .3f, u) * (1 - S(1.2f, 1.8f, u));
        float carry = float.Lerp(G.NeckIdle, G.NeckWalk, S(.08f, .4f, u)); carry = float.Lerp(carry, .30f, S(1.1f, 1.8f, u)); _bell = Ease(_bell, Bell, 2.4f, dt); _mouth = Ease(_mouth, Mouth, 16, dt); carry = float.Lerp(float.Lerp(carry, G.NeckAlert, _alert) + lie * .10f + nod, .86f, _bell); float target = 0;
        if (_graze > .01f)   // le cou descend jusqu'à ce que le museau atteigne la végétation
        { float lo = 0, hi = G.NeckLow; for (int k = 0; k < 9; k++) { float m = (lo + hi) / 2; var n = Chain(c, baseP, m, 0, 0, false); if (n.Y > _ground(n.X, n.Z) + Leg * .06f) lo = m; else hi = m; } target = (lo + hi) / 2 + .03f * MathF.Sin(_t * 2.1f); }
        Chain(c, baseP, float.Lerp(carry, target, S(0, 1, _graze)), _look.X * (1 - .6f * _bell), _look.Y * (1 - _graze) * (1 - _bell) + .78f * _bell, true);
        _chew = Chew ? _chew + dt * (_graze > .5f ? 9.5f : 7.0f) / G.Quick : 0; float open = MathF.Max(Chew ? .10f + .08f * MathF.Sin(_chew) : 0, _mouth * .46f); Rot[Bone.Jaw] = Quaternion.Normalize(Rot[Bone.Head] * Q(Vector3.UnitX, -open) * Q(Vector3.UnitY, Chew ? .10f * MathF.Cos(_chew) : 0)); Pos[Bone.Jaw] = Pos[Bone.Head] + Vector3.Transform(j[Bone.Jaw] - j[Bone.Head], Rot[Bone.Head]);
        for (int k = 0; k < 2; k++)
        {
            float side = k == 0 ? 1 : -1; var to = new Vector2(.15f * side, 0); if (Hear is { } hw) { var h = Seen(hw); var d = Vector3.Transform(h - Pos[Bone.Head], Quaternion.Inverse(Rot[Bone.Head])); float a = MathF.Atan2(d.X, -d.Z); to = new(Math.Clamp(a - .5f * side, side > 0 ? -.5f : -1.9f, side > 0 ? 1.9f : .5f), .1f); }
            to = Vector2.Lerp(to, new(-.25f * side, .12f), _alert * (Hear == null ? 1 : .45f)); if (_graze > .5f && Hear == null) to = new(side * (.5f + .5f * MathF.Sin(_t * .7f + k * 2.1f)), -.15f); if (u > 1.5f) to = new(side * 1.0f, -.35f);
            _flick[k] -= dt; if (_flick[k] < -2 && _r.NextSingle() < dt * .35f) _flick[k] = .22f; var fl = _flick[k] > 0 ? MathF.Sin(_flick[k] / .22f * MathF.PI * 3) * .5f : 0; _ear[k] = Vector2.Lerp(_ear[k], to, 1 - MathF.Exp(-9 * dt)); int b = Bone.EarR + k;
            Rot[b] = Quaternion.Normalize(Rot[Bone.Head] * Q(Vector3.UnitY, -_ear[k].X * .75f) * Q(Vector3.UnitX, _ear[k].Y - .35f * MathF.Abs(_ear[k].X)) * Q(Vector3.UnitZ, fl * side)); Pos[b] = Pos[Bone.Head] + Vector3.Transform(j[b] - j[Bone.Head], Rot[Bone.Head]);
        }
        Nose = Pos[Bone.Head] + Vector3.Transform(M.Tip[Bone.Head] - j[Bone.Head], Rot[Bone.Head]); Eye = Vector3.Lerp(Pos[Bone.Head], Nose, .35f);
    }
    /// <summary>Cou et tête pour une inclinaison donnée ; renvoie le bout du museau.</summary>
    Vector3 Chain(Quaternion c, Vector3 at, float down, float yaw, float pitch, bool keep)
    {
        var j = M.Joint; var q1 = Quaternion.Normalize(c * Q(Vector3.UnitY, yaw * .34f) * Q(Vector3.UnitX, -down * .62f + pitch * .15f)); var q2 = Quaternion.Normalize(q1 * Q(Vector3.UnitY, yaw * .30f) * Q(Vector3.UnitX, -down * .38f + pitch * .2f)); var p2 = at + Vector3.Transform(j[Bone.Neck2] - j[Bone.Neck1], q1); var p3 = p2 + Vector3.Transform(j[Bone.Head] - j[Bone.Neck2], q2);
        // la tête garde à peu près son horizon : elle rattrape l'inclinaison du cou
        float level = down < 1.1f ? down * (.55f + .45f * G.HeadLevel) : 1.1f * (.55f + .45f * G.HeadLevel) - (down - 1.1f) * .35f; var qh = Quaternion.Normalize(q2 * Q(Vector3.UnitY, yaw * .36f) * Q(Vector3.UnitX, level + pitch * .65f - .55f * _sit) * Q(Vector3.UnitZ, yaw * .08f)); if (keep) { Rot[Bone.Neck1] = q1; Rot[Bone.Neck2] = q2; Rot[Bone.Head] = qh; Pos[Bone.Neck1] = at; Pos[Bone.Neck2] = p2; Pos[Bone.Head] = p3; }
        return p3 + Vector3.Transform(M.Tip[Bone.Head] - j[Bone.Head], qh);
    }

    void Limb(int k, float tr, float ga)
    {
        int b = Bone.Leg(k); bool front = k < 2; var j = M.Joint; int hold = front ? Bone.Chest : Bone.Pelvis; var R = Rot[hold]; Vector3 W(Vector3 p) => Pos[hold] + Vector3.Transform(p - j[hold], R); var fwd = Vector3.Transform(-Vector3.UnitZ, R); var side = Vector3.Transform(Vector3.UnitX, R) * (k % 2 == 0 ? 1 : -1); float l1 = _len[k, 0], l2 = _len[k, 1], l3 = _len[k, 2];
        float s = _air[k] ? _swing[k] : 0, curl = _air[k] ? MathF.Sin(MathF.PI * MathF.Pow(s, .7f)) : 0; var yaw = Q(Vector3.UnitY, Yaw); float tilt = _air[k] ? -1.15f * curl * (1 - .5f * s) : 0; var back = (Home(k) - _foot[k]); float late = _air[k] ? 0 : S(.16f, .5f, Vector2.Dot(new(back.X, back.Z), Dir(Yaw)) / Leg) * .75f; tilt -= late;
        if (!front && _down > .001f) yaw *= Q(Vector3.UnitY, (k % 2 == 0 ? -1 : 1) * MathF.PI * .92f * _down); /* tête en bas, le pied arrière se retourne */ var qf = Quaternion.Normalize(yaw * Q(Vector3.UnitX, _pitch * .8f + tilt)); var T = _foot[k]; if (front) Paw(k, side, ref T, ref qf); var toe = Vector3.Transform(_toe[k], qf); var F = T - toe; // boulet
        // omoplate ou hanche : accompagne la patte
        var top = W(j[b]); var rest = Vector3.Transform(j[b + 1] - j[b], R); var aim = F - top; var dir0 = Vector3.Transform(j[b + 4] - j[b], R); var sw = Quaternion.Slerp(Quaternion.Identity, Arc(dir0, aim), front ? .30f : .12f); var A = top + Vector3.Transform(rest, sw); var up = Vector3.Normalize(top - F);
        float D = Vector3.Distance(A, F), fold = front ? _fold0[k] * Math.Clamp(1 + 3 * (1 - D / _reach0[k]), .2f, 4) + G.Fold * curl * (1 + .25f * tr) : Math.Clamp(_fold0[k] * (1 + 2.3f * (1 - D / _reach0[k])), .10f, 2.3f); fold = Math.Clamp(fold, .02f, 2.5f); float lr = MathF.Sqrt(l2 * l2 + l3 * l3 + 2 * l2 * l3 * MathF.Cos(fold)); var pole = front ? -fwd : fwd;
        var E = Joint(A, ref F, l1, lr, pole + side * (front ? .12f : .18f)); var ef = Vector3.Normalize(F - E); float cb = Math.Clamp((l2 * l2 + lr * lr - l3 * l3) / (2 * l2 * lr), -1, 1); var n = -pole; n = Vector3.Normalize(n - ef * Vector3.Dot(n, ef)); var C = E + (ef * cb + n * MathF.Sqrt(1 - cb * cb)) * l2;
        float lie = front ? S(0, .7f, _lie) : S(.3f, 1, _lie);
        if (lie > 0)   // couché : pattes repliées sous le corps
        {
            float g = _ground(A.X, A.Z), th = Leg * .045f; Vector3 G1(Vector3 p, float h) { p.Y = _ground(p.X, p.Z) + h; return p; } Vector3 Go(Vector3 p, Vector3 d, float l, float h) { d = Vector3.Normalize(d); var q = p + d * l; float y = _ground(q.X, q.Z) + h - p.Y; float hz = MathF.Sqrt(MathF.Max(l * l - y * y, 1e-4f)); var f2 = new Vector3(d.X, 0, d.Z); f2 = Vector3.Normalize(f2) * hz; return p + new Vector3(f2.X, MathF.Abs(y) < l ? y : -l * .98f, f2.Z); }
            var E2 = front ? Go(A, -fwd * .9f + side * .20f, l1, Leg * .11f) : Go(A, fwd + side * .55f, l1, Leg * .17f); var C2 = front ? Go(E2, fwd + side * .05f, l2, th) : Go(E2, -fwd + side * .08f, l2, th * 1.2f); var F2 = front ? Go(C2, -fwd - side * .16f, l3, th * .8f) : Go(C2, fwd - side * .12f, l3, th); var T2 = front ? Go(F2, -fwd, _toe[k].Length(), th * .3f) : Go(F2, fwd, _toe[k].Length(), th * .4f);
            Vector3 L(Vector3 p, Vector3 q, Vector3 r, float l) { var d = Vector3.Lerp(p, q, lie) - r; return r + d * (l / MathF.Max(d.Length(), 1e-4f)); } E = L(E, E2, A, l1); C = L(C, C2, E, l2); F = L(F, F2, C, l3); T = L(T, T2, F, _toe[k].Length());
        }
        void Put(int i, Vector3 p, Vector3 q, Quaternion baseR) { Pos[i] = p; Rot[i] = Quaternion.Normalize(Arc(Vector3.Transform(M.Joint[Math.Min(i + 1, b + 4)] - M.Joint[i], baseR), q - p) * baseR); } Put(b, top, A, R); Put(b + 1, A, E, R); Put(b + 2, E, C, R); Put(b + 3, C, F, R); Pos[b + 4] = F; Rot[b + 4] = Quaternion.Normalize(Arc(Vector3.Transform(_toe[k], R), T - F) * R);
    }
    /// <summary>Mains : elles tiennent la nourriture à la bouche, se croisent sur la poitrine, grattent la terre ou la tassent.</summary>
    void Paw(int k, Vector3 side, ref Vector3 T, ref Quaternion qf)
    {
        var j = M.Joint; if (_dig is > .01f or < -.01f) { float a = _t * (_dig > 0 ? 42 : 24) + (_dig > 0 ? k * MathF.PI : 0), m = MathF.Abs(_dig); var f = Flat(Dir(Yaw), 0); T += (f * (.30f * MathF.Cos(a) + .25f) + Vector3.UnitY * MathF.Max(0, MathF.Sin(a)) * (_dig > 0 ? .30f : .45f)) * (Leg * m); }
        float s = S(.12f, .75f, _sit); if (s <= 0) return; var h = Rot[Bone.Head]; var c = Rot[Bone.Chest]; var mouth = Pos[Bone.Head] + Vector3.Transform((M.Tip[Bone.Head] - j[Bone.Head]) * .90f + new Vector3(0, -.13f * Leg, 0), h) + side * (.10f * Leg); var chest = Pos[Bone.Chest] + Vector3.Transform(new Vector3(0, -.42f * Leg, -.62f * Leg), c) + side * (.17f * Leg);
        T = Vector3.Lerp(T, Vector3.Lerp(chest, mouth, _hands), s); qf = Quaternion.Normalize(Quaternion.Slerp(qf, Quaternion.Slerp(Q(Vector3.UnitY, Yaw) * Q(Vector3.UnitX, -.7f), h * Q(Vector3.UnitX, .75f), _hands), s));
    }
    /// <summary>Articulation du milieu entre a et c. Si c est trop loin, il est ramené à portée.</summary>
    static Vector3 Joint(Vector3 a, ref Vector3 c, float l1, float l2, Vector3 pole)
    { var d = c - a; float D = MathF.Max(d.Length(), 1e-4f); var u = d / D; float m = Math.Clamp(D, MathF.Abs(l1 - l2) * 1.002f + 1e-4f, (l1 + l2) * .9992f); c = a + u * m; float x = (l1 * l1 - l2 * l2 + m * m) / (2 * m); var p = pole - u * Vector3.Dot(pole, u); p = Vector3.Normalize(p); return a + u * x + p * MathF.Sqrt(MathF.Max(0, l1 * l1 - x * x)); }

    void Tail(float dt, float u)
    {
        var j = M.Joint; var q = Rot[Bone.Pelvis]; var p = Pos[Bone.Pelvis] + Vector3.Transform(j[Bone.Tail1] - j[Bone.Pelvis], q); float run = S(.5f, 1.6f, u), rest = float.Lerp(G.TailRest, G.TailRun, run);
        Span<float> raise = [-1.15f - 1.05f * _sit, -.62f, 1.05f]; for (int k = 0; k < 3; k++) { var to = new Vector2(G.TailSwing * MathF.Sin(_t * (1.4f + 5 * run) - k * .9f) - Math.Clamp(_turn * .12f, -.4f, .4f) + _curl * _lie * 1.1f, float.Lerp(rest * (k == 0 ? 1 : .55f), raise[k], _plume) + (G.Hop > 0 ? .26f * run * MathF.Sin(MathF.Tau * _phase - .9f * k + .6f) : .06f * MathF.Sin(MathF.Tau * _phase * 2 - k)) + _jerk * .42f * MathF.Sin(_t * 23 - 1.0f * k)); _tail[k] = Vector2.Lerp(_tail[k], to, 1 - MathF.Exp(-dt * (7 - k * 1.5f) / MathF.Sqrt(G.Quick) * (1 + 2 * _jerk))); int b = Bone.Tail1 + k; q = Quaternion.Normalize(q * Q(Vector3.UnitY, _tail[k].X) * Q(Vector3.UnitX, _tail[k].Y)); Pos[b] = p; Rot[b] = q; p += Vector3.Transform(M.Tip[b] - j[b], q); }
    }
    void Eyelid(float dt) { _blinkAt -= dt; if (_blinkAt < -.16f) _blinkAt = 1.5f + 6 * _r.NextSingle() * (1 + _alert); Blink = _blinkAt < 0 ? MathF.Sin(MathF.PI * -_blinkAt / .16f) : 0; }
}
