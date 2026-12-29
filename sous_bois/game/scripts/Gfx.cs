using System.Runtime.InteropServices;
using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Passage des données de la simulation à Godot.</summary>
public static class Gfx
{
    public static byte[] Bytes(string path) { var b = FileAccess.GetFileAsBytes("res://" + path); if (b.Length == 0) throw new InvalidOperationException("fichier absent : " + path); return b; }
    static T[] Cast<S, T>(List<S> l) where S : struct where T : struct => MemoryMarshal.Cast<S, T>(CollectionsMarshal.AsSpan(l)).ToArray();

    public static ArrayMesh Mesh(MeshData m, Material mat)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); var mesh = new ArrayMesh(); if (m.P.Count == 0) return mesh; if (TwoSided(mat)) m.Face();
        a[(int)Godot.Mesh.ArrayType.Vertex] = Cast<System.Numerics.Vector3, Vector3>(m.P); a[(int)Godot.Mesh.ArrayType.Normal] = Cast<System.Numerics.Vector3, Vector3>(m.N); a[(int)Godot.Mesh.ArrayType.Tangent] = Cast<System.Numerics.Vector4, float>(m.T); a[(int)Godot.Mesh.ArrayType.Color] = Cast<System.Numerics.Vector4, Color>(m.C);
        a[(int)Godot.Mesh.ArrayType.TexUV] = Cast<System.Numerics.Vector2, Vector2>(m.U); a[(int)Godot.Mesh.ArrayType.TexUV2] = Cast<System.Numerics.Vector2, Vector2>(m.U2); a[(int)Godot.Mesh.ArrayType.Index] = m.I.ToArray(); Godot.Mesh.ArrayFormat f = 0;
        if (m.O.Count == m.P.Count) { a[(int)Godot.Mesh.ArrayType.Custom0] = Cast<System.Numerics.Vector3, float>(m.O); f = (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift); }
        _tag = (mat as ShaderMaterial)?.Shader?.ResourcePath.GetFile() ?? ""; Surface(mesh, a, f); _tag = ""; mesh.SurfaceSetMaterial(0, mat); return mesh;
    }
    /// <summary>Godot lit ses arguments pendant l'appel : sans KeepAlive, le ramasse-miettes peut les libérer trop tôt, et l'objet reste invisible.</summary>
    public static void Surface(ArrayMesh m, Godot.Collections.Array a, Godot.Mesh.ArrayFormat f = 0) { if (Check) Faces(a); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a, null, null, f); GC.KeepAlive(a); GC.KeepAlive(m); }
    static readonly Dictionary<string, bool> _two = [];
    /// <summary>Matériau visible des deux côtés : un triangle à l'envers n'y laisse pas de trou, mais il est éclairé par la mauvaise face.</summary>
    static bool TwoSided(Material m) { if (m is not ShaderMaterial { Shader: { } s }) return false; if (!_two.TryGetValue(s.ResourcePath, out var t)) _two[s.ResourcePath] = t = s.Code.Contains("cull_disabled"); return t; }
    static string _tag = ""; static readonly bool Check = OS.GetCmdlineUserArgs().Contains("--faces");
    /// <summary>Contrôle (--faces) : part des triangles tournés à l'inverse de leurs normales, maillage par maillage.</summary>
    static void Faces(Godot.Collections.Array a)
    {
        var p = a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array(); var n = a[(int)Godot.Mesh.ArrayType.Normal].AsVector3Array(); var x = a[(int)Godot.Mesh.ArrayType.Index].AsInt32Array(); if (n.Length == 0 || x.Length == 0) return; int bad = 0, all = 0; for (int t = 0; t < x.Length; t += 3) { var g = (p[x[t + 2]] - p[x[t]]).Cross(p[x[t + 1]] - p[x[t]]); if (g.LengthSquared() < 1e-18f) continue; all++; if (g.Dot(n[x[t]] + n[x[t + 1]] + n[x[t + 2]]) < 0) bad++; }
        GD.Print($"FACES {bad * 100f / Math.Max(1, all),5:0.0} % à l'envers sur {all,6} : {_tag,-22} {string.Join(" < ", new System.Diagnostics.StackTrace().GetFrames().Skip(2).Select(q => q.GetMethod()).Where(q => q?.DeclaringType?.Name is { } d && !d.StartsWith("<>") && !d.StartsWith("Enumerable")).Take(4).Select(q => q!.DeclaringType!.Name + "." + q.Name))}");
    }
    public static ImageTexture Texture(Image i) { var t = ImageTexture.CreateFromImage(i); GC.KeepAlive(i); return t; }

    public static ShaderMaterial Mat(string shader, params (string, Variant)[] p) { var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/{shader}.gdshader") }; foreach (var (k, v) in p) m.SetShaderParameter(k, v); return m; }
    public static Texture2D Tex(string f) => GD.Load<Texture2D>("res://assets/" + f) ?? throw new InvalidOperationException("texture absente : " + f);
    public static Texture2DArray TexArray(string dir, string suffix, params string[] names) { var l = new Godot.Collections.Array<Image>(); foreach (var n in names) l.Add(Tex($"{dir}/{n}{suffix}.webp").GetImage()); var t = new Texture2DArray(); var e = t.CreateFromImages(l); GC.KeepAlive(l); if (e != Error.Ok) GD.PushError($"tableau {dir}{suffix} : {e}"); return t; }
    static readonly Dictionary<string, object> _kept = []; /// <summary>Ce qui ne dépend pas de la saison est construit une seule fois et gardé d'une saison à l'autre.</summary>
    public static T Keep<T>(string key, Func<T> make) where T : notnull { if (_kept.TryGetValue(key, out var o)) return (T)o; var t = make(); _kept[key] = t; return t; }
    public static void Global(string n, Variant v) => RenderingServer.GlobalShaderParameterSet(n, v);
    public static Vector3 G(this System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z); public static System.Numerics.Vector3 N(this Vector3 v) => new(v.X, v.Y, v.Z);
}

/// <summary>Un maillage répété : les exemplaires visibles sont réécrits quand leur liste change.</summary>
public sealed class Batch
{
    public readonly MultiMesh Mm = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true }; public readonly MultiMeshInstance3D Node; float[] _buf = new float[16 * 8]; int _n, _last = -1; long _hash, _old;
    public int Count => _n; public readonly int Triangles; /* mesure : jamais dessiné */ public bool Off;
    public Batch(Node parent, Mesh mesh, bool shadowOnly = false, bool shadow = false, float margin = 0)
    {
        Mm.Mesh = mesh; Mm.InstanceCount = 8; Mm.VisibleInstanceCount = 0; Node = new() { Multimesh = Mm, CustomAabb = new(new(-600, -100, -600), new(1200, 250, 1200)), CastShadow = shadowOnly ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled };
        parent.AddChild(Node); if (mesh.GetSurfaceCount() > 0) Triangles = mesh is ArrayMesh a ? a.SurfaceGetArrayIndexLen(0) / 3 : 2;
    }
    public void Begin() { if (Off) Node.Visible = false; _n = 0; _hash = 1469598103934665603; }
    public void Add(ReadOnlySpan<float> t, int id) { if ((_n + 1) * 16 > _buf.Length) Array.Resize(ref _buf, _buf.Length * 2); t.CopyTo(_buf.AsSpan(_n * 16)); _n++; _hash = (_hash ^ id) * 1099511628211; }
    public void AddMany(ReadOnlySpan<float> t, int id) { int n = t.Length / 16; while ((_n + n) * 16 > _buf.Length) Array.Resize(ref _buf, _buf.Length * 2); t.CopyTo(_buf.AsSpan(_n * 16)); _n += n; _hash = (_hash ^ id) * 1099511628211; }
    public void End()
    {
        if (Off || _n == _last && _hash == _old) return; _last = _n; _old = _hash; Node.Visible = _n > 0; if (_n == 0) { Mm.VisibleInstanceCount = 0; return; }
        if (Mm.InstanceCount * 16 != _buf.Length) Mm.InstanceCount = _buf.Length / 16; Mm.Buffer = _buf; Mm.VisibleInstanceCount = _n;
    }
}

/// <summary>Champ de vision, calculé sans passer par Godot.</summary>
public readonly struct View
{
    public readonly Vector3 P, F, R, U; readonly float _tx, _ty, _kx, _ky;
    public View(Camera3D c, float aspect, float margin = .06f) { var t = c.GlobalTransform; P = t.Origin; F = -t.Basis.Z; R = t.Basis.X; U = t.Basis.Y; _ty = MathF.Tan(Mathf.DegToRad(c.Fov) / 2) + margin; _tx = _ty * aspect; _kx = MathF.Sqrt(1 + _tx * _tx); _ky = MathF.Sqrt(1 + _ty * _ty); }
    /// <summary>Vrai si une colonne (base, hauteur, rayon) peut être visible.</summary>
    public bool Column(Vector3 b, float h, float r)
    {
        var a = b - P; var t = a + new Vector3(0, h, 0); float az = a.Dot(F), tz = t.Dot(F); if (az < -r && tz < -r) return false; float ax = a.Dot(R), tx = t.Dot(R), ay = a.Dot(U), ty = t.Dot(U), kx = r * _kx, ky = r * _ky;
        return !(ax > az * _tx + kx && tx > tz * _tx + kx) && !(-ax > az * _tx + kx && -tx > tz * _tx + kx) && !(ay > az * _ty + ky && ty > tz * _ty + ky) && !(-ay > az * _ty + ky && -ty > tz * _ty + ky);
    }
}
