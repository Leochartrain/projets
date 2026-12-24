using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Le sol : dalles planes que la carte graphique soulève selon le relief, de plus en plus fines près des pieds.</summary>
public sealed class GroundView
{
    readonly Batch _fine, _near, _mid, _far, _sub; readonly Relief _r; readonly (float X, float Z, float Y0, float Y1)[] _tiles; readonly float[] _t = new float[16];
    /// <summary>Textures du sol, partagées avec le terrier.</summary>
    public static Texture2DArray Colors = null!, Normals = null!;
    public GroundView(Node3D root, Relief r)
    {
        _r = r; Warm(); var (c, n) = (Colors, Normals); ShaderMaterial M(bool fine, float skirt) => Gfx.Mat("sol", ("sol_c", c), ("sol_n", n), ("fine", fine), ("skirt", skirt));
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
    public void Update(in View v)
    {
        Batch[] all = [_fine, _sub, _near, _mid, _far]; foreach (var b in all) b.Begin(); var e = v.P;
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
