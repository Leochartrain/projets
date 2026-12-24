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
    }
}
