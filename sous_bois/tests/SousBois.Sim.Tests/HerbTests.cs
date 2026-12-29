using System.Numerics;
using SousBois.Sim;
using Xunit;

/// <summary>Les petites plantes, vues à portée de main.</summary>
public class HerbTests
{
    static Foliage Leaf(string n) => Foliage.Read(File.ReadAllText(Path.Combine(Site.Root, "game", "assets", "feuilles", n + ".json")));
    static bool Hand(Herb k) => k is Herb.Bluebell or Herb.Anemone or Herb.Stitchwort or Herb.Lily or Herb.Sorrel or Herb.Mushroom;
    public static TheoryData<Herb> All { get { var d = new TheoryData<Herb>(); foreach (var k in Enum.GetValues<Herb>()) d.Add(k); return d; } }

    /// <summary>Un triangle tourné à l'inverse de ses normales est éclairé par l'intérieur : la tige prend un voile gris à l'ombre.</summary>
    [Theory, MemberData(nameof(All))] public void Les_faces_regardent_dehors(Herb k)
    {
        for (int lod = Hand(k) ? -1 : 0; lod <= 2; lod++)
        {
            var m = HerbMesh.Make(k, 1, lod, Leaf); int bad = 0; for (int t = 0; t < m.I.Count; t += 3) { int a = m.I[t], b = m.I[t + 1], c = m.I[t + 2]; if (Vector3.Dot(Vector3.Cross(m.P[c] - m.P[a], m.P[b] - m.P[a]), m.N[a] + m.N[b] + m.N[c]) < -1e-12f) bad++; }
            Assert.True(bad == 0, $"{k}, niveau {lod} : {bad} triangles sur {m.Triangles} regardent dedans");
        }
    }
    /// <summary>Quand on s'approche, la plante gagne des détails mais garde sa forme : même hauteur, même étendue.</summary>
    [Theory, InlineData(Herb.Bluebell), InlineData(Herb.Anemone), InlineData(Herb.Stitchwort), InlineData(Herb.Lily), InlineData(Herb.Sorrel), InlineData(Herb.Mushroom)] public void La_plante_garde_sa_forme_en_s_approchant(Herb k)
    {
        for (int v = 0; v < 6; v++)
        {
            var (a, b) = (Box(HerbMesh.Make(k, v, -1, Leaf)), Box(HerbMesh.Make(k, v, 0, Leaf))); for (int i = 0; i < 3; i++) Assert.True(MathF.Abs(a.Lo[i] - b.Lo[i]) < .03f && MathF.Abs(a.Hi[i] - b.Hi[i]) < .03f, $"{k} {v} : boîte {a} de près, {b} un peu plus loin");
        }
        static (Vector3 Lo, Vector3 Hi) Box(MeshData m) { var (lo, hi) = (new Vector3(9), new Vector3(-9)); foreach (var p in m.P) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } return (lo, hi); }
    }
}
