using System.Threading.Tasks;
using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Plantes basses et feuilles mortes : cases de 4 m remplies à l'approche, niveaux de détail plante par plante.</summary>
public sealed class HerbView
{
    sealed record Kind(Herb Herb, int Variants, float[] Ranges, string? Atlas, bool Lying, float[] Season, float[] Dry, float Gloss, bool Shadow, float Wide = 0, float High = 0, int Pack = 0, int Cast = 0, bool Hand = false, float Veins = 13, float Slim = 24);   // Wide, High, Pack : carte lointaine (m, touffes par carte) ; Cast : niveau allégé qui porte l'ombre des plantes proches ; Hand : le premier niveau se regarde à portée de main ; Veins, Slim : nervures et allongement d'une lanière
    static readonly Kind[] Kinds =
    [   //                    variantes portées de détail       planche        à plat  présence p/é/a/h       desséché p/é/a/h
        new(Herb.Leaves, 6, [4, 12.5f], "morte", true, [1, .8f, 1, .085f], [0, 0, 0, 0], .80f, false), new(Herb.Bluebell, HerbMesh.Variants(Herb.Bluebell), [1.5f, 3.2f, 5.6f, 9, 52], null, false, [1, .35f, 0, 0], [0, .9f, 1, 1], .45f, false, 1.0f, .42f, 4, 2, true), new(Herb.Anemone, HerbMesh.Variants(Herb.Anemone), [1.6f, 3.5f, 8, 26], null, false, [.8f, 0, 0, 0], [0, 1, 1, 1], .6f, false, .8f, .26f, 3, 1, true, 5, 3), new(Herb.Stitchwort, HerbMesh.Variants(Herb.Stitchwort), [1.6f, 3.5f, 9, 34], null, false, [1, .3f, 0, 0], [0, .5f, 1, 1], .6f, false, .8f, .42f, 3, 0, true, 4, 8),
        new(Herb.Lily, 4, [1.9f, 3.8f, 18], null, false, [1, 1, .4f, 0], [0, .1f, 1, 1], .42f, false, Cast: 1, Hand: true, Veins: 26, Slim: 3.4f), new(Herb.Woodruff, 3, [3, 12], null, false, [1, .9f, .3f, 0], [0, .1f, .8f, 1], .6f, false), new(Herb.Fern, 6, [5.6f, 24, 70], "fougere", false, [1, 1, .85f, .10f], [0, 0, .85f, 1], .6f, true), new(Herb.Bramble, 5, [6, 17, 48], "noisetier", false, [1, 1, .9f, .45f], [0, 0, .25f, .5f], .45f, true),
        new(Herb.Ivy, 4, [5, 22], "lierre", false, [1, 1, 1, 1], [0, 0, 0, 0], .34f, false), new(Herb.Sedge, 5, [4, 11, 50], null, false, [1, 1, .9f, .6f], [0, .1f, .5f, .8f], .5f, false, .7f, .42f, 3, 1, false, 6, 60), new(Herb.Seedling, 6, [6, 20], "hetre", false, [1, 1, .8f, .15f], [0, 0, .9f, 1], .5f, false), new(Herb.Twigs, 6, [14], null, true, [1, 1, 1, .35f], [0, 0, 0, 0], .9f, false), new(Herb.Sorrel, 3, [1.6f, 9], null, false, [1, 1, .5f, 0], [0, 0, .3f, 1], .6f, false, Hand: true, Veins: 5, Slim: 1), new(Herb.Mushroom, 6, [2, 7, 20], null, false, [0, .05f, 1, 0], [0, 0, 0, 0], .42f, false, Hand: true),
    ];
    public HerbMap Map => _map;
    const float Reach = 7; readonly HerbMap _map; readonly Batch[][][] _b; readonly Batch[]?[] _cast; readonly List<(ShaderMaterial M, int K)> _mats = []; readonly Dictionary<(int, int), float[][][]> _cells; readonly List<(int, int, float)> _todo = []; static readonly (int I, int J)[] Ring = [.. from i in Enumerable.Range(-20, 41) from j in Enumerable.Range(-20, 41) where i * i + j * j < 400 orderby i * i + j * j select (i, j)]; Season _season;
    /// <summary>Mesure : niveaux à ne pas dessiner, par exemple Bluebell2.</summary>
    public string[] Skip = []; public string Detail() { var l = new List<string>(); for (int k = 0; k < Kinds.Length; k++) for (int i = 0; i < _b[k].Length; i++) { int n = 0, t = 0; foreach (var b in _b[k][i]) if (b.Node.Visible) { n += b.Count; t += b.Count * b.Triangles; } if (t > 20000) l.Add($"{Kinds[k].Herb}{i} {n} x {t / Math.Max(1, n)} = {t / 1000} k"); } return string.Join(", ", l); }
    public int Triangles { get { int t = 0; foreach (var k in _b) foreach (var l in k) foreach (var b in l) if (b.Node.Visible) t += b.Count * b.Triangles; return t; } }

    public HerbView(Node3D root, HerbMap map, Dictionary<(int, int), float[][][]> cells)
    {
        _map = map; _cells = cells; _b = new Batch[Kinds.Length][][]; _cast = new Batch[]?[Kinds.Length];
        for (int k = 0; k < Kinds.Length; k++)
        {
            var q = Kinds[k]; if (q.Cast > 0) { _cast[k] = new Batch[q.Variants]; for (int v = 0; v < q.Variants; v++) { var (mat, mesh) = Shade(k, v); _mats.Add((mat, k)); _cast[k]![v] = new(root, mesh, true); } }
            _b[k] = new Batch[q.Ranges.Length][]; for (int l = 0; l < q.Ranges.Length; l++)
            {
                // cartes lointaines : un seul lot pour toutes les variantes, rempli de près à loin, pour que chaque touffe cache celles de derrière
                int count = Far(q, l) ? 1 : q.Variants; _b[k][l] = new Batch[count]; for (int v = 0; v < count; v++)
                {
                    var (mat, mesh) = Part(k, l, v); _mats.Add((mat, k)); if (l == q.Ranges.Length - 1 && Deep(q)) { _far.Add((mat, q.Ranges[^1])); mat.SetShaderParameter("last", q.Ranges[^1]); } _b[k][l][v] = new(root, mesh, false, q.Shadow && l == 0 && !Far(q, l));
                }
            }
        }
    }
    /// <summary>Plantes dont la forme est la même à tous les niveaux : la touffe peut en changer d'un seul coup.</summary>
    static bool Clump(Herb k) => k is Herb.Bluebell or Herb.Anemone or Herb.Stitchwort or Herb.Lily or Herb.Woodruff or Herb.Sorrel or Herb.Fern or Herb.Mushroom;
    /// <summary>Plantes dessinées plus loin quand on regarde de près au zoom : sans elles, une pente éloignée n'est qu'une surface peinte.</summary>
    static bool Deep(Kind q) => q.Pack > 0 || q.Herb == Herb.Fern; readonly List<(ShaderMaterial M, float Last)> _far = []; float _reach = 1;
    static bool Far(Kind q, int l) => q.Pack > 0 && l == q.Ranges.Length - 1;
    /// <summary>Construit d'avance les maillages, qui ne dépendent ni du lieu ni de la saison.</summary>
    public static void Warm() { for (int k = 0; k < Kinds.Length; k++) for (int l = 0; l < Kinds[k].Ranges.Length; l++) for (int v = 0; v < Kinds[k].Variants; v++) { if (v == 0 || !Far(Kinds[k], l)) Part(k, l, v); if (l == 0 && Kinds[k].Cast > 0) Shade(k, v); } }
    /// <summary>Doublure légère : invisible, elle ne fait que porter l'ombre des plantes à moins de sept mètres.</summary>
    static (ShaderMaterial, ArrayMesh) Shade(int k, int v) => Gfx.Keep($"herbe ombre {k} {v}", () => { var q = Kinds[k]; var m = Gfx.Mat("herbe", ("span", new Vector2(0, Reach)), ("last", 99f), ("gloss", q.Gloss), ("supple", 1f)); return (m, Gfx.Mesh(HerbMesh.Make(q.Herb, v, q.Cast, F), m)); });
    static (ShaderMaterial, ArrayMesh) Part(int k, int l, int v) => Gfx.Keep($"herbe {k} {l} {v}", () => Make(Kinds[k], l, v));
    static readonly Dictionary<string, Foliage> _fo = []; static Foliage F(string n) => _fo.TryGetValue(n, out var f) ? f : _fo[n] = Foliage.Read(FileAccess.GetFileAsString($"res://assets/feuilles/{n}.json"));
    static (ShaderMaterial, ArrayMesh) Make(Kind q, int l, int v) { var o = Model(q, l, v); o.Item1.RenderPriority = l; return o; } // le proche d'abord
    static (ShaderMaterial, ArrayMesh) Model(Kind q, int l, int v)
    {
        string? atlas = q.Herb == Herb.Seedling && v % 3 == 2 ? "charme" : q.Atlas; bool card = Far(q, l); var m = Gfx.Mat(atlas != null || card ? "herbe_decoupe" : "herbe", ("lying", q.Lying), ("clump", Clump(q.Herb)), ("span", new Vector2(l == 0 ? 0 : q.Ranges[l - 1], l == q.Ranges.Length - 1 ? 999 : q.Ranges[l])), ("last", q.Ranges[^1]), ("gloss", q.Gloss), ("supple", q.Herb is Herb.Bramble or Herb.Fern ? .55f : 1f), ("shine", q.Herb == Herb.Ivy ? .5f : .32f), ("strap", new Vector3(q.Veins, q.Slim, q.Hand && l == 0 || q.Herb == Herb.Sedge && l == 0 ? 1 : 0))); if (q.Herb == Herb.Fern) m.SetShaderParameter("tint", new Vector3(.80f, .74f, .62f)); if (q.Herb == Herb.Seedling) m.SetShaderParameter("tint", new Vector3(.95f, .95f, .85f));
        if (card) { var (tc, tn) = Card(q, F); m.SetShaderParameter("tex_c", tc); m.SetShaderParameter("tex_n", tn); m.SetShaderParameter("fill", 0f); m.SetShaderParameter("pack", true); return (m, Gfx.Mesh(Cross(q, v), m)); }
        if (atlas != null) { m.SetShaderParameter("tex_c", Gfx.Tex($"feuilles/{atlas}_feuille_c.png")); m.SetShaderParameter("tex_n", Gfx.Tex($"feuilles/{atlas}_feuille_n.png")); } return (m, Gfx.Mesh(HerbMesh.Make(q.Herb, v, q.Hand ? l - 1 : l, F), m));
    }
    static readonly Dictionary<Herb, (Texture2D, Texture2D)> _cards = [];
    /// <summary>Quatre touffes photographiées de face sur une planche : les plantes de près, vues de loin.</summary>
    static (Texture2D, Texture2D) Card(Kind q, Func<string, Foliage> f)
    {
        if (_cards.TryGetValue(q.Herb, out var t)) return t; var (w, h, col, nor) = FarCard.Make(q.Herb, q.Pack, q.Wide, q.High, q.Variants, f); var c = Image.CreateFromData(w, h, true, Image.Format.Rgba8, col); var n = Image.CreateFromData(w, h, true, Image.Format.Rgba8, nor);
        c.Compress(Image.CompressMode.S3Tc, Image.CompressSource.Srgb); n.Compress(Image.CompressMode.S3Tc); return _cards[q.Herb] = (Gfx.Texture(c), Gfx.Texture(n));
    }
    static MeshData Cross(Kind q, int v)
    {
        var m = new MeshData(); var uv = new System.Numerics.Vector2(v % 4 % 2, v % 4 / 2) * .5f; float id = Noise.Rnd(v, 91); for (int k = 0; k < 2; k++)
        {
            float a = k * MathF.PI / 2 + v, cx = MathF.Cos(a), cz = MathF.Sin(a); var side = new System.Numerics.Vector3(cx, 0, cz); var off = new System.Numerics.Vector3(-cz, 0, cx) * ((k - .5f) * .12f * q.Wide); int f = m.P.Count;
            for (int j = 0; j < 4; j++) { float x = j is 1 or 2 ? .5f : -.5f, y = j >= 2 ? 1 : 0; var p = off + side * (x * q.Wide) + System.Numerics.Vector3.UnitY * (y * q.High); m.Add(p, System.Numerics.Vector3.Normalize(new(-cz * .35f, 1, cx * .35f)), new(side, 1), uv + new System.Numerics.Vector2(x + .5f, 1 - y) * .5f, new(1, 1, 1, .7f), new(y * q.High, id)); m.O.Add(p); }
            m.Tri(f, f + 1, f + 2); m.Tri(f, f + 2, f + 3);
        }
        return m;
    }
    public void SetSeason(Season s) { _season = s; foreach (var (m, k) in _mats) { m.SetShaderParameter("presence", Kinds[k].Season[(int)s] * 1.05f); m.SetShaderParameter("dry", Kinds[k].Dry[(int)s]); m.SetShaderParameter("bloom", s switch { Season.Spring => new Vector4(1, 0, 0, 0), Season.Summer => new(0, .085f, .19f, .045f), _ => new(0, .60f, .040f, .014f) }); if (Kinds[k].Herb == Herb.Leaves) m.SetShaderParameter("tint", s switch { Season.Autumn => new Vector3(1.24f, 1.06f, .60f), Season.Spring => new(.60f, .67f, .82f), Season.Summer => new(.74f, .73f, .74f), _ => new(.75f, .72f, .70f) }); } }

    /// <summary>Cases déjà remplies autour d'un point, préparées hors de l'écran.</summary>
    public static Dictionary<(int, int), float[][][]> Around(HerbMap map, System.Numerics.Vector2 p) { int ci = (int)MathF.Floor(p.X / HerbMap.Cell), cj = (int)MathF.Floor(p.Y / HerbMap.Cell); var c = new float[Ring.Length][][][]; Parallel.For(0, Ring.Length, k => c[k] = Fill(map, ci + Ring[k].I, cj + Ring[k].J)); var o = new Dictionary<(int, int), float[][][]>(); for (int k = 0; k < c.Length; k++) o[(ci + Ring[k].I, cj + Ring[k].J)] = c[k]; return o; }
    static float[][][] Fill(HerbMap map, int i, int j)
    {
        var c = new float[Kinds.Length][][]; for (int k = 0; k < Kinds.Length; k++)
        {
            var q = Kinds[k]; var l = map.Fill(q.Herb, i, j, q.Variants); if (l.Count == 0) { c[k] = []; continue; } c[k] = new float[q.Variants][]; for (int v = 0; v < q.Variants; v++)
            {
                int n = 0; foreach (var p in l) if (p.Variant == v) n++; var b = new float[n * 16]; int o = 0; foreach (var p in l) if (p.Variant == v) { float a = MathF.Cos(p.Yaw) * p.Scale, s = MathF.Sin(p.Yaw) * p.Scale; b[o] = a; b[o + 2] = s; b[o + 3] = p.X; b[o + 5] = p.Scale; b[o + 7] = map.Height(p.X, p.Z); b[o + 8] = -s; b[o + 10] = a; b[o + 11] = p.Z; b[o + 12] = Noise.Rnd(o, i, j); o += 16; } c[k][v] = b;
            }
        }
        return c;
    }

    /// <summary>Le soleil atteint-il cette case ? Même portée que dans le shader : au-delà de 44 m, c'est la grille qui décide.</summary>
    static bool Lit(Cover c, System.Numerics.Vector3 p, System.Numerics.Vector3 s) { var q = p + s * 44; return q.Y > 71 || c.SunAt(q) > .012f; }
    /// <summary>budget : cases neuves remplies au plus pendant cette image.</summary>
    public void Update(in View v, int budget, Cover light, System.Numerics.Vector3 toSun, float zoom)
    {
        float reach = Math.Clamp(zoom, 1, 1.55f); if (MathF.Abs(reach - _reach) > .004f) { _reach = reach; foreach (var (m, last) in _far) m.SetShaderParameter("last", MathF.Min(78, last * reach)); }
        foreach (var k in _b) foreach (var l in k) foreach (var b in l) b.Begin(); foreach (var k in _cast) if (k != null) foreach (var b in k) b.Begin(); int ci = (int)MathF.Floor(v.P.X / HerbMap.Cell), cj = (int)MathF.Floor(v.P.Z / HerbMap.Cell);
        foreach (var (di, dj) in Ring)
        {
            int i = ci + di, j = cj + dj; if (!_cells.TryGetValue((i, j), out var c)) { if (budget-- <= 0) continue; _cells[(i, j)] = c = Fill(_map, i, j); }
            float x = i * HerbMap.Cell, z = j * HerbMap.Cell, dx = MathF.Max(0, MathF.Abs(x + 2 - v.P.X) - 2.6f), dz = MathF.Max(0, MathF.Abs(z + 2 - v.P.Z) - 2.6f), near = MathF.Sqrt(dx * dx + dz * dz), far = MathF.Sqrt(MathF.Pow(MathF.Abs(x + 2 - v.P.X) + 2.6f, 2) + MathF.Pow(MathF.Abs(z + 2 - v.P.Z) + 2.6f, 2)); float y = _map.Height(x + 2, z + 2); if (!v.Column(new(x + 2, y - 1.2f, z + 2), 2.6f, 3.6f)) continue; float over = MathF.Max(0, v.P.Y - y - .2f), over0 = MathF.Max(0, over - .9f), over1 = over + .9f, near3 = MathF.Sqrt(near * near + over0 * over0) / zoom, far3 = MathF.Sqrt(far * far + over1 * over1) / zoom; /* distance vraie de l'œil, comme dans le shader */
            for (int k = 0; k < Kinds.Length; k++) { var q = Kinds[k]; float last = Deep(q) ? MathF.Min(78, q.Ranges[^1] * _reach) : q.Ranges[^1]; if (c[k].Length == 0 || near > last * 1.1f || q.Season[(int)_season] <= 0) continue;
                if (near < Reach && _cast[k] is { } shade && Lit(light, new(x + 2, y + .5f, z + 2), toSun)) for (int w = 0; w < q.Variants; w++) { var s = c[k][w]; for (int o = 0; o < s.Length; o += 16) { float px = s[o + 3] - v.P.X, pz = s[o + 11] - v.P.Z; if (px * px + pz * pz < (Reach + .5f) * (Reach + .5f)) shade[w].Add(s.AsSpan(o, 16), (i * 4099 + j) * 31 + o); } }
                for (int l = 0; l < q.Ranges.Length; l++) { if (Skip.Length > 0 && Skip.Contains($"{q.Herb}{l}")) continue; float a = l == 0 ? 0 : q.Ranges[l - 1] * .82f, b = l == q.Ranges.Length - 1 ? 999 : q.Ranges[l] * 1.18f; if (far3 < a || near3 > b) continue; bool clump = Clump(q.Herb); float a0 = l == 0 ? 0 : q.Ranges[l - 1], b0 = l == q.Ranges.Length - 1 ? 999 : q.Ranges[l]; float part = Math.Clamp(1.25f - near / last, .4f, 1); var into = _b[k][l]; if (Far(q, l)) part *= .46f; bool whole = (clump ? near3 > a0 * 1.19f && far3 < b0 * .81f : near3 > a && far3 < b) && near > 8; for (int w = 0; w < q.Variants; w++)
                    {
                        var s = c[k][w]; int n = s.Length / 16; if (n == 0) continue; n = Math.Max(1, (int)MathF.Ceiling(n * part)); var lot = into[into.Length == 1 ? 0 : w]; if (whole) { lot.AddMany(s.AsSpan(0, n * 16), (i * 4099 + j) * 31 + n); continue; }
                        // case à cheval sur plusieurs niveaux : tri plante par plante, et rien derrière l'épaule
                        for (int o = 0; o < n * 16; o += 16) { float px = s[o + 3] - v.P.X, pz = s[o + 11] - v.P.Z, up = MathF.Max(0, v.P.Y - s[o + 7] - .2f), d2 = px * px + pz * pz, e2 = (d2 + up * up) / (zoom * zoom); if (clump) { float turn = .82f + .36f * s[o + 12], e = MathF.Sqrt(e2); if (e < a0 * turn || e >= b0 * turn || d2 < 100 && !v.Column(new(s[o + 3], y - .7f, s[o + 11]), 1.7f, .75f)) continue; } else if (e2 < (a - .55f) * MathF.Abs(a - .55f) || e2 > (b + .55f) * (b + .55f) || d2 < 100 && !v.Column(new(s[o + 3], y - .7f, s[o + 11]), 1.7f, .75f)) continue; lot.Add(s.AsSpan(o, 16), ((i * 4099 + j) * 31 + o) ^ (k << 20)); }
                    } } }
        }
        foreach (var k in _b) foreach (var l in k) foreach (var b in l) b.End(); foreach (var k in _cast) if (k != null) foreach (var b in k) b.End(); if (_cells.Count > 6000) foreach (var key in _cells.Keys.Where(q => Math.Abs(q.Item1 - ci) > 26 || Math.Abs(q.Item2 - cj) > 26).ToList()) _cells.Remove(key);
    }
}
