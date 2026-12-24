using System.Numerics;
namespace SousBois.Sim;

/// <summary>Photographie de face une touffe modélisée : couleur, relief et contour, pour les cartes lointaines.
/// Les plantes de loin gardent ainsi exactement la forme et la couleur de celles de près.</summary>
public sealed class Sprite
{
    public readonly int W, H; readonly int _w, _h; const int K = 2; readonly float[] _z; readonly Vector3[] _c, _n; readonly bool[] _on; readonly float _sx, _sy;
    /// <summary>width, height : taille réelle couverte, en mètres. L'origine est au milieu du bord bas.</summary>
    public Sprite(int w, int h, float width, float height) { W = w; H = h; _w = w * K; _h = h * K; _z = new float[_w * _h]; Array.Fill(_z, -1e9f); _c = new Vector3[_w * _h]; _n = new Vector3[_w * _h]; _on = new bool[_w * _h]; _sx = _w / width; _sy = _h / height; }

    /// <summary>Dessine un modèle tourné de yaw et décalé. tex : couleur et contour d'une planche de feuilles (linéaire).</summary>
    public void Draw(MeshData m, Vector3 at, float yaw, float scale, Func<Vector2, Vector4>? tex = null)
    {
        float cs = MathF.Cos(yaw), sn = MathF.Sin(yaw); Vector3 Rot(Vector3 p) => new(p.X * cs + p.Z * sn, p.Y, -p.X * sn + p.Z * cs); Vector2 S(Vector3 p) => new((p.X * _sx) + _w * .5f, _h - 1 - p.Y * _sy);
        for (int t = 0; t < m.I.Count; t += 3)
        {
            int a = m.I[t], b = m.I[t + 1], c = m.I[t + 2]; var pa = at + Rot(m.P[a]) * scale; var pb = at + Rot(m.P[b]) * scale; var pc = at + Rot(m.P[c]) * scale; var sa = S(pa); var sb = S(pb); var sc = S(pc); float area = (sb.X - sa.X) * (sc.Y - sa.Y) - (sb.Y - sa.Y) * (sc.X - sa.X); if (MathF.Abs(area) < 1e-3f) continue;
            int x0 = Math.Max(0, (int)MathF.Min(sa.X, MathF.Min(sb.X, sc.X))), x1 = Math.Min(_w - 1, (int)MathF.Max(sa.X, MathF.Max(sb.X, sc.X)) + 1), y0 = Math.Max(0, (int)MathF.Min(sa.Y, MathF.Min(sb.Y, sc.Y))), y1 = Math.Min(_h - 1, (int)MathF.Max(sa.Y, MathF.Max(sb.Y, sc.Y)) + 1);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    float px = x + .5f, py = y + .5f, u = ((sb.X - px) * (sc.Y - py) - (sb.Y - py) * (sc.X - px)) / area, v = ((sc.X - px) * (sa.Y - py) - (sc.Y - py) * (sa.X - px)) / area, w = 1 - u - v; if (u < -.002f || v < -.002f || w < -.002f) continue; float z = pa.Z * u + pb.Z * v + pc.Z * w; int k = y * _w + x; if (z <= _z[k]) continue;
                    var col = m.C[a] * u + m.C[b] * v + m.C[c] * w; var rgb = new Vector3(col.X, col.Y, col.Z); if (tex != null) { var q = tex(m.U[a] * u + m.U[b] * v + m.U[c] * w); if (q.W < .45f) continue; rgb *= new Vector3(q.X, q.Y, q.Z); }
                    var n = Rot(m.N[a] * u + m.N[b] * v + m.N[c] * w); if (n.Z < 0) n = new(n.X, n.Y, -n.Z); _z[k] = z; _c[k] = rgb * (.62f + .38f * Math.Clamp((z - at.Z) * 4 + .6f, 0, 1)); _n[k] = Vector3.Normalize(n); _on[k] = true;
                }
        }
    }

    /// <summary>Couleur (sRVB + contour) et normale, couleurs prolongées hors du contour pour les vues lointaines.</summary>
    public (byte[] Color, byte[] Normal) Pack()
    {
        var c = new byte[W * H * 4]; var n = new byte[W * H * 4]; var col = new Vector3[W * H]; var nor = new Vector3[W * H]; var cov = new float[W * H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { Vector3 s = default, t = default; int q = 0; for (int j = 0; j < K; j++) for (int i = 0; i < K; i++) { int k = (y * K + j) * _w + x * K + i; if (_on[k]) { s += _c[k]; t += _n[k]; q++; } } int o = y * W + x; cov[o] = q / (float)(K * K); if (q > 0) { col[o] = s / q; nor[o] = t / q; } }
        for (int pass = 0; pass < 24; pass++)
        {
            var c2 = (Vector3[])col.Clone(); bool any = false; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int o = y * W + x; if (col[o] != default) continue; Vector3 s = default, t = default; int q = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int a = x + i, b = y + j; if (a < 0 || b < 0 || a >= W || b >= H) continue; int k = b * W + a; if (col[k] != default) { s += col[k]; t += nor[k]; q++; } } if (q > 0) { c2[o] = s / q; nor[o] = t / q; any = true; } }
            col = c2; if (!any) break;
        }
        for (int o = 0; o < W * H; o++) { var v = col[o]; c[o * 4] = B(Srgb(v.X)); c[o * 4 + 1] = B(Srgb(v.Y)); c[o * 4 + 2] = B(Srgb(v.Z)); c[o * 4 + 3] = B(cov[o]); var m = nor[o].LengthSquared() > .01f ? Vector3.Normalize(nor[o]) : Vector3.UnitZ; n[o * 4] = B(m.X * .5f + .5f); n[o * 4 + 1] = B(m.Y * .5f + .5f); n[o * 4 + 2] = B(m.Z * .5f + .5f); n[o * 4 + 3] = 255; }
        return (c, n); static byte B(float v) => (byte)(Math.Clamp(v, 0, 1) * 255 + .5f); static float Srgb(float v) => v <= .0031308f ? 12.92f * v : 1.055f * MathF.Pow(v, 1 / 2.4f) - .055f;
    }
}
