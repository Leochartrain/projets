using System.Numerics;
namespace SousBois.Sim;

/// <summary>Un son placé dans la forêt. Le fil audio lit, le jeu déplace.</summary>
public sealed class Emitter
{
    public Vector3 P; public float[] D = []; public int From, Count; public bool Loop; /* niveau à 1 m, part de l'aigu qui traverse le feuillage, renvoi vers la réverbération */ public float Gain = 1, Clear = 1, Send = 1, Pitch = 1; public object? Who; public bool Fading, Done, Near;
    internal double T0; internal bool Begun; internal float Dl = -1, Dr = -1, Gl, Gr, Gw, Fade = 1; internal Ear L, R; internal struct Ear { public float X, Y, S, Lp; }
}

/// <summary>Mixage binaural : retard et ombre de la tête pour chaque oreille, distance, feuillage qui absorbe l'aigu, réverbération diffuse des troncs.</summary>
public sealed class Mixer
{
    public const int Rate = 32000, Block = 256; const float C = 340, Head = .0875f; readonly List<Emitter> _l = [], _new = []; readonly object _k = new(); double _t; Vector3 _p, _right = Vector3.UnitX; Vector3 _fwd = -Vector3.UnitZ; public float Volume = 1; float _vol = 0; public int Count => _l.Count; public float Load;
    readonly float[] _wet = new float[Block]; readonly float[][] _line; readonly int[] _at; readonly float[] _low; readonly float[] _fb; float _dcl, _dcr; float _lim = 1;
    public Mixer(float tail = 1.25f) { int[] n = [1123, 1327, 1571, 1801, 2069, 2377, 2731, 3121]; _line = [.. n.Select(k => new float[k])]; _at = new int[8]; _low = new float[8]; _fb = [.. n.Select(k => MathF.Pow(10, -3f * k / Rate / tail))]; }
    public double Now { get { lock (_k) return _t; } }
    public void Play(Emitter e, float after = 0) { lock (_k) { e.T0 = _t + after; _new.Add(e); } }
    public void Listen(Vector3 p, Vector3 right, Vector3 fwd) { lock (_k) { _p = p; _right = right; _fwd = fwd; } }
    public void Stop(object who) { lock (_k) { foreach (var e in _l) if (ReferenceEquals(e.Who, who)) e.Fading = true; foreach (var e in _new) if (ReferenceEquals(e.Who, who)) e.Fading = true; } }

    /// <summary>Rend un bloc : gauche et droite entrelacées dans o (2 x Block valeurs).</summary>
    public void Render(Span<float> o)
    {
        o.Clear(); Array.Clear(_wet); Vector3 p, right, fwd; double t; lock (_k) { _l.AddRange(_new); _new.Clear(); p = _p; right = _right; fwd = _fwd; t = _t; }
        for (int k = _l.Count - 1; k >= 0; k--) { var e = _l[k]; One(e, o, p, right, fwd, t); if (e.Done) _l.RemoveAt(k); }
        Reverb(o); float step = (Volume - _vol) / Block; for (int i = 0; i < Block; i++) { _vol += step; float a = o[2 * i] * _vol, b = o[2 * i + 1] * _vol; _dcl += (a - _dcl) * .002f; _dcr += (b - _dcr) * .002f; a -= _dcl; b -= _dcr; float m = MathF.Max(MathF.Abs(a), MathF.Abs(b)) * _lim; if (m > .92f) _lim *= .92f / m; else _lim += (1 - _lim) * .00006f; o[2 * i] = Math.Clamp(a * _lim, -1, 1); o[2 * i + 1] = Math.Clamp(b * _lim, -1, 1); }
        lock (_k) _t += Block / (double)Rate;
    }
    void One(Emitter e, Span<float> o, Vector3 p, Vector3 right, Vector3 fwd, double t)
    {
        var v = e.P - p; float d = v.Length(); v = d > .05f ? v / d : fwd; d = MathF.Max(d, .25f); float x = Math.Clamp(Vector3.Dot(v, right), -1, 1), th = MathF.Asin(x), front = Vector3.Dot(v, fwd);
        // retard : trajet, plus le contour de la tête du côté opposé
        float far = Head / C * (MathF.Abs(th) + MathF.Sin(MathF.Abs(th))), dl = d / C + (x > 0 ? far : 0), dr = d / C + (x < 0 ? far : 0); if (e.Near) dl = dr = 0; if (e.Dl < 0) { e.Dl = dl; e.Dr = dr; }
        float g = e.Gain * MathF.Pow(MathF.Max(d, .8f), -.8f), att = d * (.06f + .17f * (1 - e.Clear)), fc = 8000 / MathF.Sqrt(MathF.Pow(10, MathF.Min(att, 60) / 10) - .97f), lp = 1 - MathF.Exp(-MathF.Tau * MathF.Min(fc, 15000) / Rate); if (front < 0) lp *= 1 + .35f * front; float wet = e.Gain * e.Send * .030f / MathF.Sqrt(MathF.Max(d, 1)) * (.25f + .75f * Relief.Smoothstep(0, 25, d)); g *= MathF.Pow(10, -d * .012f / 20 * (1 + 2 * (1 - e.Clear)));
        float al = 1.05f + .95f * MathF.Cos(MathF.Acos(-x) * 1.2f), ar = 1.05f + .95f * MathF.Cos(MathF.Acos(x) * 1.2f); const float B = 2 * C / Head, K = 2 * Rate; float n = 1 / (K + B), b0l = (al * K + B) * n, b1l = (B - al * K) * n, b0r = (ar * K + B) * n, b1r = (B - ar * K) * n, a1 = (B - K) * n; if (!e.Begun) { e.Begun = true; e.Gl = e.Gr = g; e.Gw = wet; }
        float sdl = (dl - e.Dl) / Block, sdr = (dr - e.Dr) / Block, sg = (g - e.Gl) / Block, sw = (wet - e.Gw) / Block; double t0 = (t - e.T0) * Rate * e.Pitch, inc = e.Pitch; float kd = Rate * e.Pitch; var D = e.D; int from = e.From, count = e.Count; float fade = e.Fade, fs = e.Fading ? 1f / (Rate * .035f) : 0; bool over = false; ref var L = ref e.L; ref var R = ref e.R;
        for (int i = 0; i < Block; i++)
        {
            e.Dl += sdl; e.Dr += sdr; e.Gl += sg; e.Gw += sw; double q = t0 + i * inc; float a = Read(D, from, count, e.Loop, q - e.Dl * kd, ref over), b = Read(D, from, count, e.Loop, q - e.Dr * kd, ref over); if (fs > 0) { fade = MathF.Max(0, fade - fs); }
            L.Lp += (a - L.Lp) * lp; R.Lp += (b - R.Lp) * lp; float yl = b0l * L.Lp + b1l * L.X - a1 * L.Y; L.X = L.Lp; L.Y = yl; float yr = b0r * R.Lp + b1r * R.X - a1 * R.Y; R.X = R.Lp; R.Y = yr; float gg = e.Gl * fade; o[2 * i] += yl * gg; o[2 * i + 1] += yr * gg; _wet[i] += (L.Lp + R.Lp) * .5f * e.Gw * fade;
        }
        e.Fade = fade; e.Dl = dl; e.Dr = dr; if (over && !e.Loop || e.Fading && fade <= 0) e.Done = true;
    }
    static float Read(float[] d, int from, int count, bool loop, double q, ref bool over)
    {
        if (q < 0) { if (!loop) return 0; q = q % count + count; } int i = (int)q; float f = (float)(q - i); if (loop) { i %= count; int j = i + 1 == count ? 0 : i + 1; return d[from + i] + (d[from + j] - d[from + i]) * f; }
        if (i + 2 >= count) { over = true; return 0; } int k = from + i; float y0 = d[Math.Max(from, k - 1)], y1 = d[k], y2 = d[k + 1], y3 = d[k + 2]; return y1 + .5f * f * (y2 - y0 + f * (2 * y0 - 5 * y1 + 4 * y2 - y3 + f * (3 * (y1 - y2) + y3 - y0)));
    }
    /// <summary>Huit lignes à retard croisées : la queue diffuse d'une futaie, plus sourde que le son direct.</summary>
    void Reverb(Span<float> o)
    {
        Span<float> v = stackalloc float[8]; for (int i = 0; i < Block; i++) { float s = 0; for (int k = 0; k < 8; k++) { float r = _line[k][_at[k]]; _low[k] += (r - _low[k]) * (k < 4 ? .52f : .40f); v[k] = _low[k] * _fb[k]; s += v[k]; } s *= .25f; float x = _wet[i]; for (int k = 0; k < 8; k++) { _line[k][_at[k]] = v[k] - s + x * ((k & 1) == 0 ? 1 : -1); if (++_at[k] == _line[k].Length) _at[k] = 0; } o[2 * i] += (v[0] - v[2] + v[4] - v[6] + v[1]) * .62f; o[2 * i + 1] += (v[1] - v[3] + v[5] - v[7] + v[0]) * .62f; }
    }
}
