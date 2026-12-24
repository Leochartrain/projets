using System.Numerics;
namespace SousBois.Sim;

/// <summary>La matinée des bêtes. Elle se déroule que le promeneur soit là ou non : rien n'est déclenché par son passage.</summary>
public sealed class Fauna
{
    public readonly Relief Relief; public readonly Forest Forest; public readonly Ground Ground; public readonly Cover Cover; public readonly Season Season; public readonly Random Rnd; public float T; public Vector2 Wind = Vector2.Normalize(new(.86f, .51f)); public Walker Walker; /* sens de sa marche */ public Vector2 WalkerDir = Vector2.UnitX; Vector2 _last; /* où se trouve l'objectif */ public Vector3 Eye; /* hauteur du soleil, sinus : règle les heures des bêtes de nuit */ public float Sun = .25f;
    public readonly VoiceBank Bank; public readonly List<Mammal> Mammals = []; public readonly Aviary Birds; public readonly Den Den; public readonly List<Vector2> Rooted = []; /* places piétinées, presque sans plantes : centre et rayon */ public readonly List<(Vector2 P, float R)> Clearings = []; public event Action<Cry>? Heard; public event Action<object>? Hushed; public void Hush(object who) => Hushed?.Invoke(who); readonly List<Cry> _cries = []; readonly Func<string, BeastModel> _model;
    /// <summary>Bosses du tapis de feuilles que l'image ajoute près de l'œil : les pattes s'y posent. Sans image, rien.</summary>
    public Func<float, float, float>? Bumps; public float Soil(float x, float z) => Relief.Height(x, z) + (Bumps?.Invoke(x, z) ?? 0);
    /// <summary>Ce que voit l'objectif : une bête n'apparaît ni ne disparaît jamais devant lui.</summary>
    public Func<Vector3, bool> InView = _ => false;
    public Fauna(Relief r, Forest f, Ground g, Cover c, Season s, Func<string, BeastModel> model, Func<string, BirdModel> bird, VoiceBank bank, int seed) { Relief = r; Forest = f; Ground = g; Cover = c; Season = s; Bank = bank; _model = model; Rnd = new(411); Den = MakeDen(); Vista = new(this); Canopy = new(this); Rnd = new(seed); Settle(); Squirrels(new(seed + 77)); Birds = new(this, bird, bank, seed + 5); }
    float R(float a, float b) => a + (b - a) * Rnd.NextSingle(); public readonly Vista Vista; public readonly Canopy Canopy; /* nid et portée d'écureuils, au printemps */ public Litter? Litter { get; private set; }

    /// <summary>Installe les familles selon la saison, chacune là où elle vivrait.</summary>
    void Settle()
    {
        int k = Rnd.Next(1000); Vector2 far = Vector2.Zero;
        // chevreuils : la chevrette à 25-45 m du sentier, dans la fougère et la ronce, son faon tapi à l'écart
        var home = Spot(28, 50, p => 1.2f * Relief.Smoothstep(.05f, .22f, Sky(p)) - 2 * Relief.Slope(p.X, p.Y) + 3.2f * Vista.Around(p, 8) + (Vector2.Distance(p, Den.P) > 55 ? .8f : 0)); var doe = new Roe(this, _model("chevrette"), false, home, ++k); Mammals.Add(doe);
        if (Season == Season.Spring) { var bed = Spot(6.5f, 10, p => 1.2f * Relief.Smoothstep(80, 30, Vector2.Distance(p, home)) + Relief.Smoothstep(.04f, .15f, Sky(p)) - 3 * Relief.Slope(p.X, p.Y) - 1.5f * Ground.Mud(p.X, p.Y) + .5f * Seen(p, 14)); Mammals.Add(new Fawn(this, _model("faon"), doe, bed, false, ++k)); }
        else if (Season == Season.Summer) Mammals.Add(new Fawn(this, new(_model("faon"), 1.3f), doe, home + new Vector2(2, 1), true, ++k));
        var buck = Spot(30, 60, p => Vector2.Distance(p, home) > 60 ? 1 + 3 * Vista.Around(p, 9) : -3); Mammals.Add(new Roe(this, _model("brocard"), true, buck, ++k));
        // sangliers : le fond humide, loin du sentier
        far = Spot(34, 66, p => 1.8f * Ground.Wet(p.X, p.Y) - 1.5f * Relief.Slope(p.X, p.Y) + 3.2f * Vista.Around(p, 8) + (Vector2.Distance(p, home) > 55 ? .6f : 0) + (Vector2.Distance(p, Den.P) > 60 ? .8f : 0)); var sow = new Sow(this, _model("laie"), far, ++k); Mammals.Add(sow); int n = Season switch { Season.Spring => 6, Season.Summer => 5, _ => 0 }; for (int i = 0; i < n; i++) Mammals.Add(new Piglet(this, new(_model("marcassin"), Season == Season.Summer ? 1.55f : R(.94f, 1.08f)), sow, i, ++k));
        // renards : un talus sec visible de loin ; les petits ne vivent au terrier qu'au printemps
        if (Season == Season.Spring) { Mammals.Add(new Vixen(this, _model("renarde"), Den, ++k)); for (int i = 0; i < 4; i++) Mammals.Add(new Cub(this, new(_model("renardeau"), R(.93f, 1.07f)), Den, ++k)); }
        else { var p = Spot(26, 60, q => 2 * Vista.At(q)); Mammals.Add(new Vixen(this, _model("renarde"), new Den { P = p, Yaw = 0, Mouth = p }, ++k)); }
        if (Season != Season.Spring) RedDeer(home, far, ref k);
    }
    /// <summary>Cerfs : la place de brame à l'automne, une harde de biches l'hiver, une biche et son petit de six semaines l'été.</summary>
    void RedDeer(Vector2 roe, Vector2 boar, ref int k)
    {
        var place = Spot(37, 80, p => 3.6f * Vista.Around(p, 8) + .5f * Relief.Smoothstep(.06f, .25f, Sky(p)) - 2.5f * Relief.Slope(p.X, p.Y) + (Vector2.Distance(p, roe) > 50 ? .5f : 0) + (Vector2.Distance(p, boar) > 45 ? .5f : 0));
        var lead = new Roe(this, _model("biche"), false, place, ++k, null, true); Mammals.Add(lead); if (Season == Season.Summer) { Mammals.Add(new Fawn(this, _model("faon_biche"), lead, place + new Vector2(1.6f, 1), true, ++k)); return; }
        for (int i = 0; i < 3; i++) Mammals.Add(new Roe(this, new(_model("biche"), R(.93f, 1.03f)), false, place + new Vector2(MathF.Cos(i * 2.1f + 1), MathF.Sin(i * 2.1f + 1)) * R(4, 8), ++k, lead, true));
        if (Season == Season.Autumn) { var stag = new Stag(this, _model("cerf"), place + new Vector2(5, -3), ++k); stag.Hinds.AddRange(Mammals.OfType<Roe>().Where(r => r.Red)); Mammals.Add(stag); }
    }
    /// <summary>Écureuils : une mère et ses trois petits au printemps, un adulte l'été, deux solitaires l'automne, une femelle et ses prétendants en janvier.</summary>
    void Squirrels(Random r)
    {
        float U(float a, float b) => a + (b - a) * r.NextSingle(); var kept = new List<Vector2>(); string coat = Season is Season.Autumn or Season.Winter ? "ecureuil_hiver" : "ecureuil";
        Vector2 Home(float apart) { var best = Vector2.Zero; float top = -9; for (int i = 0; i < 260; i++) { var (p, d) = Relief.OnTrail(U(0, Relief.TrailLength)); p += new Vector2(-d.Y, d.X) * (U(11, 24) * (r.Next(2) * 2 - 1)); if (!Relief.Inside(p.X, p.Y, 24) || Relief.TrailAt(p.X, p.Y) < 10 || Relief.StreamAt(p.X, p.Y) < 4 || kept.Any(k => Vector2.Distance(k, p) < apart)) continue; int trees = Canopy.Around(p, 9).Count(); float s = 1.6f * Vista.Around(p, 6) + .12f * MathF.Min(trees, 5) + U(0, .5f) - (Vector2.Distance(p, Den.P) < 30 ? 1 : 0); if (s > top) { top = s; best = p; } } kept.Add(best); return best; }
        Squirrel Adult(Vector2 at) { var s = new Squirrel(this, coat, new(_model(coat), U(.96f, 1.05f)), at, r.Next()); Mammals.Add(s); return s; }
        if (Season == Season.Spring)
        {
            Bough? nest = null; float top = -1; foreach (var p in Forest.Trees.Where(t => t.R > .16f && t.Kind is Species.Oak or Species.Beech or Species.Hornbeam && Relief.Inside(t.X, t.Z, 26) && Relief.TrailAt(t.X, t.Z) is > 9 and < 15).OrderBy(_ => r.Next()).Take(80))
            {
                var t = Canopy.Of(p); var g = t.Boughs.Where(b => b.H is > 5.5f and < 11 && b.R0 > .02f).OrderBy(b => MathF.Abs(b.H - 6.5f)).FirstOrDefault(); if (g == null || t.Boughs.Length < 3) continue; float see = Watched(t, 3) + Watched(t, 5) + .7f * Watched(t, g.H); see *= 1 - .09f * MathF.Abs(g.H - 6.5f); if (see > top) { top = see; nest = g; }
            }
            if (nest == null) return; var n = new Drey(nest); Litter = new(n); for (int i = 0; i < 3; i++) { var k = new Squirrel(this, "ecureuillon", new(_model("ecureuillon"), U(.95f, 1.06f)), n.T.At, r.Next(), true) { Nest = n, Litter = Litter }; Litter.Kits.Add(k); Mammals.Add(k); if (r.Next(3) == 0) k.Inside(U(20, 160)); else k.Settle(n.T, n.H - U(.8f, 3.5f), n.Az + U(-1.5f, 1.5f), r.Next(2) * MathF.PI); }
            var ma = Adult(n.T.At); ma.Nest = n; ma.Litter = Litter; var seat = n.T.Boughs.Where(b => b != nest && b.Length > 1.4f && b.H < 14).OrderBy(b => MathF.Abs(b.H - nest.H)).First(); ma.Settle(seat, U(.7f, MathF.Max(.8f, seat.Firm))); return;
        }
        if (Season == Season.Summer) { Adult(Home(0)); return; }
        if (Season == Season.Autumn) { Adult(Home(0)); Adult(Home(70)); return; }
        var she = Adult(Home(0)); for (int i = 1; i <= 2; i++) { var m = Adult(she.Home + new Vector2(U(-3, 3), U(-3, 3))); m.Lead = she; m.Rank = i; }
    }
    /// <summary>Part du sentier voisin d'où l'on voit ce tronc à la hauteur h.</summary>
    float Watched(Stem t, float h) { float s = 0; for (int i = 0; i < Relief.TrailLine.Length; i += 5) { var q = Relief.TrailLine[i]; float d = Vector2.Distance(q, t.At); if (d > 27) continue; var to = Vector2.Normalize(q - t.At); var a = t.Axis(h); float r = t.Radius(h) + .12f; s += Relief.Smoothstep(.05f, .5f, Vista.Clear(new(a.X + to.X * r, a.Y, a.Z + to.Y * r), new(q.X, Relief.Height(q.X, q.Y) + 1.62f, q.Y))); } return s; }
    float Sky(Vector2 p) => Cover.SkyAt(new(p.X, Relief.Height(p.X, p.Y) + 1, p.Y));
    /// <summary>Meilleure vue sur ce point depuis le sentier.</summary>
    float Seen(Vector2 p, float reach) { float b = 0; var a = new Vector3(p.X, Relief.Height(p.X, p.Y) + .5f, p.Y); for (int i = 0; i < Relief.TrailLine.Length; i += 6) { var t = Relief.TrailLine[i]; if (Vector2.Distance(t, p) < reach) b = MathF.Max(b, Cover.Through(a, new(t.X, Relief.Height(t.X, t.Y) + 1.6f, t.Y))); } return b; }
    Vector2 Spot(float min, float max, Func<Vector2, float> want)
    {
        var best = Vector2.Zero; float top = -1e9f; for (int i = 0, n = 0; i < 6000 && n < 300; i++) { var (p, d) = Relief.OnTrail(R(0, Relief.TrailLength)); float s = R(min, max) * (Rnd.Next(2) * 2 - 1); p += new Vector2(-d.Y, d.X) * s; if (!Relief.Inside(p.X, p.Y, 22) || Relief.TrailAt(p.X, p.Y) < min || Relief.StreamAt(p.X, p.Y) < 2.5f || Clear(p.X, p.Y, .7f) > 0) continue; n++; float v = want(p) + R(0, .25f); if (v > top) { top = v; best = p; } }
        return best;
    }
    /// <summary>Le terrier : talus de feuilles nu, au soleil du matin, choisi parmi les sites relevés par DenSites.</summary>
    Den MakeDen() { var p = new Vector2(59.8f, 17.3f); var n = Relief.Normal(p.X, p.Y, 1.5f); var (t, _) = Relief.OnTrail(381); var down = Vector2.Normalize(Vector2.Normalize(new(n.X, n.Z)) + Vector2.Normalize(t - p) * .8f); Clearings.Add((p + down * 2.2f, 5.2f)); return new Den { P = p + down * 1.0f, Yaw = Mammal.YawTo(down), Mouth = p }; }

    /// <summary>Part de la ligne de vue que ne coupent ni le relief ni les troncs.</summary>
    public float Free(Vector3 a, Vector3 b)
    {
        var d = b - a; float l = d.Length(), s = 1; int n = Math.Max(2, (int)(l / .9f)); for (int i = 1; i < n; i++) { var p = a + d * (i / (float)n); if (p.Y < Relief.Height(p.X, p.Z)) return 0; foreach (var t in Forest.TreesNear(p.X, p.Z)) { float x = p.X - t.X, z = p.Z - t.Z, r = t.R + .1f; if (x * x + z * z < r * r) { s *= .25f; break; } } }
        return s;
    }

    /// <summary>Traces laissées dans le sol : terre rejetée devant le terrier, boutis des sangliers. À appeler avant l'affichage du relief.</summary>
    public void Dig()
    {
        var f = Quadruped.Dir(Den.Yaw); var m = Den.Mouth; Relief.Shape(m + f * .9f, 3.2f, (x, z) => { x += f.X * .9f; z += f.Y * .9f; float a = x * f.X + z * f.Y, s = x * f.Y - z * f.X; float hole = -.34f * MathF.Exp(-(MathF.Pow(a - .10f, 2) / .10f + s * s / .07f)), fan = .26f * MathF.Exp(-(MathF.Pow(a - 1.15f, 2) / .55f + s * s / .70f)) * (.8f + .5f * Noise.Fbm(x * 2 + 9, z * 2, 2, 77)), brow = .16f * MathF.Exp(-(MathF.Pow(a + .45f, 2) / .10f + s * s / .20f)); return hole + fan + brow; });
        Ground.Scrape(m + f * 1.2f, 2.4f, 1, .55f); var r = new Random(77); int made = 0; for (int i = 0; i < 400 && made < 7; i++) { var (p, d) = Relief.OnTrail(R(r, 0, Relief.TrailLength)); p += new Vector2(-d.Y, d.X) * (R(r, 3, 30) * (r.Next(2) * 2 - 1)); if (Ground.Wet(p.X, p.Y) < .25f || Relief.StreamAt(p.X, p.Y) < 3 || Relief.TrailAt(p.X, p.Y) < 2.4f) continue; made++; Rooted.Add(p); float w = R(r, 1.2f, 2.8f); Clearings.Add((p, w)); int q = made; Relief.Shape(p, w, (x, z) => (Noise.Fbm(x * 1.9f + q * 7, z * 1.9f, 2, 78) - .56f) * .34f * Relief.Smoothstep(w, w * .5f, MathF.Sqrt(x * x + z * z))); Ground.Scrape(p, w, 1, .12f); }
        static float R(Random r, float a, float b) => a + (b - a) * r.NextSingle();
    }
    /// <summary>Bruit d'un pas selon le sol, la vitesse et la posture : la litière sèche trahit, la mousse protège.</summary>
    public float StepNoise(Vector2 p, float speed, bool low) { if (speed < .1f) return 0; float g = float.Lerp(.62f, .34f, Ground.Path(p.X, p.Y)); g = float.Lerp(g, .22f, Ground.Moss(p.X, p.Y)); g = float.Lerp(g, .42f, Ground.Mud(p.X, p.Y)); if (Season is Season.Autumn) g *= 1.25f; else if (Season is Season.Winter) g *= .8f; return MathF.Min(1, g * (.35f + .65f * speed / 1.35f) * (low ? .5f : 1)); }

    /// <summary>Talus où un terrier serait à sa place et visible du sentier (outil de repérage : --terriers).</summary>
    public List<(float Score, Vector2 P, Vector2 From, float Trail)> DenSites(int n)
    {
        var l = new List<(float, Vector2, Vector2, float)>(); float len = Relief.TrailLength; for (float s = 0; s < len; s += 3) for (int side = -1; side <= 1; side += 2) for (float o = 15; o < 27; o += 2)
                {
                    var (t, d) = Relief.OnTrail(s); var p = t + new Vector2(-d.Y, d.X) * (o * side); if (!Relief.Inside(p.X, p.Y, 20) || Relief.TrailAt(p.X, p.Y) < 14 || Relief.StreamAt(p.X, p.Y) < 5 || Clear(p.X, p.Y, 1) > 0) continue; float sl = Relief.Slope(p.X, p.Y); if (sl < .14f) continue; var q = new Vector3(p.X, Relief.Height(p.X, p.Y) + .4f, p.Y);
                    var a = new Vector3(t.X, Relief.Height(t.X, t.Y) + 1.6f, t.Y); float see = Free(q, a) * Cover.Through(q, a, .8f), sun = Cover.SunAt(q + new Vector3(0, .5f, 0)), sky = Cover.SkyAt(q + new Vector3(0, .5f, 0)); var nn = Relief.Normal(p.X, p.Y, 1.5f); var toA = Vector2.Normalize(t - p); float face = Vector2.Dot(Vector2.Normalize(new(nn.X, nn.Z)), toA); float score = see * 2 + MathF.Min(sun, .5f) * 1.6f + sky * 1.2f + Relief.Smoothstep(.14f, .32f, sl) + face * .9f - Ground.Wet(p.X, p.Y); l.Add((score, p, t, s));
                }
        l.Sort((a, b) => b.Item1.CompareTo(a.Item1)); var r = new List<(float, Vector2, Vector2, float)>(); foreach (var c in l) if (r.Count < n && r.All(e => Vector2.Distance(e.Item2, c.Item2) > 12)) r.Add(c); return r;
    }
    /// <summary>Emprise des troncs au point donné : 0 si la place est libre.</summary>
    public float Clear(float x, float z, float r) { float c = 0; foreach (var t in Forest.TreesNear(x, z)) { float d = MathF.Sqrt((x - t.X) * (x - t.X) + (z - t.Z) * (z - t.Z)) - t.R * 1.15f - r; if (d < 0) c = MathF.Max(c, MathF.Min(1, .5f - d * 3)); } return c; }
    /// <summary>Petit tronc proche où frotter ses bois.</summary>
    public Vector2 Trunk(Vector2 p, float reach) { var b = p; float s = 1e9f; foreach (var t in Forest.Trees) { float d = Vector2.Distance(p, new(t.X, t.Z)); if (d < reach && d > 2 && t.R < .16f && d + Rnd.NextSingle() * 8 < s) { s = d; b = new(t.X, t.Z); } } return b; }
    public bool Unseen(Vector3 p) => !Walker.Present || !InView(p) || Vector3.Distance(p, Walker.P) > 25 && Cover.Through(p + new Vector3(0, .4f, 0), Walker.P) < .02f;
    public void Emit(object who, string kind, string call, Vector3 p, float loud, Phrase? say = null) => _cries.Add(new(who, kind, call, p, loud, say));

    public void Step(float dt)
    {
        T += dt; if (Walker.Present) { var w = Walker; w.OnTrail = Relief.Smoothstep(3.2f, 1.6f, Relief.TrailAt(w.P.X, w.P.Z)); Walker = w; var at = new Vector2(w.P.X, w.P.Z); var go = at - _last; _last = at; if (go.LengthSquared() is > 1e-8f and < 4) WalkerDir = Vector2.Normalize(WalkerDir * .8f + Vector2.Normalize(go) * .2f + new Vector2(1e-5f, 0)); }
        foreach (var m in Mammals) { var p = m.Pos; float d = Vector3.Distance(p, Eye); m.Step(dt, d < 60 || d < 130 && InView(p)); }
        Birds.Step(dt); if (_cries.Count > 0) { var l = _cries.ToArray(); _cries.Clear(); foreach (var c in l) { Heard?.Invoke(c); foreach (var m in Mammals) m.Listen(c); foreach (var b in Birds.Birds) b.Hear(c); Birds.Nest?.Hear(c); } }
    }
}
