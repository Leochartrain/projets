using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Maillages et matériaux d'un plumage, chargés une fois.</summary>
public sealed class BirdSkin
{
    static readonly Dictionary<string, BirdSkin> All = []; public readonly BirdModel Model; public readonly ArrayMesh[] Mesh; public readonly ArrayMesh Wing; public readonly float Long; public static BirdSkin Get(string n) => All.TryGetValue(n, out var s) ? s : All[n] = new(n);
    const Mesh.ArrayFormat Custom = (Godot.Mesh.ArrayFormat)(((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift) | ((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom1Shift));
    BirdSkin(string n)
    {
        var m = Model = Grove.Bird(n); var mat = Gfx.Mat("oiseau", ("tex_c", Gfx.Tex($"oiseaux/{n}.png")), ("neck", m.Neck.G()), ("gape", m.Gape.G()), ("tail", m.Tail.G()), ("hip", m.Hip.G()), ("shoulder", m.Shoulder.G()), ("skull", m.Head.G()), ("iris", n.StartsWith("picnoir") || n.StartsWith("picver") ? .95f : .35f)); Mesh = new ArrayMesh[m.Levels.Length]; float a = 9, b = -9;
        for (int k = 0; k < Mesh.Length; k++)
        {
            var l = m.Levels[k]; int c = l.P.Length; var w0 = new float[c * 4]; var w1 = new float[c * 4]; for (int i = 0; i < c; i++) { Array.Copy(l.W, i * 8, w0, i * 4, 4); Array.Copy(l.W, i * 8 + 4, w1, i * 4, 4); a = MathF.Min(a, l.P[i].Z); b = MathF.Max(b, l.P[i].Z); }
            var turn = new int[l.I.Length]; for (int i = 0; i < turn.Length; i += 3) { turn[i] = l.I[i]; turn[i + 1] = l.I[i + 2]; turn[i + 2] = l.I[i + 1]; } var r = Arrays(l.P, l.N, turn); r[(int)Godot.Mesh.ArrayType.TexUV] = l.U.Select(u => new Vector2(u.X, u.Y)).ToArray(); r[(int)Godot.Mesh.ArrayType.Color] = l.C.Select(q => new Color(q.X, q.Y, q.Z, q.W)).ToArray(); r[(int)Godot.Mesh.ArrayType.Custom0] = w0; r[(int)Godot.Mesh.ArrayType.Custom1] = w1; Mesh[k] = Done(r, mat, Custom);
        }
        Long = b - a; var g = m.Wing; int v = g.P.Length; var u1 = new Vector2[v]; var u2 = new Vector2[v]; var col = new Color[v]; var un = new float[v * 4]; float span = g.P.Max(p => p.X), chord = g.P.Max(p => p.Z);
        for (int i = 0; i < v; i++) { var t = g.T[i]; float h = t.W == 0 ? 1 : t.W == 1 ? 0 : t.Z > .72f ? 1 : 0; u1[i] = new(t.Y, t.W < 4 ? i % 3 - 1 : 0); u2[i] = new(h, t.W); col[i] = new(MathF.Sqrt(g.Top[i].X), MathF.Sqrt(g.Top[i].Y), MathF.Sqrt(g.Top[i].Z)); un[i * 4] = MathF.Sqrt(g.Under[i].X); un[i * 4 + 1] = MathF.Sqrt(g.Under[i].Y); un[i * 4 + 2] = MathF.Sqrt(g.Under[i].Z); un[i * 4 + 3] = t.X; }
        { var r = Arrays(g.P, g.N, g.I); r[(int)Godot.Mesh.ArrayType.TexUV] = u1; r[(int)Godot.Mesh.ArrayType.TexUV2] = u2; r[(int)Godot.Mesh.ArrayType.Color] = col; r[(int)Godot.Mesh.ArrayType.Custom0] = un; Wing = Done(r, Gfx.Mat("aile", ("wing", new Vector2(span, chord * .75f))), (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift)); }
    }
    static Godot.Collections.Array Arrays(System.Numerics.Vector3[] p, System.Numerics.Vector3[] n, int[] i) { var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = p.Select(v => v.G()).ToArray(); a[(int)Godot.Mesh.ArrayType.Normal] = n.Select(v => v.G()).ToArray(); a[(int)Godot.Mesh.ArrayType.Index] = i; return a; }
    static ArrayMesh Done(Godot.Collections.Array a, ShaderMaterial m, Mesh.ArrayFormat f) { var o = new ArrayMesh(); o.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a, null, null, f); o.SurfaceSetMaterial(0, m); o.CustomAabb = new(new(-.8f, -.8f, -.8f), new(1.6f, 1.6f, 1.6f)); return o; }
}

/// <summary>Un oiseau à l'écran : la simulation donne la tenue, le shader plie le corps.</summary>
public sealed class BirdView
{
    readonly BirdSkin _s; readonly MeshInstance3D _body; readonly MeshInstance3D[] _w = new MeshInstance3D[2]; public readonly Bird B; int _level = -1; static readonly StringName A = "rig_a", Bb = "rig_b", C = "rig_c", D = "rig_d", P = "pose";
    public BirdView(Node parent, Bird b) { B = b; _s = BirdSkin.Get(b.Skin); _body = Mi(_s.Mesh[^1]); for (int i = 0; i < 2; i++) _w[i] = Mi(_s.Wing); MeshInstance3D Mi(ArrayMesh m) { var x = new MeshInstance3D { Mesh = m, GIMode = GeometryInstance3D.GIModeEnum.Disabled, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; parent.AddChild(x); return x; } }
    MeshInstance3D? _food; public void Hide() { _body.Visible = _w[0].Visible = _w[1].Visible = false; if (_food != null) _food.Visible = false; }
    public void Free() { _food?.QueueFree(); _body.QueueFree(); foreach (var w in _w) w.QueueFree(); }
    public void Sync(in View v, float zoom, Wind wind, float wet)
    {
        var b = B; var p = b.Pos.G(); float d = p.DistanceTo(v.P), px = 974 * zoom * _s.Long * b.Size / MathF.Max(d, .2f); bool see = px > 1.2f && !b.Deep && v.Column(p - new Vector3(0, _s.Long, 0), _s.Long * 2, _s.Long * 1.5f); _body.Visible = see; if (!see) { Hide(); return; } if (d < 9) p.Y += GroundView.Under(b.Pos);
        if (b.Air < 1 && b.At.Sway > 0) p += wind.At(b.At.P, b.At.Root, b.At.Sway, b.At.Phase, b.At.Sway * 1.2f).G() * (1 - b.Air); int l = px > 60 ? 0 : px > 16 ? 1 : 2; if (l != _level) { _level = l; _body.Mesh = _s.Mesh[l]; }
        var up = b.Up.G(); var f = b.Fwd.G(); var right = f.Cross(up).Normalized(); up = right.Cross(f).Normalized(); var basis = new Basis(right, up, -f); if (b.Bank != 0) basis *= new Basis(Vector3.Back, b.Bank); basis = basis.Scaled(Vector3.One * b.Size); var m = _s.Model; if (b.Air > 0) p -= basis * (m.Hip.G() * b.Air); var x = new Transform3D(basis, p); _body.Transform = x; _body.CastShadow = d < 22 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        float shut = Relief.Smoothstep(.55f, .92f, b.Fold); _body.SetInstanceShaderParameter(A, new Vector4(b.HeadYaw, b.HeadPitch, b.HeadRoll, b.Beak)); _body.SetInstanceShaderParameter(Bb, new Vector4(b.TailPitch, b.TailYaw, b.Fan, b.Droop)); _body.SetInstanceShaderParameter(C, new Vector4(b.Pitch, b.Crouch, b.Puff, shut)); _body.SetInstanceShaderParameter(D, new Vector4(b.Stride, b.Tuck, b.Blink, wet));
        if (b.Food && d < 30) // la becquée suit le bout du bec : mêmes rotations que dans le shader
        {
            if (_food == null) _body.GetParent().AddChild(_food = new() { Mesh = NestView.Worms(), GIMode = GeometryInstance3D.GIModeEnum.Disabled }); var skull = m.Head.G(); var neck = m.Neck.G(); var hp = m.Hip.G(); var q = m.Bill.G(); static Transform3D About(Vector3 c, Basis r) => new(r, c - r * c); var head = About(neck, new Basis(Vector3.Up, b.HeadYaw) * new Basis(Vector3.Right, b.HeadPitch)) * About(skull, new Basis(Vector3.Back, b.HeadRoll)); _food.Transform = x * new Transform3D(Basis.Identity, new(0, -b.Crouch, 0)) * About(hp, new Basis(Vector3.Right, b.Pitch)) * head * new Transform3D(Basis.Identity, q); _food.Visible = true;
        }
        else if (_food != null) _food.Visible = false;
        bool open = shut < .97f; for (int i = 0; i < 2; i++) { _w[i].Visible = open; if (!open) continue; float s = i == 0 ? 1 : -1; var hip = m.Hip.G(); hip.X = 0; var pitch = new Transform3D(new Basis(Vector3.Right, b.Pitch), hip - new Vector3(0, b.Crouch, 0)) * new Transform3D(Basis.Identity, -hip); var sh = new Vector3(MathF.Abs(m.Shoulder.X) * s * .8f, m.Shoulder.Y, m.Shoulder.Z); _w[i].Transform = x * pitch * new Transform3D(new Basis(Vector3.Right, .55f) * Basis.FromScale(new(s, 1, 1)), sh); _w[i].SetInstanceShaderParameter(P, new Vector4(b.Flap, b.Hand, b.Fold, -b.Hand * .5f)); _w[i].CastShadow = _body.CastShadow; }
    }
}

/// <summary>La hulotte endormie contre son tronc, et ses jeunes : même corps articulé, paupières qui tombent, tête qui pivote très loin.</summary>
public sealed class OwlView
{
    readonly BirdSkin _s; readonly MeshInstance3D _m; public readonly Owl O; int _level = -1; static readonly StringName A = "rig_a", B = "rig_b", C = "rig_c", D = "rig_d";
    public OwlView(Node parent, Owl o)
    {
        O = o; _s = BirdSkin.Get(o.Skin); foreach (var m in _s.Mesh) { var x = (ShaderMaterial)m.SurfaceGetMaterial(0); x.SetShaderParameter("owl", 1f); x.SetShaderParameter("lid", o.Child ? new Vector3(.46f, .30f, .25f) : new Vector3(.24f, .19f, .145f)); x.SetShaderParameter("gloss", .15f); } parent.AddChild(_m = new() { Mesh = _s.Mesh[^1], GIMode = GeometryInstance3D.GIModeEnum.Disabled });
    }
    public void Sync(in View v, float zoom, Wind wind, float wet)
    {
        var p = O.Pos.G() + wind.At(O.At.P, O.At.Root, O.At.Sway, O.At.Phase, O.At.Sway * 1.2f).G(); float d = p.DistanceTo(v.P), px = 974 * zoom * .38f * O.Size / MathF.Max(d, .2f); _m.Visible = px > 1.5f && v.Column(p - new Vector3(0, .3f, 0), .8f, .5f); if (!_m.Visible) return; int l = px > 90 ? 0 : px > 26 ? 1 : 2; if (l != _level) _m.Mesh = _s.Mesh[_level = l];
        var f = O.Fwd.G(); var right = f.Cross(Vector3.Up).Normalized(); f = Vector3.Up.Cross(right); _m.Transform = new(new Basis(right, Vector3.Up, -f).Scaled(Vector3.One * O.Size), p); _m.CastShadow = d < 25 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
        _m.SetInstanceShaderParameter(A, new Vector4(O.HeadYaw, O.HeadPitch, O.HeadRoll, 0)); _m.SetInstanceShaderParameter(B, Vector4.Zero); _m.SetInstanceShaderParameter(C, new Vector4(0, O.Bob, O.Puff, 1)); _m.SetInstanceShaderParameter(D, new Vector4(0, 0, O.Lids, wet));
    }
}
