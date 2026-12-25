using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Maillages et matériaux d'un plumage, chargés une fois.</summary>
public sealed class BirdSkin
{
    static readonly Dictionary<string, BirdSkin> All = []; public readonly BirdModel Model; public readonly ArrayMesh[] Mesh; public readonly ArrayMesh Wing, Down; public readonly ShaderMaterial DownMat; static ImageTexture? _barb, _fuzz; public readonly float Long; public static BirdSkin Get(string n) => All.TryGetValue(n, out var s) ? s : All[n] = new(n);
    const Mesh.ArrayFormat Custom = (Godot.Mesh.ArrayFormat)(((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift) | ((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom1Shift));
    BirdSkin(string n)
    {
        var m = Model = Grove.Bird(n); var mat = Gfx.Mat("oiseau", ("tex_c", Gfx.Tex($"oiseaux/{n}.png")), ("neck", m.Neck.G()), ("gape", m.Gape.G()), ("tail", m.Tail.G()), ("hip", m.Hip.G()), ("shoulder", m.Shoulder.G()), ("skull", m.Head.G()), ("iris", n.StartsWith("picnoir") || n.StartsWith("picver") ? .95f : .35f)); Mesh = new ArrayMesh[m.Levels.Length]; float a = 9, b = -9;
        for (int k = 0; k < Mesh.Length; k++)
        {
            var l = m.Levels[k]; int c = l.P.Length; var w0 = new float[c * 4]; var w1 = new float[c * 4]; for (int i = 0; i < c; i++) { Array.Copy(l.W, i * 8, w0, i * 4, 4); Array.Copy(l.W, i * 8 + 4, w1, i * 4, 4); a = MathF.Min(a, l.P[i].Z); b = MathF.Max(b, l.P[i].Z); }
            var turn = new int[l.I.Length]; for (int i = 0; i < turn.Length; i += 3) { turn[i] = l.I[i]; turn[i + 1] = l.I[i + 2]; turn[i + 2] = l.I[i + 1]; } var r = Arrays(l.P, l.N, turn); r[(int)Godot.Mesh.ArrayType.TexUV] = l.U.Select(u => new Vector2(u.X, u.Y)).ToArray(); r[(int)Godot.Mesh.ArrayType.Color] = l.C.Select(q => new Color(q.X, q.Y, q.Z, q.W)).ToArray(); r[(int)Godot.Mesh.ArrayType.Custom0] = w0; r[(int)Godot.Mesh.ArrayType.Custom1] = w1; Mesh[k] = Done(r, mat, Custom);
        }
        DownMat = Gfx.Mat("plumule", ("tex_c", Gfx.Tex($"oiseaux/{n}.png")), ("tex_barb", n.StartsWith("hulotte") && n != "hulotte" ? _fuzz ??= BeastSkin.Lock(46, 1.25f) : _barb ??= BeastSkin.Lock(120, .95f)), ("neck", m.Neck.G()), ("gape", m.Gape.G()), ("tail", m.Tail.G()), ("hip", m.Hip.G()), ("shoulder", m.Shoulder.G()), ("skull", m.Head.G())); if (n is "picnoir" or "picnoire" or "corneille") { mat.SetShaderParameter("tone", .68f); DownMat.SetShaderParameter("tone", .68f); } Long = b - a; Down = Plumules(n); var g = m.Wing; int v = g.P.Length; var u1 = new Vector2[v]; var u2 = new Vector2[v]; var col = new Color[v]; var un = new float[v * 4]; float span = g.P.Max(p => p.X), chord = g.P.Max(p => p.Z);
        for (int i = 0; i < v; i++) { var t = g.T[i]; float h = t.W == 0 ? 1 : t.W == 1 ? 0 : t.Z > .72f ? 1 : 0; u1[i] = new(t.Y, t.W < 4 ? i % 3 - 1 : 0); u2[i] = new(h, t.W); col[i] = new(MathF.Sqrt(g.Top[i].X), MathF.Sqrt(g.Top[i].Y), MathF.Sqrt(g.Top[i].Z)); un[i * 4] = MathF.Sqrt(g.Under[i].X); un[i * 4 + 1] = MathF.Sqrt(g.Under[i].Y); un[i * 4 + 2] = MathF.Sqrt(g.Under[i].Z); un[i * 4 + 3] = t.X; }
        { var r = Arrays(g.P, g.N, g.I); r[(int)Godot.Mesh.ArrayType.TexUV] = u1; r[(int)Godot.Mesh.ArrayType.TexUV2] = u2; r[(int)Godot.Mesh.ArrayType.Color] = col; r[(int)Godot.Mesh.ArrayType.Custom0] = un; Wing = Done(r, Gfx.Mat("aile", ("wing", new Vector2(span, chord * .75f))), (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift)); }
    }
    /// <summary>Plumules : de petites plumes barbues semées sur le corps, couchées vers la queue. Chacune hérite des poids du point où elle s'attache et suit donc toutes les postures. Les jeunes hulottes portent un duvet long et ébouriffé.</summary>
    ArrayMesh Plumules(string skin)
    {
        var l = Model.Levels[0]; bool fluff = skin.StartsWith("hulotte") && skin != "hulotte", chick = skin == "oisillon"; float open = fluff ? .55f : .09f, size = Long * (fluff ? .062f : skin == "hulotte" ? .060f : .054f); var axis = (Model.Tail - Model.Neck).G().Normalized(); var r = new Random(11); float R(float a, float b) => a + (b - a) * r.NextSingle(); static int Reg(System.Numerics.Vector4 c) => (int)MathF.Round(c.Y * 8);
        var eyes = new Vector3[2]; var num = new int[2]; for (int i = 0; i < l.P.Length; i++) if (l.C[i].X > .9f) { int e = l.P[i].X > 0 ? 0 : 1; eyes[e] += l.P[i].G(); num[e]++; } float ball = 0; for (int e = 0; e < 2; e++) eyes[e] /= Math.Max(1, num[e]); for (int i = 0; i < l.P.Length; i++) if (l.C[i].X > .9f) ball = MathF.Max(ball, l.P[i].G().DistanceTo(eyes[l.P[i].X > 0 ? 0 : 1]));
        var P = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var U2 = new List<Vector2>(); var C = new List<Color>(); var W0 = new List<float>(); var W1 = new List<float>(); var I = new List<int>(); float debt = 0; if (!chick) for (int t = 0; t < l.I.Length; t += 3)
        {
            int a = l.I[t], b = l.I[t + 1], c = l.I[t + 2]; int reg = Reg(l.C[a]); if (reg != 0 && reg != 3 || Reg(l.C[b]) != reg || Reg(l.C[c]) != reg || l.C[a].X > .1f) continue; float head = (l.W[a * 8] + l.W[b * 8] + l.W[c * 8]) / 3, len0 = size * Mathf.Lerp(1, .46f, head) * (reg == 3 ? .8f : 1), wide0 = len0 * (fluff ? .40f : .46f); debt += System.Numerics.Vector3.Cross(l.P[b] - l.P[a], l.P[c] - l.P[a]).Length() * .5f / (len0 * wide0) * 2.3f;
            for (; debt >= 1; debt--)
            {
                float u = r.NextSingle(), v = r.NextSingle(); if (u + v > 1) { u = 1 - u; v = 1 - v; } float w = 1 - u - v; var at = (l.P[a] * w + l.P[b] * u + l.P[c] * v).G(); float len = len0 * R(.8f, 1.25f), wide = wide0 * R(.85f, 1.2f), near = MathF.Min(at.DistanceTo(eyes[0]), at.DistanceTo(eyes[1])); if (near < ball * (skin.StartsWith("hulotte") ? .96f : 1.06f) + len * (skin.StartsWith("hulotte") ? .38f : .55f)) continue; var n = (l.N[a] * w + l.N[b] * u + l.N[c] * v).G().Normalized(); var f = axis - n * n.Dot(axis); if (f.LengthSquared() < .01f) continue; f = f.Normalized(); var side = n.Cross(f); float yaw = fluff ? .7f : .20f; f = (f + side * R(-yaw, yaw)).Normalized(); side = n.Cross(f).Normalized(); float roll = R(-.25f, .25f); side = side * MathF.Cos(roll) + n * MathF.Sin(roll);
                int k0 = w > u && w > v ? a : u > v ? b : c, o = P.Count; float up = open * (fluff ? 1 + .5f * head : 1) * R(.6f, 1.5f), span = R(.20f, .30f), u0 = r.NextSingle(), tone = r.NextSingle(); var uv = l.U[a] * w + l.U[b] * u + l.U[c] * v; var p = at - n * (len * .03f) - f * (len * .45f);
                for (int k = 0; k <= 2; k++) { float s = k / 2f; if (k > 0) { float q = up * (k == 1 ? 1.3f : .5f); p += (f * MathF.Cos(q) + n * MathF.Sin(q)) * (len / 2); } for (int e = -1; e <= 1; e += 2) { P.Add(p + side * (wide * .5f * e * (k == 0 ? .7f : 1))); N.Add((n + side * (e * .35f)).Normalized()); U.Add(new(uv.X, uv.Y)); U2.Add(new(u0 + span * (e + 1) / 2, s)); C.Add(new(0, tone, 0, (e + 1) / 2f)); for (int j = 0; j < 4; j++) { W0.Add(l.W[k0 * 8 + j]); W1.Add(l.W[k0 * 8 + 4 + j]); } } if (k > 0) { int q = o + k * 2; I.AddRange([q - 2, q - 1, q, q - 1, q + 1, q]); } }
            }
        }
        var m = new ArrayMesh(); if (P.Count == 0) return m; var g = new Godot.Collections.Array(); g.Resize((int)Godot.Mesh.ArrayType.Max); g[(int)Godot.Mesh.ArrayType.Vertex] = P.ToArray(); g[(int)Godot.Mesh.ArrayType.Normal] = N.ToArray(); g[(int)Godot.Mesh.ArrayType.TexUV] = U.ToArray(); g[(int)Godot.Mesh.ArrayType.TexUV2] = U2.ToArray(); g[(int)Godot.Mesh.ArrayType.Color] = C.ToArray(); g[(int)Godot.Mesh.ArrayType.Custom0] = W0.ToArray(); g[(int)Godot.Mesh.ArrayType.Custom1] = W1.ToArray(); g[(int)Godot.Mesh.ArrayType.Index] = I.ToArray(); return Done(g, DownMat, Custom);
    }
    static Godot.Collections.Array Arrays(System.Numerics.Vector3[] p, System.Numerics.Vector3[] n, int[] i) { var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = p.Select(v => v.G()).ToArray(); a[(int)Godot.Mesh.ArrayType.Normal] = n.Select(v => v.G()).ToArray(); a[(int)Godot.Mesh.ArrayType.Index] = i; return a; }
    static ArrayMesh Done(Godot.Collections.Array a, ShaderMaterial m, Mesh.ArrayFormat f) { var o = new ArrayMesh(); Gfx.Surface(o, a, f); o.SurfaceSetMaterial(0, m); o.CustomAabb = new(new(-.8f, -.8f, -.8f), new(1.6f, 1.6f, 1.6f)); return o; }
}

/// <summary>Un oiseau à l'écran : la simulation donne la tenue, le shader plie le corps.</summary>
public sealed class BirdView
{
    readonly BirdSkin _s; readonly MeshInstance3D _body, _down; readonly MeshInstance3D[] _w = new MeshInstance3D[2]; public readonly Bird B; int _level = -1; static readonly StringName A = "rig_a", Bb = "rig_b", C = "rig_c", D = "rig_d", P = "pose";
    public BirdView(Node parent, Bird b) { B = b; _s = BirdSkin.Get(b.Skin); _body = Mi(_s.Mesh[^1]); _down = Mi(_s.Down); for (int i = 0; i < 2; i++) _w[i] = Mi(_s.Wing); MeshInstance3D Mi(ArrayMesh m) { var x = new MeshInstance3D { Mesh = m, GIMode = GeometryInstance3D.GIModeEnum.Disabled, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; parent.AddChild(x); return x; } }
    MeshInstance3D? _food; public void Hide() { _body.Visible = _down.Visible = _w[0].Visible = _w[1].Visible = false; if (_food != null) _food.Visible = false; }
    public void Free() { _food?.QueueFree(); _body.QueueFree(); _down.QueueFree(); foreach (var w in _w) w.QueueFree(); }
    public void Sync(in View v, float zoom, Wind wind, float wet)
    {
        var b = B; var p = b.Pos.G(); float d = p.DistanceTo(v.P), px = 974 * zoom * _s.Long * b.Size / MathF.Max(d, .2f); bool see = px > 1.2f && !b.Deep && v.Column(p - new Vector3(0, _s.Long, 0), _s.Long * 2, _s.Long * 1.5f); _body.Visible = see; if (!see) { Hide(); return; } if (d < 9) p.Y += GroundView.Under(b.Pos);
        if (b.Air < 1 && b.At.Sway > 0) p += wind.At(b.At.P, b.At.Root, b.At.Sway, b.At.Phase, b.At.Sway * 1.2f).G() * (1 - b.Air); int l = px > 60 ? 0 : px > 16 ? 1 : 2; if (l != _level) { _level = l; _body.Mesh = _s.Mesh[l]; }
        var basis = new Basis(new Quaternion(b.Frame.X, b.Frame.Y, b.Frame.Z, b.Frame.W)); if (b.Bank != 0) basis *= new Basis(Vector3.Back, b.Bank); basis = basis.Scaled(Vector3.One * b.Size); var m = _s.Model; if (b.Air > 0) p -= basis * (m.Hip.G() * b.Air); var x = new Transform3D(basis, p); _body.Transform = _down.Transform = x; _down.Visible = px > 130; _body.CastShadow = d < 22 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        float shut = Relief.Smoothstep(.55f, .92f, b.Fold); if (_down.Visible) { _down.SetInstanceShaderParameter(A, new Vector4(b.HeadYaw, b.HeadPitch, b.HeadRoll, b.Beak)); _down.SetInstanceShaderParameter(Bb, new Vector4(b.TailPitch, b.TailYaw, b.Fan, b.Droop)); _down.SetInstanceShaderParameter(C, new Vector4(b.Pitch, b.Crouch, b.Puff, shut)); _down.SetInstanceShaderParameter(D, new Vector4(b.Stride, b.Tuck, b.Blink, wet)); } _body.SetInstanceShaderParameter(A, new Vector4(b.HeadYaw, b.HeadPitch, b.HeadRoll, b.Beak)); _body.SetInstanceShaderParameter(Bb, new Vector4(b.TailPitch, b.TailYaw, b.Fan, b.Droop)); _body.SetInstanceShaderParameter(C, new Vector4(b.Pitch, b.Crouch, b.Puff, shut)); _body.SetInstanceShaderParameter(D, new Vector4(b.Stride, b.Tuck, b.Blink, wet));
        if (b.Food && d < 30) // la becquée suit le bout du bec : mêmes rotations que dans le shader
        {
            if (_food == null) _body.GetParent().AddChild(_food = new() { Mesh = b.Band != null ? NestView.Grub() : NestView.Worms(), GIMode = GeometryInstance3D.GIModeEnum.Disabled }); var skull = m.Head.G(); var neck = m.Neck.G(); var hp = m.Hip.G(); var q = m.Bill.G(); static Transform3D About(Vector3 c, Basis r) => new(r, c - r * c); var head = About(neck, new Basis(Vector3.Up, b.HeadYaw) * new Basis(Vector3.Right, b.HeadPitch)) * About(skull, new Basis(Vector3.Back, b.HeadRoll)); _food.Transform = x * new Transform3D(Basis.Identity, new(0, -b.Crouch, 0)) * About(hp, new Basis(Vector3.Right, b.Pitch)) * head * new Transform3D(Basis.Identity, q); _food.Visible = true;
        }
        else if (_food != null) _food.Visible = false;
        bool open = shut < .97f; for (int i = 0; i < 2; i++) { _w[i].Visible = open; if (!open) continue; float s = i == 0 ? 1 : -1; var hip = m.Hip.G(); hip.X = 0; var pitch = new Transform3D(new Basis(Vector3.Right, b.Pitch), hip - new Vector3(0, b.Crouch, 0)) * new Transform3D(Basis.Identity, -hip); var sh = new Vector3(MathF.Abs(m.Shoulder.X) * s * .8f, m.Shoulder.Y, m.Shoulder.Z); _w[i].Transform = x * pitch * new Transform3D(new Basis(Vector3.Right, .55f) * Basis.FromScale(new(s, 1, 1)), sh); _w[i].SetInstanceShaderParameter(P, new Vector4(b.Flap, b.Hand, b.Fold, -b.Hand * .5f)); _w[i].CastShadow = _body.CastShadow; }
    }
}

/// <summary>La hulotte endormie contre son tronc, et ses jeunes : même corps articulé, paupières qui tombent, tête qui pivote très loin.</summary>
public sealed class OwlView
{
    readonly BirdSkin _s; readonly MeshInstance3D _m, _down; public readonly Owl O; int _level = -1; static readonly StringName A = "rig_a", B = "rig_b", C = "rig_c", D = "rig_d";
    public OwlView(Node parent, Owl o)
    {
        O = o; _s = BirdSkin.Get(o.Skin); foreach (var m in _s.Mesh) { var x = (ShaderMaterial)m.SurfaceGetMaterial(0); x.SetShaderParameter("owl", 1f); x.SetShaderParameter("lid", o.Child ? new Vector3(.46f, .30f, .25f) : new Vector3(.24f, .19f, .145f)); x.SetShaderParameter("gloss", .15f); } if (o.Child) { foreach (var m in _s.Mesh) ((ShaderMaterial)m.SurfaceGetMaterial(0)).SetShaderParameter("tone", .70f); _s.DownMat.SetShaderParameter("tone", .70f); } parent.AddChild(_m = new() { Mesh = _s.Mesh[^1], GIMode = GeometryInstance3D.GIModeEnum.Disabled }); parent.AddChild(_down = new() { Mesh = _s.Down, GIMode = GeometryInstance3D.GIModeEnum.Disabled, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
    }
    public void Sync(in View v, float zoom, Wind wind, float wet)
    {
        var p = O.Pos.G() + wind.At(O.At.P, O.At.Root, O.At.Sway, O.At.Phase, O.At.Sway * 1.2f).G(); float d = p.DistanceTo(v.P), px = 974 * zoom * .38f * O.Size / MathF.Max(d, .2f); _m.Visible = px > 1.5f && v.Column(p - new Vector3(0, .3f, 0), .8f, .5f); _down.Visible = _m.Visible && px > 150; if (!_m.Visible) return; int l = px > 90 ? 0 : px > 26 ? 1 : 2; if (l != _level) _m.Mesh = _s.Mesh[_level = l];
        var f = O.Fwd.G(); var right = f.Cross(Vector3.Up).Normalized(); f = Vector3.Up.Cross(right); _m.Transform = new(new Basis(right, Vector3.Up, -f).Scaled(Vector3.One * O.Size), p); _m.CastShadow = d < 25 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        _down.Transform = _m.Transform; foreach (var x in new[] { _m, _down }) { if (!x.Visible) continue; x.SetInstanceShaderParameter(A, new Vector4(O.HeadYaw, O.HeadPitch, O.HeadRoll, 0)); x.SetInstanceShaderParameter(B, Vector4.Zero); x.SetInstanceShaderParameter(C, new Vector4(0, O.Bob, O.Puff, 1)); x.SetInstanceShaderParameter(D, new Vector4(0, 0, O.Lids, wet)); }
    }
}
