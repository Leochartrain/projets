using System.Numerics;
namespace SousBois.Sim;

public enum InsectKind { SpeckledWood, OrangeTip, Fritillary, Bumblebee }

/// <summary>Un papillon ou un bourdon : une place, un but, et une façon bien à lui de s'y rendre.</summary>
public sealed class Insect
{
    public InsectKind Kind; public Vector3 Pos, Vel, Fwd = Vector3.UnitZ, Up = Vector3.UnitY; public bool Flying = true; public float Wing = .4f, Flap, Size = 1; public string Doing = "vole";
    internal Vector3 Goal, Home, Seat, SeatUp, SeatFwd, Push; internal float T, Jerk, Glide, Spin; internal Insect? Rival; internal bool Owner; internal int Left; public BeeFlower? Flower;
}
/// <summary>Clochette ou fleur visitée : place au repos, sens de la corolle, et de quoi suivre son balancement.</summary>
public readonly record struct BeeFlower(Vector3 P, Vector3 D, Vector3 Root, float Id, bool Hanging);

/// <summary>
/// Papillons et bourdons. Le tircis défend une tache de soleil et chasse ses rivaux en spirale ; l'aurore patrouille sans fin le long des clairières ; le bourdon vide les clochettes une à une.
/// Tout se passe que le promeneur soit là ou non.
/// </summary>
public sealed class Insects
{
    public readonly List<Insect> All = []; readonly Relief _r; readonly Forest _f; readonly Cover _c; readonly HerbMap _h; readonly Season _s; readonly Random _rnd; float _t; public Vector3 Sun = Vector3.UnitY; public Vector3 Walker = new(9999, 0, 0); public float WalkerSpeed;
    float U(float a, float b) => a + (b - a) * (float)_rnd.NextDouble(); float G(Vector3 p) => _r.Height(p.X, p.Z);
    public Insects(Relief r, Forest f, Cover c, HerbMap h, Season s, int seed)
    {
        (_r, _f, _c, _h, _s, _rnd) = (r, f, c, h, s, new(seed * 31 + 7)); var (tircis, aurore, tabac, bee) = s switch { Season.Spring => (16, 7, 0, 26), Season.Summer => (14, 0, 7, 0), Season.Autumn => (3, 0, 0, 0), _ => (0, 0, 0, 0) };
        for (int i = 0; i < tircis; i++) Born(InsectKind.SpeckledWood, 14, .10f); for (int i = 0; i < aurore; i++) Born(InsectKind.OrangeTip, 30, .4f); for (int i = 0; i < tabac; i++) Born(InsectKind.Fritillary, 26, .4f); for (int i = 0; i < bee; i++) { var b = new Insect { Kind = InsectKind.Bumblebee, Size = U(.82f, 1.12f) }; if (Meadow(b, default, 400)) { b.Pos = b.Goal + new Vector3(U(-1, 1), U(.1f, .5f), U(-1, 1)); All.Add(b); } }
        for (int i = 0; i < 600; i++) Step(.05f);
    }
    /// <summary>Une place ensoleillée près du sentier, loin des autres mâles.</summary>
    void Born(InsectKind k, float apart, float h)
    {
        (float V, Vector3 P) best = (-1, default); for (int i = 0; i < 260; i++) { var (p, d) = _r.OnTrail(U(0, _r.TrailLength)); float o = k == InsectKind.OrangeTip ? U(1.2f, 9) : MathF.Pow(U(0, 1), 1.6f) * 8; if (_rnd.Next(2) == 0) o = -o; p += new Vector2(-d.Y, d.X) * o; var q = new Vector3(p.X, _r.Height(p.X, p.Y) + h, p.Y); if (_r.StreamAt(p.X, p.Y) < 1.4f || k != InsectKind.OrangeTip && !Bare(q) || All.Any(a => a.Kind == k && Vector3.Distance(a.Home, q) < apart)) continue; float v = _c.SunAt(q) + U(0, .08f); if (v > best.V) best = (v, q); }
        if (best.V < 0) return; All.Add(new() { Kind = k, Home = best.P, Pos = best.P + new Vector3(0, .5f, 0), Size = U(.92f, 1.08f), T = U(2, 20), Goal = best.P + new Vector3(U(-3, 3), .6f, U(-3, 3)) });
    }
    public void Step(float dt)
    {
        _t += dt; foreach (var b in All) if (b.Kind == InsectKind.Bumblebee) Bee(b, dt); else Butterfly(b, dt);
    }

    // ---------- papillons
    void Butterfly(Insect b, float dt)
    {
        b.T -= dt; float w = Vector3.Distance(Walker, b.Pos), fear = 1.0f + .55f * WalkerSpeed; if (b.Kind == InsectKind.Fritillary) fear += .8f;
        if (!b.Flying)
        {
            b.Pos = b.Seat; b.Up = Vector3.Normalize(Vector3.Lerp(b.Up, b.SeatUp, 1 - MathF.Exp(-dt * 6))); b.Fwd = Turn(b.Fwd, b.SeatFwd, dt * 4); bool bask = b.Kind != InsectKind.OrangeTip; float slow = .5f + .5f * MathF.Sin(_t * .9f + b.Size * 60), open = bask ? .10f + 1.05f * MathF.Pow(slow, 9) : 1.44f - .25f * MathF.Pow(slow, 14); b.Wing += (open - b.Wing) * (1 - MathF.Exp(-dt * 5)); b.Doing = bask ? "se chauffe au soleil" : "boit une fleur";
            var rival = b.Kind == InsectKind.SpeckledWood ? All.Find(a => a != b && a.Kind == b.Kind && a.Flying && a.Rival == null && Vector3.Distance(a.Pos, b.Pos) < 3.2f) : null; if (rival != null) { Fight(b, rival); return; }
            if (w < fear || b.T < 0) { TakeOff(b, w < fear * 1.2f); } return;
        }
        if (b.Rival is { } o)   // combat en spirale : l'occupant de la tache de soleil gagne, l'intrus s'en va
        {
            b.Doing = "combat en spirale"; b.Spin += dt * 10; var c = (b.Pos + o.Pos) / 2; if (b.Owner) { c = Vector3.Lerp(c, new(b.Home.X, c.Y, b.Home.Z), dt * .6f); } float a = b.Spin + (b.Owner ? 0 : MathF.PI); b.Goal = c + new Vector3(MathF.Cos(a) * .13f, MathF.Min(.5f, G(b.Pos) + 4.5f - b.Pos.Y) * .8f, MathF.Sin(a) * .13f);
            if (b.T < 0) { o.Rival = null; b.Rival = null; var lose = b.Owner ? o : b; var win = b.Owner ? b : o; lose.Goal = Spot(lose.Home, 3); lose.T = U(6, 14); win.Goal = win.Home + new Vector3(0, .3f, 0); win.T = 0; }
        }
        else if (Vector3.Distance(b.Pos, b.Goal) < .35f) { if (b.T < 0) { if (Settle(b)) { } else b.T = U(2, 5); } else b.Goal = b.Kind == InsectKind.OrangeTip ? Patrol(b) : Spot(b.Home, b.Kind == InsectKind.Fritillary ? 9 : 4.5f); }
        if (b.Rival == null && w < .9f) b.Goal = b.Pos + Vector3.Normalize(b.Pos - Walker + new Vector3(0, .8f, 0)) * 2.5f;
        // vol haché : battements, courts planés, écarts brusques
        float cruise = b.Kind switch { InsectKind.SpeckledWood => b.Rival != null ? 2.6f : 1.5f, InsectKind.OrangeTip => 1.9f, _ => 3.0f }, freq = b.Kind switch { InsectKind.Fritillary => 8.5f, InsectKind.OrangeTip => 9.5f, _ => 11 }; if ((b.Jerk -= dt) < 0) { b.Jerk = U(.09f, .26f); float k = b.Kind == InsectKind.Fritillary ? 1.1f : 1.5f; b.Push = new(U(-k, k), U(-.8f, 1.0f), U(-k, k)); if (b.Glide <= 0 && U(0, 1) < (b.Kind == InsectKind.Fritillary ? .22f : .08f)) b.Glide = U(.12f, b.Kind == InsectKind.Fritillary ? .9f : .3f); }
        var to = b.Goal - b.Pos; float l = to.Length(); bool land = b.Seat != default && b.Goal == b.Seat; var want = to / MathF.Max(l, .01f) * cruise * MathF.Min(1, l * (land ? 1.6f : 4) + .15f) + b.Push * (land ? MathF.Min(1, l * 1.2f) : 1); float gy = G(b.Pos); if (!land && b.Rival == null) { if (b.Pos.Y < gy + .25f) want.Y += 1.4f; if (b.Pos.Y > gy + 2.3f) want.Y -= .8f; }
        foreach (var t in _f.TreesNear(b.Pos.X, b.Pos.Z)) { var q = new Vector2(b.Pos.X - t.X, b.Pos.Z - t.Z); float d = q.Length(), rr = t.R + .3f; if (d < rr && d > .01f && t.H > 2) want += new Vector3(q.X, 0, q.Y) / d * (rr - d) * 14; }
        b.Vel += (want - b.Vel) * (1 - MathF.Exp(-dt * 7)); b.Pos += b.Vel * dt; if (b.Pos.Y < gy + .03f) b.Pos.Y = gy + .03f; b.Glide -= dt; if (b.Glide > 0) b.Wing += (.32f - b.Wing) * (1 - MathF.Exp(-dt * 30)); else { b.Flap = (b.Flap + dt * freq) % 1; b.Wing = .42f + 1.0f * MathF.Sin(b.Flap * MathF.Tau); b.Pos.Y += MathF.Cos(b.Flap * MathF.Tau) * dt * -.35f; }
        var h = new Vector3(b.Vel.X, 0, b.Vel.Z); if (h.Length() > .15f) b.Fwd = Turn(b.Fwd, Vector3.Normalize(h), dt * 11); b.Up = Vector3.Normalize(Vector3.Lerp(b.Up, Vector3.Normalize(Vector3.UnitY - b.Fwd * .35f), 1 - MathF.Exp(-dt * 8))); if (b.Rival == null) b.Doing = land ? "se pose" : "vole";
        if (land && l < .035f) { b.Flying = false; b.Vel = default; b.T = b.Kind switch { InsectKind.SpeckledWood => U(18, 80), InsectKind.OrangeTip => U(3, 9), _ => U(6, 30) }; }
    }
    void Fight(Insect owner, Insect other) { owner.Flying = true; owner.Seat = other.Seat = default; owner.Rival = other; other.Rival = owner; owner.Owner = true; other.Owner = false; owner.T = other.T = U(5, 13); owner.Spin = other.Spin = U(0, 6); owner.Goal = other.Pos; }
    void TakeOff(Insect b, bool scared) { b.Flying = true; b.Seat = default; b.T = b.Kind == InsectKind.OrangeTip ? U(25, 90) : scared ? U(5, 10) : U(3, 14); var away = scared ? Vector3.Normalize(b.Pos - Walker with { Y = b.Pos.Y } + new Vector3(.01f, 0, 0)) : Vector3.Normalize(new Vector3(U(-1, 1), 0, U(-1, 1.01f))); b.Goal = b.Pos + away * U(1.5f, 4) + new Vector3(0, U(.5f, 1.1f), 0); b.Vel = away * .6f + Vector3.UnitY * .9f; if (_c.SunAt(b.Home) < .12f) Move(b); }
    /// <summary>Sol dégagé, sans rien qui cache un papillon posé.</summary>
    bool Bare(Vector3 p) => _h.Density(Herb.Bluebell, p.X, p.Z) + _h.Density(Herb.Bramble, p.X, p.Z) + _h.Density(Herb.Fern, p.X, p.Z) + .5f * _h.Density(Herb.Sedge, p.X, p.Z) + .5f * _h.Density(Herb.Stitchwort, p.X, p.Z) < .45f;
    /// <summary>La tache de soleil s'est éteinte : une autre, pas trop loin.</summary>
    void Move(Insect b) { (float V, Vector3 P) best = (_c.SunAt(b.Home), b.Home); for (int i = 0; i < 14; i++) { var p = b.Home + new Vector3(U(-12, 12), 0, U(-12, 12)); if (!Relief.Inside(p.X, p.Z, 8)) continue; p.Y = G(p) + .1f; float v = _c.SunAt(p); if (v > best.V && _r.StreamAt(p.X, p.Z) > 1.4f && Bare(p)) best = (v, p); } b.Home = best.P; }
    Vector3 Spot(Vector3 c, float r) { var p = c + new Vector3(U(-r, r), 0, U(-r, r)); p.Y = G(p) + U(.35f, 1.5f); return p; }
    /// <summary>L'aurore longe les clairières : le prochain point est devant elle, là où il y a de la lumière.</summary>
    Vector3 Patrol(Insect b) { (float V, Vector3 P) best = (-9, Spot(b.Home, 6)); for (int i = 0; i < 7; i++) { var d = Vector3.Normalize(b.Fwd + new Vector3(U(-1.1f, 1.1f), 0, U(-1.1f, 1.1f))); var p = b.Pos + d * U(3, 8); if (!Relief.Inside(p.X, p.Z, 8)) continue; p.Y = G(p) + U(.4f, 1.3f); float v = _c.SunAt(p) + .6f * _c.SkyAt(p) - .02f * Vector3.Distance(p, b.Home) + U(0, .15f); if (v > best.V) best = (v, p); } return best.P; }
    bool Settle(Insect b)
    {
        if (b.Kind == InsectKind.OrangeTip) { var f = Flowers(Herb.Stitchwort, b.Pos, 3.5f); if (f.Count == 0) f = Flowers(Herb.Anemone, b.Pos, 3.5f); if (f.Count == 0) return false; var q = f[_rnd.Next(f.Count)]; b.Seat = b.Goal = q.P + q.D * .006f; b.SeatUp = q.D; }
        else { var p = b.Home + new Vector3(U(-.7f, .7f), 0, U(-.7f, .7f)); p.Y = G(p) + .014f; b.Home = b.Home with { Y = p.Y }; b.Seat = b.Goal = p; var n = _r.Normal(p.X, p.Z, .4f); b.SeatUp = Vector3.Normalize(n + new Vector3(Sun.X, 0, Sun.Z) * .45f); }
        var az = new Vector3(-Sun.X, 0, -Sun.Z); az = az.Length() < .05f ? Vector3.UnitZ : Vector3.Normalize(az + new Vector3(U(-.5f, .5f), 0, U(-.5f, .5f))); b.SeatFwd = Vector3.Normalize(az - b.SeatUp * Vector3.Dot(az, b.SeatUp)); return true;
    }
    static Vector3 Turn(Vector3 a, Vector3 b, float k) { var v = Vector3.Lerp(a, b, Math.Clamp(k, 0, 1)); return v.Length() < .01f ? b : Vector3.Normalize(v); }

    // ---------- bourdons
    void Bee(Insect b, float dt)
    {
        b.T -= dt; if (b.Flower is not { } f) { if (!Meadow(b, b.Pos, 40) && !Meadow(b, default, 200)) return; f = b.Flower!.Value; }
        var seat = f.P + f.D * (f.Hanging ? .013f : .004f); if (!b.Flying)
        {
            b.Doing = "butine"; b.Pos = seat; var fwd = f.Hanging ? -f.D : Vector3.Normalize(Vector3.Cross(f.D, Vector3.UnitX)); var up = f.Hanging ? Vector3.Normalize(new Vector3(f.D.X, 0, f.D.Z) + new Vector3(.001f, 0, 0)) : f.D; b.Fwd = Turn(b.Fwd, fwd, dt * 9); up = Vector3.Normalize(up - b.Fwd * Vector3.Dot(up, b.Fwd)); b.Up = Turn(b.Up, up, dt * 9); b.Wing += (0 - b.Wing) * (1 - MathF.Exp(-dt * 14)); if (b.T < 0 || Vector3.Distance(Walker, b.Pos) < .30f) Next(b); return;
        }
        b.Doing = "vole"; b.Wing = 1; b.Flap = (b.Flap + dt * 31) % 1; var to = seat - b.Pos; float l = to.Length(); if ((b.Jerk -= dt) < 0) { b.Jerk = U(.12f, .4f); b.Push = new(U(-.35f, .35f), U(-.22f, .28f), U(-.35f, .35f)); }
        float v = MathF.Min(3.2f, .10f + l * 2.6f); var want = to / MathF.Max(l, .001f) * v + b.Push * MathF.Min(1, l * 2.5f); if (l > .6f) want.Y += .55f; float gy = G(b.Pos); if (b.Pos.Y < gy + .12f) want.Y += .8f; foreach (var t in _f.TreesNear(b.Pos.X, b.Pos.Z)) { var q = new Vector2(b.Pos.X - t.X, b.Pos.Z - t.Z); float d = q.Length(), rr = t.R + .25f; if (d < rr && d > .01f && t.H > 2) want += new Vector3(q.X, 0, q.Y) / d * (rr - d) * 20; }
        b.Vel += (want - b.Vel) * (1 - MathF.Exp(-dt * 6)); b.Pos += b.Vel * dt; var h = new Vector3(b.Vel.X, 0, b.Vel.Z); if (l < .12f && f.Hanging) h = new(-f.D.X, 0, -f.D.Z); if (h.Length() > .05f) b.Fwd = Turn(b.Fwd, Vector3.Normalize(Vector3.Normalize(h) + Vector3.UnitY * .22f), dt * 7); b.Up = Turn(b.Up, Vector3.Normalize(Vector3.UnitY - b.Fwd * .2f), dt * 7); if (l < .010f || l < .03f && b.Vel.Length() < .12f) { b.Flying = false; b.Vel = default; b.T = U(1.6f, 5.5f); }
    }
    /// <summary>Clochette voisine sur la même hampe, sinon une autre touffe ; après une quarantaine de fleurs, un vol plus long.</summary>
    void Next(Insect b)
    {
        b.Flying = true; var at = b.Pos; b.Vel = Vector3.UnitY * .15f - b.Fwd * .25f; if (--b.Left <= 0) { b.Left = _rnd.Next(25, 50); if (Meadow(b, at + new Vector3(U(-14, 14), 0, U(-14, 14)), 30)) return; }
        var l = Flowers(Herb.Bluebell, at, 1.6f); if (l.Count == 0) { Meadow(b, at, 40); return; } var near = l.Where(q => Vector3.Distance(q.P, at) is > .012f and < .22f).ToList(); if (near.Count > 0 && U(0, 1) < .62f) { b.Flower = near[_rnd.Next(near.Count)]; return; } b.Flower = l[_rnd.Next(l.Count)];
    }
    /// <summary>Cherche une nappe de jacinthes : autour de c, ou n'importe où près du sentier.</summary>
    bool Meadow(Insect b, Vector3 c, int tries)
    {
        for (int i = 0; i < tries; i++) { Vector3 q; if (c == default) { var (p, d) = _r.OnTrail(U(0, _r.TrailLength)); p += new Vector2(-d.Y, d.X) * (U(.8f, 9) * (_rnd.Next(2) * 2 - 1)); q = new(p.X, 0, p.Y); } else q = c + new Vector3(U(-6, 6), 0, U(-6, 6)); if (!Relief.Inside(q.X, q.Z, 8) || _h.Density(Herb.Bluebell, q.X, q.Z) < 2.4f) continue; q.Y = G(q); var l = Flowers(Herb.Bluebell, q, 2); if (l.Count == 0) continue; b.Flower = l[_rnd.Next(l.Count)]; b.Goal = b.Flower.Value.P; b.Left = _rnd.Next(20, 50); return true; }
        return false;
    }
    /// <summary>Fleurs réelles autour d'un point : mêmes touffes, mêmes hampes que celles qui sont dessinées.</summary>
    public List<BeeFlower> Flowers(Herb k, Vector3 c, float r)
    {
        var l = new List<BeeFlower>(); int v = HerbMesh.Variants(k), i0 = (int)MathF.Floor((c.X - r) / HerbMap.Cell), i1 = (int)MathF.Floor((c.X + r) / HerbMap.Cell), j0 = (int)MathF.Floor((c.Z - r) / HerbMap.Cell), j1 = (int)MathF.Floor((c.Z + r) / HerbMap.Cell);
        for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) foreach (var p in Patch(k, i, j, v))
        {
            if (MathF.Abs(p.X - c.X) > r + .5f || MathF.Abs(p.Z - c.Z) > r + .5f) continue; float a = MathF.Cos(p.Yaw) * p.Scale, s = MathF.Sin(p.Yaw) * p.Scale; Vector3 R(Vector3 o) => new(a * o.X + s * o.Z, o.Y * p.Scale, -s * o.X + a * o.Z);
            foreach (var q in HerbMesh.Spots(k, p.Variant)) { var root = R(q.Root); root = new(root.X + p.X, 0, root.Z + p.Z); root.Y = _r.Height(root.X, root.Z); var o = R(q.P - q.Root); var n = _r.Normal(root.X, root.Z, .25f); o += new Vector3(n.X, 0, n.Z) * (o.Y * .25f); var w = root + o; if (Vector3.Distance(w with { Y = 0 }, c with { Y = 0 }) < r) l.Add(new(w, Vector3.Normalize(R(q.D)), root, q.Id, k == Herb.Bluebell)); }
        }
        return l;
    }
    readonly Dictionary<(Herb, int, int), List<(float X, float Z, float Yaw, float Scale, int Variant)>> _patch = []; List<(float X, float Z, float Yaw, float Scale, int Variant)> Patch(Herb k, int i, int j, int v) { if (_patch.TryGetValue((k, i, j), out var l)) return l; if (_patch.Count > 400) _patch.Clear(); return _patch[(k, i, j)] = _h.Fill(k, i, j, v); }
}
