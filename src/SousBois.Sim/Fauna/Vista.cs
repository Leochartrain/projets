using System.Numerics;
namespace SousBois.Sim;

/// <summary>Carte de vue : pour chaque coin de la forêt, la longueur de sentier d'où l'on y verrait une bête. Tient compte du relief, des troncs, du feuillage et des plantes basses, qui cachent bien plus qu'on ne croit.</summary>
public sealed class Vista
{
    const int N = 64, L = 256; const float Step = 4, Half = 128; readonly float[] _v = new float[N * N], _tall = new float[L * L], _short = new float[L * L]; readonly Relief _r; readonly Cover _c; readonly Fauna _f;
    /// <summary>Hauteur des fougères et des ronces selon la saison : dressées l'été, couchées l'hiver.</summary>
    readonly float _top, _thick, _bell;
    public Vista(Fauna f)
    {
        _f = f; _r = f.Relief; _c = f.Cover; (_top, _thick, _bell) = f.Season switch { Season.Spring => (.70f, .85f, 1f), Season.Summer => (.85f, 1f, 0f), Season.Autumn => (.62f, .8f, 0f), _ => (.28f, .5f, 0f) }; var h = new HerbMap(f.Relief, f.Ground, f.Cover, f.Forest, f.Clearings);
        Parallel.For(0, L, j => { for (int i = 0; i < L; i++) { float x = i + .5f - Half, z = j + .5f - Half; if (!Relief.Inside(x, z, 3)) continue; _tall[j * L + i] = _thick * (.34f * h.Density(Herb.Fern, x, z) + .50f * h.Density(Herb.Bramble, x, z)); if (_bell > 0) _short[j * L + i] = .040f * h.Density(Herb.Bluebell, x, z); } });
        var line = _r.TrailLine; float ds = _r.TrailLength / line.Length; int by = Math.Max(1, (int)(4 / ds)); Parallel.For(0, N, j =>
        {
            for (int i = 0; i < N; i++)
            {
                float x = (i + .5f) * Step - Half, z = (j + .5f) * Step - Half, sum = 0; if (!Relief.Inside(x, z, 16)) continue; var a = new Vector3(x, _r.Height(x, z) + .62f, z); for (int k = 0; k < line.Length; k += by) { var t = line[k]; float d = Vector2.Distance(t, new(x, z)); if (d is < 24 or > 64) continue; sum += Relief.Smoothstep(.08f, .45f, Clear(a, new(t.X, _r.Height(t.X, t.Y) + 1.62f, t.Y))) * MathF.Min(1, 40 / d) * by * ds; }
                _v[j * N + i] = 1 - MathF.Exp(-sum / 16);
            }
        });
    }
    /// <summary>Encombrement des fougères et des ronces autour d'un point : 0 sur un sol dégagé, environ 0,5 en plein roncier ; un tapis de jacinthes compte un peu.</summary>
    public float Bush(Vector2 p) { float s = 0; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int i = (int)MathF.Floor(p.X + Half) + a, j = (int)MathF.Floor(p.Y + Half) + b; if ((uint)i < L && (uint)j < L) s += (_tall[j * L + i] + _short[j * L + i] * 3) * (a == 0 && b == 0 ? .4f : .075f); } return s; }
    /// <summary>De 0 (invisible du sentier) à 1 (à découvert sur des dizaines de mètres).</summary>
    public float At(Vector2 p) { float x = (p.X + Half) / Step - .5f, z = (p.Y + Half) / Step - .5f; int i = (int)MathF.Floor(x), j = (int)MathF.Floor(z); float u = x - i, w = z - j; float V(int a, int b) => (uint)a < N && (uint)b < N ? _v[b * N + a] : 0; return (V(i, j) * (1 - u) + V(i + 1, j) * u) * (1 - w) + (V(i, j + 1) * (1 - u) + V(i + 1, j + 1) * u) * w; }
    /// <summary>Moyenne sur une zone : une bonne place reste bonne quand la bête s'y déplace.</summary>
    public float Around(Vector2 p, float r) { float s = At(p); for (int k = 0; k < 6; k++) { float a = k * MathF.Tau / 6; s += At(p + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r); } return s / 7; }
    /// <summary>Part d'une bête (point a) que voit un œil (point b).</summary>
    public float Clear(Vector3 a, Vector3 b)
    {
        float c = _r.Over(a, b); if (c < .05f) return 0; c *= _c.Through(a, b); if (c < .05f) return 0; c *= _f.Free(a, b); if (c < .05f) return 0;
        var d = b - a; float l = new Vector2(d.X, d.Z).Length(), tau = 0; int n = Math.Max(2, (int)l); for (int k = 0; k < n; k++) { var p = a + d * ((k + .5f) / n); int i = (int)(p.X + Half), j = (int)(p.Z + Half); if ((uint)i >= L || (uint)j >= L) continue; float up = p.Y - _r.Height(p.X, p.Z); if (up > _top + .15f) continue; int o = j * L + i; tau += (_tall[o] * Relief.Smoothstep(_top + .12f, _top * .55f, up) + _short[o] * Relief.Smoothstep(.36f, .22f, up)) * l / n; }
        return c * MathF.Exp(-tau);
    }
}
