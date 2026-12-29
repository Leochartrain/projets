using System.Numerics;
namespace SousBois.Sim;

/// <summary>Corps d'un mammifère dans la forêt : déplacement entre les arbres, intentions, perception. Chaque espèce décide dans Think.</summary>
public abstract class Mammal
{
    public readonly Fauna F; public readonly string Skin; public readonly Quadruped Q; public readonly Mind Mind; public Vector2 P; public float Yaw, Speed; /* rentré au terrier */ public bool Gone; protected readonly Random R; Vector2 _goal; float _want, _stop, _steer, _course, _sense, _scan, _hearT; bool _go; Vector3? _look; public float Turn = 2.6f, Accel = 1.6f, Wide = .28f;
    /// <summary>Ce que fait la bête, pour les essais et les fiches.</summary>
    public string Doing = "repos"; protected float Clock;
    /// <summary>Espèce dont il faut charger les voix, si la bête parle.</summary>
    public virtual string? Speaks => null;
    protected Mammal(Fauna f, string skin, BeastModel m, Gait g, Senses s, Vector2 at, float yaw, int seed) { F = f; Skin = skin; R = new(seed); Q = new(m, g, f.Soil, seed); Mind = new(s); P = at; Yaw = Wrap(yaw); Q.Teleport(at, Yaw); }
    public virtual Vector3 Pos => new(P.X, F.Relief.Height(P.X, P.Y), P.Y); public virtual Vector3 EyeAt => Pos + new Vector3(0, Q.Leg * (Q.Lie > .5f ? .7f : 1.35f), 0);
    protected float Rnd(float a, float b) => a + (b - a) * R.NextSingle(); protected float Dist(Vector2 p) => Vector2.Distance(P, p); protected static float Wrap(float a) => MathF.IEEERemainder(a, MathF.Tau); public static float YawTo(Vector2 d) => MathF.Atan2(-d.X, -d.Y);
    protected void Go(Vector2 to, float speed, float stop = .35f) { _goal = to; _want = speed; _stop = stop; _go = true; } protected void Halt() { _go = false; _want = 0; } protected bool Moving => _go; protected Vector2 Goal => _goal;
    protected void Face(Vector2 p, float rate, float dt) { float e = Wrap(YawTo(p - P) - Yaw); if (MathF.Abs(e) > .25f) Yaw += Math.Clamp(e, -rate * dt, rate * dt); }
    protected abstract void Think(float dt); protected virtual void OnCry(Cry c) { }
    public void Listen(Cry c) { if (c.Who == this) return; OnCry(c); }

    public void Step(float dt, bool near)
    {
        Clock += dt; _sense -= dt; if (_sense <= 0) { float s = near ? .2f : .6f; Mind.Sense(F, EyeAt, s + -_sense); _sense += s * (.8f + .4f * R.NextSingle()); if (_sense < 0) _sense = 0; }
        Think(dt); if (Gone) return; Drive(dt); Place(); if (near && _far) { _far = false; Q.Teleport(Q.At, Q.Yaw); } if (near) Q.Update(dt); else _far = true;
    }
    bool _far = true; /* d'où sort la voix : le museau, ou la hauteur des yeux quand le corps lointain n'est pas calculé */ public Vector3 Muzzle => _far ? EyeAt : Q.Nose;
    /// <summary>Donne au corps sa place et son allure.</summary>
    protected virtual void Place() { Q.At = P; Q.Yaw = Yaw; Q.Speed = Speed; }
    protected virtual void Drive(float dt)
    {
        float want = _go ? _want : 0; if (_go)
        {
            var d = _goal - P; float l = d.Length(); if (l < _stop + Speed * .12f) { _go = false; want = 0; }
            else { _steer -= dt; if (_steer <= 0) { _steer = Speed > 3 ? .05f : .12f; _course = Course(YawTo(d), l); } float e = Wrap(_course - Yaw), rate = Turn * (1 + (Speed > 3 ? .3f : 0)); Yaw += Math.Clamp(e, -rate * dt, rate * dt); want *= 1 - .75f * Relief.Smoothstep(.35f, 1.5f, MathF.Abs(e)); if (l < 1.5f && _want < 2) want = MathF.Min(want, .3f + l * .6f); }
        }
        float a = want > Speed ? Accel * (_want > 2.5f ? 4.5f : 1) : Accel * (_want > 2.5f || Speed > 2.5f ? 4 : 2); Speed += Math.Clamp(want - Speed, -a * dt, a * dt); if (Speed < .02f) { Speed = 0; return; } var n = P + Quadruped.Dir(Yaw) * Speed * dt; var q = F.Relief.Block(n.X, n.Y, F.Forest); if (Vector2.Distance(q, n) > .001f) n = Vector2.Lerp(n, q, .6f); if (Relief.Inside(n.X, n.Y, 8)) P = n; else _go = false;
    }
    /// <summary>Cap dégagé le plus proche du cap voulu.</summary>
    float Course(float yaw, float left)
    {
        float best = yaw, top = -9, reach = MathF.Min(left, .7f + Speed * .55f); foreach (float k in Turns)
        {
            float y = yaw + k, s = MathF.Cos(k * .8f) - .12f * MathF.Abs(Wrap(y - Yaw)); var d = Quadruped.Dir(y); for (int i = 1; i <= 3; i++) { var p = P + d * (reach * i / 3); float c = F.Clear(p.X, p.Y, Wide); s -= c * (1.6f - i * .3f); if (!Relief.Inside(p.X, p.Y, 10)) s -= 2; if (Speed < 3 && F.Relief.StreamAt(p.X, p.Y) < .7f) s -= .25f; }
            if (s > top) { top = s; best = y; }
        }
        return best;
    }
    static readonly float[] Turns = [0, .3f, -.3f, .65f, -.65f, 1.05f, -1.05f, 1.6f, -1.6f];

    // ---- attitudes communes
    protected void Watch(Vector3? at) => Q.Look = at; protected void Ears(Vector3? at) => Q.Hear = at;
    /// <summary>Regard qui balaie les alentours, par à-coups.</summary>
    protected void Scan(float dt, float every = 2.4f) { _scan -= dt; if (_scan <= 0) { _scan = every * Rnd(.5f, 1.6f); float a = Yaw + Rnd(-1.7f, 1.7f); var d = Quadruped.Dir(a); _look = R.NextSingle() < .2f ? null : EyeAt + new Vector3(d.X * 14, Rnd(-1.5f, 1.2f), d.Y * 14); } Q.Look = _look; }
    protected void Listening(float dt) { _hearT -= dt; if (_hearT <= 0) Q.Hear = null; } protected void Hear(Vector3 at, float secs) { Q.Hear = at; _hearT = secs; }
    /// <summary>Un point à l'abri, loin de la menace, en évitant le sentier.</summary>
    protected Vector2 Refuge(Vector3 threat, float min, float max)
    {
        var best = P; float top = -1e9f; var t = new Vector2(threat.X, threat.Z); float away = YawTo(P - t); for (int k = 0; k < 26; k++) { float a = away + Rnd(-1.25f, 1.25f); var p = P + Quadruped.Dir(a) * Rnd(min, max); if (!Relief.Inside(p.X, p.Y, 16)) continue; float s = Vector2.Distance(p, t) * .6f + 14 * (1 - F.Cover.Through(new(p.X, F.Relief.Height(p.X, p.Y) + .8f, p.Y), threat)) - 10 * F.Clear(p.X, p.Y, .4f) + MathF.Min(F.Relief.TrailAt(p.X, p.Y), 25) * .5f - 3 * F.Relief.Slope(p.X, p.Y); if (s > top) { top = s; best = p; } }
        return best;
    }
    /// <summary>Un point libre autour d'un centre.</summary>
    protected Vector2 Around(Vector2 c, float min, float max) { for (int k = 0; k < 20; k++) { float a = Rnd(0, MathF.Tau); var p = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * Rnd(min, max); if (Relief.Inside(p.X, p.Y, 14) && F.Clear(p.X, p.Y, .35f) <= 0 && F.Relief.StreamAt(p.X, p.Y) > 1.2f) return p; } return c; }
}
