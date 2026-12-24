using System.Numerics; using System.Runtime.InteropServices;
namespace SousBois.Sim;

/// <summary>Oiseau préparé par tools/blender/oiseaux.py : corps à trois niveaux, aile ouverte, points d'articulation. Il regarde -Z, en mètres, pattes en y = 0.</summary>
public sealed class BirdModel
{
    public sealed class Level { public Vector3[] P = [], N = []; public Vector2[] U = []; public Vector4[] C = []; public float[] W = []; public int[] I = []; }
    public sealed class WingMesh { public Vector3[] P = [], N = []; public Vector4[] T = [], Top = [], Under = []; public int[] I = []; }
    public readonly Vector3 Neck, Gape, Tail, Hip, Shoulder, Head, Bill; public readonly Level[] Levels; public readonly WingMesh Wing;
    public BirdModel(byte[] b)
    {
        if (System.Text.Encoding.ASCII.GetString(b, 0, 4) != "OIS1") throw new InvalidDataException("oiseau inconnu"); int o = 4; int I() { int v = BitConverter.ToInt32(b, o); o += 4; return v; }
        T[] A<T>(int n) where T : struct { int l = n * Marshal.SizeOf<T>(); var r = MemoryMarshal.Cast<byte, T>(b.AsSpan(o, l)).ToArray(); o += l; return r; }
        Levels = new Level[I()]; var p = A<Vector3>(7); (Neck, Gape, Tail, Hip, Shoulder, Head, Bill) = (p[0], p[1], p[2], p[3], p[4], p[5], p[6]);
        for (int k = 0; k < Levels.Length; k++) { int n = I(), i = I(); Levels[k] = new() { P = A<Vector3>(n), N = A<Vector3>(n), U = A<Vector2>(n), C = A<Vector4>(n), W = A<float>(n * 8), I = A<int>(i) }; }
        { int n = I(), i = I(); Wing = new() { P = A<Vector3>(n), N = A<Vector3>(n), T = A<Vector4>(n), Top = A<Vector4>(n), Under = A<Vector4>(n), I = A<int>(i) }; }
        var l = Levels[0]; for (int i = 0; i < l.P.Length; i++) if (l.W[i * 8 + 2] > .5f && l.P[i].Z > TailTip.Z) TailTip = l.P[i]; Fit(.44f);
    }

    // ---- accroché à une écorce : pattes fléchies, la queue sert d'appui et le bec atteint le bois. Hauteurs comptées depuis l'écorce.
    /// <summary>Bout de la queue au repos ; tangage du corps pour que le bec, tête basculée de Blow, touche le bois.</summary>
    public readonly Vector3 TailTip; public float Strike { get; private set; } public const float Blow = -1.05f, Lean = -.34f; float _cling; public float Flex => Hip.Y * _cling;
    /// <summary>Flexion des pattes sur l'écorce, en part de leur hauteur : le pic se tient à distance, le grimpereau s'aplatit.</summary>
    public void Fit(float cling) { if (_cling == cling) return; _cling = cling; float lo = -.95f, hi = .1f; for (int k = 0; k < 24; k++) { float m = (lo + hi) / 2; if (BillAt(m, Blow).Y > -.002f) hi = m; else lo = m; } Strike = hi; }
    static Vector3 Rx(Vector3 v, float a) { float c = MathF.Cos(a), s = MathF.Sin(a); return new(v.X, v.Y * c - v.Z * s, v.Y * s + v.Z * c); }
    /// <summary>Pointe du bec dans le repère de l'oiseau, avec les mêmes rotations que le shader.</summary>
    public Vector3 BillAt(float pitch, float head) => Hip + Rx(Neck + Rx(Bill - Neck, head) - Hip, pitch) - Vector3.UnitY * Flex;
    /// <summary>Tangage de la queue qui pose son bout sur l'écorce.</summary>
    public float Prop(float pitch, float flex) { var d = TailTip - Tail; float r = MathF.Sqrt(d.Y * d.Y + d.Z * d.Z), y = .002f - (Hip.Y - flex + Rx(Tail - Hip, pitch).Y); return Math.Clamp(pitch - MathF.Atan2(d.Y, d.Z) + MathF.Asin(Math.Clamp(y / r, -1, 1)), -.9f, .7f); }
}
