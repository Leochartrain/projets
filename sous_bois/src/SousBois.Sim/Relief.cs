using System.Numerics;
namespace SousBois.Sim;

/// <summary>Bruit de valeur lissé, déterministe, sans dépendance.</summary>
public static class Noise
{
    public static uint Hash(int x, int y, int s = 0) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; return h ^ (h >> 16); }
    public static float Rnd(int x, int y, int s = 0) => (Hash(x, y, s) & 0xFFFFFF) / 16777216f;
    public static float At(float x, float y, int s = 0)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
        float a = Rnd(i, j, s), b = Rnd(i + 1, j, s), c = Rnd(i, j + 1, s), d = Rnd(i + 1, j + 1, s);
        return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }
    /// <summary>Somme d'octaves, entre 0 et 1.</summary>
    public static float Fbm(float x, float y, int oct = 4, int s = 0) { float t = 0, a = .5f, n = 0; for (int k = 0; k < oct; k++) { t += At(x, y, s + k * 17) * a; n += a; a *= .5f; x = x * 2.03f + 13.7f; y = y * 2.03f - 7.1f; } return t / n; }
}

/// <summary>Le vrai vallon : relief, canopée et houx relevés par le LiDAR HD de l'IGN (512 m x 512 m au pas de 50 cm).
/// Repère du monde : x vers l'est, z vers le sud, en mètres ; l'origine est au milieu du vallon.</summary>
public sealed class Relief
{
    public const int N = 1024; public const float Pas = .5f, Cx = 215, Cz = 235, Base = 106;
    readonly float[] _h = new float[N * N], _micro; readonly byte[] _can, _houx;
    public readonly float[] Trail, Stream;          // distance au sentier et au ruisseau (m), une valeur par point
    public readonly Vector2[] TrailLine, StreamLine; public readonly float[] StreamBed;

    /// <summary>Le sentier, en mètres depuis le coin nord-ouest du relevé : boucle basse, amphithéâtre, retour par le versant.</summary>
    static readonly (float, float)[] Boucle = [
        (247,168),(240,178),(233,189),(228,200),(223,211),(219,222),(214,233),(208,243),(203,253),(197,264),(191,275),(186,286),(180,297),(173,306),
        (165,307),(158,301),(154,291),(153,280),(157,270),(165,263),(171,264),(178,262),(186,270),(190,281),
        (190,294),(193,305),(201,311),(211,308),(221,300),(230,291),(238,282),(246,271),(252,260),(256,248),(261,237),(266,226),(270,214),(272,203),(278,195),(285,188),(289,179),(288,170),(282,163),(274,158),(266,155),(258,158),(252,163)];

    public Relief(Func<string, byte[]> load)
    {
        var r = load("relief.bin"); for (int i = 0; i < N * N; i++) _h[i] = BitConverter.ToUInt16(r, i * 2) * .001f + 100 - Base;
        _can = load("canopee.bin"); _houx = load("houx.bin");
        StreamLine = TraceStream(); TrailLine = Smooth(Boucle.Select(p => new Vector2(p.Item1 - Cx, p.Item2 - Cz)).ToArray(), true);
        Trail = Distance(TrailLine, true); Stream = Distance(StreamLine, false);
        StreamBed = StreamLine.Select(p => Raw(p.X, p.Y)).ToArray(); for (int k = 1; k < StreamBed.Length; k++) StreamBed[k] = MathF.Min(StreamBed[k], StreamBed[k - 1] - .002f);
        _micro = new float[N * N]; Shape();
        Parallel.For(0, NF, j => { for (int i = 0; i < NF; i++) { float x = i * PasF - Cx, z = j * PasF - Cz; H[j * NF + i] = Bed(x, z, Cubic(_h, x, z) + Cubic(_micro, x, z) + Fine(x, z)); } });
    }

    /// <summary>Niveau de l'eau au point k du ruisseau.</summary>
    public float Water(int k) => StreamBed[k] - .02f;
    /// <summary>Le lit : toujours sous l'eau en son milieu, avec des creux et des radiers.</summary>
    float Bed(float x, float z, float h)
    {
        float d = StreamAt(x, z), tr = d < 9 ? TrailAt(x, z) : 9; if (d > 2.2f && tr > 2.6f) return h; int k = Nearest(StreamLine, new(x, z));
        // au gué, les passages ont usé la berge en pente douce
        float ramp = Water(k) + .03f + MathF.Max(0, d - .35f) * .27f; if (ramp < h) h += (ramp - h) * Smoothstep(2.6f, 1.0f, tr) * Smoothstep(9, 7, d); if (d > 2.2f) return h; float wide = .55f + .45f * Noise.Fbm(k * .11f, 3.7f, 2, 90), deep = .05f + .16f * Noise.Fbm(k * .16f, 9.1f, 2, 91); float t = Water(k) - deep * (1 - MathF.Pow(MathF.Min(1, d / wide), 2)) + MathF.Max(0, d - wide) * .55f + (Noise.Fbm(x * 2.2f, z * 2.2f, 2, 92) - .5f) * .07f;
        return h + (MathF.Min(h, t) - h) * Smoothstep(2.2f, 1.1f, d);
    }

    /// <summary>Relief final au pas de 25 cm, partagé avec la carte graphique : ce qu'on voit est ce sur quoi on marche.</summary>
    public const int NF = 2048; public const float PasF = .25f; public float[] H { get; private set; } = new float[NF * NF];
    /// <summary>Même relief, dans lequel les bêtes d'une saison peuvent creuser sans toucher à l'original.</summary>
    public Relief Copy() { var r = (Relief)MemberwiseClone(); r.H = (float[])H.Clone(); r.Lumps = [.. Lumps]; return r; }

    /// <summary>Butte de terre et de feuilles amassées au pied d'un arbre, plus haute côté amont.</summary>
    public void Mound(float x, float z, float r, float h, Vector2 slope)
    {
        float reach = r * 3.2f + .35f; int i0 = Math.Max(0, (int)((x - reach + Cx) / PasF)), i1 = Math.Min(NF - 1, (int)((x + reach + Cx) / PasF) + 1), j0 = Math.Max(0, (int)((z - reach + Cz) / PasF)), j1 = Math.Min(NF - 1, (int)((z + reach + Cz) / PasF) + 1);
        for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { var d = new Vector2(i * PasF - Cx - x, j * PasF - Cz - z); float l = d.Length(), a = MathF.Atan2(d.Y, d.X); float lobes = .75f + .25f * MathF.Sin(a * 5 + x * 7) + .18f * MathF.Sin(a * 3 + z * 5); H[j * NF + i] += h * Smoothstep(reach, r * .8f, l) * lobes + .35f * Vector2.Dot(d, slope) * Smoothstep(reach, r, l); }
    }

    /// <summary>Remanie le relief fin autour d'un point : terre rejetée, trou, terre retournée.</summary>
    public void Shape(Vector2 c, float reach, Func<float, float, float> add)
    {
        int i0 = Math.Max(0, (int)((c.X - reach + Cx) / PasF)), i1 = Math.Min(NF - 1, (int)((c.X + reach + Cx) / PasF) + 1), j0 = Math.Max(0, (int)((c.Y - reach + Cz) / PasF)), j1 = Math.Min(NF - 1, (int)((c.Y + reach + Cz) / PasF) + 1); for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float x = i * PasF - Cx - c.X, z = j * PasF - Cz - c.Y; if (x * x + z * z < reach * reach) H[j * NF + i] += add(x, z); }
    }

    /// <summary>Le ruisseau suit le fond de son lit, de l'amont (sud-ouest) vers l'aval (nord-est).</summary>
    Vector2[] TraceStream()
    {
        (float x, float y)[] g = [(0,396),(28,392),(50,391),(72,389),(90,386),(103,375),(115,368),(122,358),(127,345),(133,334),(145,326),(152,316),(160,305),(170,296),(177,289),(178,281),(171,277),(174,272),(182,266),(190,259),(198,252),(209,248),(218,247),(227,243),(232,234),(231,224),(229,214),(234,209),(244,206),(252,200),(257,190),(262,180),(267,170),(271,160),(281,157),(287,151),(294,148),(302,140),(308,134),(307,125),(311,117),(322,113),(331,104),(345,92),(362,88),(380,82),(400,74),(420,64),(445,53),(470,37),(500,12),(511,3)];
        var p = Smooth(g.Select(a => new Vector2(a.x - Cx, a.y - Cz)).ToArray(), false);
        for (int it = 0; it < 6; it++)   // chaque point glisse vers le creux voisin
        {
            var q = (Vector2[])p.Clone();
            for (int k = 1; k < p.Length - 1; k++)
            {
                var d = Vector2.Normalize(p[k + 1] - p[k - 1]); var n = new Vector2(-d.Y, d.X); float best = float.MaxValue; var b = p[k];
                for (float t = -2.5f; t <= 2.5f; t += .5f) { var c = p[k] + n * t; float h = Raw(c.X, c.Y) + MathF.Abs(t) * .02f; if (h < best) { best = h; b = c; } }
                q[k] = b;
            }
            for (int k = 1; k < p.Length - 1; k++) p[k] = (q[k - 1] + q[k] * 2 + q[k + 1]) / 4;
        }
        return p;
    }

    /// <summary>Courbe de Catmull-Rom, un point par mètre environ.</summary>
    static Vector2[] Smooth(Vector2[] p, bool loop)
    {
        var o = new List<Vector2>(); int n = p.Length, m = loop ? n : n - 1; Vector2 P(int i) => loop ? p[(i % n + n) % n] : p[Math.Clamp(i, 0, n - 1)];
        for (int i = 0; i < m; i++) { int s = Math.Max(1, (int)Vector2.Distance(P(i), P(i + 1))); for (int k = 0; k < s; k++) { float t = k / (float)s; o.Add(.5f * (2 * P(i) + (P(i + 1) - P(i - 1)) * t + (2 * P(i - 1) - 5 * P(i) + 4 * P(i + 1) - P(i + 2)) * t * t + (3 * P(i) - P(i - 1) - 3 * P(i + 1) + P(i + 2)) * t * t * t)); } }
        if (!loop) o.Add(p[^1]); return [.. o];
    }

    static float[] Distance(Vector2[] line, bool loop)
    {
        const float max = 40; var d = new float[N * N]; Array.Fill(d, max);
        int m = loop ? line.Length : line.Length - 1;
        Parallel.For(0, N, j =>
        {
            float z = j * Pas - Cz;
            for (int k = 0; k < m; k++)
            {
                var a = line[k]; var b = line[(k + 1) % line.Length]; if (z < MathF.Min(a.Y, b.Y) - max || z > MathF.Max(a.Y, b.Y) + max) continue;
                int i0 = Math.Max(0, (int)((MathF.Min(a.X, b.X) - max + Cx) / Pas)), i1 = Math.Min(N - 1, (int)((MathF.Max(a.X, b.X) + max + Cx) / Pas)); var ab = b - a; float l = 1 / MathF.Max(ab.LengthSquared(), 1e-6f);
                for (int i = i0; i <= i1; i++) { var p = new Vector2(i * Pas - Cx, z) - a; float t = Math.Clamp(Vector2.Dot(p, ab) * l, 0, 1), e = (p - ab * t).LengthSquared(); if (e < d[j * N + i] * d[j * N + i]) d[j * N + i] = MathF.Sqrt(e); }
            }
        });
        return d;
    }

    /// <summary>Microrelief ajouté au relevé : buttes, sentier tassé, ancienne route effacée.</summary>
    void Shape() => Parallel.For(0, N, j =>
    {
        for (int i = 0; i < N; i++)
        {
            float x = i * Pas - Cx, z = j * Pas - Cz; int k = j * N + i;
            float path = Smoothstep(1.5f, .35f, Trail[k]), wet = Smoothstep(2.2f, .6f, Stream[k]);
            _micro[k] = (Noise.Fbm(x * .55f, z * .55f, 3, 3) - .5f) * .16f * (1 - path * .75f) * (1 - wet) - path * .07f - wet * .10f;
        }
    });

    public static float Smoothstep(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    static float Bi(float[] f, float x, float z)
    {
        float u = Math.Clamp((x + Cx) / Pas, 0, N - 1.001f), v = Math.Clamp((z + Cz) / Pas, 0, N - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int k = j * N + i;
        return (f[k] * (1 - u) + f[k + 1] * u) * (1 - v) + (f[k + N] * (1 - u) + f[k + N + 1] * u) * v;
    }
    /// <summary>Interpolation cubique : pas de facettes sur les pentes.</summary>
    static float Cubic(float[] f, float x, float z)
    {
        float u = Math.Clamp((x + Cx) / Pas, 1, N - 3.001f), v = Math.Clamp((z + Cz) / Pas, 1, N - 3.001f); int i = (int)u, j = (int)v; u -= i; v -= j;
        static float H(float a, float b, float c, float d, float t) => b + .5f * t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a)));
        float R(int r) { int k = r * N + i; return H(f[k - 1], f[k], f[k + 1], f[k + 2], u); }
        return H(R(j - 1), R(j), R(j + 1), R(j + 2), v);
    }
    float Raw(float x, float z) => Cubic(_h, x, z);
    public float Height(float x, float z)
    {
        float u = Math.Clamp((x + Cx) / PasF, 0, NF - 1.001f), v = Math.Clamp((z + Cz) / PasF, 0, NF - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int k = j * NF + i;
        return (H[k] * (1 - u) + H[k + 1] * u) * (1 - v) + (H[k + NF] * (1 - u) + H[k + NF + 1] * u) * v;
    }
    /// <summary>Vue par-dessus le relief : 1 si rien ne dépasse entre les deux points, 0 si une bosse la coupe.</summary>
    public float Over(Vector3 a, Vector3 b) { int n = (int)(new Vector2(b.X - a.X, b.Z - a.Z).Length() / 2.5f); float m = 9; for (int i = 1; i < n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); m = MathF.Min(m, p.Y - Height(p.X, p.Z)); } return Smoothstep(-.12f, .22f, m); }
    /// <summary>Repère du départ de la balade : lisière brumeuse, hêtre au soleil, et la fourmilière cinq mètres plus loin.</summary>
    public const float Gate = 413;
    /// <summary>Longueur du sentier, en mètres.</summary>
    public float TrailLength { get { float l = 0; for (int k = 0; k < TrailLine.Length; k++) l += Vector2.Distance(TrailLine[k], TrailLine[(k + 1) % TrailLine.Length]); return l; } }
    /// <summary>Point du sentier à une distance donnée du départ, et sa direction.</summary>
    public (Vector2 P, Vector2 D) OnTrail(float s)
    {
        float len = TrailLength; s = (s % len + len) % len; for (int k = 0; ; k++) { var a = TrailLine[k % TrailLine.Length]; var b = TrailLine[(k + 1) % TrailLine.Length]; float d = Vector2.Distance(a, b); if (s <= d || k > TrailLine.Length) return (Vector2.Lerp(a, b, d > 0 ? s / d : 0), Vector2.Normalize(b - a)); s -= d; }
    }
    /// <summary>Petites bosses de moins de 40 cm, trop fines pour la grille.</summary>
    float Fine(float x, float z) { float p = Smoothstep(1.4f, .3f, TrailAt(x, z)); return (Noise.Fbm(x * 2.6f, z * 2.6f, 2, 11) - .5f) * (.055f - .035f * p); }
    public float TrailAt(float x, float z) => Bi(Trail, x, z);
    public float StreamAt(float x, float z) => Bi(Stream, x, z);
    public Vector3 Normal(float x, float z, float e = .4f) => Vector3.Normalize(new(Height(x - e, z) - Height(x + e, z), 2 * e, Height(x, z - e) - Height(x, z + e)));
    /// <summary>Pente large, en mètres par mètre.</summary>
    public float Slope(float x, float z) { const float e = 1.5f; return new Vector2(Raw(x + e, z) - Raw(x - e, z), Raw(x, z + e) - Raw(x, z - e)).Length() / (2 * e); }
    static int Idx(float x, float z) => Math.Clamp((int)((z + Cz) / Pas), 0, N - 1) * N + Math.Clamp((int)((x + Cx) / Pas), 0, N - 1);
    public float Canopy(float x, float z) => _can[Idx(x, z)] * .25f;
    /// <summary>Feuillage persistant vu sous les arbres nus de janvier : là où pousse vraiment le houx.</summary>
    public float Holly(float x, float z) => _houx[Idx(x, z) * 2] / 255f;
    public float HollyTop(float x, float z) => _houx[Idx(x, z) * 2 + 1] * .04f;
    public static bool Inside(float x, float z, float m = 2) => x > -Cx + m && z > -Cz + m && x < N * Pas - Cx - m && z < N * Pas - Cz - m;
    /// <summary>Hauteur au-dessus du ruisseau le plus proche : mesure simple de la fraîcheur du sol.</summary>
    public float Wet(float x, float z) { float s = StreamAt(x, z); if (s > 38) return 0; var k = Nearest(StreamLine, new(x, z)); float dh = Raw(x, z) - StreamBed[k]; return Smoothstep(3.2f, .5f, dh) * Smoothstep(26, 3, s); }
    /// <summary>Obstacles posés au sol, en plus des troncs : centre et rayon.</summary>
    public List<(Vector2 P, float R)> Lumps = [];
    /// <summary>Corrige une position : on contourne les troncs, on ne quitte pas le vallon.</summary>
    public Vector2 Block(float x, float z, Forest f)
    {
        foreach (var (p, m) in Lumps) { float dx = x - p.X, dz = z - p.Y, d = MathF.Sqrt(dx * dx + dz * dz); if (d >= m) continue; if (d < 1e-3f) { dx = 1; d = 1; } x = p.X + dx / d * m; z = p.Y + dz / d * m; }
        foreach (var t in f.TreesNear(x, z)) { float dx = x - t.X, dz = z - t.Z, d = MathF.Sqrt(dx * dx + dz * dz), m = t.R * 1.25f + .28f; if (d < m) { if (d < 1e-3f) { dx = 1; d = 1; } x = t.X + dx / d * m; z = t.Z + dz / d * m; } }
        return new(x, z);
    }
    public static int Nearest(Vector2[] l, Vector2 p) { int b = 0; float d = float.MaxValue; for (int k = 0; k < l.Length; k++) { float e = Vector2.DistanceSquared(l[k], p); if (e < d) { d = e; b = k; } } return b; }
}
