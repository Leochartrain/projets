using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Outils de mesure : douze points de vue fixes, et parcours chronométré du sentier.</summary>
public sealed partial class Main
{
    Action<float>? _tool; public Camera3D Camera => _cam;
    /// <summary>Distance le long du sentier, angle par rapport à la marche, inclinaison, hauteur d'œil, champ.</summary>
    static readonly (string Name, float S, float Yaw, float Pitch, float Eye, float Fov)[] Views = [("depart", 6, 0, -4, 1.66f, 58), ("sol", 30, 8, -52, 1.2f, 50), ("vallon", 52, 35, -8, 1.66f, 58), ("ruisseau", 78, 50, -18, 1.6f, 58), ("souche", 120, -40, -16, 1.5f, 55), ("amphitheatre", 165, 20, 4, 1.66f, 62), ("cimes", 205, 0, 62, 1.6f, 70), ("versant", 262, -25, -3, 1.66f, 58), ("contrejour", 315, 70, 2, 1.66f, 50), ("houx", 352, -60, -8, 1.5f, 50), ("tronc", 398, 30, 0, 1.6f, 40), ("lisiere", 445, 10, -2, 1.66f, 58)];

    void StartTools() { Input.MouseMode = Input.MouseModeEnum.Visible; RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true); if (Has("capture")) StartCapture(); else StartBench(); if (Has("sansherbe")) _herbs.Skip = Arg("sansherbe").Split(','); }
    void Aim(float s, float yaw, float pitch, float eye, float fov) { var (p, d) = Relief.OnTrail(s); _walker.P = new(p.X, p.Y); _walker.Yaw = MathF.Atan2(-d.X, -d.Y) - Mathf.DegToRad(yaw); _walker.Pitch = Mathf.DegToRad(pitch); _walker.Eye = eye; _walker.Speed = 0; _cam.Fov = fov; _walker.Place(0); _snap = true; }

    /// <summary>Va voir une bête : distance, angle autour d'elle, hauteur d'œil et champ (--chez="renardeau:5,30;faon:2.5"). Choisit l'angle le plus dégagé si aucun n'est donné.</summary>
    void Visit(Mammal m, float dist, float angle, float eye, float fov)
    {
        Fauna.Eye = m.Pos; for (int i = 0; i < 90; i++) Fauna.Step(1 / 60f); float best = -1; var at = m.P; for (int k = 0; k < 24; k++) { if (angle != 0 && k > 0) break; float a = m.Yaw + (angle != 0 ? Mathf.DegToRad(angle) : k * Mathf.Tau / 24); var p = m.P + Quadruped.Dir(a) * dist; float h = Relief.Height(p.X, p.Y) + eye, s = Fauna.Free(new(p.X, h, p.Y), m.EyeAt) * (Fauna.Clear(p.X, p.Y, .5f) > 0 ? .2f : 1) * (1 + .25f * MathF.Cos(a - m.Yaw - .9f)) * (.4f + Cover.SkyAt(new(m.P.X, m.Pos.Y + 1, m.P.Y))); if (s > best) { best = s; at = p; } }
        _walker.P = new(at.X, at.Y); _walker.Eye = eye; _walker.Speed = 0; var o = new Vector3(at.X, Relief.Height(at.X, at.Y) + eye, at.Y); var d = m.EyeAt.G() - o; _walker.Yaw = MathF.Atan2(-d.X, -d.Z); _walker.Pitch = MathF.Atan2(d.Y, new Vector2(d.X, d.Z).Length()); _cam.Fov = fov; _walker.Place(0); _snap = true; GD.Print($"CHEZ {m.Skin} : {m.Doing}");
    }

    Stage? _stage;
    void StartCapture()
    {
        var dir = Arg("capture"); var list = Has("at") ? new List<(string, float, float, float, float, float)>() : [.. Views]; if (Has("views")) { var k = Arg("views").Split(','); list = [.. Views.Where((v, i) => k.Contains(v.Name) || k.Contains($"{i + 1}"))]; }
        if (Has("at")) foreach (var (a, i) in Arg("at").Split(';').Select((a, i) => (a, i))) { var f = a.Split(',').Select(F).ToArray(); list.Add(($"vue{i + 1}", f[0], f.Length > 1 ? f[1] : 0, f.Length > 2 ? f[2] : 0, f.Length > 3 ? f[3] : 1.66f, f.Length > 4 ? f[4] : 58)); }
        var chez = new List<Mammal>(); if (Has("chez")) { float mn = F(Arg("matin", "240")); for (float t = 0; t < mn; t += .05f) Fauna.Step(.05f); foreach (var m in Fauna.Mammals) GD.Print($"BETE {m.Skin,-10} {m.Doing,-18} {(m.Gone ? "absente" : "")} x {m.P.X:0} z {m.P.Y:0}, sentier a {Relief.TrailAt(m.P.X, m.P.Y):0} m"); list.Clear(); foreach (var a in Arg("chez").Split(';')) { var f = a.Split(':'); var g = f.Length > 1 ? f[1].Split(',').Select(F).ToArray() : []; int nth = f[0][^1] is >= '0' and <= '9' ? f[0][^1] - '0' : 0; var m = Fauna.Mammals.Where(x => x.Skin == f[0].TrimEnd('0', '1', '2', '3', '4', '5') && !x.Gone).Skip(nth).FirstOrDefault(); if (m == null) continue; chez.Add(m); list.Add(($"{a.Replace(':', '_').Replace(',', '_')}", g.Length > 0 ? g[0] : 6, g.Length > 1 ? g[1] : 0, 0, g.Length > 2 ? g[2] : 1.2f, g.Length > 3 ? g[3] : 40)); } }
        if (Has("terriers")) { list.Clear(); foreach (var (sc, p, from, s) in Fauna.DenSites((int)F(Arg("terriers")))) { var (_, d) = Relief.OnTrail(s); float to = MathF.Atan2(-(p.X - from.X), -(p.Y - from.Y)), cap = MathF.Atan2(-d.X, -d.Y); float dist = System.Numerics.Vector2.Distance(p, from); list.Add(($"site{list.Count}", s, Mathf.RadToDeg(cap - to), Mathf.RadToDeg(MathF.Atan2(Relief.Height(p.X, p.Y) + .4f - Relief.Height(from.X, from.Y) - 1.6f, dist)), 1.6f, 26)); GD.Print($"SITE {list.Count - 1} score {sc:0.00} x {p.X:0.0} z {p.Y:0.0} sentier {s:0} distance {dist:0} pente {Relief.Slope(p.X, p.Y):0.00}"); } }
        int v = -1, frame = 0, wait = (int)F(Arg("frames", "14")); double gpu = 0, cpu = 0; int n = 0; _time = F(Arg("time", "20"));
        _tool = dt =>
        {
            if (v >= 0 && frame > 4) { gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()); cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(GetViewport().GetViewportRid()); n++; }
            if (v < 0 || ++frame >= wait)
            {
                if (v >= 0) { var img = GetViewport().GetTexture().GetImage(); var f = $"{dir}{list[v].Item1}.png"; img.SavePng(f); GD.Print($"VUE {list[v].Item1,-13} gpu {gpu / Math.Max(1, n):0.0} ms cpu {cpu / Math.Max(1, n):0.0} ms, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame) / 1000} k triangles, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} appels, herbes {_herbs.Triangles / 1000} k, arbres {_trees.Triangles / 1000} k, video {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} Mo, expo {_eye:0.00}"); if (Has("detail")) GD.Print("  " + _herbs.Detail()); }
                if (++v >= list.Count) { _tool = _ => { }; GetTree().Quit(); return; } var c = list[v]; if (chez.Count > 0) Visit(chez[v], c.Item2, c.Item3, c.Item5, c.Item6); else Aim(c.Item2, c.Item3, c.Item4, c.Item5, c.Item6); if (Has("betes")) { _stage ??= new(this, Group("betes"), Arg("betes")); _stage.Place(); _stage.Sync(); } frame = 0; gpu = cpu = 0; n = 0;
            }
        };
    }

    /// <summary>Marche accélérée sur tout le sentier : images par seconde, 1 % les plus lentes, mémoire vidéo.</summary>
    void StartBench()
    {
        float s = 0, len = Relief.TrailLength, secs = F(Arg("bench", "40")), t = -2; var ms = new List<float>(); double gpu = 0; long top = 0; DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); ulong last = Time.GetTicksUsec(); _snap = false;
        _tool = dt =>
        {
            ulong now = Time.GetTicksUsec(); float d = (now - last) / 1000f; last = now; t += d / 1000; s = MathF.Max(0, t) / secs * len; var (p, dir) = Relief.OnTrail(s); var (p2, d2) = Relief.OnTrail(s + 3); _walker.P = new(p.X, p.Y); _walker.Yaw = Mathf.LerpAngle(_walker.Yaw, MathF.Atan2(-d2.X, -d2.Y), MathF.Min(1, d / 300)); _walker.Pitch = -.05f; _walker.Speed = 1.3f; _walker.Place(d / 1000);
            if (t > 0) { ms.Add(d); gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()); top = Math.Max(top, (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed)); }
            if (t > secs) { ms.Sort(); int k = ms.Count; float avg = ms.Average(), low = ms.Skip(k * 99 / 100).Average(); GD.Print($"PARCOURS {k} images, moyenne {1000 / avg:0} i/s, 1 % lentes {1000 / low:0} i/s, pire {ms[^1]:0.0} ms, carte {gpu / k:0.0} ms, video {top / 1048576} Mo, memoire {OS.GetStaticMemoryUsage() / 1048576} Mo + .NET {GC.GetTotalMemory(false) / 1048576} Mo"); _tool = _ => { }; GetTree().Quit(); }
        };
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_tool != null) return; if (e is InputEventMouseMotion m && Input.MouseMode == Input.MouseModeEnum.Captured) _walker.Look(m.Relative); else if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) GetTree().Quit();
    }
}
