using System.Runtime.InteropServices;
using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Maillages, textures et matériaux d'une bête, chargés une fois.</summary>
public sealed class BeastSkin
{
    static readonly Dictionary<string, BeastSkin> All = []; public readonly BeastModel Model; public readonly ArrayMesh[] Mesh; public readonly ArrayMesh Fur; public readonly Skin Skin = new(); public readonly ShaderMaterial[] Mat; public readonly ShaderMaterial FurMat; static ImageTexture? _hair;
    const int Shells = 14; const float FurMax = .06f;
    public static BeastSkin Get(string n) => All.TryGetValue(n, out var s) ? s : All[n] = new(n);
    BeastSkin(string n)
    {
        Model = Grove.Beast(n); _hair ??= Hair(); for (int i = 0; i < Bone.Count; i++) Skin.AddBind(i, new Transform3D(Basis.Identity, -Model.Joint[i].G())); Mat = new ShaderMaterial[Model.Levels.Length]; Mesh = new ArrayMesh[Mat.Length];
        for (int k = 0; k < Mat.Length; k++) { var t = Gfx.Tex($"betes/{n}_{Math.Min(k, 2)}.png"); Mat[k] = Gfx.Mat("bete", ("tex_c", t), ("fur_max", FurMax)); Mesh[k] = Build(Model.Levels[k], Mat[k], 0); }
        FurMat = Gfx.Mat("bete_poil", ("tex_c", Gfx.Tex($"betes/{n}_0.png")), ("tex_hair", _hair), ("fur_max", FurMax), ("bristle", n switch { "laie" => .62f, "marcassin" => .35f, "cerf" => .5f, _ => .25f })); Fur = Build(Model.Levels[0], FurMat, Shells);
    }
    /// <summary>Brins de poil : points étirés, hauteur au hasard (rouge), teinte propre à chacun (vert).</summary>
    static ImageTexture Hair()
    {
        const int n = 256; var h = new float[n * n]; var c = new byte[n * n]; var r = new Random(4); for (int i = 0; i < 9000; i++) { int x = r.Next(n), y = r.Next(n), l = 2 + r.Next(3); float v = .25f + .75f * r.NextSingle(); byte tone = (byte)r.Next(256); for (int k = 0; k < l; k++) for (int a = -1; a <= 1; a++) { int q = (y + k) % n * n + (x + a + n) % n; float w = v * (1 - .35f * MathF.Abs(a)) * (1 - .12f * k); if (w > h[q]) { h[q] = w; c[q] = tone; } } }
        var b = new byte[n * n * 2]; for (int i = 0; i < h.Length; i++) { b[i * 2] = (byte)(h[i] * 255); b[i * 2 + 1] = c[i]; } var im = Image.CreateFromData(n, n, false, Image.Format.Rg8, b); im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im);
    }
    static ArrayMesh Build(BeastModel.Level l, ShaderMaterial mat, int shells)
    {
        int n = l.P.Length; var keep = shells == 0 ? l.I : l.I.Chunk(3).Where(t => t.Any(i => l.Flow[i].W > .0005f)).SelectMany(t => t).ToArray(); int c = Math.Max(1, shells); var P = new Vector3[n * c]; var N = new Vector3[n * c]; var U = new Vector2[n * c]; var T = new float[n * c * 4]; var C = new Color[n * c]; var B = new int[n * c * 4]; var W = new float[n * c * 4]; var I = new int[keep.Length * c];
        for (int s = 0; s < c; s++)
        {
            for (int i = 0; i < n; i++) { int o = s * n + i; P[o] = l.P[i].G(); N[o] = l.N[i].G(); U[o] = new(l.U[i].X, l.U[i].Y); var f = l.Flow[i]; T[o * 4] = f.X; T[o * 4 + 1] = f.Y; T[o * 4 + 2] = f.Z; T[o * 4 + 3] = 1; C[o] = new(l.Gloss[i], shells == 0 ? 0 : (s + 1f) / shells, MathF.Min(1, f.W / FurMax)); for (int k = 0; k < 4; k++) { B[o * 4 + k] = l.B[i * 4 + k]; W[o * 4 + k] = l.W[i * 4 + k]; } }
            for (int i = 0; i < keep.Length; i++) I[s * keep.Length + i] = keep[i] + s * n;
        }
        var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = P; a[(int)Godot.Mesh.ArrayType.Normal] = N; a[(int)Godot.Mesh.ArrayType.Tangent] = T; a[(int)Godot.Mesh.ArrayType.TexUV] = U; a[(int)Godot.Mesh.ArrayType.Color] = C; a[(int)Godot.Mesh.ArrayType.Bones] = B; a[(int)Godot.Mesh.ArrayType.Weights] = W; a[(int)Godot.Mesh.ArrayType.Index] = I; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a); m.SurfaceSetMaterial(0, mat); m.CustomAabb = new(new(-2, -1.5f, -2), new(4, 4, 4)); return m;
    }
}

/// <summary>Une bête à l'écran : squelette posé par la simulation, niveau de détail selon la distance.</summary>
public sealed class BeastView
{
    public readonly Node3D Node = new(); readonly Skeleton3D _sk = new(); readonly MeshInstance3D[] _mi; readonly MeshInstance3D _fur, _shadow; readonly BeastSkin _s; public readonly Quadruped Q; int _level = -1; public float Wet;
    public BeastView(Node parent, string skin, Quadruped q)
    {
        Q = q; _s = BeastSkin.Get(skin); parent.AddChild(Node); Node.AddChild(_sk); for (int i = 0; i < Bone.Count; i++) { _sk.AddBone($"o{i}"); _sk.SetBoneRest(i, new Transform3D(Basis.Identity, _s.Model.Joint[i].G())); }
        MeshInstance3D Mi(ArrayMesh m, GeometryInstance3D.ShadowCastingSetting sh) { var x = new MeshInstance3D { Mesh = m, Skin = _s.Skin, CastShadow = sh, GIMode = GeometryInstance3D.GIModeEnum.Disabled, Visible = false }; _sk.AddChild(x); x.Skeleton = new NodePath(".."); return x; }
        _mi = [.. _s.Mesh.Select(m => Mi(m, GeometryInstance3D.ShadowCastingSetting.Off))]; _fur = Mi(_s.Fur, GeometryInstance3D.ShadowCastingSetting.Off); _shadow = Mi(_s.Mesh[Math.Min(1, _s.Mesh.Length - 1)], GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
    }
    public void Sync(Vector3 cam, bool visible, float zoom = 1)
    {
        Node.Visible = visible; if (!visible) return; float z = Q.M.Scale; var o = Q.Pos[Bone.Loin].G(); Node.Position = o; if (z != 1) Node.Scale = Vector3.One * z; float d = o.DistanceTo(cam); for (int i = 0; i < Bone.Count; i++) { var r = Q.Rot[i]; _sk.SetBonePosePosition(i, (Q.Pos[i].G() - o) / z); _sk.SetBonePoseRotation(i, new Quaternion(r.X, r.Y, r.Z, r.W)); }
        float near = d / MathF.Max(1, zoom); float puff = 1 + Q.Puff; _sk.SetBonePoseScale(Bone.Loin, new(puff, 1 + Q.Puff * .5f, 1)); float k = Q.Leg / .7f; int l = near < 16 * k + 4 ? 0 : near < 45 * k + 6 ? 1 : 2; l = Math.Min(l, _mi.Length - 1); if (l != _level) { _level = l; for (int i = 0; i < _mi.Length; i++) _mi[i].Visible = i == l; } _fur.Visible = near < 9 * k + 3; _shadow.Visible = d < 42;
        if (l == 0) { _mi[0].SetInstanceShaderParameter("blink", Q.Blink); _mi[0].SetInstanceShaderParameter("wet", Wet); _fur.SetInstanceShaderParameter("wet", Wet); }
    }
}
