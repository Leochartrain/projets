using System.Numerics;
namespace SousBois.Sim;

/// <summary>Surface qui porte une bête quand ce n'est pas le sol. La marche est calculée à plat (x à droite, y vers l'extérieur, -z vers l'avant du cap 0), puis chaque os est reporté ici.</summary>
public abstract class Hold
{
    public abstract Vector3 Point(Vector3 l); public abstract Quaternion Frame(Vector3 l);
    /// <summary>Hauteur de la surface dans le plan : 0, sauf sur une branche qui s'arrondit.</summary>
    public virtual float Ground(float x, float z) => 0; /* écart maximal des pieds de part et d'autre de l'axe */ public virtual float Wide => 9;
    /// <summary>Pour suivre le vent comme le bois : racine de l'arbre, balancement et phase de la branche.</summary>
    public Vector3 Root; public float Sway, Phase; public virtual Vector3 Drift(Wind w, Vector3 p) => w.At(p, Root, Sway, Phase, Sway * 1.2f);
    /// <summary>Point du monde vu depuis la bête placée en `me` dans le plan.</summary>
    public Vector3 Local(Vector3 w, Vector3 me) => me + Vector3.Transform(w - Point(me), Quaternion.Inverse(Frame(me)));
    protected static Quaternion Basis(Vector3 x, Vector3 y, Vector3 z) => Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
}

/// <summary>Un arbre de la forêt, avec son tronc et ses charpentières en coordonnées du monde.</summary>
public sealed class Stem
{
    public readonly Plant T; public readonly Tree M; public readonly Bough[] Boughs; public Vector2 At => new(T.X, T.Z);
    public Stem(Plant t, Tree m) { T = t; M = m; Boughs = [.. m.Boughs.Select((b, i) => new Bough(this, b, i))]; }
    public Vector3 World(Vector3 v) { float c = MathF.Cos(T.Yaw) * T.Scale, s = MathF.Sin(T.Yaw) * T.Scale; return new(T.X + c * v.X + s * v.Z, T.Y + v.Y * T.Scale, T.Z - s * v.X + c * v.Z); }
    public Vector3 Local(Vector3 w) { float k = 1 / (T.Scale * T.Scale), c = MathF.Cos(T.Yaw) * T.Scale * k, s = MathF.Sin(T.Yaw) * T.Scale * k, x = w.X - T.X, z = w.Z - T.Z; return new(c * x - s * z, (w.Y - T.Y) / T.Scale, s * x + c * z); }
    /// <summary>Axe et rayon de l'écorce à la hauteur h (mètres au-dessus du pied), dans la direction az du monde.</summary>
    public Vector3 Axis(float h) => World(M.Bole(h / T.Scale).C); public float Bark(float h, float az) => M.Bark(h / T.Scale, az + T.Yaw) * T.Scale; public float Radius(float h) => MathF.Max(.02f, M.Bole(h / T.Scale).R * T.Scale); public float Top => M.TrunkTop * T.Scale; public float SwayAt(float h) { float q = h / T.Scale / M.Height; return q * q; }
    /// <summary>Hauteur du sol au pied, mesurée dans le repère du tronc.</summary>
    public float Foot(Relief r, float az, float off) { var p = At + new Vector2(MathF.Cos(az), MathF.Sin(az)) * off; return r.Height(p.X, p.Y) - T.Y; }
}

/// <summary>Une charpentière : de son départ sur le tronc jusqu'à son bout fin.</summary>
public sealed class Bough
{
    public readonly Stem T; public readonly int Index; public readonly Vector3[] P; public readonly float[] S; public readonly float Length, R0, R1, Sway, Phase; public readonly Vector3 Lo, Hi, /* vers où elle s'écarte du tronc */ Out; /* hauteur et azimut de l'attache */ public readonly float H, Az;
    public Bough(Stem t, Tree.Limbs b, int i) { T = t; Index = i; P = [.. b.P.Select(t.World)]; S = new float[P.Length]; for (int k = 1; k < P.Length; k++) S[k] = S[k - 1] + Vector3.Distance(P[k], P[k - 1]); Length = S[^1]; R0 = b.R0 * t.T.Scale; R1 = b.R1 * t.T.Scale; Sway = b.Sway; Phase = b.Phase; H = P[0].Y - t.T.Y; var o = P[Math.Min(2, P.Length - 1)] - t.Axis(H); Az = MathF.Atan2(o.Z, o.X); var far = P[^1] - P[0]; far.Y = 0; Out = far.LengthSquared() < 1e-4f ? new(MathF.Cos(Az), 0, MathF.Sin(Az)) : Vector3.Normalize(far); Lo = Hi = P[0]; foreach (var p in P) { Lo = Vector3.Min(Lo, p); Hi = Vector3.Max(Hi, p); } }
    int Seg(float s) { int i = 1; while (i < S.Length - 1 && S[i] < s) i++; return i; }
    public Vector3 At(float s) { int i = Seg(s); return Vector3.Lerp(P[i - 1], P[i], (s - S[i - 1]) / MathF.Max(1e-4f, S[i] - S[i - 1])); }
    /// <summary>Direction adoucie, pour que le corps ne casse pas à chaque segment.</summary>
    public Vector3 Dir(float s) => Vector3.Normalize(At(MathF.Min(Length, s + .17f)) - At(MathF.Max(0, s - .17f))); public float R(float s) => R0 + (R1 - R0) * MathF.Pow(Math.Clamp(s / Length, 0, 1), .8f);
    public bool Near(Bough b, float d) => Lo.X < b.Hi.X + d && Hi.X > b.Lo.X - d && Lo.Z < b.Hi.Z + d && Hi.Z > b.Lo.Z - d && Lo.Y < b.Hi.Y + d && Hi.Y > b.Lo.Y - d;
    float Reach(float r) { float s = Length; while (s > .3f && R(s) < r) s -= .1f; return s; }
    /// <summary>Jusqu'où l'écureuil s'installe (rayon de 9 mm), et jusqu'où il court pour sauter (6 mm).</summary>
    public float Firm => Reach(.009f); public float Thin => Reach(.006f);
}

/// <summary>Le tronc déroulé : x le long de l'écorce, -z vers le haut. Le plan est recentré sur la bête, car le tronc s'amincit en montant ; il s'incline au pied, où les racines s'évasent.</summary>
public sealed class BarkHold : Hold
{
    public readonly Stem T; /* place de la bête : abscisse cumulée, hauteur, azimut */ public float X, H, Az; /* chemin parcouru, pente et rayon moyens de l'écorce autour d'elle */ float _s, _slope, _r, _c;
    public BarkHold(Stem t, float h, float az) { T = t; H = _s = h; Az = az; Root = new(t.T.X, t.T.Y, t.T.Z); Phase = t.M.TrunkPhase; Sway = t.SwayAt(h); Lean(); }
    public Vector2 At => new(X, -_s); public float R => _r;
    void Lean() { const float e = .055f; float a = .03f / T.Radius(H), low = 0, high = 0; for (int k = -1; k <= 1; k++) { low += T.Bark(H - e, Az + k * a) / 3; high += T.Bark(H + e, Az + k * a) / 3; } _slope = Math.Clamp((high - low) / (2 * e), -1.2f, 1.2f); _r = (low + high) / 2; _c = 1 / MathF.Sqrt(1 + _slope * _slope); }
    (float H, float Az) On(Vector3 l) => (H + (-l.Z - _s) * _c, Az - (l.X - X) / (_r + MathF.Max(0, l.Y)));
    public override Vector3 Point(Vector3 l) { var (h, az) = On(l); var n = new Vector3(MathF.Cos(az), 0, MathF.Sin(az)); float r = float.Lerp(T.Bark(h, az), _r + _slope * (h - H), Relief.Smoothstep(0, .02f, l.Y)); return T.Axis(h) + n * r + (n - Vector3.UnitY * _slope) * (_c * l.Y); }
    public override Quaternion Frame(Vector3 l) { var (_, az) = On(l); float c = MathF.Cos(az), s = MathF.Sin(az); return Basis(new(s, 0, -c), new Vector3(c, -_slope, s) * _c, new Vector3(-_slope * c, -1, -_slope * s) * _c); }
    public void Move(float yaw, float d) { var v = Quadruped.Dir(yaw) * d; X += v.X; _s -= v.Y; H -= v.Y * _c; Az = MathF.IEEERemainder(Az - v.X / _r, MathF.Tau); Sway = T.SwayAt(H); Lean(); }
}

/// <summary>Le dessus d'une branche : -z vers le bout, les pieds de part et d'autre de l'arrondi.</summary>
public sealed class BoughHold : Hold
{
    public readonly Bough B; public float S; public BoughHold(Bough b, float s) { B = b; S = s; Root = new(b.T.T.X, b.T.T.Y, b.T.T.Z); Sway = b.Sway * b.Sway; Phase = b.Phase; }
    public Vector2 At => new(0, -S); public override float Wide => B.R(S) * .82f; public override float Ground(float x, float z) { float r = B.R(-z); return MathF.Sqrt(MathF.Max(0, r * r - x * x)) - r; }
    (Vector3 X, Vector3 Y, Vector3 Z) Axes(float s) { var d = B.Dir(s); /* sur une branche dressée, le dessus est le côté du tronc : sinon il tournerait autour du bois au moindre coude */ var x = Vector3.Cross(d, Vector3.UnitY - B.Out * (.9f * Relief.Smoothstep(.45f, .85f, d.Y))); x = x.LengthSquared() < 1e-4f ? Vector3.UnitX : Vector3.Normalize(x); return (x, Vector3.Cross(x, d), -d); }
    public override Vector3 Point(Vector3 l) { float s = -l.Z, q = Math.Clamp(s, 0, B.Length); var (x, y, z) = Axes(q); return B.At(q) - z * (s - q) + x * l.X + y * (B.R(q) + l.Y); }
    public override Quaternion Frame(Vector3 l) { var (x, y, z) = Axes(Math.Clamp(-l.Z, 0, B.Length)); return Basis(x, y, z); }
}

/// <summary>Un saut : le corps entier suit une trajectoire tendue d'une surface à l'autre et se tourne en vol vers sa réception.</summary>
public sealed class LeapHold : Hold
{
    readonly Vector3 _a, _b; readonly Quaternion _qa, _qb, _qv; readonly float _arc; public readonly float Time; public float U; /* d'où il part, où il arrive : nul pour le sol */ public Hold? From, To; public override Vector3 Drift(Wind w, Vector3 p) => Vector3.Lerp(From?.Drift(w, p) ?? default, To?.Drift(w, p) ?? default, U); public LeapHold(Vector3 a, Quaternion qa, Vector3 b, Quaternion qb, float speed)
    {
        _a = a; _b = b; _qa = qa; _qb = Quaternion.Dot(qa, qb) < 0 ? -qb : qb; float l = Vector3.Distance(a, b); Time = MathF.Max(.13f, l / speed); _arc = MathF.Min(.35f, 9.81f * Time * Time / 8);
        var d = b - a; var f = l > .01f ? d / l : Vector3.UnitX; var up = Vector3.Normalize(Vector3.Transform(Vector3.UnitY, qa) + Vector3.Transform(Vector3.UnitY, _qb) + new Vector3(0, .6f, 0)); var x = Vector3.Cross(f, up); x = x.LengthSquared() < 1e-3f ? Vector3.Transform(Vector3.UnitX, qa) : Vector3.Normalize(x); _qv = Basis(x, Vector3.Normalize(Vector3.Cross(x, f)), -f); if (Quaternion.Dot(_qv, _qa) < 0) _qv = -_qv;
    }
    public Vector3 Place => Vector3.Lerp(_a, _b, U) + new Vector3(0, 4 * U * (1 - U) * _arc, 0); static float Sm(float a, float b, float v) => Relief.Smoothstep(a, b, v);
    Quaternion Turn { get { float free = Sm(.25f, .9f, Vector3.Distance(_a, _b)); var m = Quaternion.Slerp(_qa, _qb, Sm(0, 1, U)); var v = Quaternion.Slerp(Quaternion.Slerp(_qa, _qv, Sm(0, .35f, U)), _qb, Sm(.55f, 1, U)); return Quaternion.Normalize(Quaternion.Slerp(m, v, free)); } }
    public override Vector3 Point(Vector3 l) => Place + Vector3.Transform(l, Turn); public override Quaternion Frame(Vector3 l) => Turn;
}
