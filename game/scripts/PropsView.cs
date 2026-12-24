using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Bois mort, souches, pierres et touffes numérisées ; ruisseau ; brume.</summary>
public sealed class PropsView
{
    readonly Props _p; readonly Batch[][][] _b; readonly float[] _d; readonly List<(ShaderMaterial M, string File)> _plants = [];
    public PropsView(Node3D root, Props p)
    {
        _p = p; _b = new Batch[Props.Kinds.Length][][];
        for (int k = 0; k < Props.Kinds.Length; k++)
        {
            var q = Props.Kinds[k]; var (m, near, far) = Part(q.File, k); if (q.Plant) _plants.Add((m, q.File)); _b[k] = [.. near.Select((x, v) => new Batch[] { new(root, x, false, q.Shadow), new(root, far[v], false, q.Shadow && q.Far > 60) })];
        }
        _d = new float[p.Items.Count * 16]; for (int i = 0; i < p.Items.Count; i++) { var t = p.Items[i]; var b = new Basis(new Quaternion(t.Q.X, t.Q.Y, t.Q.Z, t.Q.W)).Scaled(Vector3.One * t.Scale); float[] f = [b.X.X, b.Y.X, b.Z.X, t.X, b.X.Y, b.Y.Y, b.Z.Y, t.Y, b.X.Z, b.Y.Z, b.Z.Z, t.Z, Noise.Rnd(i, 1), Noise.Rnd(i, 2), t.Scale, 0]; f.CopyTo(_d, i * 16); }
    }
    /// <summary>Construit d'avance les maillages, qui ne dépendent ni du lieu ni de la saison.</summary>
    public static void Warm() { for (int k = 0; k < Props.Kinds.Length; k++) Part(Props.Kinds[k].File, k); }
    static (ShaderMaterial, ArrayMesh[], ArrayMesh[]) Part(string file, int k) => Gfx.Keep("objet " + file, () =>
    {
        var q = Props.Kinds[k]; var moss = Gfx.Tex("ecorces/mousse_c.webp"); var mesh = Props.Read(Gfx.Bytes($"assets/objets/{q.File}.bin")); var c = Gfx.Tex($"objets/{q.File}_c.webp"); var n = Gfx.Tex($"objets/{q.File}_n.webp"); ShaderMaterial m;
            if (q.Plant) { m = Gfx.Mat("touffe", ("tex_c", c), ("tex_n", n), ("last", q.Far), ("thin", q.File == "moss_01" ? .25f : .8f), ("tint", q.File switch { "grass_medium_01" or "grass_medium_02" => new Vector3(.85f, .92f, .70f), "moss_01" => new(.75f, .72f, .60f), _ => new(.85f, .88f, .78f) })); }
            else m = Gfx.Mat("objet", ("tex_c", c), ("tex_n", n), ("moss_c", moss), ("base_rough", q.File is "stone_01" or "rock_moss_set_01" or "rock_moss_set_02" ? .62f : .82f), ("mossy", q.File switch { "bark_debris_01" => .15f, "dry_branches_medium_01" => .3f, "rock_moss_set_01" or "rock_moss_set_02" => .25f, "stone_01" => .4f, _ => .75f }), ("tint", q.File switch { "stone_01" => new Vector3(.62f, .56f, .47f), "rock_moss_set_01" or "rock_moss_set_02" => new(.70f, .64f, .55f), _ => new(.92f, .90f, .86f) }));
            var all = Enumerable.Range(0, Math.Min(q.Variants, mesh.Count / 2)); return (m, all.Select(v => Gfx.Mesh(mesh[$"{v}_0"], m)).ToArray(), all.Select(v => Gfx.Mesh(mesh[$"{v}_1"], m)).ToArray());
    });
    public void SetSeason(Season s) { foreach (var (m, f) in _plants) { bool ever = f is "moss_01" or "periwinkle_plant"; m.SetShaderParameter("presence", ever ? 1.1f : s switch { Season.Spring => 1.1f, Season.Summer => f == "celandine_01" ? .1f : 1.1f, Season.Autumn => f == "celandine_01" ? 0 : .7f, _ => f.StartsWith("grass") ? .5f : .05f }); m.SetShaderParameter("dry", ever ? 0f : s switch { Season.Autumn => .55f, Season.Winter => .85f, _ => 0f }); } }
    public void Update(in View v)
    {
        foreach (var k in _b) foreach (var q in k) foreach (var b in q) b.Begin(); for (int i = 0; i < _p.Items.Count; i++)
        {
            var t = _p.Items[i]; var q = Props.Kinds[t.Kind]; float dx = t.X - v.P.X, dz = t.Z - v.P.Z, d = dx * dx + dz * dz; if (d > q.Far * q.Far || !v.Column(new(t.X, t.Y - .3f, t.Z), 1.2f, t.Radius + .7f)) continue; var b = _b[t.Kind]; b[t.Variant % b.Length][d < q.Near * q.Near ? 0 : 1].Add(_d.AsSpan(i * 16, 16), i);
        }
        foreach (var k in _b) foreach (var q in k) foreach (var b in q) b.End();
    }

    /// <summary>Ruban d'eau posé dans le lit ; la berge le coupe là où elle monte. En tronçons : quand aucun n'est en vue à moins de 34 m, la carte graphique ne recopie pas l'écran pour rien.</summary>
    public static Node3D Stream(Relief r)
    {
        var root = new Node3D(); const float near = 34; var mat = Gfx.Mat("eau"); var far = Gfx.Mat("eau_loin"); void Cut(MeshData q)
        {
            if (q.I.Count == 0) return; foreach (var (m, a, b) in new[] { (mat, 0f, near), (far, near, 80f) }) root.AddChild(new MeshInstance3D { Mesh = Gfx.Mesh(q, m), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeBegin = a, VisibilityRangeEnd = b });
        }
        var m = new MeshData(); float s = 0; const int w = 6; for (int k = 0; k < r.StreamLine.Length; k++)
        {
            var p = r.StreamLine[k]; var a = r.StreamLine[Math.Max(0, k - 2)]; var b = r.StreamLine[Math.Min(r.StreamLine.Length - 1, k + 2)]; var d = System.Numerics.Vector2.Normalize(b - a); if (k > 0) s += System.Numerics.Vector2.Distance(p, r.StreamLine[k - 1]); float drop = Math.Clamp((r.StreamBed[Math.Max(0, k - 3)] - r.StreamBed[Math.Min(r.StreamBed.Length - 1, k + 3)]) / 6 * 11, 0, 1) * Relief.Smoothstep(.50f, .72f, Noise.Fbm(s * .16f, 7.3f, 2, 61));   // des passages rapides entre de petites mares calmes

            for (int i = 0; i <= w; i++) { float x = (i / (float)w - .5f) * 3.6f; m.Add(new(p.X - d.Y * x, r.Water(k), p.Y + d.X * x), new(0, 1, 0), new(1, 0, 0, 1), new(x, s), new(.06f + .94f * drop, d.X * .5f + .5f, d.Y * .5f + .5f, 1)); }
            if (k > 0) for (int i = 0; i < w; i++) { int q = m.P.Count - (w + 1) + i, o = q - (w + 1); m.Tri(o, o + 1, q); m.Tri(o + 1, q + 1, q); }
            if (k % 14 == 13 && k < r.StreamLine.Length - 1) { var old = m; Cut(m); m = new(); for (int i = old.P.Count - (w + 1); i < old.P.Count; i++) m.Add(old.P[i], old.N[i], old.T[i], old.U[i], old.C[i]); }
        }
        Cut(m); return root;
    }
}
