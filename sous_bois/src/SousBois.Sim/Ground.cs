using System.Numerics;
namespace SousBois.Sim;

/// <summary>Nature du sol tous les 50 cm : tassement du sentier, eau, mousse, ombre des souches, essence de la litière, herbes, terre nue, gravier.</summary>
public sealed class Ground
{
    public const int N = Relief.N; public readonly byte[] A = new byte[N * N * 4], B = new byte[N * N * 4]; readonly Relief _r;
    /// <summary>Copie que les bêtes d'une saison peuvent gratter.</summary>
    public Ground(Ground o, Relief r) { _r = r; o.A.CopyTo(A, 0); o.B.CopyTo(B, 0); }
    public Ground(Relief r, Forest f)
    {
        _r = r; var shade = new float[N * N]; var oak = new float[N * N]; var tot = new float[N * N];
        void Disc(float x, float z, float rad, Action<int, float> put) { int i0 = Math.Max(0, (int)((x - rad + Relief.Cx) * 2)), i1 = Math.Min(N - 1, (int)((x + rad + Relief.Cx) * 2) + 1), j0 = Math.Max(0, (int)((z - rad + Relief.Cz) * 2)), j1 = Math.Min(N - 1, (int)((z + rad + Relief.Cz) * 2) + 1); for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float d = MathF.Sqrt(Sq(i * .5f - Relief.Cx - x) + Sq(j * .5f - Relief.Cz - z)); if (d < rad) put(j * N + i, d / rad); } }
        foreach (var t in f.Trees) { Disc(t.X, t.Z, t.R * 2 + .7f, (k, d) => shade[k] = MathF.Max(shade[k], (1 - d) * 1.1f)); Disc(t.X, t.Z, f.TreeModels[t.Variant].Crown * t.Scale + 3, (k, d) => { float w = 1 - d; tot[k] += w; if (t.Kind == Species.Oak) oak[k] += w; else if (t.Kind == Species.Pine) oak[k] += w * .6f; }); }
        foreach (var t in f.Shrubs) { float c = f.ShrubModels[t.Variant].Crown * t.Scale; Disc(t.X, t.Z, c * 1.1f + .3f, (k, d) => shade[k] = MathF.Max(shade[k], (1 - d) * (t.Kind == Species.Holly ? .8f : .45f))); }
        Parallel.For(0, N, j =>
        {
            for (int i = 0; i < N; i++)
            {
                float x = i * .5f - Relief.Cx, z = j * .5f - Relief.Cz; int k = j * N + i, q = k * 4; float tr = r.Trail[k], st = r.Stream[k], wet = r.Wet(x, z), sl = r.Slope(x, z), n = Noise.Fbm(x * .21f, z * .21f, 3, 21), m = Noise.Fbm(x * .08f, z * .08f, 3, 33), nn = Noise.Fbm(x * .9f, z * .9f, 2, 5);
                float path = Relief.Smoothstep(1.25f, .25f, tr + (nn - .5f) * .7f), bed = Relief.Smoothstep(1.35f, .5f, st + (nn - .5f) * .8f), bank = Relief.Smoothstep(3.2f, .9f, st) * Relief.Smoothstep(.18f, .5f, sl);
                float mud = Math.Clamp(Relief.Smoothstep(.35f, .85f, wet + (n - .5f) * .9f) * (.35f + path * .9f), 0, 1), bare = Math.Clamp(bank * 1.1f + Relief.Smoothstep(.55f, .95f, sl) * (.3f + n) + Relief.Smoothstep(.68f, .8f, n) * .5f, 0, 1);
                float moss = Math.Clamp(Relief.Smoothstep(.52f, .74f, n * .6f + m * .4f + wet * .16f + sl * .10f) + shade[k] * .55f * (.4f + n), 0, 1) * (1 - path) * (1 - bed) * (1 - mud * .8f);
                A[q] = U(path); A[q + 1] = U(mud); A[q + 2] = U(moss); A[q + 3] = U(1 - .62f * MathF.Min(1, shade[k])); B[q] = U(tot[k] > 0 ? oak[k] / tot[k] : .5f); B[q + 1] = U(wet); B[q + 2] = U(bare * (1 - path)); B[q + 3] = U(bed);
            }
        });
        static float Sq(float a) => a * a; static byte U(float v) => (byte)(Math.Clamp(v, 0, 1) * 255);
    }
    /// <summary>Sol remanié par une bête : terre à nu, plus d'herbe ni de mousse.</summary>
    public void Scrape(Vector2 c, float r, float bare, float packed)
    {
        for (float z = c.Y - r; z <= c.Y + r; z += .5f) for (float x = c.X - r; x <= c.X + r; x += .5f) { float d = Vector2.Distance(new(x, z), c) / r + (Noise.Fbm(x * 1.3f, z * 1.3f, 2, 61) - .5f) * .5f; if (d > 1) continue; int k = Idx(x, z) * 4; float w = Relief.Smoothstep(1, .45f, d); byte Mx(byte a, float v) => (byte)MathF.Max(a, 255 * v); byte Mn(byte a, float v) => (byte)(a * (1 - v)); A[k] = Mx(A[k], packed * w); A[k + 2] = Mn(A[k + 2], w); B[k + 2] = Mx(B[k + 2], bare * w); }
    }
    static int Idx(float x, float z) => Math.Clamp((int)((z + Relief.Cz) * 2 + .5f), 0, N - 1) * N + Math.Clamp((int)((x + Relief.Cx) * 2 + .5f), 0, N - 1);
    public float Path(float x, float z) => A[Idx(x, z) * 4] / 255f; public float Mud(float x, float z) => A[Idx(x, z) * 4 + 1] / 255f; public float Moss(float x, float z) => A[Idx(x, z) * 4 + 2] / 255f; public float Shade(float x, float z) => 1 - A[Idx(x, z) * 4 + 3] / 255f;
    public float Oak(float x, float z) => B[Idx(x, z) * 4] / 255f; public float Wet(float x, float z) => B[Idx(x, z) * 4 + 1] / 255f; public float Bare(float x, float z) => B[Idx(x, z) * 4 + 2] / 255f; public float Bed(float x, float z) => B[Idx(x, z) * 4 + 3] / 255f;
}
