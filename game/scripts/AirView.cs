using Godot;
using SousBois.Sim;
using V2 = System.Numerics.Vector2; using V3 = System.Numerics.Vector3;
namespace SousBois;

/// <summary>Ce qui flotte dans l'air selon la saison : pollens et poussières dans les rayons, moucherons qui dansent, feuilles d'automne, neige fine.</summary>
public sealed class AirView
{
    readonly Node3D _root; static QuadMesh Quad(Material m) => new() { Size = new(1, 1), Material = m };
    public AirView(Node3D root, Relief r, Cover c, Season s)
    {
        _root = root; if (s != Season.Winter) Cloud(2600, Gfx.Mat("air_poussiere", ("body", .0f), ("size", s == Season.Autumn ? .0013f : .0017f), ("tone", s == Season.Spring ? new Vector3(1, .98f, .86f) : new Vector3(1, .97f, .90f))));
        else { Cloud(15000, Gfx.Mat("air_neige", ("box", 16f), ("size", .0038f), ("fall", new Vector3(0, -.74f, 0)), ("carry", 1.1f), ("body", .95f), ("tone", new Vector3(.95f, .97f, 1)))); }
        if (s == Season.Autumn) Leaves(420, .062f, new(1.9f, 1.35f, .42f), new(1.35f, .72f, .26f), 1); else if (s == Season.Spring) Leaves(70, .016f, new(.62f, .42f, .26f), new(.85f, .52f, .30f), .8f); /* écailles des bourgeons de hêtre */ else if (s == Season.Summer) Leaves(14, .055f, new(1.4f, 1.2f, .45f), new(1.1f, .8f, .35f), 1);
        if (s != Season.Winter) Midges(r, c);
    }
    void Cloud(int n, ShaderMaterial m) => Add(n, Quad(m), new(new(-600, -100, -600), new(1200, 250, 1200)), 0);
    MultiMeshInstance3D Add(int n, Mesh mesh, Aabb box, float far) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = n }; for (int i = 0; i < n; i++) mm.SetInstanceTransform(i, Transform3D.Identity); var node = new MultiMeshInstance3D { Multimesh = mm, CustomAabb = box, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = far }; _root.AddChild(node); return node; }
    void Leaves(int n, float size, Vector3 a, Vector3 b, float heavy)
    {
        var m = new MeshData(); for (int i = 0; i <= 3; i++) for (int j = 0; j <= 1; j++) { float x = i / 3f - .5f, z = j - .5f; m.Add(new(x * .62f, x * x * .5f, z), V3.Normalize(new(-x, 1, 0)), new(1, 0, 0, 1), new(i / 3f, j), new(1, 1, 1, 1)); } for (int i = 0; i < 3; i++) { int k = i * 2; m.Tri(k, k + 1, k + 2); m.Tri(k + 2, k + 1, k + 3); }
        Add(n, Gfx.Mesh(m, Gfx.Mat("air_feuille", ("tex_c", Gfx.Tex("feuilles/morte_feuille_c.png")), ("size", size), ("tone_a", a), ("tone_b", b), ("heavy", heavy))), new(new(-600, -100, -600), new(1200, 250, 1200)), 0);
    }
    /// <summary>Essaims de moucherons : au-dessus des endroits ensoleillés et humides, à hauteur d'homme, toujours aux mêmes places.</summary>
    void Midges(Relief r, Cover c)
    {
        var rnd = new Random(404); var at = new List<V3>(); for (int i = 0; i < 3000 && at.Count < 18; i++)
        {
            var (p, d) = r.OnTrail((float)rnd.NextDouble() * r.TrailLength); float o = 2.5f + 11 * (float)rnd.NextDouble(); if (rnd.Next(2) == 0) o = -o; p += new V2(-d.Y, d.X) * o; var q = new V3(p.X, r.Height(p.X, p.Y) + 1.5f + .9f * (float)rnd.NextDouble(), p.Y);
            float wet = Relief.Smoothstep(40, 4, r.StreamAt(p.X, p.Y)); if (c.SunAt(q) < .42f - .14f * wet || at.Any(x => V3.Distance(x, q) < 24)) continue; at.Add(q);
        }
        foreach (var q in at) { var n = Add(46, Quad(Gfx.Mat("air_moucheron", ("center", q.G()), ("size", .0024f), ("body", .035f), ("tone", new Vector3(.75f, .70f, .62f)))), new(new(-1.4f, -1.2f, -1.4f), new(2.8f, 2.4f, 2.8f)), 22); n.Position = Vector3.Zero; n.CustomAabb = new(q.G() - new Vector3(1.4f, 1.2f, 1.4f), new(2.8f, 2.4f, 2.8f)); }
        GD.Print($"AIR {at.Count} essaims de moucherons");
    }
}
