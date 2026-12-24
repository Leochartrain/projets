using System.Numerics;
namespace SousBois.Sim;

/// <summary>Le vent, identique à la fonction wind() de foret.gdshaderinc : sert à poser les oiseaux sur des branches qui bougent et à entendre une rafale venir.</summary>
public sealed class Wind(byte[] noise, int n)
{
    public Vector2 Dir = new(.86f, .51f); public float Force, T;
    /// <summary>Champ de rafales, 0-1 ; il se déplace de 6,5 m par seconde dans le sens du vent.</summary>
    public float Gust(float x, float z)
    {
        float u = (x - Dir.X * T * 6.5f) / 110, v = (z - Dir.Y * T * 6.5f) / 110; u = (u - MathF.Floor(u)) * n - .5f; v = (v - MathF.Floor(v)) * n - .5f; int i = (int)MathF.Floor(u), j = (int)MathF.Floor(v); float a = u - i, b = v - j; float P(int x, int y) => noise[((y % n + n) % n) * n + (x % n + n) % n] / 255f; return (P(i, j) * (1 - a) + P(i + 1, j) * a) * (1 - b) + (P(i, j + 1) * (1 - a) + P(i + 1, j + 1) * a) * b;
    }
    /// <summary>Force locale du vent, rafale comprise (0 à 1,75 fois la force moyenne).</summary>
    public float Local(float x, float z) => Force * (.25f + 1.5f * Relief.Smoothstep(.42f, .75f, Gust(x, z)));
    /// <summary>Balancement d'une herbe ou d'une fleur, identique à herbe.gdshaderinc. h : hauteur au-dessus de sa racine.</summary>
    public Vector3 Herb(Vector3 root, float h, float id) { float f = Force * (.35f + 1.4f * Relief.Smoothstep(.42f, .75f, Gust(root.X, root.Z))), k = h * h * f * (.9f + .9f * MathF.Sin(T * 2.6f + root.X * 1.3f + id * 6)) * .55f; return new(Dir.X * k + MathF.Sin(T * 4.3f + id * 40) * h * f * .035f, 0, Dir.Y * k + MathF.Cos(T * 3.7f + id * 31) * h * f * .035f); }
    public Vector3 At(Vector3 w, Vector3 root, float sway, float phase, float flutter)
    {
        float f = Local(root.X, root.Z), t = T, h = root.X * .13f + root.Z * .17f, slow = .55f + .45f * MathF.Sin(t * 1.25f + h) + .2f * MathF.Sin(t * 2.3f + h * 1.7f + phase * 2); var o = new Vector3(Dir.X, 0, Dir.Y) * (sway * .62f * f * slow) + new Vector3(-Dir.Y, 0, Dir.X) * (sway * .16f * f * MathF.Sin(t * 1.7f + h * 2));
        float b = f * flutter; o += new Vector3(MathF.Sin(t * 3.1f + phase * 40 + w.Y), MathF.Sin(t * 3.7f + phase * 53 + w.X * 1.3f) * .8f, MathF.Cos(t * 2.9f + phase * 31 + w.Z)) * (.035f * b);
        return o + new Vector3(MathF.Sin(t * 9 + w.X * 9 + phase * 91), MathF.Cos(t * 11 + w.Z * 8 + phase * 71), MathF.Sin(t * 8 + w.Y * 9)) * (.009f * b * Relief.Smoothstep(.3f, 1, f));
    }
}
