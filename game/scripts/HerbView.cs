using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Plantes basses et feuilles mortes : cases de 4 m remplies à l'approche, niveaux de détail plante par plante.</summary>
public sealed class HerbView
{
    sealed record Kind(Herb Herb, int Variants, float[] Ranges, string? Atlas, bool Lying, float[] Season, float[] Dry, float Gloss, bool Shadow);
    static readonly Kind[] Kinds =
    [   //                    variantes portées de détail       planche        à plat  présence p/é/a/h       desséché p/é/a/h
        new(Herb.Leaves, 6, [4, 12.5f], "morte", true, [1, .8f, 1, .8f], [0, 0, 0, 0], .80f, false), new(Herb.Bluebell, 5, [3.4f, 10, 44], null, false, [1, .35f, 0, 0], [0, .9f, 1, 1], .45f, false), new(Herb.Anemone, 4, [3.5f, 18], null, false, [.8f, 0, 0, 0], [0, 1, 1, 1], .6f, false), new(Herb.Stitchwort, 4, [3.5f, 20], null, false, [1, .3f, 0, 0], [0, .5f, 1, 1], .6f, false),
        new(Herb.Lily, 4, [3.5f, 18], null, false, [1, 1, .4f, 0], [0, .1f, 1, 1], .5f, false), new(Herb.Woodruff, 3, [3, 12], null, false, [1, .9f, .3f, 0], [0, .1f, .8f, 1], .6f, false), new(Herb.Fern, 6, [6.5f, 24, 70], "fougere", false, [1, 1, .85f, .5f], [0, 0, .85f, 1], .6f, true), new(Herb.Bramble, 5, [6, 48], "noisetier", false, [1, 1, .9f, .45f], [0, 0, .25f, .5f], .45f, true),
        new(Herb.Ivy, 4, [5, 22], "lierre", false, [1, 1, 1, 1], [0, 0, 0, 0], .34f, false), new(Herb.Sedge, 5, [4, 14, 48], null, false, [1, 1, .9f, .6f], [0, .1f, .5f, .8f], .5f, false), new(Herb.Seedling, 6, [6, 20], "hetre", false, [1, 1, .8f, .15f], [0, 0, .9f, 1], .5f, false), new(Herb.Twigs, 6, [14], null, true, [1, 1, 1, .7f], [0, 0, 0, 0], .9f, false), new(Herb.Sorrel, 3, [9], null, false, [1, 1, .5f, 0], [0, 0, .3f, 1], .6f, false), new(Herb.Mushroom, 6, [7, 18], null, false, [0, .05f, 1, 0], [0, 0, 0, 0], .42f, false),
    ];
    readonly HerbMap _map; readonly Batch[][][] _b; readonly List<(ShaderMaterial M, int K)> _mats = []; readonly Dictionary<(int, int), float[][][]> _cells = []; readonly List<(int, int, float)> _todo = []; readonly List<(int I, int J)> _ring; Season _season;
    public int Triangles { get { int t = 0; foreach (var k in _b) foreach (var l in k) foreach (var b in l) if (b.Node.Visible) t += b.Count * b.Triangles; return t; } }

    public HerbView(Node3D root, HerbMap map)
    {
        _map = map; var fo = new Dictionary<string, Foliage>(); Foliage F(string n) => fo.TryGetValue(n, out var f) ? f : fo[n] = Foliage.Read(FileAccess.GetFileAsString($"res://assets/feuilles/{n}.json")); _b = new Batch[Kinds.Length][][];
        for (int k = 0; k < Kinds.Length; k++)
        {
            var q = Kinds[k]; _b[k] = new Batch[q.Ranges.Length][]; for (int l = 0; l < q.Ranges.Length; l++)
            {
                _b[k][l] = new Batch[q.Variants]; for (int v = 0; v < q.Variants; v++)
                {
                    string? atlas = q.Herb == Herb.Seedling && v % 3 == 2 ? "charme" : q.Atlas; var m = Gfx.Mat("herbe", ("textured", atlas != null), ("lying", q.Lying), ("span", new Vector2(l == 0 ? 0 : q.Ranges[l - 1], l == q.Ranges.Length - 1 ? 999 : q.Ranges[l])), ("last", q.Ranges[^1]), ("gloss", q.Gloss), ("supple", q.Herb is Herb.Bramble or Herb.Fern ? .55f : 1f), ("shine", q.Herb == Herb.Ivy ? .5f : .32f)); if (q.Herb == Herb.Fern) m.SetShaderParameter("tint", new Vector3(.80f, .74f, .62f)); if (q.Herb == Herb.Seedling) m.SetShaderParameter("tint", new Vector3(.95f, .95f, .85f));
                    if (atlas != null) { m.SetShaderParameter("tex_c", Gfx.Tex($"feuilles/{atlas}_feuille_c.png")); m.SetShaderParameter("tex_n", Gfx.Tex($"feuilles/{atlas}_feuille_n.png")); } _mats.Add((m, k)); _b[k][l][v] = new(root, Gfx.Mesh(HerbMesh.Make(q.Herb, v, l, F), m), false, q.Shadow && l == 0);
                }
            }
        }
        _ring = [.. from i in Enumerable.Range(-20, 41) from j in Enumerable.Range(-20, 41) where i * i + j * j < 400 orderby i * i + j * j select (i, j)];
    }
    public void SetSeason(Season s) { _season = s; foreach (var (m, k) in _mats) { m.SetShaderParameter("presence", Kinds[k].Season[(int)s] * 1.05f); m.SetShaderParameter("dry", Kinds[k].Dry[(int)s]); if (Kinds[k].Herb == Herb.Leaves) m.SetShaderParameter("tint", s switch { Season.Autumn => new Vector3(1.35f, 1.0f, .62f), Season.Spring => new(.68f, .70f, .74f), Season.Summer => new(.74f, .73f, .74f), _ => new(.75f, .72f, .70f) }); } }

    float[][][] Fill(int i, int j)
    {
        var c = new float[Kinds.Length][][]; for (int k = 0; k < Kinds.Length; k++)
        {
            var q = Kinds[k]; var l = _map.Fill(q.Herb, i, j, q.Variants); if (l.Count == 0) { c[k] = []; continue; } c[k] = new float[q.Variants][]; for (int v = 0; v < q.Variants; v++)
            {
                int n = 0; foreach (var p in l) if (p.Variant == v) n++; var b = new float[n * 16]; int o = 0; foreach (var p in l) if (p.Variant == v) { float a = MathF.Cos(p.Yaw) * p.Scale, s = MathF.Sin(p.Yaw) * p.Scale; b[o] = a; b[o + 2] = s; b[o + 3] = p.X; b[o + 5] = p.Scale; b[o + 8] = -s; b[o + 10] = a; b[o + 11] = p.Z; b[o + 12] = Noise.Rnd(o, i, j); o += 16; } c[k][v] = b;
            }
        }
        return c;
    }

    /// <summary>budget : cases neuves remplies au plus pendant cette image.</summary>
    public void Update(in View v, int budget)
    {
        foreach (var k in _b) foreach (var l in k) foreach (var b in l) b.Begin(); int ci = (int)MathF.Floor(v.P.X / HerbMap.Cell), cj = (int)MathF.Floor(v.P.Z / HerbMap.Cell);
        foreach (var (di, dj) in _ring)
        {
            int i = ci + di, j = cj + dj; if (!_cells.TryGetValue((i, j), out var c)) { if (budget-- <= 0) continue; _cells[(i, j)] = c = Fill(i, j); }
            float x = i * HerbMap.Cell, z = j * HerbMap.Cell, dx = MathF.Max(0, MathF.Abs(x + 2 - v.P.X) - 2.6f), dz = MathF.Max(0, MathF.Abs(z + 2 - v.P.Z) - 2.6f), near = MathF.Sqrt(dx * dx + dz * dz), far = MathF.Sqrt(MathF.Pow(MathF.Abs(x + 2 - v.P.X) + 2.6f, 2) + MathF.Pow(MathF.Abs(z + 2 - v.P.Z) + 2.6f, 2)); float y = _map.Height(x + 2, z + 2); if (!v.Column(new(x + 2, y - 1.2f, z + 2), 2.6f, 3.6f)) continue;
            for (int k = 0; k < Kinds.Length; k++) { var q = Kinds[k]; if (c[k].Length == 0 || near > q.Ranges[^1] * 1.1f || q.Season[(int)_season] <= 0) continue; for (int l = 0; l < q.Ranges.Length; l++) { float a = l == 0 ? 0 : q.Ranges[l - 1] * .82f, b = l == q.Ranges.Length - 1 ? 999 : q.Ranges[l] * 1.18f; if (far < a || near > b) continue; float part = Math.Clamp(1.25f - near / q.Ranges[^1], .4f, 1); for (int w = 0; w < q.Variants; w++) { int n = c[k][w].Length / 16; if (n > 0) { n = Math.Max(1, (int)MathF.Ceiling(n * part)); _b[k][l][w].AddMany(c[k][w].AsSpan(0, n * 16), (i * 4099 + j) * 31 + n); } } } }
        }
        foreach (var k in _b) foreach (var l in k) foreach (var b in l) b.End(); if (_cells.Count > 6000) foreach (var key in _cells.Keys.Where(q => Math.Abs(q.Item1 - ci) > 26 || Math.Abs(q.Item2 - cj) > 26).ToList()) _cells.Remove(key);
    }
}
