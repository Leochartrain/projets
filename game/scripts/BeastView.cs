using System.Runtime.InteropServices;
using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Maillages, textures et matériaux d'une bête, chargés une fois.</summary>
public sealed class BeastSkin
{
    static readonly Dictionary<string, BeastSkin> All = []; public readonly BeastModel Model; public readonly ArrayMesh[] Mesh; public readonly ArrayMesh Fur; public readonly Skin Skin = new(); public readonly ShaderMaterial[] Mat; public readonly ShaderMaterial FurMat; static ImageTexture? _hair, _lock; /* longs poils de la queue et des oreilles, pour les écureuils */ public readonly ArrayMesh? Plume;
    const int Shells = 14; const float FurMax = .06f;
    public static BeastSkin Get(string n) => All.TryGetValue(n, out var s) ? s : All[n] = new(n);
    BeastSkin(string n)
    {
        Model = Grove.Beast(n); _hair ??= Hair(); for (int i = 0; i < Bone.Count; i++) Skin.AddBind(i, new Transform3D(Basis.Identity, -Model.Joint[i].G())); Mat = new ShaderMaterial[Model.Levels.Length]; Mesh = new ArrayMesh[Mat.Length];
        for (int k = 0; k < Mat.Length; k++) { var t = Gfx.Tex($"betes/{n}_{Math.Min(k, 2)}.png"); Mat[k] = Gfx.Mat("bete", ("tex_c", t), ("fur_max", FurMax)); Mesh[k] = Build(Model.Levels[k], Mat[k], 0); }
        FurMat = Gfx.Mat("bete_poil", ("tex_c", Gfx.Tex($"betes/{n}_0.png")), ("tex_hair", _hair), ("fur_max", FurMax), ("bristle", n switch { "laie" => .62f, "marcassin" => .35f, "cerf" => .5f, _ => .25f })); Fur = Build(Model.Levels[0], FurMat, Shells); if (n.StartsWith("ecureuil")) Plume = Locks(n);
    }
    /// <summary>Brins de poil : points étirés, hauteur au hasard (rouge), teinte propre à chacun (vert).</summary>
    static ImageTexture Hair()
    {
        const int n = 256; var h = new float[n * n]; var c = new byte[n * n]; var r = new Random(4); for (int i = 0; i < 9000; i++) { int x = r.Next(n), y = r.Next(n), l = 2 + r.Next(3); float v = .25f + .75f * r.NextSingle(); byte tone = (byte)r.Next(256); for (int k = 0; k < l; k++) for (int a = -1; a <= 1; a++) { int q = (y + k) % n * n + (x + a + n) % n; float w = v * (1 - .35f * MathF.Abs(a)) * (1 - .12f * k); if (w > h[q]) { h[q] = w; c[q] = tone; } } }
        var b = new byte[n * n * 2]; for (int i = 0; i < h.Length; i++) { b[i * 2] = (byte)(h[i] * 255); b[i * 2 + 1] = c[i]; } var im = Image.CreateFromData(n, n, false, Image.Format.Rg8, b); im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im);
    }
    /// <summary>Mèche : une trentaine de longs poils couchés de bas en haut, inégaux, un peu ondulés (rouge : présence ; vert : teinte de chacun).</summary>
    static ImageTexture Lock()
    {
        const int w = 256, h = 256; var a = new float[w * h]; var c = new byte[w * h]; var r = new Random(9); for (int i = 0; i < 84; i++)
        {
            float x0 = r.NextSingle() * w, end = .26f + .74f * r.NextSingle(), wave = (r.NextSingle() - .5f) * 16, ph = r.NextSingle() * 6, lean = (r.NextSingle() - .5f) * 34, fat = 1.1f + 1.4f * r.NextSingle(); byte tone = (byte)r.Next(256);
            for (int y = 0; y < h * end; y++) { float t = y / (h * end), x = x0 + wave * MathF.Sin(t * 3 + ph) + lean * t * t, half = fat * (1 - .80f * t); for (int k = (int)(x - half - 1); k <= x + half + 1; k++) { float v = Math.Clamp(half + .5f - MathF.Abs(k - x), 0, 1); int q = y * w + ((k % w) + w) % w; if (v > a[q]) { a[q] = v; c[q] = tone; } } }
        }
        var b = new byte[w * h * 2]; for (int i = 0; i < a.Length; i++) { b[i * 2] = (byte)(a[i] * 255); b[i * 2 + 1] = c[i]; } var im = Image.CreateFromData(w, h, false, Image.Format.Rg8, b); im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im);
    }
    /// <summary>Panache : des mèches couchées vers la pointe, longues sur les côtés et courtes dessus, puis les pinceaux d'oreilles en hiver.</summary>
    ArrayMesh Locks(string skin)
    {
        var P = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var C = new List<Color>(); var B = new List<int>(); var W = new List<float>(); var I = new List<int>(); var r = new Random(17); float R(float a, float b) => a + (b - a) * r.NextSingle(); bool cold = skin == "ecureuil_hiver", kit = skin == "ecureuillon"; float size = kit ? .58f : cold ? 1.08f : .92f; var j = Model.Joint;
        void Strip(Vector3 root, Vector3 d0, Vector3 d1, Vector3 side, Vector3 n, float len, float w0, float w1, int bone, int bone2, float mix)
        {
            const int seg = 4; float u0 = r.NextSingle(), span = R(.16f, .30f); int b = P.Count; var p = root; for (int k = 0; k <= seg; k++) { float t = k / (float)seg; if (k > 0) p += d0.Lerp(d1, t - .5f / seg).Normalized() * (len / seg); float half = Mathf.Lerp(w0, w1, MathF.Sqrt(t)) / 2; for (int s = -1; s <= 1; s += 2) { P.Add(p + side * (half * s)); N.Add((n + side * (s * .45f) + d1 * .15f).Normalized()); U.Add(new(u0 + span * (s + 1) / 2, t)); C.Add(new(0, t, r.NextSingle())); B.AddRange([bone, bone2, 0, 0]); W.AddRange([1 - mix, mix, 0, 0]); } if (k > 0) { int q = b + k * 2; I.AddRange([q - 2, q - 1, q, q - 1, q + 1, q]); } }
        }
        Vector3[] ax = [j[Bone.Tail1].G(), j[Bone.Tail2].G(), j[Bone.Tail3].G(), Model.Tip[Bone.Tail3].G()]; float[] cut = [0, .30f, .64f, 1]; const int rings = 74, spokes = 9; for (int i = 0; i < rings; i++) for (int k = 0; k < spokes; k++)
        {
            float s = Math.Clamp((i + r.NextSingle()) / rings, 0, .995f); int g = s < .30f ? 0 : s < .64f ? 1 : 2; float f = (s - cut[g]) / (cut[g + 1] - cut[g]); var at = ax[g].Lerp(ax[g + 1], f); var d = (ax[g + 1] - ax[g]).Normalized(); var x = d.Cross(Vector3.Up).Normalized(); var y = x.Cross(d); float a = k < 6 ? (k % 2) * MathF.PI + R(-.55f, .55f) : R(0, MathF.Tau); var o = x * MathF.Cos(a) + y * MathF.Sin(a); float flat = MathF.Abs(MathF.Cos(a));
            float len = size * R(.80f, 1.15f) * (.018f + .034f * Relief.Smoothstep(.02f, .40f, s)) * (.50f + .50f * flat), open = Mathf.Lerp(1.15f, .30f, MathF.Pow(s, 1.6f)); var d0 = d * MathF.Cos(open) + o * MathF.Sin(open); var d1 = (d0 * .55f + d * .85f).Normalized(); var side = d0.Cross(o).LengthSquared() > .01f ? d0.Cross(o).Normalized() : y; side = (side + o * R(-.5f, .5f)).Normalized(); side = (side - d0 * side.Dot(d0)).Normalized();
            float soft = .16f, mix = g < 2 && f > 1 - soft ? (f - 1 + soft) / (2 * soft) : 0; int b1 = Bone.Tail1 + g, b2 = Math.Min(Bone.Tail3, b1 + 1); if (g > 0 && f < soft) { mix = .5f - f / (2 * soft); b2 = b1 - 1; } Strip(at + o * (.0035f * size), d0, d1, side, (o * .8f + y * .45f).Normalized(), len, .0055f * size, .0125f * size, b1, b2, mix);
        }
        if (cold) foreach (int e in new[] { Bone.EarR, Bone.EarL }) { var t = Model.Tip[e].G(); var up = (t - j[e].G()).Normalized(); up = (up + Vector3.Up * .8f).Normalized(); var back = Vector3.Back; for (int k = 0; k < 26; k++) { var o = new Vector3(R(-1, 1), R(-.2f, .2f), R(-1, 1)).Normalized(); var d0 = (up + o * R(0, .22f)).Normalized(); var d1 = (up + o * R(.05f, .42f) + back * .16f).Normalized(); var side = d0.Cross(o).Normalized(); Strip(t - up * R(.002f, .013f) + o * R(0, .0022f), d0, d1, side, (o + up * .2f).Normalized(), R(.026f, .042f), .0032f, .0085f, e, e, 0); } }
        var a0 = new Godot.Collections.Array(); a0.Resize((int)Godot.Mesh.ArrayType.Max); a0[(int)Godot.Mesh.ArrayType.Vertex] = P.ToArray(); a0[(int)Godot.Mesh.ArrayType.Normal] = N.ToArray(); a0[(int)Godot.Mesh.ArrayType.TexUV] = U.ToArray(); a0[(int)Godot.Mesh.ArrayType.Color] = C.ToArray(); a0[(int)Godot.Mesh.ArrayType.Bones] = B.ToArray(); a0[(int)Godot.Mesh.ArrayType.Weights] = W.ToArray(); a0[(int)Godot.Mesh.ArrayType.Index] = I.ToArray();
        var (root, tip) = cold ? (new Vector3(.060f, .026f, .015f), new Vector3(.175f, .064f, .030f)) : kit ? (new(.130f, .050f, .026f), new(.280f, .112f, .050f)) : (new Vector3(.125f, .044f, .020f), new Vector3(.300f, .112f, .048f)); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a0); m.SurfaceSetMaterial(0, Gfx.Mat("bete_panache", ("tex_hair", _lock ??= Lock()), ("root_c", root), ("tip_c", tip))); m.CustomAabb = new(new(-2, -1.5f, -2), new(4, 4, 4)); return m;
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
    public readonly Node3D Node = new(); readonly Skeleton3D _sk = new(); readonly MeshInstance3D[] _mi; readonly MeshInstance3D _fur, _shadow; readonly MeshInstance3D? _plume; readonly BeastSkin _s; public readonly Quadruped Q; int _level = -1; public float Wet;
    public BeastView(Node parent, string skin, Quadruped q)
    {
        Q = q; _s = BeastSkin.Get(skin); parent.AddChild(Node); Node.AddChild(_sk); for (int i = 0; i < Bone.Count; i++) { _sk.AddBone($"o{i}"); _sk.SetBoneRest(i, new Transform3D(Basis.Identity, _s.Model.Joint[i].G())); }
        MeshInstance3D Mi(ArrayMesh m, GeometryInstance3D.ShadowCastingSetting sh) { var x = new MeshInstance3D { Mesh = m, Skin = _s.Skin, CastShadow = sh, GIMode = GeometryInstance3D.GIModeEnum.Disabled, Visible = false }; _sk.AddChild(x); x.Skeleton = new NodePath(".."); return x; }
        _mi = [.. _s.Mesh.Select(m => Mi(m, GeometryInstance3D.ShadowCastingSetting.Off))]; _fur = Mi(_s.Fur, GeometryInstance3D.ShadowCastingSetting.Off); _shadow = Mi(_s.Mesh[Math.Min(1, _s.Mesh.Length - 1)], GeometryInstance3D.ShadowCastingSetting.ShadowsOnly); if (_s.Plume != null) _plume = Mi(_s.Plume, GeometryInstance3D.ShadowCastingSetting.On);
    }
    public void Sync(Vector3 cam, bool visible, float zoom = 1, Wind? wind = null)
    {
        Node.Visible = visible; if (!visible) return; float z = Q.M.Scale; var o = Q.Pos[Bone.Loin].G(); Node.Position = o + (wind != null && Q.On is { } h ? h.Drift(wind, Q.Pos[Bone.Loin]).G() : Vector3.Zero); if (z != 1) Node.Scale = Vector3.One * z; float d = o.DistanceTo(cam); for (int i = 0; i < Bone.Count; i++) { var r = Q.Rot[i]; _sk.SetBonePosePosition(i, (Q.Pos[i].G() - o) / z); _sk.SetBonePoseRotation(i, new Quaternion(r.X, r.Y, r.Z, r.W)); }
        float near = d / MathF.Max(1, zoom); float puff = 1 + Q.Puff; _sk.SetBonePoseScale(Bone.Loin, new(puff, 1 + Q.Puff * .5f, 1)); float k = Q.Leg / .7f; int l = near < MathF.Max(16 * k + 4, 6) ? 0 : near < MathF.Max(45 * k + 6, 14) ? 1 : 2; l = Math.Min(l, _mi.Length - 1); if (l != _level) { _level = l; for (int i = 0; i < _mi.Length; i++) _mi[i].Visible = i == l; } _fur.Visible = near < MathF.Max(9 * k + 3, 6); _shadow.Visible = d < 42; if (_plume != null) _plume.Visible = near < 34;
        if (l == 0) { _mi[0].SetInstanceShaderParameter("blink", Q.Blink); _mi[0].SetInstanceShaderParameter("wet", Wet); _fur.SetInstanceShaderParameter("wet", Wet); }
    }
}
