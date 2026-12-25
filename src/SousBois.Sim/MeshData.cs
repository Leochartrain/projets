using System.Numerics;
namespace SousBois.Sim;

/// <summary>Maillage en mémoire, indépendant du moteur. Couleur : r balancement, g phase, b frémissement, a ombre propre.</summary>
public sealed class MeshData
{
    public readonly List<Vector3> P = []; public readonly List<Vector3> N = []; public readonly List<Vector4> T = []; public readonly List<Vector2> U = []; public readonly List<Vector2> U2 = []; public readonly List<Vector4> C = []; public readonly List<int> I = []; /// <summary>Décalage de chaque sommet par rapport à son point d'attache (cartes et herbes).</summary>
    public readonly List<Vector3> O = [];
    public int Add(Vector3 p, Vector3 n, Vector4 t, Vector2 u, Vector4 c, Vector2 u2 = default) { P.Add(p); N.Add(n); T.Add(t); U.Add(u); C.Add(c); U2.Add(u2); return P.Count - 1; }
    public void Tri(int a, int b, int c) { I.Add(a); I.Add(b); I.Add(c); }
    public int Triangles => I.Count / 3;
    /// <summary>Tourne chaque triangle du côté de ses normales. Godot affiche dans le sens horaire et retourne la normale des faces vues de dos : un triangle à l'envers serait éclairé par l'intérieur.</summary>
    public MeshData Face() { for (int t = 0; t < I.Count; t += 3) { int a = I[t], b = I[t + 1], c = I[t + 2]; if (Vector3.Dot(Vector3.Cross(P[c] - P[a], P[b] - P[a]), N[a] + N[b] + N[c]) < 0) (I[t + 1], I[t + 2]) = (c, b); } return this; }

    /// <summary>Tube le long d'une ligne. shape : rayon selon l'anneau et l'angle ; bend : place définitive d'un sommet (anneau, rang, rayon unitaire, place prévue).</summary>
    public void Tube(IReadOnlyList<Vector3> pts, Func<int, float> radius, int sides, float texW, float texH, Func<int, Vector4> color, Func<int, float, float>? shape = null, Func<int, Vector2>? uv2 = null, float v0 = 0, Func<int, int, Vector3, Vector3, Vector3>? bend = null)
    {
        int n = pts.Count; if (n < 2) return; float r0 = MathF.Max(radius(0), radius(Math.Min(1, n - 1))); int rep = Math.Max(1, (int)MathF.Round(2 * MathF.PI * r0 / texW)); float v = v0; int first = P.Count;
        var dir = Vector3.Normalize(pts[1] - pts[0]); var side = Vector3.Normalize(Vector3.Cross(dir, MathF.Abs(dir.Y) > .9f ? Vector3.UnitX : Vector3.UnitY));
        for (int i = 0; i < n; i++)
        {
            var d = Vector3.Normalize(pts[Math.Min(n - 1, i + 1)] - pts[Math.Max(0, i - 1)]); side = Vector3.Normalize(side - d * Vector3.Dot(side, d)); var up = Vector3.Cross(side, d);
            if (i > 0) v += Vector3.Distance(pts[i], pts[i - 1]) / texH * (texW * rep / MathF.Max(2 * MathF.PI * r0, .01f)); float r = radius(i); var col = color(i); var w = uv2?.Invoke(i) ?? default;
            for (int k = 0; k <= sides; k++)
            {
                float a = k * 2 * MathF.PI / sides; var o = side * MathF.Cos(a) + up * MathF.Sin(a); float q = shape?.Invoke(i, a) ?? 1;
                var at = pts[i] + o * r * q; Add(bend?.Invoke(i, k % sides, o, at) ?? at, o, new Vector4(-side * MathF.Sin(a) + up * MathF.Cos(a), -1), new(k * rep / (float)sides, v), col, w);
            }
            if (i == 0) continue; int b = P.Count - (sides + 1), c = b - (sides + 1);
            for (int k = 0; k < sides; k++) { Tri(c + k, c + k + 1, b + k); Tri(b + k, c + k + 1, b + k + 1); }
        }
        if (shape != null || bend != null) Smooth(first, n, sides);
    }

    /// <summary>Normales recalculées quand la section n'est pas ronde (racines, cannelures).</summary>
    void Smooth(int f, int rings, int sides)
    {
        int w = sides + 1;
        for (int i = 0; i < rings; i++) for (int k = 0; k <= sides; k++)
            {
                var a = P[f + Math.Min(rings - 1, i + 1) * w + k] - P[f + Math.Max(0, i - 1) * w + k]; int k0 = k == 0 ? sides - 1 : k - 1, k1 = k == sides ? 1 : k + 1; var b = P[f + i * w + k1] - P[f + i * w + k0];
                var n = Vector3.Cross(b, a); if (n.LengthSquared() > 1e-12f) { n = Vector3.Normalize(n); if (Vector3.Dot(n, N[f + i * w + k]) < 0) n = -n; N[f + i * w + k] = n; }
            }
    }
}
