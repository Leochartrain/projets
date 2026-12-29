using System.Numerics;
namespace SousBois.Sim;

/// <summary>Tous les oiseaux du lieu : territoires, perchoirs, voisinage, chouette au reposoir et passages de l'épervier.</summary>
public sealed class Aviary
{
    public sealed record Bole(Plant T, Tree M, float Low, float Top, float R);
    public readonly Fauna F; public readonly List<Bird> Birds = []; public readonly VoiceBank Bank; public Owl? Owl; public Nest? Nest; public Hollow? Hollow; public Band? Band; readonly Dictionary<(int, int), List<(Plant P, Tree M)>> _cells = []; /* gros troncs de toute la forêt, pour les grands voyageurs */ readonly (Plant P, Tree M)[] _big; readonly Random R; readonly Func<string, BirdModel> _model; const float Cell = 8;

    public Aviary(Fauna f, Func<string, BirdModel> model, VoiceBank bank, int seed)
    {
        F = f; Bank = bank; bank.Late = f.Season >= Season.Autumn; _model = model; R = new(seed); void Put(Plant p, Tree m) { var k = Key(p.X, p.Z); if (!_cells.TryGetValue(k, out var l)) _cells[k] = l = []; l.Add((p, m)); }
        foreach (var p in f.Forest.Trees) if (f.Relief.TrailAt(p.X, p.Z) < 39) Put(p, f.Forest.TreeModels[p.Variant]); foreach (var p in f.Forest.Shrubs) if (p.H > 1.2f && f.Relief.TrailAt(p.X, p.Z) < 39) Put(p, f.Forest.ShrubModels[p.Variant]); _big = [.. f.Forest.Trees.Where(t => t.R > .15f && Relief.Inside(t.X, t.Z, 16) && f.Relief.TrailAt(t.X, t.Z) < 150).Select(t => (t, f.Forest.TreeModels[t.Variant]))]; Populate();
    }
    static (int, int) Key(float x, float z) => ((int)MathF.Floor(x / Cell), (int)MathF.Floor(z / Cell)); float Rnd(float a, float b) => a + (b - a) * R.NextSingle();

    void Populate()
    {
        int s = (int)F.Season; bool spring = F.Season == Season.Spring, summer = F.Season == Season.Summer;
        void Add(BirdKind k, int males, int females, int young, float min, float max)
        {
            if (k.Here[s] <= 0) return; var homes = Territories(males, min, max, k.Territory); if (k == BirdKind.Blackbird && Nest != null) { homes[^1] = new(Nest.P.X, Nest.P.Z); if (Vector2.Distance(homes[0], homes[^1]) < 30) homes[0] = Territories(12, min, max, k.Territory).MaxBy(h => Vector2.Distance(h, homes[^1])); } if (k == BirdKind.Black && Hollow != null) homes[0] = Hollow.T.At; if (k == BirdKind.Green) homes[0] = Territories(26, min, max, 12).MaxBy(Light); for (int i = 0; i < homes.Count; i++)
            {
                var m = New(k, k.Male, true, false, homes[i]); int first = Birds.Count - 1; if (k.Song[s] > .02f) m.Voice = Bank.Take(k.Name, k.Cock); m.Voice ??= Bank.Take(k.Name, "cri"); if (i < females) New(k, k.Female, false, false, homes[i]).Voice = (k.Hen != "" ? Bank.Take(k.Name, k.Hen) : null) ?? Bank.Take(k.Name, "cri"); if (k == BirdKind.Black && Hollow != null) for (int j = first; j < Birds.Count; j++) { Birds[j].Loge = Hollow; Hollow.Pair.Add(Birds[j]); }
                if (k.Young != null && (spring || summer) && i * 2 < young) for (int j = 0; j < 2; j++) { var c = New(k, k.Young, false, true, homes[i]); c.Parent = m; }
                if (k == BirdKind.Blackbird && spring && Nest != null && i == homes.Count - 1) { for (int j = first; j < Birds.Count; j++) { Birds[j].Brood = Nest; Nest.Parents.Add(Birds[j]); } Nest.Hatch(() => new Bird(this, k, "oisillon", _model("oisillon"), false, true, homes[i], R.Next())); }
            }
        }
        Bird New(BirdKind k, string skin, bool male, bool child, Vector2 home) { var b = new Bird(this, k, skin, _model(skin), male, child, home, R.Next()); Birds.Add(b); return b; }
        Nest = Nest.Build(this, R.Next()); Hollow = Hollow.Settle(this); Add(BirdKind.Robin, 4, 3, 2, 3, 14); Add(BirdKind.Blackbird, 2, 2, 2, 5, 18); Add(BirdKind.Thrush, 2, 1, 0, 8, 24); Add(BirdKind.Wren, 3, 1, 0, 3, 12); Add(BirdKind.Chaffinch, 4, 2, 0, 4, 20); Add(BirdKind.Blackcap, 3, 1, 0, 5, 16); Add(BirdKind.Chiffchaff, 3, 1, 0, 5, 20); Add(BirdKind.GreatTit, 3, 3, summer ? 4 : 0, 3, 16); Add(BirdKind.BlueTit, 2, 2, 0, 3, 16); Add(BirdKind.MarshTit, 1, 1, 0, 4, 12); Add(BirdKind.Nuthatch, 2, 1, 0, 3, 14); Add(BirdKind.Woodpecker, 1, 1, 0, 8, 22); Add(BirdKind.Jay, 1, 1, 0, 14, 28); Add(BirdKind.Pigeon, 2, 1, 0, 10, 28); Add(BirdKind.Cuckoo, 1, 0, 0, 30, 36); Add(BirdKind.Hawk, 1, 0, 0, 28, 36); Add(BirdKind.Black, 1, 1, 0, 12, 34); Add(BirdKind.Green, 1, 1, 0, 6, 34); if (spring) Hollow?.Brood(R);
        Owl = Owl.Settle(this, R);
        Add(BirdKind.Treecreeper, 2, 2, 0, 4, 18); Add(BirdKind.Firecrest, 2, 2, 0, 3, 14); Add(BirdKind.Crow, 1, 1, 0, 20, 34);
        // la bande de mésanges à longue queue : une nichée tout juste sortie au printemps, la famille en été, une douzaine d'oiseaux ensuite
        { var b = Band = new(this, R.Next()); void Join(string skin, bool child) { var o = New(BirdKind.LongTail, skin, false, child, b.At); o.Band = b; if (child) b.Young.Add(o); else b.Flock.Add(o); if (!child && skin == "orite") o.Voice = Bank.Take("longuequeue", "cri"); } if (spring) { b.Rails.AddRange(Band.Seats(F, 7)); b.Rail = b.Rails.FirstOrDefault(); if (b.Rail != null) b.Line.Clear(); } for (int i = 0; i < (spring ? 3 : summer ? 2 : 11); i++) Join("orite", false); if (summer) for (int i = 0; i < 7; i++) Join("orite_jeune", false); if (b.Rail is { } rail) { for (int i = 0; i < 7; i++) Join("orite_jeune", true); b.Line.AddRange(b.Young); b.Young[R.Next(7)].Back = b.Young[R.Next(7)].Back = true; foreach (var c in b.Young) c.Alight(); foreach (var o in b.Flock) { o.Home = new(rail.P.X, rail.P.Z); o.Put(Perch(o, o.Home, 9, 1, 10) ?? o.At); } } }
    }
    float Light(Vector2 p) => F.Cover.SkyAt(new(p.X, F.Relief.Height(p.X, p.Y) + .6f, p.Y));
    /// <summary>Centres de territoires écartés les uns des autres, le long du sentier.</summary>
    List<Vector2> Territories(int n, float min, float max, float size)
    {
        var l = new List<Vector2>(); for (int k = 0; k < n; k++) { var best = Vector2.Zero; float top = -1; for (int i = 0; i < 40; i++) { var (p, d) = F.Relief.OnTrail(Rnd(0, F.Relief.TrailLength)); p += new Vector2(-d.Y, d.X) * (Rnd(min, max) * (R.Next(2) * 2 - 1)); if (!Relief.Inside(p.X, p.Y, 18)) continue; float s = l.Count == 0 ? 1 : l.Min(q => Vector2.Distance(q, p)); s = MathF.Min(s, size * 2.2f) + Rnd(0, 6); if (s > top) { top = s; best = p; } } l.Add(best); } return l;
    }

    // ---- où se poser
    static Vector3 World(in Plant p, Vector3 v) { float c = MathF.Cos(p.Yaw) * p.Scale, s = MathF.Sin(p.Yaw) * p.Scale; return new(p.X + c * v.X + s * v.Z, p.Y + v.Y * p.Scale, p.Z - s * v.X + c * v.Z); }
    static Vector3 Turn(in Plant p, Vector3 v) { float c = MathF.Cos(p.Yaw), s = MathF.Sin(p.Yaw); return new(c * v.X + s * v.Z, v.Y, -s * v.X + c * v.Z); }
    (Plant P, Tree M)? Near(Vector2 c, float r) { for (int i = 0; i < 6; i++) { float a = Rnd(0, MathF.Tau), d = r * MathF.Sqrt(R.NextSingle()); if (_cells.TryGetValue(Key(c.X + MathF.Cos(a) * d, c.Y + MathF.Sin(a) * d), out var l)) { var q = l[R.Next(l.Count)]; if (Vector2.Distance(new(q.P.X, q.P.Z), c) < r + 5) return q; } } return null; }
    /// <summary>Une branche à la bonne hauteur et à la bonne grosseur ; un poste de chant est choisi en vue.</summary>
    public Spot? Perch(Bird b, Vector2 c, float r, float low, float high, bool post = false)
    {
        Spot? best = null; float top = -1e9f, thick = 0; for (int k = 0; k < 40; k++)
        {
            if (Near(c, r) is not { } q) continue; var l = q.M.Roosts; if (l.Length == 0) continue; var o = l[R.Next(l.Length)]; var p = World(q.P, o.P); float h = p.Y - F.Relief.Height(p.X, p.Z); if (h < low || h > high || o.R * q.P.Scale > b.K.Toe * 1.6f || !Relief.Inside(p.X, p.Z, 12)) continue;
            float s = -Vector2.Distance(new(p.X, p.Z), c) / MathF.Max(r, 1) * .5f + Rnd(0, .5f) - o.Sway * 2 + (b.K == BirdKind.Firecrest && q.P.Kind == Species.Holly ? .6f : 0); if (post) s += (h - low) / MathF.Max(1, high - low) * .5f + F.Cover.SkyAt(p) * 2 + F.Cover.SunAt(p) * .8f; if (s > top) { top = s; var d = Turn(q.P, o.Dir); best = new(p, Vector3.Normalize(Vector3.UnitY - d * d.Y * .6f), d, o.Sway, o.Phase, new(q.P.X, q.P.Y, q.P.Z)); thick = o.R * q.P.Scale * .92f; }
        }
        if (best is { } on && !post && b.K.Hang > R.NextSingle()) { var up = Vector3.Normalize(Vector3.UnitY - on.Dir * on.Dir.Y); var side = Vector3.Normalize(Vector3.Cross(on.Dir, up)); var down = Vector3.Normalize(-up + side * Rnd(-1.2f, 1.2f)); best = on with { P = on.P - up * thick + down * thick, Up = down }; } // pendu sous le rameau
        return best;
    }
    readonly Dictionary<Tree, Tree.Roost[]> _crest = []; /// <summary>Un perchoir à la cime d'un grand arbre, à ciel ouvert.</summary>
    public Spot? Treetop(Bird b, Vector2 c, float r)
    {
        Spot? best = null; float top = -1e9f; for (int k = 0; k < 260; k++)
        {
            var q = _big[R.Next(_big.Length)]; float d = Vector2.Distance(new(q.P.X, q.P.Z), c); if (d > r || q.P.H < b.K.PostLow) continue; if (!_crest.TryGetValue(q.M, out var l)) _crest[q.M] = l = [.. q.M.Roosts.Where(o => o.R < .03f).OrderByDescending(o => o.P.Y).Take(12)]; if (l.Length == 0) continue; var o = l[R.Next(l.Length)]; var p = World(q.P, o.P); float s = (p.Y - F.Relief.Height(p.X, p.Z)) * .05f + F.Cover.SkyAt(p) * 1.5f + Rnd(0, .6f) - d / r * .4f - o.Sway; if (s <= top) continue; top = s; var dir = Turn(q.P, o.Dir); best = new(p, Vector3.Normalize(Vector3.UnitY - dir * dir.Y * .6f), dir, o.Sway, o.Phase, new(q.P.X, q.P.Y, q.P.Z));
        }
        return best;
    }
    /// <summary>Perchoirs disponibles autour d'un point, entre deux hauteurs : de quoi nourrir une bande.</summary>
    public int Room(Vector2 c, float low, float high) { int n = 0; var (i, j) = Key(c.X, c.Y); for (int a = -1; a <= 1; a++) for (int e = -1; e <= 1; e++) if (_cells.TryGetValue((i + a, j + e), out var l)) foreach (var q in l) if (Vector2.Distance(new(q.P.X, q.P.Z), c) < 6) foreach (var o in q.M.Roosts) { float h = o.P.Y * q.P.Scale; if (h > low && h < high && o.R * q.P.Scale < .014f) n++; } return n; }
    public Spot OnGround(Vector2 p, float yaw) { for (int k = 0; k < 8 && F.Clear(p.X, p.Y, .1f) > 0; k++) p += new Vector2(Rnd(-1, 1), Rnd(-1, 1)); return new(new(p.X, F.Relief.Height(p.X, p.Y) + .004f, p.Y), Vector3.UnitY, Vector3.Zero); }
    /// <summary>Le rouge-gorge suit ce qui remue la terre : un sanglier qui vermille, ou un promeneur devenu immobile. Il se pose à quelques mètres.</summary>
    public Vector2? Follow(Bird b)
    {
        if (b.K != BirdKind.Robin || b.Child || b.Mind.Arousal > .35f || R.NextSingle() < .35f) return null; Vector2? to = null; float reach = 30; if (F.Walker.Present && F.Walker.Still > 75) { var w = new Vector2(F.Walker.P.X, F.Walker.P.Z); float d = Vector2.Distance(w, b.Home); if (d < reach) { reach = d; to = w; } }
        foreach (var m in F.Mammals) if (m is Sow && !m.Gone && m.Doing == "vermille" && Vector2.Distance(m.P, b.Home) < reach) { reach = Vector2.Distance(m.P, b.Home); to = m.P; } if (to is not { } t) return null; for (int k = 0; k < 12; k++) { float a = Rnd(0, MathF.Tau); var p = t + new Vector2(MathF.Cos(a), MathF.Sin(a)) * Rnd(2.6f, 5.5f); if (F.Clear(p.X, p.Y, .15f) <= 0 && F.Relief.StreamAt(p.X, p.Y) > 1.2f) return p; } return null;
    }
    /// <summary>Le pic vert cherche ses fourmis là où le ciel s'ouvre : clairière, bord du sentier.</summary>
    Vector2 Ants(Bird b)
    {
        var c = Vector2.Lerp(new(b.Pos.X, b.Pos.Z), b.Home, .5f); var best = c; float top = -9; for (int k = 0; k < 26; k++) { float a = Rnd(0, MathF.Tau); var p = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * Rnd(3, b.K.Territory * .5f); if (!Relief.Inside(p.X, p.Y, 14) || F.Relief.TrailAt(p.X, p.Y) > 38 || F.Clear(p.X, p.Y, .3f) > 0 || F.Relief.StreamAt(p.X, p.Y) < 2) continue; float s = Rnd(0, .25f) + Light(p) * 2.4f + F.Ground.Path(p.X, p.Y) * .1f - F.Relief.Slope(p.X, p.Y) * .3f - F.Vista.Bush(p) * 6; if (F.Walker.Present) s -= MathF.Max(0, 1 - Vector2.Distance(p, new(F.Walker.P.X, F.Walker.P.Z)) / (b.K.Flight * 1.6f)) * 4; if (s > top) { top = s; best = p; } }
        return best;
    }
    public Vector2 Feeding(Bird b) { if (b.K.Probe > 0) return Ants(b); if (Follow(b) is { } near) return near; var c = new Vector2(b.Pos.X, b.Pos.Z); var best = c; float top = -9; for (int k = 0; k < 10; k++) { float a = Rnd(0, MathF.Tau); var p = Vector2.Lerp(c, b.Home, .3f) + new Vector2(MathF.Cos(a), MathF.Sin(a)) * Rnd(1, 9); if (F.Clear(p.X, p.Y, .15f) > 0 || F.Relief.StreamAt(p.X, p.Y) < 1.2f || !Relief.Inside(p.X, p.Y, 12)) continue; float s = Rnd(0, 1) + F.Ground.Wet(p.X, p.Y) * .4f + F.Ground.Path(p.X, p.Y) * .3f - F.Vista.Bush(p) * (b.K == BirdKind.Wren ? 0 : 2); if (F.Walker.Present) s -= MathF.Max(0, 1 - Vector2.Distance(p, new(F.Walker.P.X, F.Walker.P.Z)) / (b.K.Flight * 1.5f)) * 4; if (s > top) { top = s; best = p; } } return best; }
    /// <summary>Un tronc où grimper. Un pic choisit devant lui, loin du promeneur ; il se pose du côté par lequel il arrive. Vers : étape d'un long trajet.</summary>
    public (Bole B, float Y, float Az)? Trunk(Bird b, bool post = false, Vector3? toward = null, float near = 0)
    {
        var at = new Vector2(b.Pos.X, b.Pos.Z); if (b.K.Pic)
        {
            (Plant P, Tree M)? best = null; float top1 = -1e9f, lo = post ? b.K.PostLow : MathF.Min(b.K.Low, 1.2f), hi = post ? b.K.PostHigh : b.K.High; var w = new Vector2(F.Walker.P.X, F.Walker.P.Z); for (int k = 0; k < 40; k++)
            {
                (Plant P, Tree M) q; if (b.K.Roams) q = _big[R.Next(_big.Length)]; else if (Near(Vector2.Lerp(at, b.Home, .4f), b.K.Territory * .5f) is { } n) q = n; else continue; if (q.P.R < (b.K.Roams ? .15f : .11f) || q.M.CrownBase * q.P.Scale + 5 < lo + 1.5f) continue; var p = new Vector2(q.P.X, q.P.Z); float d = Vector2.Distance(p, at); if (d < 3 || b.K.Roams && d is < 16 or > 78) continue; var dir = (p - at) / d;
                float s = Rnd(0, 1) + MathF.Min(q.P.R, .4f) * (b.K.Roams ? 2.2f : .8f) + (MathF.Abs(b.Up.Y) < .5f ? .9f * Vector2.Dot(dir, new(b.Up.X, b.Up.Z)) : 0); if (F.Walker.Present) s -= MathF.Max(0, 1 - Vector2.Distance(p, w) / (b.K.Flight * 1.7f)) * 4; if (toward is { } g) { var t = new Vector2(g.X, g.Z); s -= MathF.Max(0, Vector2.Distance(p, t) - near) * .10f + (Vector2.Distance(p, t) < 6 ? 5 : 0); } if (s > top1) { top1 = s; best = q; }
            }
            if (best is not { } c1) return null; float roof = MathF.Min(hi, c1.M.CrownBase * c1.P.Scale + (post ? 5 : 2)), soil = Foot(c1.P); lo = MathF.Max(MathF.Min(lo, roof - 1.5f), soil + .7f); roof = MathF.Max(roof, lo + 1); float u = R.NextSingle(); var o = at - new Vector2(c1.P.X, c1.P.Z); return (new(c1.P, c1.M, MathF.Max(soil + .5f, lo * .8f), roof, c1.P.R), lo + (roof - lo) * (post ? MathF.Sqrt(u) : b.K.Roams ? u * u : u), MathF.Atan2(o.Y, o.X) + Rnd(-.8f, .8f));
        }
        if (b.K.Creep) // un arbre voisin, un chêne de préférence, abordé tout en bas
        {
            (Plant P, Tree M)? best = null; float top1 = -1e9f; for (int k = 0; k < 44; k++) { if (Near(Vector2.Lerp(at, b.Home, .35f), b.K.Territory * .5f) is not { } q || q.P.R < .11f || q.M.CrownBase * q.P.Scale < 2) continue; var p = new Vector2(q.P.X, q.P.Z); float d = Vector2.Distance(p, at); if (d < 2.5f) continue; float s = Rnd(0, 1) + (q.P.Kind == Species.Oak ? .9f : 0) + MathF.Min(q.P.R, .4f) * 1.5f - d * .04f; if (F.Walker.Present) s -= MathF.Max(0, 1 - Vector2.Distance(p, new(F.Walker.P.X, F.Walker.P.Z)) / (b.K.Flight * 1.7f)) * 4; if (s > top1) { top1 = s; best = q; } }
            if (best is not { } t) return null; var o = at - new Vector2(t.P.X, t.P.Z); float az = MathF.Atan2(o.Y, o.X) + Rnd(-.8f, .8f); return (new(t.P, t.M, .3f, MathF.Min(b.K.High, t.M.CrownBase * t.P.Scale + 4), t.P.R), Foot(t.P, az) + Rnd(.4f, 1.3f), az);
        }
        var c = Vector2.Lerp(new(b.Pos.X, b.Pos.Z), b.Home, .4f); for (int k = 0; k < 30; k++) { if (Near(c, b.K.Territory * .5f) is not { } q || q.P.R < .11f) continue; float top = MathF.Min(b.K.High, q.M.CrownBase * q.P.Scale + 5), low = MathF.Max(MathF.Max(1.2f, b.K.Low * .4f), Foot(q.P) + .8f); if (top < low + 2) continue; return (new(q.P, q.M, low, top, q.P.R), Rnd(MathF.Max(low, b.K.Low), top), Rnd(0, MathF.Tau)); } return null;
    }
    /// <summary>Hauteur du sol contre l'écorce, au-dessus de la base de l'arbre : dans une pente, les troncs sont enfoncés et le sol monte plus haut du côté amont.</summary>
    public float Foot(Plant t, float az) { float r = t.R * 1.1f + .07f; return MathF.Max(0, F.Relief.Height(t.X + MathF.Cos(az) * r, t.Z + MathF.Sin(az) * r) - t.Y); }
    float Foot(Plant t) { float m = 0; for (int k = 0; k < 8; k++) m = MathF.Max(m, Foot(t, k * MathF.Tau / 8)); return m; }
    /// <summary>Point de l'écorce à la hauteur y, dans la direction az ; h : cap sur le tronc (0 vers le haut).</summary>
    public Spot OnBark(Bole b, float y, float az, float h)
    {
        var (c, _) = b.M.Bole(y / b.T.Scale); var n = new Vector3(MathF.Cos(az), 0, MathF.Sin(az)); float r = b.M.Bark(y / b.T.Scale, az + b.T.Yaw) * b.T.Scale; var side = new Vector3(-MathF.Sin(az), 0, MathF.Cos(az)); float q = y / b.T.Scale / b.M.Height; return new(World(b.T, c) + n * (r + .002f), n, Vector3.UnitY * MathF.Cos(h) + side * MathF.Sin(h), q * q, b.M.TrunkPhase, new(b.T.X, b.T.Y, b.T.Z));
    }
    public Spot Beside(Bird child, Random r) => child.At.Dir == Vector3.Zero ? OnGround(new(child.Pos.X + child.Fwd.X * .16f, child.Pos.Z + child.Fwd.Z * .16f), 0) : child.At with { P = child.At.P + child.At.Dir * (.13f * (r.Next(2) * 2 - 1)) };
    public Bird? Hungry(Bird b) { foreach (var c in Birds) if (c.Child && c.Parent == b && !c.Flying && Vector3.Distance(c.Pos, b.Pos) < 45) return c; return null; }
    public bool Rival(Bird b) { foreach (var o in Birds) if (o != b && o.K == b.K && o.Singing && Vector3.Distance(o.Pos, b.Pos) < 95) return true; return false; }
    /// <summary>Trajet entre deux perchoirs : creux au milieu, écarts pour contourner les troncs.</summary>
    public (Vector3, Vector3) Path(Vector3 a, Vector3 b, float l, BirdKind k, Random r, Vector3 from = default, Vector3 onto = default)
    {
        /* quitte l'écorce et y revient de face : from et onto sont les normales des troncs */ from *= MathF.Min(3, l * .16f); onto *= MathF.Min(3, l * .16f); int tries = l > 24 ? 14 : 6; var d = (b - a) / l; var side = Vector3.Normalize(Vector3.Cross(d, Vector3.UnitY) + new Vector3(1e-4f, 0, 0)); (Vector3, Vector3) best = default; float top = 1e9f; for (int i = 0; i < tries; i++)
        {
            float s = i == 0 ? 0 : (i % 2 == 0 ? 1 : -1) * (.5f + i * .28f) * MathF.Min(1, l / 6), v = k == BirdKind.Hawk ? -.25f : k.Over ? MathF.Min(.26f, 9 / l) : -.06f; var p1 = a + from + d * (l * .33f) + side * s * 1.3f + Vector3.UnitY * (l * v * .6f + MathF.Min(.2f, l * .1f)); var p2 = a + onto + d * (l * .70f) + side * s * 1.1f + Vector3.UnitY * (l * v); float c = MathF.Abs(s) * .1f; int n = Math.Max(4, (int)(l / .8f)); for (int j = 1; j < n; j++) { float u = j / (float)n, w = 1 - u; var p = a * (w * w * w) + p1 * (3 * w * w * u) + p2 * (3 * w * u * u) + b * (u * u * u); float g = F.Relief.Height(p.X, p.Z); if (p.Y < g + .15f && u is > .12f and < .88f) c += .4f; if (u is > .06f and < .94f) c += F.Clear(p.X, p.Z, .18f) * 2; }
            if (c < top) { top = c; best = (p1, p2); } if (c < .2f) break;
        }
        float low = .14f + .07f * MathF.Max(0, 10 - k.Flap); for (int i = 0; i < 5; i++)   // le vol passe au-dessus des bosses, jamais au travers ; un grand oiseau garde la place de battre des ailes
        {
            var (p1, p2) = best; float deep = 0, at = .5f; int n = Math.Max(6, (int)(l / .6f)); for (int j = 1; j < n; j++) { float u = j / (float)n, w = 1 - u; var p = a * (w * w * w) + p1 * (3 * w * w * u) + p2 * (3 * w * u * u) + b * (u * u * u); float need = F.Relief.Height(p.X, p.Z) + low * MathF.Min(1, 2.2f * MathF.Sin(MathF.PI * u)) - p.Y; if (need > deep) { deep = need; at = u; } }
            if (deep < .01f) break; best = (p1 + Vector3.UnitY * (deep * (at < .5f ? 2.0f : .9f)), p2 + Vector3.UnitY * (deep * (at < .5f ? .9f : 2.0f)));
        }
        return best;
    }

    float _mob = 60; public void Step(float dt)
    {
        Nest?.Step(dt); Hollow?.Step(dt); Band?.Step(dt); foreach (var b in Birds) { float d = Vector3.Distance(b.Pos, F.Eye); b.Late += dt; if (d < 55 || b.Flying && d < 150 || b.Late > .11f) { b.Step(MathF.Min(b.Late, .15f)); b.Late = 0; if (b.K == BirdKind.Hawk && b.Flying && b.Doing == "chasse" && (b.Watch -= dt) < 0) { b.Watch = .5f; F.Emit(b, "epervier", "epervier", b.Pos, 0); } } }
        if (Owl != null) { Owl.Step(dt); _mob -= dt; if (_mob < 0) { _mob = 1; foreach (var b in Birds) if (b.K.Mobs && !b.Child && !b.Busy && Vector3.Distance(b.Pos, Owl.Pos) < 7 && R.NextSingle() < .12f) { _mob = Rnd(500, 1000); F.Emit(b, b.K.Name, "houspille", b.Pos, .8f); b.Alarm(); Owl.Mobbed = Rnd(60, 160); break; } } }
    }
}

/// <summary>La chouette hulotte au reposoir, collée au tronc, avec ses jeunes sortis du nid.</summary>
public sealed class Owl
{
    public Vector3 Pos, Up = Vector3.UnitY, Fwd; public float HeadYaw, HeadPitch, HeadRoll, Lids = .75f, Puff, Mobbed; public readonly bool Child; public readonly List<Owl> Young = []; readonly Aviary A; readonly Random R; float _t, _hy, _hp, _hr, _lid = .7f, _clock, _bob, _wake; /* jeunes : > 0 éveillé pour ce temps, < 0 endormi pour ce temps */ public float Bob, Size = 1; public Voice? Voice; Phrase? _say; float _saying, _next = 1e9f; /* gorge gonflée pendant le cri */ public float Throat; public string Doing = "somnole"; public Spot At; public string Skin => Child ? "hulotte_jeune" : "hulotte"; public Vector3 EyeAt => Pos + Up * (.17f * Size) + Fwd * (.06f * Size);
    Owl(Aviary a, Spot s, Vector3 fwd, bool child, int seed) { A = a; Child = child; R = new(seed); At = s; Pos = s.P; Fwd = fwd; Size = child ? Rnd(.80f, .90f) : 1; _clock = Rnd(0, 40); _wake = Child ? Rnd(-200, 60) : 0; }
    float Rnd(float a, float b) => a + (b - a) * R.NextSingle();
    /// <summary>Grosse branche morte et moussue d'un vieil arbre : le reposoir. Il sert toute l'année, les jeunes branchés s'y alignent au printemps.</summary>
    public sealed class Limb
    {
        public Vector3 A, Dir, Side, Root; public float Length = 2.1f, R = .058f; public Species Kind; public float Radius(float s) => R * (1 - .34f * MathF.Max(0, s) / Length) * (1 + .055f * MathF.Sin(s * 9.3f + A.X) + .04f * MathF.Sin(s * 23 + A.Z)) + .06f * MathF.Exp(-MathF.Max(0, s + .06f) / .09f);
        public Vector3 Axis(float s) => A + Dir * s + Vector3.UnitY * (.10f * s - .055f * s * s + .012f * MathF.Sin(s * 4.1f + A.X)) + Side * (.05f * MathF.Sin(s * 2.3f + A.Z) + .018f * MathF.Sin(s * 6.1f)); public Vector3 Top(float s) => Axis(s) + Vector3.UnitY * (Radius(s) * .96f);
    }
    public Limb Seat = null!;
    /// <summary>L'arbre : un gros tronc à 4-11 m du sentier, et la face d'où la branche se voit le mieux en marchant.</summary>
    public static Owl? Settle(Aviary a, Random r)
    {
        var f = a.F; var line = f.Relief.TrailLine; float best = -1; Limb? limb = null; foreach (var t in f.Forest.Trees)
        {
            float tr = f.Relief.TrailAt(t.X, t.Z); if (tr is < 4 or > 10.5f || t.R < .24f || t.Kind is not (Species.Oak or Species.Beech)) continue; var m = f.Forest.TreeModels[t.Variant]; const float h = 4.6f; var (ax, br) = m.Bole(h / t.Scale); float c = MathF.Cos(t.Yaw) * t.Scale, s = MathF.Sin(t.Yaw) * t.Scale; var o = new Vector3(t.X + c * ax.X + s * ax.Z, t.Y + h, t.Z - s * ax.X + c * ax.Z); int n = Relief.Nearest(line, new(t.X, t.Z));
            for (int k = 0; k < 16; k++)
            {
                float g = k * MathF.Tau / 16; var d = new Vector3(MathF.Cos(g), 0, MathF.Sin(g)); var p = o + d * (br * t.Scale + .62f) + new Vector3(0, .25f, 0); if (f.Clear(p.X, p.Z, .5f) > 0) continue; float w = t.Kind == Species.Oak ? .15f : 0; for (int q = -4; q <= 4; q++) { var l = line[((n + q * 3) % line.Length + line.Length) % line.Length]; var eye = new Vector3(l.X, f.Relief.Height(l.X, l.Y) + 1.65f, l.Y); float dist = Vector3.Distance(eye, p); if (dist > 15) continue; float side = MathF.Abs(Vector3.Dot(Vector3.Normalize(new(eye.X - p.X, 0, eye.Z - p.Z)), d)); w += f.Free(p, eye) * f.Cover.Through(p, eye) * (1 - .75f * side) * (1.4f - dist * .07f) * (.5f + f.Cover.SkyAt(p)); }
                if (w <= best) continue; best = w; var e = line[n]; var sd = new Vector3(-d.Z, 0, d.X); if (Vector3.Dot(sd, new(e.X - p.X, 0, e.Y - p.Z)) < 0) sd = -sd; limb = new() { A = o + d * (br * t.Scale - .05f), Dir = d, Side = sd, Root = new(t.X, t.Y, t.Z), Kind = t.Kind, R = .050f + .02f * t.R };
            }
        }
        if (limb == null) return null; Owl At(float s, bool child) => new(a, new(limb.Top(s), Vector3.UnitY, limb.Dir, 0, 0, limb.Root), limb.Side, child, r.Next()) { Seat = limb }; var owl = At(.34f, false); if (f.Season == Season.Spring) { owl.Young.Add(At(.64f, true)); owl.Young.Add(At(.83f, true)); owl.Young[0].Voice = a.Bank.Take("hulotte", "jeune"); owl.Young[0]._next = r.Next(20, 90); } owl.Voice = a.Bank.Take("hulotte", "chant"); owl._next = r.Next(15, 60); return owl;
    }
    public void Step(float dt)
    {
        _clock += dt; _t -= dt; Mobbed -= dt; if (Child) { if (_wake > 0) { if ((_wake -= dt) <= 0) _wake = -Rnd(120, 480); } else if ((_wake += dt) >= 0) _wake = Rnd(40, 150); } var w = A.F.Walker; float d = w.Present ? Vector3.Distance(w.P, Pos) : 99; bool sees = d < 17 && w.Present; if (Child && _wake < 0 && (sees || Mobbed > 0)) { _wake = Rnd(40, 150); _t = MathF.Min(_t, Rnd(.2f, 1.2f)); } /* un pas ou une alarme le réveille */
        bool nap = !Child || _wake < 0; if (_t <= 0)
        {
            _t = nap ? Rnd(5, 20) : Rnd(1.2f, 6); if (Mobbed > 0) { Doing = "houspillée"; _hy = Rnd(-1.8f, 1.8f); _hp = Rnd(-.1f, .4f); _lid = .25f; _t = Rnd(1, 3); } else if (sees) { Doing = "observe"; var l = w.P - Pos; var right = Vector3.Cross(Fwd, Up); _hy = MathF.Atan2(-Vector3.Dot(l, right), Vector3.Dot(l, Fwd)); _hp = MathF.Atan2(l.Y - .3f, new Vector2(l.X, l.Z).Length()); _lid = Child ? 0 : .35f; _hr = Child && R.NextSingle() < .5f ? Rnd(-.9f, .9f) : 0; if (Child && R.NextSingle() < .6f) _bob = 1; _t = Rnd(1, 4); } else { Doing = nap ? "somnole" : "curieux"; _hy = Rnd(-.9f, .9f) * (nap ? 1 : 1.6f); _hp = Rnd(-.3f, .05f); _hr = nap ? 0 : Rnd(-.5f, .5f); _lid = nap ? Rnd(.7f, 1) : R.NextSingle() < .3f ? .8f : .1f; }
        }
        float k = 1 - MathF.Exp(-dt * (nap ? 3 : 7)); HeadYaw += (_hy - HeadYaw) * k; HeadPitch += (_hp - HeadPitch) * k; HeadRoll += (_hr - HeadRoll) * k; Lids += (_lid - Lids) * (1 - MathF.Exp(-dt * 5)); if (_bob > 0) { _bob -= dt / 1.4f; Bob = MathF.Sin(MathF.Max(0, _bob) * MathF.Tau * 2) * .035f; } else Bob = 0; Puff = .5f + .06f * MathF.Sin(_clock * 1.9f) + Throat * (Child ? .12f : .30f); foreach (var y in Young) y.Step(dt); Speak(dt, d);
    }
    /// <summary>Le mâle hulule au crépuscule et à l'aube, très rarement en plein jour ; un jeune branché réclame de loin en loin. Tous se taisent quand on approche ou qu'on les houspille.</summary>
    void Speak(float dt, float walker)
    {
        if (_say != null) { _saying += dt; Throat = _say.Open(_saying); if (_saying >= _say.Length) { _say = null; Throat = 0; } }
        if (Voice == null || (_next -= dt) > 0) return; float dusk = Relief.Smoothstep(.16f, .02f, A.F.Sun), cold = A.F.Season >= Season.Autumn ? 1 : .5f; _next = Child ? Rnd(45, 200) / (1 + 2 * dusk) : dusk > .3f ? Rnd(25, 90) / cold : Rnd(700, 2200);
        if (Mobbed > 0 || walker < (Child ? 5 : 9)) return; _say = Voice.Next(Child ? "jeune" : "chant", R); _saying = 0; if (_say == null) return; if (!Child) { _lid = .5f; _hp = .05f; } else { _wake = MathF.Max(_wake, 25); _t = 0; } A.F.Emit(this, "hulotte", Child ? "jeune" : "chant", EyeAt, 1, _say);
    }
}
