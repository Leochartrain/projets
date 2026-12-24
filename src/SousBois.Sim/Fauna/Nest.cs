using System.Numerics;
namespace SousBois.Sim;

/// <summary>Le nid du merle, dans un arbuste au bord du sentier : quatre oisillons au printemps, une coupe vide le reste de l'année.</summary>
public sealed class Nest
{
    /// <summary>Rayon de la coupe et hauteur du rebord au-dessus du fond, en mètres.</summary>
    public const float Cup = .050f, Lip = .052f;
    public readonly Spot At; public readonly Vector3 P; public readonly float Az; public readonly List<Bird> Chicks = []; public readonly List<Bird> Parents = []; readonly Voice? _cry; readonly int _loud; readonly Aviary A; readonly Random R; readonly float[] _rise = new float[4], _late = new float[4], _need = new float[4], _side = new float[4]; float _clock, _call, _wait, _hush; bool _up; public int Fed;
    Nest(Aviary a, Spot at, float az, int seed) { A = a; At = at; P = at.P; Az = az; R = new(seed); _cry = a.Bank.Lend("merle", "jeune"); _loud = seed & 3; }
    float Rnd(float a, float b) => a + (b - a) * R.NextSingle();

    /// <summary>La fourche d'un arbuste, à hauteur d'homme, à demi cachée par le feuillage quand on passe sur le sentier.</summary>
    public static Nest? Build(Aviary a, int seed)
    {
        var f = a.F; var line = f.Relief.TrailLine; float best = -9; Spot at = default; float az = 0; foreach (var t in f.Forest.Shrubs)
        {
            float tr = f.Relief.TrailAt(t.X, t.Z); if (t.H < 1.7f || tr is < 1.9f or > 6.5f || f.Relief.StreamAt(t.X, t.Z) < 3) continue; var m = f.Forest.ShrubModels[t.Variant]; float c = MathF.Cos(t.Yaw) * t.Scale, s = MathF.Sin(t.Yaw) * t.Scale; int n = Relief.Nearest(line, new(t.X, t.Z)); foreach (var o in m.Roosts)
            {
                float r = o.R * t.Scale; if (r < .0035f) continue; var p = new Vector3(t.X + c * o.P.X + s * o.P.Z, t.Y + o.P.Y * t.Scale, t.Z - s * o.P.X + c * o.P.Z); float h = p.Y - f.Relief.Height(p.X, p.Z), away = Vector2.Distance(new(p.X, p.Z), new(t.X, t.Z)); if (h is < .95f or > 1.55f || away > .55f || f.Clear(p.X, p.Z, .25f) > 0) continue;
                float see = 0; for (int q = -2; q <= 2; q++) { var l = line[((n + q * 2) % line.Length + line.Length) % line.Length]; var eye = new Vector3(l.X, f.Relief.Height(l.X, l.Y) + 1.65f, l.Y); see += f.Free(p, eye) * f.Cover.Through(p, eye) / 5; } float w = MathF.Min(see, .75f) + (t.Kind == Species.Holly ? .30f : 0) - MathF.Abs(h - 1.2f) * .5f - away * .4f + MathF.Min(r, .012f) * 12 + f.Cover.SkyAt(p) * .5f; if (w <= best) continue;
                best = w; var d = Vector3.Normalize(new(c * o.Dir.X + s * o.Dir.Z, 0, -s * o.Dir.X + c * o.Dir.Z)); at = new(p + new Vector3(0, .018f, 0), Vector3.UnitY, d, o.Sway, o.Phase, new(t.X, t.Y, t.Z)); az = MathF.Atan2(p.Z - t.Z, p.X - t.X);
            }
        }
        return best < -5 ? null : new(a, at, az, seed);
    }
    public void Hatch(Func<Bird> chick) { for (int i = 0; i < 4; i++) { var c = chick(); float g = Az + (i % 2 == 0 ? -1 : 1) * Rnd(.15f, .60f); var f = new Vector3(MathF.Cos(Az), 0, MathF.Sin(Az)); var side = new Vector3(-f.Z, 0, f.X); var o = f * (i < 2 ? .013f : -.019f) + side * ((i % 2 == 0 ? -1 : 1) * (i < 2 ? .023f : .017f)) + new Vector3(0, i < 2 ? 0 : .009f, 0); c.At = At with { P = P + o }; c.Up = Vector3.UnitY; c.Fwd = new(MathF.Cos(g), 0, MathF.Sin(g)); c.Fold = 1; c.Tuck = 1; c.Size = Rnd(.93f, 1.05f); _need[i] = Rnd(0, 1); _side[i] = Rnd(-1, 1); Chicks.Add(c); } }
    /// <summary>Le parent se pose toujours sur le même bord, du côté libre.</summary>
    public Spot Rim(Bird b) { float g = Az + (b.Male ? 1.25f : -1.25f); var o = new Vector3(MathF.Cos(g), 0, MathF.Sin(g)); return At with { P = P + o * (Cup + .026f) + new Vector3(0, Lip + .006f, 0), Dir = new(-o.Z, 0, o.X) }; }
    /// <summary>Les parents ne montrent pas le nid : personne à moins d'une dizaine de mètres, sauf un promeneur assis depuis un moment.</summary>
    public bool Safe { get { var w = A.F.Walker; if (!w.Present) return true; float d = Vector3.Distance(w.P, P); return d > 11 || w.Still > 50 && d > 3.2f; } }
    public Bird? Hungriest() { int k = -1; for (int i = 0; i < Chicks.Count; i++) if (_rise[i] > .5f && (k < 0 || _need[i] > _need[k])) k = i; return k < 0 ? null : Chicks[k]; }
    public void Feed(Bird c) { int i = Chicks.IndexOf(c); if (i < 0) return; _need[i] = 0; _late[i] = _clock + Rnd(20, 40); Fed++; }
    public void Hear(Cry c) { if (c.Call is "alarme" or "epervier" or "fuite" && Vector3.Distance(c.P, P) < 28) _hush = Rnd(6, 16); }

    public void Step(float dt)
    {
        if (Chicks.Count == 0) return; _clock += dt; _hush -= dt; _wait -= dt; Bird? near = null; float d = 2.6f; foreach (var p in Parents) { float l = Vector3.Distance(p.Pos, P); if (l < d) { d = l; near = p; } }
        var w = A.F.Walker; bool still = _hush > 0 || w.Present && Vector3.Distance(w.P, P) < 4 && w.Still < 6; bool up = !still && (near != null && (near.Food || _wait > 0)); if (near is { Food: true }) _wait = 2.6f; if (up && !_up) for (int i = 0; i < 4; i++) _late[i] = _clock + Rnd(.02f, .55f); _up = up;
        for (int i = 0; i < Chicks.Count; i++)
        {
            var c = Chicks[i]; _need[i] = MathF.Min(1, _need[i] + dt / 300); float to = up && _clock > _late[i] ? .55f + .45f * _need[i] : 0; _rise[i] += (to - _rise[i]) * (1 - MathF.Exp(-dt * (to > _rise[i] ? 11 : 4))); float r = _rise[i], b = MathF.Sin(_clock * 6.2f + i * 1.7f), t = r * r; c.At = At with { P = c.At.P }; c.Pos = c.At.P + new Vector3(0, -.004f + .021f * r + .0006f * b, 0);
            c.Pitch = .12f + .70f * r; c.HeadPitch = .22f + .20f * r + t * .05f * MathF.Sin(_clock * 43 + i); c.HeadYaw = _side[i] * .5f * (1 - r) + t * .10f * MathF.Sin(_clock * 37 + i * 2); c.HeadRoll = _side[i] * .2f * (1 - r); c.Puff = .35f + .10f * b; c.Crouch = 0; c.Droop = .25f * r; float open = Relief.Smoothstep(.30f, .62f, r) * (.92f + .10f * MathF.Sin(_clock * 13 + i * 3)); c.Beak += (open - c.Beak) * (1 - MathF.Exp(-dt * 22)); c.Doing = r > .4f ? "bec ouvert" : still ? "tapi" : "dort"; c.Blink = r > .2f ? 0 : still ? 0 : MathF.Sin(_clock * .21f + i * 2.1f) > -.2f ? 1 : 0;
            if (R.NextSingle() < dt * .05f) _side[i] = Rnd(-1, 1); c.Turn(dt);
        }
        if (up && (_call -= dt) < 0) { _call = Rnd(.25f, .8f); if (_cry?.Next("jeune", R) is { } p) A.F.Emit(Chicks[_loud], "merle", "jeune", P, .35f, p); } // un seul oiseau enregistré : un seul des quatre donne de la voix
    }
}
