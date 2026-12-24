using System.Numerics; using System.Runtime.InteropServices;
namespace SousBois.Sim;

/// <summary>Bête préparée par tools/blender/betes.py : maillages allégés, os et poids. Elle regarde -Z, en mètres.</summary>
public sealed class BeastModel
{
    public sealed class Level { public Vector3[] P = [], N = []; public Vector2[] U = []; public Vector4[] Flow = []; public float[] Gloss = [], W = []; public int[] B = [], I = []; }
    /// <summary>Articulation de départ et bout de chaque os, au repos.</summary>
    public readonly Vector3[] Joint, Tip; public readonly int[] Parent; public readonly Level[] Levels;
    /// <summary>Taille par rapport au fichier : les maillages restent communs, l'affichage les met à l'échelle.</summary>
    public readonly float Scale = 1;
    public BeastModel(BeastModel m, float s) { Levels = m.Levels; Parent = m.Parent; Scale = m.Scale * s; Joint = [.. m.Joint.Select(p => p * s)]; Tip = [.. m.Tip.Select(p => p * s)]; }
    public BeastModel(byte[] b)
    {
        if (System.Text.Encoding.ASCII.GetString(b, 0, 4) != "BET3") throw new InvalidDataException("bête inconnue"); int o = 4; int I() { int v = BitConverter.ToInt32(b, o); o += 4; return v; }
        T[] A<T>(int n) where T : struct { int l = n * Marshal.SizeOf<T>(); var r = MemoryMarshal.Cast<byte, T>(b.AsSpan(o, l)).ToArray(); o += l; return r; }
        Levels = new Level[I()]; int nb = I(); Joint = A<Vector3>(nb); Tip = A<Vector3>(nb); Parent = A<int>(nb);
        for (int k = 0; k < Levels.Length; k++) { int n = I(), i = I(); Levels[k] = new() { P = A<Vector3>(n), N = A<Vector3>(n), U = A<Vector2>(n), Flow = A<Vector4>(n), Gloss = A<float>(n), B = A<int>(n * 4), W = A<float>(n * 4), I = A<int>(i) }; }
    }
}

/// <summary>Os communs à tous les mammifères, dans l'ordre du fichier.</summary>
public static class Bone
{
    public const int Pelvis = 0, Loin = 1, Chest = 2, Neck1 = 3, Neck2 = 4, Head = 5, Jaw = 6, EarR = 7, EarL = 8, Tail1 = 9, Tail2 = 10, Tail3 = 11, FrontR = 12, FrontL = 17, HindR = 22, HindL = 27, Count = 32;
    /// <summary>Premier os de la patte k : avant droite, avant gauche, arrière droite, arrière gauche.</summary>
    public static int Leg(int k) => 12 + 5 * k;
}
