using System.Threading.Tasks;
using Godot;
using SousBois.Sim;
using V3 = System.Numerics.Vector3; using V2 = System.Numerics.Vector2; using V4 = System.Numerics.Vector4;
namespace SousBois;

/// <summary>Toiles et araignées à l'écran. Une toile n'est maillée qu'à l'approche : au-delà de dix mètres, plus rien ne s'en voit.</summary>
public sealed class WebView
{
    sealed class Shown { public Task<MeshData>? Job; public MeshInstance3D? Node; public ShaderMaterial? Mat; }
    readonly Webs _s; readonly Wind _wind; readonly Node3D _root; readonly Shown[] _w; readonly Batch[] _b = new Batch[3]; readonly Batch _prey; int _frame;
    public WebView(Node3D root, Webs s, Wind wind)
    {
        (_s, _wind, _root) = (s, wind, root); _w = [.. s.All.Select(_ => new Shown())]; for (int k = 0; k < 3; k++) _b[k] = new(root, Gfx.Keep($"araignee {k}", () => Gfx.Mesh(Spider((WebKind)k), Gfx.Mat("araignee", ("kind", k)))), false, true); _prey = new(root, Gfx.Keep("proie", () => { var m = new MeshData(); Ball(m, default, new(.16f, .16f, .30f), 8, 6, _ => new(.50f, .48f, .44f, .5f)); return Gfx.Mesh(m, Gfx.Mat("araignee", ("kind", 3))); }));
    }
    const float Reach = 10;
    /// <param name="zoom">Rapprochement de la visée : une toile se voit alors de plus loin.</param>
    public void Sync(in View v, float zoom)
    {
        _frame++; foreach (var b in _b) b.Begin(); _prey.Begin(); Span<float> t = stackalloc float[16]; bool busy = _w.Any(w => w.Job is { IsCompleted: false }); for (int i = 0; i < _w.Length; i++)
        {
            var w = _s.All[i]; var o = _w[i]; float d = (w.Hub.G() - v.P).Length() / zoom; if (d > Reach * 1.8f && o.Node != null) Drop(o); if (d > Reach * 1.3f) continue;
            if (o.Node == null && o.Job == null && !busy) { o.Job = Task.Run(() => Mesh(w)); busy = true; } if (o.Node == null && o.Job is { IsCompletedSuccessfully: true } j) Show(o, w, j.Result); if (o.Node == null) continue;
            o.Node.Visible = d < Reach; if (d >= Reach) continue; o.Mat!.SetShaderParameter("fade", Relief.Smoothstep(Reach, Reach * .75f, d)); if (d > 7 || !v.Column(w.Hub.G() - new Vector3(0, w.R, 0), w.R * 2, w.R)) continue;
            // l'araignée se tient sous la toile inclinée, ou du côté du sentier quand la toile est verticale
            var p = w.Point(w.At); p += _wind.Local(0, 0) < 0 ? default : w.Drift(_wind, p); var n = w.N; if (n.Y > .25f) n = -n; float c = MathF.Cos(w.Head), s = MathF.Sin(w.Head); var z = V3.Normalize(w.Side * c + w.Up * s); var x = V3.Cross(n, z); float k = w.Size; Put(t, x, n, z, p + n * (k * .20f), k); bool walks = w.Doing is not ("attend au moyeu" or "attend sous la nappe" or "cachée au bord" or "mange au centre" or "sent vibrer un fil"); t[12] = w.Walked / k * .42f; t[13] = walks ? 1 : .05f; t[14] = t[15] = 0; _b[(int)w.Kind].Add(t, _frame);
            if (w.Caught) { var q = w.Point(w.Prey); q += w.Drift(_wind, q); Put(t, x, n, z, q + n * .0008f, MathF.Min(k, .006f)); t[12] = t[13] = t[14] = t[15] = 0; _prey.Add(t, _frame); }
        }
        foreach (var b in _b) b.End(); _prey.End();
    }
    static void Put(Span<float> t, V3 x, V3 y, V3 z, V3 p, float s) { t[0] = x.X * s; t[1] = y.X * s; t[2] = z.X * s; t[3] = p.X; t[4] = x.Y * s; t[5] = y.Y * s; t[6] = z.Y * s; t[7] = p.Y; t[8] = x.Z * s; t[9] = y.Z * s; t[10] = z.Z * s; t[11] = p.Z; }
    /// <summary>Prépare tout de suite les toiles autour d'un point, pour les captures.</summary>
    public void Ready(Vector3 at) { for (int i = 0; i < _w.Length; i++) if (_w[i].Node == null && (_s.All[i].Hub.G() - at).Length() < Reach * 3) Show(_w[i], _s.All[i], Mesh(_s.All[i])); }
    /// <summary>Tout est libéré ici, sans attendre le ramasse-miettes, qui le ferait depuis un autre fil.</summary>
    static void Drop(Shown o) { var mesh = o.Node!.Mesh; o.Node.Mesh = null; o.Node.Free(); mesh.Dispose(); o.Mat!.Dispose(); (o.Node, o.Mat, o.Job) = (null, null, null); }
    void Show(Shown o, Web w, MeshData m)
    {
        Vector4 T(Tie q) => new(q.P.X, q.P.Y, q.P.Z, q.Sway); o.Mat = Gfx.Mat("toile", ("tie_a", T(w.Ties[0])), ("tie_b", T(w.Ties[1])), ("tie_c", T(w.Ties[2])), ("phases", new Vector3(w.Ties[0].Phase, w.Ties[1].Phase, w.Ties[2].Phase)), ("root", w.Root.G()), ("face", w.N.G()), ("size", w.R)); o.Mat.RenderPriority = 20; /* après toutes les feuilles */
        o.Node = new() { Mesh = Gfx.Mesh(m, o.Mat), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled, ExtraCullMargin = .3f }; _root.AddChild(o.Node);
    }
    /// <summary>Un ruban par bout de fil ; le shader le tourne vers l'œil et y dessine les gouttes.</summary>
    static MeshData Mesh(Web w)
    {
        var m = new MeshData(); foreach (var s in w.Threads)
        {
            var d = V3.Normalize(s.B - s.A); float l = V3.Distance(s.A, s.B); if (l < 1e-5f) continue; int k = m.P.Count; for (int i = 0; i < 4; i++) { var p = i < 2 ? s.A : s.B; m.Add(p, d, new(1, 0, 0, 1), new(i % 2 * 2 - 1, s.Along + (i < 2 ? 0 : l)), w.Hold(p), new(s.Drop * 1000, s.Step * 1000)); m.O.Add(new(s.Id, s.Rank, s.Pitch)); } m.Tri(k, k + 1, k + 2); m.Tri(k + 1, k + 3, k + 2);
        }
        return m;
    }

    // ---------- l'araignée : longueur du corps = 1, tête vers +z, dos vers +y
    static void Ball(MeshData m, V3 c, V3 r, int a, int b, Func<V3, V4> color, Func<V3, V2>? map = null, float egg = 0) { int k = m.P.Count; for (int j = 0; j <= b; j++) for (int i = 0; i <= a; i++) { float t = i * MathF.Tau / a, f = j * MathF.PI / b; var o = new V3(MathF.Sin(f) * MathF.Cos(t), MathF.Sin(f) * MathF.Sin(t), MathF.Cos(f)); m.Add(c + o * r * new V3(1 + egg * o.Z * (1 - o.Z * o.Z), 1, 1), V3.Normalize(o / r), new(1, 0, 0, 1), default, color(o), map?.Invoke(o) ?? new(9, 9)); } for (int j = 0; j < b; j++) for (int i = 0; i < a; i++) { int o = k + j * (a + 1) + i, p = o + a + 1; m.Tri(o, p, o + 1); m.Tri(o + 1, p, p + 1); } }
    static MeshData Spider(WebKind kind)
    {
        var m = new MeshData(); var (belly, at, head, leg, ring, long_) = kind switch { WebKind.Araneus => (new V3(.215f, .185f, .30f), new V3(0, .05f, -.22f), new V3(.30f, .185f, .085f), new V3(.40f, .24f, .105f), new V3(.10f, .055f, .028f), new[] { 1.45f, 1.35f, .82f, 1.22f }), WebKind.Linyphia => (new(.125f, .145f, .27f), new(0, .06f, -.22f), new(.27f, .17f, .075f), new(.36f, .23f, .10f), new(.30f, .19f, .08f), [2.0f, 1.8f, 1.05f, 1.55f]), _ => (new(.150f, .150f, .28f), new(0, .04f, -.21f), new(.36f, .25f, .115f), new(.44f, .32f, .16f), new(.16f, .10f, .05f), [2.15f, 1.85f, 1.0f, 1.45f]) };
        // abdomen en œuf, le plus large aux « épaules » ; le dessin du dos est fait par le shader
        Ball(m, at, belly, 18, 14, _ => new(ring, .35f), o => new(o.X, o.Z), kind == WebKind.Araneus ? .34f : .18f); Ball(m, new(0, 0, .20f), new(.135f, .095f, .20f), 12, 9, _ => new(head, .3f), o => new(o.X + 4, o.Z), -.2f); for (int s = -1; s <= 1; s += 2) Ball(m, new(s * .05f, -.045f, .40f), new(.035f, .05f, .055f), 6, 5, _ => new(head * .5f, 0));
        // pattes : les deux premières paires vers l'avant, la troisième courte et de côté, la quatrième vers l'arrière ; les griffes touchent la toile, du côté du ventre
        float[] aim = [.62f, 1.02f, 1.62f, 2.52f], beat = [0, .5f, .06f, .56f]; for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 4; i++)
            {
                float a = aim[i], l = long_[i]; V3 D(float az, float up) => new(s * MathF.Sin(az) * MathF.Cos(up), MathF.Sin(up), MathF.Cos(az) * MathF.Cos(up)); var p0 = new V3(s * .10f, -.03f, .30f - i * .075f); var p1 = p0 + D(a, .75f) * (l * .34f); var p2 = p1 + D(a * .97f, -.18f) * (l * .34f); var p3 = p2 + D(a * .93f, 0) * (l * .30f); p3.Y = -.20f; float off = (beat[i] + (s > 0 ? .5f : 0)) % 1; V3[] q = [p0, Bend(p0, p1, .3f), p1, Bend(p1, p2, .3f), p2, Bend(p2, p3, .15f), p3]; static V3 Bend(V3 a, V3 b, float k) => (a + b) / 2 + new V3(0, V3.Distance(a, b) * .12f * k, 0);
                for (int k = 0; k < q.Length - 1; k++) { var d = V3.Normalize(q[k + 1] - q[k]); var x = V3.Normalize(V3.Cross(d, V3.UnitY + V3.UnitX * .01f)); var y = V3.Cross(d, x); int b = m.P.Count; for (int e = 0; e < 2; e++) { float w = (k + e) / 6f, r = float.Lerp(.030f, .010f, MathF.Pow(w, .7f)) * (kind == WebKind.Araneus ? 1.35f : 1); bool dark = kind != WebKind.Linyphia && (k is 1 or 3 or 5); var c = new V4(dark ? ring : leg, .35f); for (int j = 0; j < 4; j++) { float t = j * MathF.Tau / 4; var o = x * MathF.Cos(t) + y * MathF.Sin(t); m.Add(q[k + e] + o * r, o, new(1, 0, 0, 1), new(off, w), c, new(9, 9)); } } for (int j = 0; j < 4; j++) { int f = (j + 1) % 4; m.Tri(b + j, b + 4 + j, b + f); m.Tri(b + f, b + 4 + j, b + 4 + f); } }
            }
        return m;
    }
}
