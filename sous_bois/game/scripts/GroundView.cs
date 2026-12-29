using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Le sol : dalles planes que la carte graphique soulève selon le relief, de plus en plus fines près des pieds.</summary>
public sealed class GroundView
{
    readonly Batch _fine, _near, _mid, _far, _sub; readonly Relief _r; readonly (float X, float Z, float Y0, float Y1)[] _tiles; readonly float[] _t = new float[16];
    /// <summary>Textures du sol, partagées avec le terrier.</summary>
    public static Texture2DArray Colors = null!, Normals = null!;
    public GroundView(Node3D root, Relief r, Ground g, Colony ants)
    {
        _r = _soil = r; _map = g; Warm(); if (_litter.N == 0) (_litter, _packed) = (Bumps("litiere", 6), Bumps("sentier", 8)); var (c, n) = (Colors, Normals); ShaderMaterial M(bool fine, float skirt) => Gfx.Mat("sol", ("sol_c", c), ("sol_n", n), ("fine", fine), ("skirt", skirt), ("ants_map", Trails().Item1), ("ants_box", Trails().Item2)); (Texture2D, Vector4) Trails() => Gfx.Keep("pistes", () => { const int n = 1024; var (d, at, size) = ants.Map(n); return ((Texture2D)Gfx.Texture(Image.CreateFromData(n, n, false, Image.Format.L8, d)), new Vector4(at.X, at.Y, 1 / size, 0)); });
        Batch New(float size, int k, bool fine, float skirt) => new(root, Gfx.Keep($"sol {size} {k}", () => Flat(size, k, M(fine, skirt)))); _fine = New(4, 64, true, .08f); _sub = New(4, 16, true, .10f); _near = New(16, 64, false, .12f); _mid = New(16, 16, false, .35f); _far = New(16, 8, false, .7f);
        var l2 = new List<(float, float, float, float)>(); for (float z = -Relief.Cz; z < 512 - Relief.Cz; z += 16) for (float x = -Relief.Cx; x < 512 - Relief.Cx; x += 16) { float a = 1e9f, b = -1e9f; for (int j = 0; j <= 8; j++) for (int i = 0; i <= 8; i++) { float h = r.Height(x + i * 2, z + j * 2); a = MathF.Min(a, h); b = MathF.Max(b, h); } l2.Add((x, z, a - 1, b + 1)); } _tiles = [.. l2];
        _t[0] = _t[5] = _t[10] = 1;
    }
    public static void Warm() { Colors ??= Gfx.TexArray("sols", "_c", Names); Normals ??= Gfx.TexArray("sols", "_n", Names); } static readonly string[] Names = ["litiere", "feuilles", "humus", "mousse", "sentier", "boue", "gravier", "neige", "vieille"];
    static ArrayMesh Flat(float size, int n, Material mat)
    {
        var m = new MeshData(); float s = size / n; for (int j = -1; j <= n + 1; j++) for (int i = -1; i <= n + 1; i++) { int a = Math.Clamp(i, 0, n), b = Math.Clamp(j, 0, n); m.Add(new(a * s, 0, b * s), new(0, 1, 0), new(1, 0, 0, 1), default, new(a != i || b != j ? 1 : 0, 0, 0, 1)); }
        int w = n + 3; for (int j = 0; j < w - 1; j++) for (int i = 0; i < w - 1; i++) { int a = j * w + i; m.Tri(a, a + 1, a + w); m.Tri(a + 1, a + w + 1, a + w); } return Gfx.Mesh(m, mat);
    }
    // ---- bosses du tapis de feuilles : même calcul que dans sol.gdshader, sur les mêmes mailles de 6 cm, pour que pattes et oiseaux s'y posent
    static (float[] H, int N) _litter, _packed; static Ground _map = null!; static Relief _soil = null!; static System.Numerics.Vector3 _eye;
    static (float[], int) Bumps(string name, int by) { var im = Gfx.Tex($"sols/{name}_c.webp").GetImage(); if (im.IsCompressed()) im.Decompress(); int n = im.GetWidth() / by; im.Resize(n, n, Image.Interpolation.Trilinear); im.Convert(Image.Format.Rgba8); var d = im.GetData(); var h = new float[n * n]; for (int i = 0; i < h.Length; i++) h[i] = d[i * 4 + 3] / 255f; return (h, n); }
    static float Tile((float[] H, int N) t, float u, float v) { u = (u - MathF.Floor(u)) * t.N - .5f; v = (v - MathF.Floor(v)) * t.N - .5f; int i = (int)MathF.Floor(u), j = (int)MathF.Floor(v); u -= i; v -= j; float P(int a, int b) => t.H[(b + t.N) % t.N * t.N + (a + t.N) % t.N]; return (P(i, j) * (1 - u) + P(i + 1, j) * u) * (1 - v) + (P(i, j + 1) * (1 - u) + P(i + 1, j + 1) * u) * v; }
    static float Knot(int i, int j)
    {
        float x = i * Cell, z = j * Cell, k = Relief.Smoothstep(8, 5, System.Numerics.Vector3.Distance(new(x, _soil.Height(x, z), z), _eye)); return k <= 0 ? 0 : Raw(i, j) * k;
    }
    static float Raw(int i, int j)
    {
        float x = i * Cell, z = j * Cell, u = MathF.Floor(x * 2) / 2, v = MathF.Floor(z * 2) / 2, a = (x - u) * 2, b = (z - v) * 2, path = (_map.Path(u, v) * (1 - a) + _map.Path(u + .5f, v) * a) * (1 - b) + (_map.Path(u, v + .5f) * (1 - a) + _map.Path(u + .5f, v + .5f) * a) * b;
        return (float.Lerp(Tile(_litter, x * .88f, z * .88f), Tile(_packed, x * .55f, z * .55f) * .5f, path) - .55f) * .035f;
    }
    // ---- hauteur exacte du sol affiché, pour les fourmis : les nœuds déjà calculés sont gardés
    static readonly Dictionary<long, (float Y, float B)> _knots = []; static (float Y, float B) At(int i, int j) { long k = ((long)i << 32) ^ (uint)j; if (_knots.TryGetValue(k, out var q)) return q; if (_knots.Count > 60000) _knots.Clear(); return _knots[k] = (_soil.Height(i * Cell, j * Cell), Raw(i, j)); }
    /// <summary>Hauteur du triangle affiché sous ce point, bosse comprise ; `fade` : part de la bosse visible à cette distance de l'œil.</summary>
    public static float Exact(float x, float z, float fade) { float u = x / Cell, v = z / Cell; int i = (int)MathF.Floor(u), j = (int)MathF.Floor(v); u -= i; v -= j; float P(int a, int b) { var (y, h) = At(a, b); return y + h * fade; } float b = P(i + 1, j), c = P(i, j + 1); return u + v < 1 ? P(i, j) * (1 - u - v) + b * u + c * v : P(i + 1, j + 1) * (u + v - 1) + b * (1 - v) + c * (1 - u); }
    /// <summary>La même bosse à pleine hauteur, pour un objet dont le shader fait lui-même le fondu.</summary>
    public static float Bump(float x, float z) => _litter.N == 0 ? 0 : Raw((int)MathF.Round(x / Cell), (int)MathF.Round(z / Cell));
    const float Cell = 4 / 64f; /// <summary>Bosse du sol affiché à cet endroit, en mètres : nulle à plus de 8 m de l'œil.</summary>
    public static float Micro(float x, float z) { float dx = x - _eye.X, dz = z - _eye.Z; if (_litter.N == 0 || dx * dx + dz * dz > 66) return 0; float u = x / Cell, v = z / Cell; int i = (int)MathF.Floor(u), j = (int)MathF.Floor(v); u -= i; v -= j; float b = Knot(i + 1, j), c = Knot(i, j + 1); return u + v < 1 ? Knot(i, j) * (1 - u - v) + b * u + c * v : Knot(i + 1, j + 1) * (u + v - 1) + b * (1 - v) + c * (1 - u); }
    /// <summary>De quoi soulever un oiseau posé au sol ; rien s'il vole ou perche.</summary>
    public static float Under(System.Numerics.Vector3 p) => _litter.N == 0 ? 0 : Micro(p.X, p.Z) * Relief.Smoothstep(.22f, .05f, p.Y - _soil.Height(p.X, p.Z));
    public void Update(in View v)
    {
        _eye = v.P.N(); Batch[] all = [_fine, _sub, _near, _mid, _far]; foreach (var b in all) b.Begin(); var e = v.P;
        void Put(Batch b, float x, float z) { _t[3] = x; _t[11] = z; b.Add(_t, (int)(x * 4) * 8191 + (int)(z * 4)); }
        foreach (var (x, z, y0, y1) in _tiles)
        {
            if (!v.Column(new(x + 8, y0, z + 8), y1 - y0, 11.5f)) continue; float dx = MathF.Max(0, MathF.Abs(x + 8 - e.X) - 8), dz = MathF.Max(0, MathF.Abs(z + 8 - e.Z) - 8), d = MathF.Sqrt(dx * dx + dz * dz);
            if (d < 7) for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) { float sx = x + i * 4, sz = z + j * 4; if (!v.Column(new(sx + 2, y0, sz + 2), y1 - y0, 3)) continue; float ex = MathF.Max(0, MathF.Abs(sx + 2 - e.X) - 2), ez = MathF.Max(0, MathF.Abs(sz + 2 - e.Z) - 2); Put(ex * ex + ez * ez < 49 ? _fine : _sub, sx, sz); }
            else Put(d < 34 ? _near : d < 120 ? _mid : _far, x, z);
        }
        foreach (var b in all) b.End();
    }
}
