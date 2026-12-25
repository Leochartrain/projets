using System.Runtime.InteropServices;
using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Maillages, textures et matériaux d'une bête, chargés une fois.</summary>
public sealed class BeastSkin
{
    static readonly Dictionary<string, BeastSkin> All = []; public readonly BeastModel Model; public readonly ArrayMesh[] Mesh; public readonly Skin Skin = new(); public readonly ShaderMaterial[] Mat; static ImageTexture? _lock, _coatLock; /* longs poils de la queue et des oreilles, pour les écureuils */ public readonly ArrayMesh? Plume; public readonly ArrayMesh Coat; public readonly ShaderMaterial CoatMat;
    public static BeastSkin Get(string n) => All.TryGetValue(n, out var s) ? s : All[n] = new(n);
    BeastSkin(string n)
    {
        Model = Grove.Beast(n); for (int i = 0; i < Bone.Count; i++) Skin.AddBind(i, new Transform3D(Basis.Identity, -Model.Joint[i].G())); Mat = new ShaderMaterial[Model.Levels.Length]; Mesh = new ArrayMesh[Mat.Length];
        for (int k = 0; k < Mat.Length; k++) { var t = Gfx.Tex($"betes/{n}_{Math.Min(k, 2)}.png"); Mat[k] = Gfx.Mat("bete", ("tex_c", t), ("lids", Lids(n).Shape), ("lid_c", Lids(n).Skin), ("iris_c", Iris(n).C), ("slit", Iris(n).Slit)); Mesh[k] = Build(Model.Levels[k], Mat[k]); }
        if (n.StartsWith("ecureuil")) Plume = Locks(n);
        CoatMat = Gfx.Mat("bete_toison", ("tex_c", Gfx.Tex($"betes/{n}_0.png")), ("tex_hair", _coatLock ??= Lock(62, 1.15f)), ("bristle", n switch { "laie" => .55f, "marcassin" => .40f, "cerf" => .45f, _ => .28f }), ("sheen", n switch { "laie" => .55f, "marcassin" => .30f, _ => .8f })); Coat = Tufts(Model, CoatMat, n);
    }
    /// <summary>Toison : des milliers de petites mèches couchées dans le sens du poil, semées à densité égale sur la peau. Elles donnent le grain, le lustre et le contour velu.</summary>
    static ArrayMesh Tufts(BeastModel model, ShaderMaterial mat, string skin)
    {
        var l = model.Levels[0]; using var paint = Gfx.Tex($"betes/{skin}_0.png").GetImage(); if (paint.IsCompressed()) paint.Decompress(); int pw = paint.GetWidth(), ph = paint.GetHeight();
        var (longer, open) = skin switch { "laie" => (1.7f, .22f), "marcassin" => (1.7f, .24f), "renarde" or "renardeau" => (1.35f, .20f), "faon" => (1.9f, .16f), _ when skin.StartsWith("ecureuil") => (1.6f, .20f), _ => (2.0f, .11f) };
        var r = new Random(23); float R(float a, float b) => a + (b - a) * r.NextSingle(); int tri = l.I.Length / 3; var want = new float[tri]; float all = 0; (float L, float W) Size(float fur) { float len = MathF.Max(.0075f, fur * longer); return (len, MathF.Max(.0036f, len * .27f)); }
        for (int t = 0; t < tri; t++) { int a = l.I[t * 3], b = l.I[t * 3 + 1], c = l.I[t * 3 + 2]; float fur = (l.Flow[a].W + l.Flow[b].W + l.Flow[c].W) / 3; if (fur < .0008f || l.Gloss[a] > .05f) continue; var (len, wide) = Size(fur); want[t] = System.Numerics.Vector3.Cross(l.P[b] - l.P[a], l.P[c] - l.P[a]).Length() * .5f / (len * wide) * 2.1f; all += want[t]; }
        const int Max = 42000; float thin = MathF.Min(1, Max / MathF.Max(1, all)), grow = MathF.Sqrt(1 / thin); int n = (int)(all * thin) + 64; const int seg = 2, per = (seg + 1) * 2; var P = new List<Vector3>(n * per); var N = new List<Vector3>(n * per); var T = new List<float>(n * per * 4); var U = new List<Vector2>(n * per); var U2 = new List<Vector2>(n * per); var C = new List<Color>(n * per); var B = new List<int>(n * per * 4); var W = new List<float>(n * per * 4); var I = new List<int>(n * seg * 6); float debt = 0; var bone = new int[4]; var bw = new float[4];
        for (int t = 0; t < tri; t++)
        {
            debt += want[t] * thin; for (; debt >= 1; debt--)
            {
                int a = l.I[t * 3], b = l.I[t * 3 + 1], c = l.I[t * 3 + 2]; float u = r.NextSingle(), v = r.NextSingle(); if (u + v > 1) { u = 1 - u; v = 1 - v; } float w = 1 - u - v; var nn = (l.N[a] * w + l.N[b] * u + l.N[c] * v).G().Normalized(); var f4 = l.Flow[a] * w + l.Flow[b] * u + l.Flow[c] * v; var f = new Vector3(f4.X, f4.Y, f4.Z); f = f - nn * f.Dot(nn); var uv = l.U[a] * w + l.U[b] * u + l.U[c] * v; if (paint.GetPixel(Math.Clamp((int)(uv.X * pw), 0, pw - 1), Math.Clamp((int)(uv.Y * ph), 0, ph - 1)).A < .02f) continue; /* truffe et sabots : peau nue */ int near = w > u && w > v ? a : u > v ? b : c; for (int k = 0; k < 4; k++) { bone[k] = l.B[near * 4 + k]; bw[k] = l.W[near * 4 + k]; }
                int ear = 0; for (int k = 0; k < 4; k++) if (bw[k] > .5f && bone[k] is Bone.EarL or Bone.EarR && bw[k] > .5f) ear = bone[k]; float edge = 1; if (ear != 0) { var up2 = (model.Tip[ear] - model.Joint[ear]).G().Normalized(); f = up2 - nn * nn.Dot(up2); edge = .62f; } /* oreille : poils ras, couchés vers la pointe */ if (f.LengthSquared() < 1e-6f) continue; f = f.Normalized();
                var side = nn.Cross(f); f = (f + side * R(-.26f, .26f)).Normalized(); side = nn.Cross(f).Normalized(); float roll = R(-.42f, .42f); side = (side * MathF.Cos(roll) + nn * MathF.Sin(roll)).Normalized(); var (len, wide) = Size(f4.W); len *= R(.75f, 1.3f) * grow * edge; wide *= R(.8f, 1.25f) * grow; float up = open * R(.55f, 1.5f) * (ear != 0 ? .35f : 1), span = R(.16f, .30f), u0 = r.NextSingle(), tone = r.NextSingle(); if (r.Next(2) == 0) { u0 += span; span = -span; }
                var root = (l.P[a] * w + l.P[b] * u + l.P[c] * v).G() - nn * (len * .05f) - f * (len * .45f); int o = P.Count; var p = root;
                for (int k = 0; k <= seg; k++) { float s = k / (float)seg; if (k > 0) { float q = up * (k == 1 ? 1.35f : .45f); p += (f * MathF.Cos(q) + nn * MathF.Sin(q)) * (len / seg); } float half = wide * .5f * (k == 0 ? .8f : 1); for (int e = -1; e <= 1; e += 2) { P.Add(p + side * (half * e)); N.Add((nn + side * (e * .30f)).Normalized()); T.Add(f.X); T.Add(f.Y); T.Add(f.Z); T.Add(1); U.Add(new(u0 + span * (e + 1) / 2, s)); U2.Add(new(uv.X, uv.Y)); C.Add(new(0, s, tone)); B.AddRange(bone); W.AddRange(bw); } if (k > 0) { int q = o + k * 2; I.AddRange([q - 2, q - 1, q, q - 1, q + 1, q]); } }
            }
        }
        var g = new Godot.Collections.Array(); g.Resize((int)Godot.Mesh.ArrayType.Max); g[(int)Godot.Mesh.ArrayType.Vertex] = P.ToArray(); g[(int)Godot.Mesh.ArrayType.Normal] = N.ToArray(); g[(int)Godot.Mesh.ArrayType.Tangent] = T.ToArray(); g[(int)Godot.Mesh.ArrayType.TexUV] = U.ToArray(); g[(int)Godot.Mesh.ArrayType.TexUV2] = U2.ToArray(); g[(int)Godot.Mesh.ArrayType.Color] = C.ToArray(); g[(int)Godot.Mesh.ArrayType.Bones] = B.ToArray(); g[(int)Godot.Mesh.ArrayType.Weights] = W.ToArray(); g[(int)Godot.Mesh.ArrayType.Index] = I.ToArray();
        var m = new ArrayMesh(); Gfx.Surface(m, g); m.SurfaceSetMaterial(0, mat); m.CustomAabb = new(new(-2, -1.5f, -2), new(4, 4, 4)); return m;
    }
    /// <summary>Mèche : une trentaine de longs poils couchés de bas en haut, inégaux, un peu ondulés (rouge : présence ; vert : teinte de chacun).</summary>
    public static ImageTexture Lock(int hairs = 84, float fine = 1)
    {
        const int w = 256, h = 256; var a = new float[w * h]; var c = new byte[w * h]; var r = new Random(9); for (int i = 0; i < hairs; i++)
        {
            float x0 = r.NextSingle() * w, end = .26f + .74f * r.NextSingle(), wave = (r.NextSingle() - .5f) * 16, ph = r.NextSingle() * 6, lean = (r.NextSingle() - .5f) * 34, fat = (1.1f + 1.4f * r.NextSingle()) * fine; byte tone = (byte)r.Next(256);
            for (int y = 0; y < h * end; y++) { float t = y / (h * end), x = x0 + wave * MathF.Sin(t * 3 + ph) + lean * t * t, half = fat * (1 - .80f * t); for (int k = (int)(x - half - 1); k <= x + half + 1; k++) { float v = Math.Clamp(half + .5f - MathF.Abs(k - x), 0, 1); int q = y * w + ((k % w) + w) % w; if (v > a[q]) { a[q] = v; c[q] = tone; } } }
        }
        var b = new byte[w * h * 2]; for (int i = 0; i < a.Length; i++) { b[i * 2] = (byte)(a[i] * 255); b[i * 2 + 1] = c[i]; } var im = Image.CreateFromData(w, h, false, Image.Format.Rg8, b); im.GenerateMipmaps(); return Gfx.Texture(im);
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
        var (root, tip) = cold ? (new Vector3(.060f, .026f, .015f), new Vector3(.175f, .064f, .030f)) : kit ? (new(.130f, .050f, .026f), new(.280f, .112f, .050f)) : (new Vector3(.125f, .044f, .020f), new Vector3(.300f, .112f, .048f)); var m = new ArrayMesh(); Gfx.Surface(m, a0); m.SurfaceSetMaterial(0, Gfx.Mat("bete_panache", ("tex_hair", _lock ??= Lock()), ("root_c", root), ("tip_c", tip))); m.CustomAabb = new(new(-2, -1.5f, -2), new(4, 4, 4)); return m;
    }
    /// <summary>Paupières : demi-largeur, haut, bas (en rayons d'œil), pente vers le museau, et couleur de la peau autour.</summary>
    static (Vector4 Shape, Vector3 Skin) Lids(string n) => n switch
    {
        "renarde" => (new(.92f, .50f, .40f, .42f), new(.20f, .080f, .028f)), "renardeau" => (new(.92f, .60f, .52f, .25f), new(.09f, .055f, .035f)), "laie" => (new(.90f, .52f, .42f, .22f), new(.030f, .024f, .019f)), "marcassin" => (new(.90f, .60f, .50f, .15f), new(.085f, .050f, .030f)),
        _ when n.StartsWith("ecureuil") => (new(.94f, .76f, .70f, .12f), new(.30f, .20f, .13f)), _ => (new(.92f, .64f, .48f, .20f), new(.060f, .040f, .028f))
    };
    /// <summary>Couleur de l'iris et demi-axes de la pupille : fendue debout chez le renard, couchée chez les cervidés, ronde et noyée de noir ailleurs.</summary>
    static (Vector3 C, Vector2 Slit) Iris(string n) => n switch { "renarde" => (new(.36f, .185f, .035f), new(.17f, .56f)), "renardeau" => (new(.17f, .15f, .12f), new(.36f, .56f)), "laie" or "marcassin" => (new(.045f, .025f, .013f), new(.55f, .55f)), _ when n.StartsWith("ecureuil") => (new(.020f, .011f, .007f), new(.7f, .7f)), _ => (new(.040f, .021f, .011f), new(.72f, .40f)) };
    static ArrayMesh Build(BeastModel.Level l, ShaderMaterial mat)
    {
        int n = l.P.Length; var T = new float[n * 4]; var C = new Color[n]; for (int i = 0; i < n; i++) { var f = l.Flow[i]; T[i * 4] = f.X; T[i * 4 + 1] = f.Y; T[i * 4 + 2] = f.Z; T[i * 4 + 3] = 1; C[i] = new(l.Gloss[i], l.P[i].X > 0 ? 1 : 0, MathF.Min(1, f.W / .06f)); }
        var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = l.P.Select(p => p.G()).ToArray(); a[(int)Godot.Mesh.ArrayType.Normal] = l.N.Select(p => p.G()).ToArray(); a[(int)Godot.Mesh.ArrayType.Tangent] = T; a[(int)Godot.Mesh.ArrayType.TexUV] = l.U.Select(u => new Vector2(u.X, u.Y)).ToArray(); a[(int)Godot.Mesh.ArrayType.Color] = C; a[(int)Godot.Mesh.ArrayType.Bones] = l.B; a[(int)Godot.Mesh.ArrayType.Weights] = l.W; a[(int)Godot.Mesh.ArrayType.Index] = l.I; var m = new ArrayMesh(); Gfx.Surface(m, a); m.SurfaceSetMaterial(0, mat); m.CustomAabb = new(new(-2, -1.5f, -2), new(4, 4, 4)); return m;
    }
}

/// <summary>Une bête à l'écran : squelette posé par la simulation, niveau de détail selon la distance.</summary>
public sealed class BeastView
{
    public readonly Node3D Node = new(); readonly Skeleton3D _sk = new(); readonly MeshInstance3D[] _mi; readonly MeshInstance3D _coat, _shadow; readonly MeshInstance3D? _plume; readonly BeastSkin _s; public readonly Quadruped Q; int _level = -1; public float Wet;
    public BeastView(Node parent, string skin, Quadruped q)
    {
        Q = q; _s = BeastSkin.Get(skin); parent.AddChild(Node); Node.AddChild(_sk); for (int i = 0; i < Bone.Count; i++) { _sk.AddBone($"o{i}"); _sk.SetBoneRest(i, new Transform3D(Basis.Identity, _s.Model.Joint[i].G())); }
        MeshInstance3D Mi(ArrayMesh m, GeometryInstance3D.ShadowCastingSetting sh) { var x = new MeshInstance3D { Mesh = m, Skin = _s.Skin, CastShadow = sh, GIMode = GeometryInstance3D.GIModeEnum.Disabled, Visible = false }; _sk.AddChild(x); x.Skeleton = new NodePath(".."); return x; }
        _mi = [.. _s.Mesh.Select(m => Mi(m, GeometryInstance3D.ShadowCastingSetting.Off))]; _coat = Mi(_s.Coat, GeometryInstance3D.ShadowCastingSetting.Off); _shadow = Mi(_s.Mesh[Math.Min(1, _s.Mesh.Length - 1)], GeometryInstance3D.ShadowCastingSetting.ShadowsOnly); if (_s.Plume != null) _plume = Mi(_s.Plume, GeometryInstance3D.ShadowCastingSetting.On);
    }
    public void Sync(Vector3 cam, bool visible, float zoom = 1, Wind? wind = null)
    {
        Node.Visible = visible; if (!visible) return; float z = Q.M.Scale; var o = Q.Pos[Bone.Loin].G(); Node.Position = o + (wind != null && Q.On is { } h ? h.Drift(wind, Q.Pos[Bone.Loin]).G() : Vector3.Zero); if (z != 1) Node.Scale = Vector3.One * z; float d = o.DistanceTo(cam); for (int i = 0; i < Bone.Count; i++) { var r = Q.Rot[i]; _sk.SetBonePosePosition(i, (Q.Pos[i].G() - o) / z); _sk.SetBonePoseRotation(i, new Quaternion(r.X, r.Y, r.Z, r.W)); }
        float near = d / MathF.Max(1, zoom); float puff = 1 + Q.Puff; _sk.SetBonePoseScale(Bone.Loin, new(puff, 1 + Q.Puff * .5f, 1)); float k = Q.Leg / .7f; int l = near < MathF.Max(16 * k + 4, 6) ? 0 : near < MathF.Max(45 * k + 6, 14) ? 1 : 2; l = Math.Min(l, _mi.Length - 1); if (l != _level) { _level = l; for (int i = 0; i < _mi.Length; i++) _mi[i].Visible = i == l; } _coat.Visible = near < MathF.Max(12 * k + 3, 6); _shadow.Visible = d < 42; if (_plume != null) _plume.Visible = near < 34;
        if (l == 0) { _mi[0].SetInstanceShaderParameter("blink", Q.Blink); _mi[0].SetInstanceShaderParameter("wet", Wet); _coat.SetInstanceShaderParameter("wet", Wet); }
    }
}
