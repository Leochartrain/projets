using System.Numerics;
namespace SousBois.Sim;

public struct Plant { public float X, Y, Z, H, R, Yaw, Scale; public Species Kind; public ushort Variant; public Vector2 Slope; }

/// <summary>Où pousse chaque arbre et chaque arbuste. Les grands arbres et les houx viennent du LiDAR ; le reste suit la lumière, l'eau et la pente.</summary>
public sealed class Forest
{
    public readonly List<Plant> Trees = [], Shrubs = []; public readonly List<Tree> TreeModels = [], ShrubModels = []; readonly Relief _r;
    /// <summary>Limite de la promenade : au-delà, talus, ronciers et ruisseau.</summary>
    public const float Reach = 17;

    public Forest(Relief r, byte[] trees, Func<Species, Foliage> foliage)
    {
        _r = r; _foliage = foliage; var rnd = new Random(1);
        // individus modeles : hauteurs couvrant ce que le LiDAR a mesure
        void Model(List<Tree> l, Species s, params (float h, float c)[] a) { foreach (var (h, c) in a) l.Add(new Tree(s, l.Count * 31 + 7, h, c, foliage(s))); }
        Model(TreeModels, Species.Oak, (36, 5.2f), (33, 4.6f), (38, 5.6f), (30, 4.0f), (26, 3.6f), (35, 6.2f), (20, 3.0f), (32, 5.0f));
        Model(TreeModels, Species.Beech, (35, 5.4f), (31, 4.6f), (37, 5.8f), (27, 4.2f), (22, 3.6f), (15, 3.0f), (33, 6.0f), (10, 2.4f));
        Model(TreeModels, Species.Hornbeam, (22, 3.8f), (17, 3.2f), (13, 2.9f), (25, 4.2f), (9, 2.3f), (19, 3.0f));
        Model(TreeModels, Species.Birch, (24, 2.8f), (20, 2.5f), (15, 2.1f), (27, 3.1f), (11, 1.8f), (22, 2.4f));
        Model(TreeModels, Species.Pine, (31, 3.6f), (28, 3.1f), (34, 4.0f), (25, 2.9f), (30, 3.3f), (22, 2.7f));
        for (int i = 0; i * 16 + 15 < trees.Length; i++)
        {
            float x = BitConverter.ToSingle(trees, i * 16), z = BitConverter.ToSingle(trees, i * 16 + 4), h = BitConverter.ToSingle(trees, i * 16 + 8), c = BitConverter.ToSingle(trees, i * 16 + 12); if (!Relief.Inside(x, z)) continue;
            float need = 1.15f + h * .012f, t = r.TrailAt(x, z); if (t < need) { var p = new Vector2(x, z); int k = Relief.Nearest(r.TrailLine, p), nl = r.TrailLine.Length; var q = r.TrailLine[k]; var u = Vector2.Normalize(r.TrailLine[(k + 1) % nl] - r.TrailLine[(k + nl - 1) % nl]); var d = new Vector2(-u.Y, u.X); if (Vector2.Dot(p - q, d) < 0) d = -d; p = q + d * need; if (r.TrailAt(p.X, p.Y) < need * .85f) p = q - d * need; x = p.X; z = p.Y; }
            if (r.StreamAt(x, z) < 1.1f) { var p = new Vector2(x, z); var q = r.StreamLine[Relief.Nearest(r.StreamLine, p)]; var d = p - q; d = d.LengthSquared() < .01f ? Vector2.UnitX : Vector2.Normalize(d); p = q + d * 1.7f; if (r.TrailAt(p.X, p.Y) < 1) continue; x = p.X; z = p.Y; }
            var s = Pick(x, z, h, rnd); Put(Trees, TreeModels, s, x, z, h, rnd);
        }
        foreach (var t in Trees) r.Mound(t.X, t.Z, t.R, .05f + t.R * .30f, t.Slope);
        Under(rnd); Settle(Trees); Settle(Shrubs);
        foreach (var t in Trees) { var k = ((int)MathF.Floor(t.X / 4), (int)MathF.Floor(t.Z / 4)); if (!_cells.TryGetValue(k, out var l)) _cells[k] = l = []; l.Add(t); }
        void Settle(List<Plant> l) { for (int k = 0; k < l.Count; k++) { var p = l[k]; float y = r.Height(p.X, p.Z); for (int a = 0; a < 6; a++) y = MathF.Min(y, r.Height(p.X + MathF.Cos(a) * p.R, p.Z + MathF.Sin(a) * p.R)); p.Y = y; l[k] = p; } }
    }

    readonly Dictionary<(int, int), List<Plant>> _cells = [];
    /// <summary>Les arbres des neuf cases de 4 m autour d'un point.</summary>
    public IEnumerable<Plant> TreesNear(float x, float z) { int i = (int)MathF.Floor(x / 4), j = (int)MathF.Floor(z / 4); for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (_cells.TryGetValue((i + a, j + b), out var l)) foreach (var p in l) yield return p; }

    /// <summary>Chênaie sur les pentes douces, hêtraie sur le versant raide et frais, charme près de l'eau, bouleau dans les trouées.</summary>
    Species Pick(float x, float z, float h, Random rnd)
    {
        float wet = _r.Wet(x, z), sl = _r.Slope(x, z), n = Noise.Fbm(x * .018f, z * .018f, 3, 41), g = Noise.Fbm(x * .03f, z * .03f, 2, 77); bool west = z * .9f + x < -28;
        float oak = (west ? .34f : .62f) * (h > 24 ? 1.35f : .55f) * (.6f + n), beech = (west ? .62f : .34f) * (h > 14 ? 1.2f : .9f) * (1.5f - n) * (1 - wet * .4f), horn = (.10f + wet * .55f) * (h < 26 ? 1.4f : .25f), birch = (h is > 9 and < 29 ? .22f : 0) * (g > .53f ? 4 : .5f), pine = !west && z > 40 && g < .42f && h > 21 ? .75f : .015f;
        float q = (float)rnd.NextDouble() * (oak + beech + horn + birch + pine); if ((q -= oak) < 0) return Species.Oak; if ((q -= beech) < 0) return Species.Beech; if ((q -= horn) < 0) return Species.Hornbeam; return (q -= birch) < 0 ? Species.Birch : Species.Pine;
    }

    void Put(List<Plant> to, List<Tree> models, Species s, float x, float z, float h, Random rnd)
    {
        int best = -1; float bd = 1e9f; for (int k = 0; k < models.Count; k++) { if (models[k].Kind != s) continue; float d = MathF.Abs(MathF.Log(h / models[k].Height)) + (float)rnd.NextDouble() * .22f; if (d < bd) { bd = d; best = k; } }
        float sc = Math.Clamp(h / models[best].Height, .55f, 1.45f); const float e = .8f; var sl = new Vector2(_r.Height(x + e, z) - _r.Height(x - e, z), _r.Height(x, z + e) - _r.Height(x, z - e)) / (2 * e);
        to.Add(new Plant { X = x, Y = _r.Height(x, z), Z = z, H = models[best].Height * sc, R = models[best].Radius * sc, Yaw = (float)rnd.NextDouble() * 6.2832f, Scale = sc, Kind = s, Variant = (ushort)best, Slope = sl });
    }

    /// <summary>Houx, noisetiers et jeunes hêtres.</summary>
    void Under(Random rnd)
    {
        void Model(Species s, Foliage fo, params (float h, float c)[] a) { foreach (var (h, c) in a) ShrubModels.Add(new Tree(s, ShrubModels.Count * 37 + 3, h, c, fo, s is Species.Beech or Species.Hornbeam)); }
        Model(Species.Beech, FoliageOf(Species.Beech), (.7f, .32f), (1.2f, .60f), (1.9f, 1.0f), (2.8f, 1.45f), (4.0f, 1.9f), (1.5f, .85f), (5.5f, 2.3f));
        Model(Species.Holly, FoliageOf(Species.Holly), (.6f, .3f), (1.2f, .55f), (2.0f, .8f), (3.1f, 1.15f), (4.6f, 1.5f));
        Model(Species.Hazel, FoliageOf(Species.Hazel), (3.4f, 1.6f), (4.4f, 2.0f), (2.6f, 1.2f)); Model(Species.Hornbeam, FoliageOf(Species.Hornbeam), (1.6f, .8f), (3.0f, 1.45f), (6.5f, 2.4f), (9f, 2.9f)); Model(Species.Beech, FoliageOf(Species.Beech), (7.2f, 2.7f), (9.5f, 3.1f), (6.2f, 2.7f));
        var grid = new Dictionary<(int, int), List<Vector2>>(); bool Free(float x, float z, float d) { int i = (int)MathF.Floor(x / 3), j = (int)MathF.Floor(z / 3); for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (grid.TryGetValue((i + a, j + b), out var l)) foreach (var p in l) if (Vector2.DistanceSquared(p, new(x, z)) < d * d) return false; return true; }
        void Take(float x, float z) { var k = ((int)MathF.Floor(x / 3), (int)MathF.Floor(z / 3)); if (!grid.TryGetValue(k, out var l)) grid[k] = l = []; l.Add(new(x, z)); }
        foreach (var t in Trees) Take(t.X, t.Z); float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
        for (float z = -200; z < 240; z += 1.25f) for (float x = -200; x < 240; x += 1.25f)   // le houx, la ou le LiDAR l'a vu
            {
                float px = x + R(-.5f, .5f), pz = z + R(-.5f, .5f), d = Relief.Inside(px, pz) ? _r.Holly(px, pz) : 0; if (d < .42f || rnd.NextDouble() > .5 || _r.TrailAt(px, pz) < 1.3f || _r.StreamAt(px, pz) < 1 || !Free(px, pz, 1.1f)) continue; Put(Shrubs, ShrubModels, Species.Holly, px, pz, Math.Clamp(_r.HollyTop(px, pz) * R(.6f, 1), .6f, 5), rnd); Take(px, pz);
            }
        for (int k = 0; k < 9000; k++)   // gaulis
        {
            float x = R(-205, 235), z = R(-215, 235); if (!Relief.Inside(x, z)) continue; float tr = _r.TrailAt(x, z), n = Noise.Fbm(x * .035f + 60, z * .035f, 3, 19), wet = _r.Wet(x, z); if (tr < 2.6f || _r.StreamAt(x, z) < 1.6f || n < .47f || rnd.NextDouble() > (n - .45f) * 6 || !Free(x, z, 2.7f)) continue;
            Put(Shrubs, ShrubModels, wet > .3f && rnd.NextDouble() < .6 || rnd.NextDouble() < .25 ? Species.Hornbeam : Species.Beech, x, z, R(5.2f, 10.5f), rnd); Take(x, z);
        }
        for (int k = 0; k < 26000; k++)
        {
            float x = R(-205, 235), z = R(-215, 235); if (!Relief.Inside(x, z)) continue; float can = _r.Canopy(x, z), tr = _r.TrailAt(x, z), st = _r.StreamAt(x, z), n = Noise.Fbm(x * .055f, z * .055f, 3, 9), wet = _r.Wet(x, z), far = MathF.Sqrt(x * x + z * z); if (tr < .95f || st < 1.2f || can < 2 && far > 150) continue;
            double u = rnd.NextDouble(); if (far > 110 && u > .5) continue;
            if (u < .055 && Free(x, z, 2.4f) && tr > 1.9f && (wet > .15f || n > .55f)) { Put(Shrubs, ShrubModels, Species.Hazel, x, z, R(2.4f, 4.8f), rnd); Take(x, z); }
            else if (u < .085 && Free(x, z, 1.2f) && tr > 1.3f) { Put(Shrubs, ShrubModels, Species.Holly, x, z, R(.5f, 2.6f), rnd); Take(x, z); }
            else if (n > .52f && rnd.NextDouble() < (n - .50f) * 5 && Free(x, z, .75f)) { float h = R(0, 1); h = .5f + h * h * h * 5.2f; if (tr < 1.6f) h = MathF.Min(h, 1.3f); Put(Shrubs, ShrubModels, wet > .35f && rnd.NextDouble() < .5 ? Species.Hornbeam : Species.Beech, x, z, h, rnd); Take(x, z); }
        }
    }
    readonly Func<Species, Foliage> _foliage; Foliage FoliageOf(Species s) => _foliage(s);
}

/// <summary>Le couvert vu comme un volume : combien de soleil et de ciel atteignent chaque point de la forêt.</summary>
public sealed class Cover
{
    public const int Nx = 256, Ny = 40, Nz = 256; public const float Cell = 2; public static readonly Vector3 Origin = new(-Relief.Cx, -8, -Relief.Cz);
    readonly float[] _leaf, _wood, _rho = new float[Nx * Ny * Nz]; public readonly float[] Sun = new float[Nx * Ny * Nz], Sky = new float[Nx * Ny * Nz];
    /// <summary>Feuillage et bois des couronnes, les mêmes en toute saison.</summary>
    public sealed class Crowns { internal readonly float[] Leaf = new float[Nx * Ny * Nz], Wood = new float[Nx * Ny * Nz]; public Crowns(Relief r, Forest f) => Fill(r, f, Leaf, Wood); }
    public Cover(Crowns c) { _leaf = c.Leaf; _wood = c.Wood; } public Cover(Relief r, Forest f) : this(new Crowns(r, f)) { }
    static int K(int x, int y, int z) => (z * Ny + y) * Nx + x;

    static void Fill(Relief r, Forest f, float[] _leaf, float[] _wood)
    {
        void Crown(Plant p, Tree t, float lad)
        {
            float c = t.Crown * p.Scale, b = t.CrownBase * p.Scale, h = p.H; int x0 = (int)((p.X - c - Origin.X) / Cell), x1 = (int)((p.X + c - Origin.X) / Cell), z0 = (int)((p.Z - c - Origin.Z) / Cell), z1 = (int)((p.Z + c - Origin.Z) / Cell), y0 = (int)((p.Y + b - Origin.Y) / Cell), y1 = (int)((p.Y + h - Origin.Y) / Cell); bool ever = p.Kind is Species.Pine or Species.Holly;
            for (int z = Math.Max(0, z0); z <= Math.Min(Nz - 1, z1); z++) for (int x = Math.Max(0, x0); x <= Math.Min(Nx - 1, x1); x++) for (int y = Math.Max(0, y0); y <= Math.Min(Ny - 1, y1); y++)
                    {
                        var q = Origin + new Vector3(x + .5f, y + .5f, z + .5f) * Cell; float u = Math.Clamp((q.Y - p.Y - b) / MathF.Max(h - b, .1f), 0, 1), e = c * MathF.Sqrt(MathF.Max(.05f, 1 - MathF.Pow((u - .42f) / .62f, 2))), d = MathF.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z)); if (d > e + 1) continue;
                        float v = lad * (.35f + 1.3f * Noise.Fbm(q.X * .35f + q.Y * .21f, q.Z * .35f - q.Y * .17f, 2, 5)) * Math.Clamp(e + 1 - d, 0, 1); int k = K(x, y, z); if (ever) _wood[k] += v; else { _leaf[k] += v; _wood[k] += .035f; }
                    }
            int tx = (int)((p.X - Origin.X) / Cell), tz = (int)((p.Z - Origin.Z) / Cell); if (tx < 0 || tz < 0 || tx >= Nx || tz >= Nz) return; for (int y = Math.Max(0, (int)((p.Y - Origin.Y) / Cell)); y <= Math.Min(Ny - 1, (int)((p.Y + b - Origin.Y) / Cell)); y++) _wood[K(tx, y, tz)] += p.R * .5f;
        }
        foreach (var p in f.Trees) Crown(p, f.TreeModels[p.Variant], p.Kind == Species.Pine ? .20f : .30f);
        foreach (var p in f.Shrubs) Crown(p, f.ShrubModels[p.Variant], p.H < 1.5f ? .05f : p.Kind == Species.Holly ? .45f : .22f);
        Parallel.For(0, Nz, z => { for (int x = 0; x < Nx; x++) { float g = r.Height(Origin.X + (x + .5f) * Cell, Origin.Z + (z + .5f) * Cell); for (int y = 0; y < Ny; y++) { float c = Origin.Y + (y + .5f) * Cell; if (c < g - .6f) _wood[K(x, y, z)] += 6 * Math.Clamp((g - .6f - c) * .5f, 0, 1); } } });
    }

    /// <summary>Part de feuillage déployé : 0 en hiver, 1 en été.</summary>
    public void SetLeaves(float leaf) { for (int k = 0; k < _rho.Length; k++) _rho[k] = _leaf[k] * leaf + _wood[k]; }

    /// <summary>Transmission dans une direction, tranche par tranche depuis la source. Le décalage d'une tranche à l'autre est constant : les poids le sont aussi, et huit cellules se calculent d'un coup.</summary>
    public void Sweep(Vector3 s, float[] o, float ext = .55f)
    {
        int ax = MathF.Abs(s.X) >= MathF.Abs(s.Z) && MathF.Abs(s.X) >= MathF.Abs(s.Y) * .5f ? 0 : MathF.Abs(s.Z) >= MathF.Abs(s.Y) * .5f ? 2 : 1; int n = ax == 0 ? Nx : ax == 1 ? Ny : Nz, na = ax == 0 ? Ny : Nx, nb = ax == 2 ? Ny : Nz;
        float m = ax == 0 ? s.X : ax == 1 ? s.Y : s.Z; int dir = m > 0 ? 1 : -1; float da = (ax == 0 ? s.Y : s.X) / MathF.Abs(m), db = (ax == 2 ? s.Y : s.Z) / MathF.Abs(m), step = Cell / MathF.Abs(m);
        const int B = 4; int ia = (int)MathF.Floor(da), ib = (int)MathF.Floor(db), w = na + 2 * B; float u = da - ia, v = db - ib; float[] prev = new float[w * (nb + 2 * B)], cur = new float[prev.Length], rho = new float[na], row = new float[na];
        for (int b = -B; b < nb + B; b++) for (int a = -B; a < na + B; a++) prev[(b + B) * w + a + B] = cur[(b + B) * w + a + B] = (uint)a < (uint)na && (uint)b < (uint)nb ? 1 : Edge(a, b);
        int V = Vector<float>.Count; var w00 = new Vector<float>((1 - u) * (1 - v)); var w10 = new Vector<float>(u * (1 - v)); var w01 = new Vector<float>((1 - u) * v); var w11 = new Vector<float>(u * v); var q = new Vector<float>(-ext * step * .5f);
        for (int k = 0; k < n; k++)
        {
            int i = dir > 0 ? n - 1 - k : k; for (int b = 0; b < nb; b++)
            {
                int p = (b + B + ib) * w + B + ia, c = (b + B) * w + B, id = ax == 1 ? K(0, i, b) : K(0, b, i); if (ax == 0) for (int a = 0; a < na; a++) rho[a] = _rho[K(i, a, b)]; var r = ax == 0 ? rho.AsSpan() : _rho.AsSpan(id, na); var res = ax == 0 ? row.AsSpan() : o.AsSpan(id, na);
                for (int a = 0; a < na; a += V)   // na est un multiple de huit dans les trois sens
                {
                    var t = new Vector<float>(prev, p + a) * w00 + new Vector<float>(prev, p + a + 1) * w10 + new Vector<float>(prev, p + a + w) * w01 + new Vector<float>(prev, p + a + w + 1) * w11; var e = Vector.Exp(new Vector<float>(r[a..]) * q); t *= e; t.CopyTo(res[a..]); (t * e).CopyTo(cur, c + a);
                }
                if (ax == 0) for (int a = 0; a < na; a++) o[K(i, a, b)] = row[a];
            }
            (prev, cur) = (cur, prev);
        }
        float Edge(int x, int y) => ax == 0 && x >= na || ax == 2 && y >= nb || ax == 1 ? 1 : ax == 0 && x < 0 || ax == 2 && y < 0 ? 0 : .5f;
    }

    /// <summary>Part de ciel visible, moyenne pondérée de 18 directions.</summary>
    public void ComputeSky()
    {
        var dirs = new List<(Vector3, float)>(); foreach (var (el, n, w) in new[] { (14f, 6, .5f), (38f, 7, 1f), (66f, 4, 1.15f), (90f, 1, 1.2f) }) for (int k = 0; k < n; k++) { float a = (k + el * .13f) * 2 * MathF.PI / n, e = el * MathF.PI / 180; dirs.Add((new(MathF.Cos(a) * MathF.Cos(e), MathF.Sin(e), MathF.Sin(a) * MathF.Cos(e)), w)); }
        Array.Clear(Sky); float tot = dirs.Sum(d => d.Item2); var gate = new object();
        Parallel.ForEach(dirs, () => new float[Sky.Length], (d, _, buf) => { Sweep(d.Item1, buf, .5f); var w = new Vector<float>(d.Item2 / tot); lock (gate) for (int k = 0; k < Sky.Length; k += Vector<float>.Count) (new Vector<float>(Sky, k) + new Vector<float>(buf, k) * w).CopyTo(Sky, k); return buf; }, _ => { });
    }
    public void ComputeSun(Vector3 toSun) => Sweep(Vector3.Normalize(toSun), Sun);
    public byte[] Pack() { var b = new byte[Nx * Ny * Nz * 2]; for (int k = 0; k < Sun.Length; k++) { b[k * 2] = (byte)(MathF.Sqrt(Math.Clamp(Sun[k], 0, 1)) * 255); b[k * 2 + 1] = (byte)(MathF.Sqrt(Math.Clamp(Sky[k], 0, 1)) * 255); } return b; }
    /// <summary>Part de la vue (ou du son aigu) qui passe entre deux points à travers troncs et feuillage, de 0 à 1.</summary>
    public float Through(Vector3 a, Vector3 b, float ext = .55f) { var d = b - a; float l = d.Length(); int n = Math.Max(1, (int)(l / 1.4f)); float s = 0; for (int k = 0; k < n; k++) s += At(_rho, a + d * ((k + .5f) / n)); return MathF.Exp(-ext * s * l / n); }
    public float SunAt(Vector3 p) => At(Sun, p); public float SkyAt(Vector3 p) => At(Sky, p);
    static float At(float[] f, Vector3 p) { p = (p - Origin) / Cell; int x = Math.Clamp((int)p.X, 0, Nx - 1), y = Math.Clamp((int)p.Y, 0, Ny - 1), z = Math.Clamp((int)p.Z, 0, Nz - 1); return f[K(x, y, z)]; }
}

/// <summary>Position du soleil à Bercé (47,79° N, 0,41° E).</summary>
public static class SunPosition
{
    /// <summary>Direction vers le soleil. Jour de l'année de 1 à 365, heure solaire légale (UTC + 1 h, + 2 h en été).</summary>
    public static Vector3 At(float day, float hour)
    {
        float utc = hour - (day is > 87 and < 299 ? 2 : 1); double n = 9860.5 + day + utc / 24, L = Rad(280.46 + .9856474 * n), g = Rad(357.528 + .9856003 * n), la = L + Rad(1.915 * Math.Sin(g) + .02 * Math.Sin(2 * g)), e = Rad(23.439), ra = Math.Atan2(Math.Cos(e) * Math.Sin(la), Math.Cos(la)), de = Math.Asin(Math.Sin(e) * Math.Sin(la));
        double h = Rad(280.46061837 + 360.98564736629 * n + .41) - ra, p = Rad(47.79), al = Math.Asin(Math.Sin(p) * Math.Sin(de) + Math.Cos(p) * Math.Cos(de) * Math.Cos(h)), az = Math.Atan2(-Math.Sin(h), Math.Tan(de) * Math.Cos(p) - Math.Sin(p) * Math.Cos(h));
        return new((float)(Math.Cos(al) * Math.Sin(az)), (float)Math.Sin(al), (float)(-Math.Cos(al) * Math.Cos(az)));
        static double Rad(double d) => d % 360 * Math.PI / 180;
    }
}
