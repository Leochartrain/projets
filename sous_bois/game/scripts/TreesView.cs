using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Arbres et arbustes : quatre niveaux de détail continus, doublures légères pour les ombres.</summary>
public sealed class TreesView
{
    public static string Nom(Species s) => s switch { Species.Oak => "chene", Species.Beech => "hetre", Species.Hornbeam => "charme", Species.Birch => "bouleau", Species.Pine => "pin", Species.Hazel => "noisetier", _ => "houx" };
    sealed class Model { public Batch[] Wood = [], Cards = []; public Batch? Near, Twigs, ShadeWood, ShadeLeaf; public float Height, Crown; }
    readonly List<Model> _trees = [], _shrubs = []; readonly Forest _f; readonly float[] _tb, _sb; readonly Node3D _root; readonly List<Batch> _all = [];
    static readonly Dictionary<Species, ShaderMaterial> _bark = [], _leaf = [], _leafS = [], _near = [], _shade = []; static ShaderMaterial _shadeWood = null!;
    /// <summary>Hiver : sans feuilles, les rameaux fins se voient de plus loin.</summary>
    public bool Bare;
    public const float NearCut = 5.2f; static readonly float[] Lod = [12, 24, 46, 92], LodS = [7.5f, 15, 30, 60];
    public int Triangles { get { int t = 0; foreach (var b in _all) if (b.Node.Visible) t += b.Count * b.Triangles; return t; } }

    /// <summary>Mesure : familles à ne pas dessiner, par exemple « bois3 » ou « feuilles ».</summary>
    public void Hide(string[] n) { foreach (var g in new[] { _trees, _shrubs }) foreach (var m in g) { for (int i = 0; i < 4; i++) { if (n.Contains($"bois{i}")) m.Wood[i].Off = true; if (n.Contains($"rameaux{i}")) m.Cards[i].Off = true; } if (n.Contains("feuilles") && m.Near != null) m.Near.Off = true; if (n.Contains("ombres")) m.ShadeWood!.Off = m.ShadeLeaf!.Off = true; } }
    /// <summary>Mesure : triangles par famille et niveau de détail.</summary>
    public string Detail()
    {
        var l = new List<string>(); void Sum(string n, IEnumerable<Batch?> q) { int c = 0, t = 0; foreach (var b in q) if (b != null && b.Node.Visible) { c += b.Count; t += b.Count * b.Triangles; } if (t > 5000) l.Add($"{n} {c} x {t / Math.Max(1, c)} = {t / 1000} k"); }
        foreach (var (n, g) in new[] { ("arbre", _trees), ("arbuste", _shrubs) }) { for (int i = 0; i < 4; i++) Sum($"{n} bois{i}", g.Select(m => m.Wood[i])); for (int i = 0; i < 4; i++) Sum($"{n} rameaux{i}", g.Select(m => m.Cards[i])); Sum($"{n} feuilles", g.Select(m => m.Near)); Sum($"{n} brindilles", g.Select(m => m.Twigs)); Sum($"{n} ombre bois", g.Select(m => m.ShadeWood)); Sum($"{n} ombre feuilles", g.Select(m => m.ShadeLeaf)); }
        return string.Join(", ", l);
    }

    public TreesView(Node3D root, Forest f)
    {
        _root = root; _f = f; Prepare();
        for (int i = 0; i < f.TreeModels.Count; i++) _trees.Add(Build(f.TreeModels[i], false, i)); for (int i = 0; i < f.ShrubModels.Count; i++) _shrubs.Add(Build(f.ShrubModels[i], true, i));
        _tb = Pack(f.Trees); _sb = Pack(f.Shrubs);
    }

    void Prepare() { if (_bark.Count > 0) return; _shadeWood = Gfx.Mat("ombre"); foreach (var s in Enum.GetValues<Species>()) Materials(s); }
    static float[] Pack(List<Plant> l)
    {
        var b = new float[l.Count * 16]; for (int i = 0; i < l.Count; i++) { var p = l[i]; float c = MathF.Cos(p.Yaw) * p.Scale, s = MathF.Sin(p.Yaw) * p.Scale; float[] v = [c, 0, s, p.X, 0, p.Scale, 0, p.Y, -s, 0, c, p.Z, Noise.Rnd(i, 3), Noise.Rnd(i, 7), p.Scale, Noise.Rnd(i, 11)]; v.CopyTo(b, i * 16); }
        return b;
    }

    void Materials(Species s)
    {
        string n = Nom(s), e = s switch { Species.Holly => "hetre", _ => n }, l = s == Species.Pine ? "pin" : n; var mc = Gfx.Tex("ecorces/mousse_c.webp"); var mn = Gfx.Tex("ecorces/mousse_n.webp");
        _bark[s] = Gfx.Mat("bois", ("tex_c", Gfx.Tex($"ecorces/{e}_c.webp")), ("tex_n", Gfx.Tex($"ecorces/{e}_n.webp")), ("moss_c", mc), ("moss_n", mn), ("relief", s switch { Species.Oak => 1f, Species.Pine => 1.4f, Species.Beech or Species.Holly => 1f, _ => 1f }), ("mossy", s switch { Species.Birch or Species.Pine => .55f, Species.Beech or Species.Hazel or Species.Holly => .74f, _ => .95f }),
            ("deep", s switch { Species.Oak => new Vector3(.013f, 1.02f, 2.05f), Species.Pine => new(.009f, .9f, .9f), Species.Beech or Species.Holly => new(0, 1.23f, 2.46f), _ => new(0, 1, 1) }), ("smooth_bark", s is Species.Oak or Species.Pine ? 0f : 1f), ("tint", s switch { Species.Beech => new Vector3(.63f, .595f, .56f), Species.Hornbeam => new(.98f, .98f, 1.02f), Species.Oak => new(.95f, .84f, .69f), Species.Birch => new(.95f, .95f, 1.0f), Species.Hazel => new(.62f, .52f, .44f), Species.Holly => new(.27f, .34f, .21f), _ => Vector3.One }), ("high", s == Species.Pine ? new Vector3(.52f, .25f, .11f) : Vector3.One), ("high_from", s == Species.Pine ? 7f : 999f));
        var tc = Gfx.Tex($"feuilles/{l}_rameau_c.png"); var tn = Gfx.Tex($"feuilles/{l}_rameau_n.png"); var ti = Gfx.Tex($"feuilles/{l}_rameau_i.png"); float ever = s is Species.Pine or Species.Holly ? 1 : 0;
        (Vector3 spring, Vector3 summer, Vector3 fa, Vector3 fb, Vector3 trans) = s switch
        {
            Species.Oak => (new Vector3(1.05f, .92f, .70f), new Vector3(.68f, .63f, .50f), new Vector3(1.05f, .72f, .24f), new Vector3(.72f, .40f, .16f), new Vector3(1.10f, 1.22f, .40f)), Species.Beech => (new Vector3(1.12f, 1.16f, .86f), new Vector3(.81f, .76f, .66f), new Vector3(1.30f, .82f, .20f), new Vector3(1.02f, .46f, .12f), new Vector3(1.05f, 1.32f, .42f)), Species.Hornbeam => (new Vector3(1.0f, 1.0f, .82f), new Vector3(.70f, .67f, .52f), new Vector3(1.35f, 1.05f, .22f), new Vector3(1.0f, .68f, .18f), new Vector3(1.05f, 1.28f, .42f)),
            Species.Birch => (new Vector3(1.0f, 1.05f, .85f), new Vector3(.76f, .73f, .56f), new Vector3(1.45f, 1.12f, .18f), new Vector3(1.25f, .86f, .14f), new Vector3(1.1f, 1.3f, .45f)), Species.Hazel => (new Vector3(1.0f, 1.04f, .84f), new Vector3(.78f, .73f, .57f), new Vector3(1.25f, 1.0f, .26f), new Vector3(.95f, .70f, .22f), new Vector3(1.05f, 1.28f, .42f)), Species.Holly => (new Vector3(1, 1, 1), new Vector3(1, 1, 1), new Vector3(1, 1, 1), new Vector3(1, 1, 1), new Vector3(.35f, .45f, .16f)), _ => (new Vector3(.9f, 1, .9f), new Vector3(.85f, .95f, .85f), new Vector3(1, 1, 1), new Vector3(1, 1, 1), new Vector3(.5f, .6f, .25f)),
        };
        ShaderMaterial Leaf(Texture2D c, Texture2D no, float[] lod, bool near, bool shrub) => Gfx.Mat(near || shrub ? "feuillage" : "feuillage_haut", ("tex_c", c), ("tex_n", no), ("tex_i", ti), ("spring", spring), ("summer", summer), ("fall_a", fa), ("fall_b", fb), ("trans", trans), ("lod", new Vector4(lod[0], lod[1], lod[2], lod[3])), ("evergreen", ever), ("gloss", s == Species.Holly ? .30f : .52f), ("waxy", s == Species.Holly ? 1f : 0f), ("thin", s switch { Species.Beech => 0f, Species.Pine => .085f, Species.Birch => .06f, Species.Holly => .055f, _ => .022f }), ("leaves3d", near), ("near_cut", shrub ? NearCut : 0f), ("keep_dead", shrub && s is Species.Beech or Species.Hornbeam && shrub ? .72f : 0f));
        _leaf[s] = Leaf(tc, tn, Lod, false, false); _leafS[s] = Leaf(tc, tn, LodS, false, true); _shade[s] = Gfx.Mat("ombre", ("tex_c", tc), ("tex_n", tn), ("leafy", true), ("evergreen", ever));
        if (s is not Species.Pine) _near[s] = Leaf(Gfx.Tex($"feuilles/{l}_feuille_c.png"), Gfx.Tex($"feuilles/{l}_feuille_n.png"), Lod, true, true);
    }

    /// <summary>Même matériau, tracé plus ou moins tôt : les feuilles proches d'abord, pour que la carte saute celles qu'elles cachent.</summary>
    static ShaderMaterial Rank(ShaderMaterial m, int r) { var q = (ShaderMaterial)m.Duplicate(); q.RenderPriority = r; return q; }
    Batch New(Mesh m, bool shadowOnly = false) { var b = new Batch(_root, m, shadowOnly); _all.Add(b); return b; }
    Model Build(Tree t, bool shrub, int index)
    {
        Mesh K(string n, Func<Mesh> make) => Gfx.Keep($"{(shrub ? "arbuste" : "arbre")} {index} {n}", make); var s = t.Kind; var leaf = shrub ? _leafS[s] : _leaf[s]; var m = new Model { Height = t.Height, Crown = t.Crown };
        m.Wood = [.. Enumerable.Range(0, 4).Select(k => New(K($"bois{k}", () => Gfx.Mesh(t.Wood(k), _bark[s]))))]; int first = shrub ? -30 : -28; m.Cards = [New(K("rameaux0", () => Gfx.Mesh(t.Cards(), Rank(leaf, first)))), New(K("rameaux1", () => Gfx.Mesh(t.Cards(.5f), Rank(leaf, first + 5)))), New(K("rameaux2", () => Gfx.Mesh(t.Cards(.25f), Rank(leaf, first + 10)))), New(K("rameaux3", () => Gfx.Mesh(t.Cards(.13f, true), Rank(leaf, first + 15))))];
        if (shrub && t.Height < 5) { m.Near = New(K("feuilles", () => Gfx.Mesh(t.Leaves(), Rank(_near[s], -40)))); }
        if (shrub) m.Twigs = New(K("brindilles", () => Gfx.Mesh(t.Twigs(5.5f), _bark[s])));
        m.ShadeWood = New(K("ombre bois", () => Gfx.Mesh(t.Wood(2), _shadeWood)), true); m.ShadeLeaf = New(K("ombre feuilles", () => Gfx.Mesh(t.Cards(shrub ? .42f : .25f), _shade[s])), true); return m;
    }

    /// <summary>L'ombre portée de cette plante touche-t-elle ce qu'on voit de près ?</summary>
    static bool Shades(in View v, Vector3 o, Vector3 down, float reach, float c, float far)
    {
        for (float s = 0; ; s += c + 3) { if (s > reach) s = reach; var q = o + down * s; float dx = q.X - v.P.X, dz = q.Z - v.P.Z, d = dx * dx + dz * dz; if (d < (far + c) * (far + c) && (d < 9 || v.Column(q - Vector3.Up * 4, 9, c + 1.5f))) return true; if (s >= reach) return false; }
    }

    int[] _ti = [], _si = []; Vector3 _sorted = new(1e9f, 0, 0);
    void Sort(Vector3 e)
    {
        if ((e - _sorted).LengthSquared() < 4) return; _sorted = e; int[] By(List<Plant> l) { var k = new float[l.Count]; var o = new int[l.Count]; for (int i = 0; i < k.Length; i++) { float dx = l[i].X - e.X, dz = l[i].Z - e.Z; k[i] = dx * dx + dz * dz; o[i] = i; } Array.Sort(k, o); return o; }
        _ti = By(_f.Trees); _si = By(_f.Shrubs);
    }

    public void Update(in View v, Vector3 toSun)
    {
        foreach (var b in _all) b.Begin(); var e = v.P; var down = new Vector3(-toSun.X, 0, -toSun.Z); float hz = MathF.Max(down.Length(), .05f); down /= hz; float rise = toSun.Y / hz;
        Sort(e); foreach (int i in _ti)
        {
            var p = _f.Trees[i]; var o = new Vector3(p.X, p.Y, p.Z); float dx = p.X - e.X, dz = p.Z - e.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d > 330) continue; var m = _trees[p.Variant]; var t = _tb.AsSpan(i * 16, 16); float c = m.Crown * p.Scale;
            if (d < 86 && Shades(v, o, down, MathF.Min(44, p.H / MathF.Max(rise, .05f)), c, 36)) { m.ShadeWood!.Add(t, i); m.ShadeLeaf!.Add(t, i); }
            if (!v.Column(o, p.H, c)) continue; m.Wood[d < 15 ? 0 : d < 48 ? 1 : d < 115 ? 2 : 3].Add(t, i); m.Cards[d < Lod[1] ? 0 : d < Lod[2] ? 1 : d < Lod[3] ? 2 : 3].Add(t, i);
        }
        foreach (int i in _si)
        {
            var p = _f.Shrubs[i]; float dx = p.X - e.X, dz = p.Z - e.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d > (p.H > 4.5f ? 190 : 125)) continue; var m = _shrubs[p.Variant]; var t = _sb.AsSpan(i * 16, 16); float c = m.Crown * p.Scale + .4f; if (d < 34 && Shades(v, new(p.X, p.Y, p.Z), down, MathF.Min(14, p.H / MathF.Max(rise, .05f)), c, 30)) { m.ShadeWood!.Add(t, i); m.ShadeLeaf!.Add(t, i); }
            if (d > 60 && p.H < 1.2f || !v.Column(new(p.X, p.Y, p.Z), p.H, c)) continue; if (d < (p.H > 4.5f ? 60 : 30)) m.Wood[d < 8 ? 0 : d < 30 ? 1 : 2].Add(t, i); if (m.Near != null && d < NearCut + .5f) m.Near.Add(t, i); if (d < (Bare ? 12 : m.Near != null ? NearCut + .5f : 0)) m.Twigs!.Add(t, i);
            if (m.Near == null || d > NearCut - .6f) m.Cards[d < LodS[1] ? 0 : d < LodS[2] ? 1 : d < LodS[3] ? 2 : 3].Add(t, i);
        }
        foreach (var b in _all) b.End();
    }
}
