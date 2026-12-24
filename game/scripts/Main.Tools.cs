using Godot;
using SousBois.Sim;
using V3 = System.Numerics.Vector3;
namespace SousBois;

/// <summary>Outils de mesure : douze points de vue fixes, et parcours chronométré du sentier.</summary>
public sealed partial class Main
{
    Action<float>? _tool; public Camera3D Camera => _cam;
    /// <summary>Distance le long du sentier, angle par rapport à la marche, inclinaison, hauteur d'œil, champ.</summary>
    static readonly (string Name, float S, float Yaw, float Pitch, float Eye, float Fov)[] Views = [("depart", 6, 0, -4, 1.66f, 58), ("sol", 30, 8, -52, 1.2f, 50), ("vallon", 52, 35, -8, 1.66f, 58), ("ruisseau", 78, 50, -18, 1.6f, 58), ("souche", 120, -40, -16, 1.5f, 55), ("amphitheatre", 165, 20, 4, 1.66f, 62), ("cimes", 205, 0, 62, 1.6f, 70), ("versant", 262, -25, -3, 1.66f, 58), ("contrejour", 315, 70, 2, 1.66f, 50), ("houx", 352, -60, -8, 1.5f, 50), ("tronc", 398, 30, 0, 1.6f, 40), ("lisiere", 445, 10, -2, 1.66f, 58)];

    /// <summary>Essai automatique (--essai) : le jeu normal, son coupé, menu ouvert, puis passage par les quatre saisons.</summary>
    static int _trial; float _trialT; void Trial(float dt)
    {
        _trialT += dt; if (Ear != null) Ear.Volume = 0; if (_trialT is > 1.5f and < 90 && _menu is { Open: false }) { _menu.Toggle(); } if (_trialT > 4 && _trialT < 90) { _trialT = 100; GetViewport().GetTexture().GetImage().SavePng($"{Arg("essai")}essai-{Season}.png"); GD.Print($"ESSAI {Season} : {Engine.GetFramesPerSecond()} i/s, son {Ear?.Voices} voix {Ear?.Mix.Count} sources, {OS.GetStaticMemoryUsage() / 1048576} Mo + .NET {GC.GetTotalMemory(false) / 1048576} Mo, video {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} Mo"); if (++_trial > 4) { GetTree().Quit(); return; } Set.Season = (Season)(_trial % 4); Set.Hour = -1; Settings.Forced = Set; Reload(); }
    }
    void StartTools() { Input.MouseMode = Input.MouseModeEnum.Visible; RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true); if (Has("ecoute")) { _tool = _ => { }; Listen(Arg("capture"), F(Arg("ecoute")), F(Arg("depuis", "40"))); } else if (Has("capture")) StartCapture(); else StartBench(); if (Has("sansherbe")) _herbs.Skip = Arg("sansherbe").Split(','); }
    /// <summary>Écoute sans attendre (--ecoute=60) : simule une minute de promenade et l'écrit en WAV, pour contrôler niveaux et spectre.</summary>
    void Listen(string file, float secs, float s0)
    {
        Ear.Only = Arg("sons"); StartEar(true); Aim(s0, 0, 0, 1.66f, 58); GD.Print($"ECOUTE {Ear!.Voices} fichiers de voix"); var o = new float[Mixer.Block * 2]; var pcm = new List<short>(); float t = 0, acc = 0, s = s0; bool still = Has("assis"); Ear.Mix.Volume = Ear.Volume; int cries = 0; Fauna.Heard += c => { if (c.Say != null) cries++; };
        while (t < secs) { acc += Mixer.Block / (float)Mixer.Rate; t += Mixer.Block / (float)Mixer.Rate; while (acc > 1 / 60f) { acc -= 1 / 60f; const float dt = 1 / 60f; _time += dt; Wind.Force = Seasons.Of(Season).Wind; Wind.T = _time; if (!still) { s += 1.2f * dt; var (p, d) = Relief.OnTrail(s); _walker.P = new(p.X, p.Y); _walker.Yaw = MathF.Atan2(-d.X, -d.Y); _walker.Speed = 1.2f; } else _walker.Speed = 0; _walker.Place(dt); _fauna.Step(dt, _walker, still ? t : 0); var b = _cam.GlobalBasis; Fauna.Eye = _cam.GlobalPosition.N(); Ear.Step(dt, _cam.GlobalPosition, b.X, -b.Z); } Ear.Mix.Render(o); foreach (var v in o) pcm.Add((short)(v * 32000)); }
        using var f = new System.IO.BinaryWriter(System.IO.File.Create(file)); int n = pcm.Count * 2; f.Write("RIFF"u8); f.Write(36 + n); f.Write("WAVEfmt "u8); f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(Mixer.Rate); f.Write(Mixer.Rate * 4); f.Write((short)4); f.Write((short)16); f.Write("data"u8); f.Write(n); foreach (var v in pcm) f.Write(v); GD.Print($"ECOUTE {file} : {secs:0} s, {cries} phrases"); GetTree().Quit();
    }
    void Aim(float s, float yaw, float pitch, float eye, float fov) { var (p, d) = Relief.OnTrail(s); _walker.P = new(p.X, p.Y); _walker.Yaw = MathF.Atan2(-d.X, -d.Y) - Mathf.DegToRad(yaw); _walker.Pitch = Mathf.DegToRad(pitch); _walker.Eye = eye; _walker.Speed = 0; _cam.Fov = fov; _walker.Place(0); _snap = true; }

    /// <summary>Va voir une bête : distance, angle autour d'elle, hauteur d'œil et champ (--chez="renardeau:5,30;faon:2.5"). Choisit l'angle le plus dégagé si aucun n'est donné.</summary>
    void Visit(Mammal m, float dist, float angle, float eye, float fov)
    {
        Fauna.Eye = m.Pos; for (int i = 0; i < 90; i++) Fauna.Step(1 / 60f); float best = -1; var at = m.P; for (int k = 0; k < 24; k++) { if (angle != 0 && k > 0) break; float a = m.Yaw + (angle != 0 ? Mathf.DegToRad(angle) : k * Mathf.Tau / 24); var p = m.P + Quadruped.Dir(a) * dist; float h = Relief.Height(p.X, p.Y) + eye, s = Fauna.Free(new(p.X, h, p.Y), m.EyeAt) * (Fauna.Clear(p.X, p.Y, .5f) > 0 ? .2f : 1) * (1 + .25f * MathF.Cos(a - m.Yaw - .9f)) * (.4f + Cover.SkyAt(new(m.P.X, m.Pos.Y + 1, m.P.Y))); if (s > best) { best = s; at = p; } }
        _walker.P = new(at.X, at.Y); _walker.Eye = eye; _walker.Speed = 0; var o = new Vector3(at.X, Relief.Height(at.X, at.Y) + eye, at.Y); var d = m.EyeAt.G() - o; _walker.Yaw = MathF.Atan2(-d.X, -d.Z); _walker.Pitch = MathF.Atan2(d.Y, new Vector2(d.X, d.Z).Length()); _cam.Fov = fov; _walker.Place(0); _snap = true; GD.Print($"CHEZ {m.Skin} : {m.Doing}");
    }

    /// <summary>Même chose pour un oiseau ; la hauteur d'œil est comptée depuis l'oiseau.</summary>
    void VisitBird(Bird b, float dist, float angle, float eye, float fov)
    {
        for (int i = 0; i < 1200 && (b.Flying || i < 30); i++) Fauna.Step(1 / 60f); VisitAt(b.Pos, b.EyeAt, b.Fwd, b.Up, $"{b.Skin} : {b.Doing}", dist, angle, eye, fov);
    }
    void VisitAt(System.Numerics.Vector3 pos, System.Numerics.Vector3 eyeAt, System.Numerics.Vector3 fwd, System.Numerics.Vector3 up, string say, float dist, float angle, float eye, float fov)
    {
        var b = (Pos: pos, EyeAt: eyeAt, Fwd: fwd, Up: up); float best = -1; var at = b.Pos; float yaw = MathF.Atan2(-b.Fwd.X, -b.Fwd.Z); for (int k = 0; k < 48; k++) { if (angle != 0 && k > 0) break; if (MathF.Abs(b.Up.Y) < .5f) yaw = MathF.Atan2(-b.Up.X, -b.Up.Z) + (k & 1) * .4f; float a = yaw + (angle != 0 ? Mathf.DegToRad(angle) : k * Mathf.Tau / 24), r = dist * (k < 24 ? 1 : .8f); var q = Quadruped.Dir(a) * r; var p = new System.Numerics.Vector3(b.Pos.X + q.X, b.Pos.Y + eye, b.Pos.Z + q.Y); if (p.Y < Relief.Height(p.X, p.Z) + .12f) continue; float s = Fauna.Free(p, b.EyeAt) * Cover.Through(p, b.EyeAt) * (1 + .5f * MathF.Cos(a - yaw - .9f)) * (.3f + Cover.SkyAt(b.Pos)); if (s > best) { best = s; at = p; } }
        _walker.P = new(at.X, at.Z); _walker.Eye = at.Y - Relief.Height(at.X, at.Z); _walker.Speed = 0; var d = b.EyeAt.G() - at.G(); _walker.Yaw = MathF.Atan2(-d.X, -d.Z); _walker.Pitch = MathF.Atan2(d.Y, new Vector2(d.X, d.Z).Length()); _cam.Fov = fov; _walker.Place(0); _snap = true; GD.Print($"CHEZ {say}, a {b.Pos.Y - Relief.Height(b.Pos.X, b.Pos.Z):0.0} m du sol");
    }

    /// <summary>Planche de postures d'un plumage (--voliere=rougegorge) : douze tenues côte à côte, pour contrôler les articulations.</summary>
    void Aviary(string skin, float s)
    {
        var b0 = Fauna.Birds.Birds.First(b => b.Skin == skin); float L = BirdSkin.Get(skin).Long, w = L * 1.75f, hgt = L * 1.55f; var (p, d) = Relief.OnTrail(s); var o = new Vector3(p.X, Relief.Height(p.X, p.Y) + 1.55f, p.Y); var f = new Vector3(d.X, 0, d.Y); var r = f.Cross(Vector3.Up); float dist = L * 9.5f; var c = o + f * dist;
        var poses = new (string, Action<Bird>)[] { ("repos", b => { }), ("chant", b => { b.Pitch = .25f; b.HeadPitch = .35f; b.Beak = .5f; b.Puff = .5f; b.TailPitch = -.1f; }), ("regard", b => { b.HeadYaw = 1.2f; }), ("toilette dos", b => { b.HeadYaw = 2.35f; b.HeadPitch = -.35f; b.Puff = .6f; }), ("toilette ventre", b => { b.HeadYaw = .5f; b.HeadPitch = -.95f; b.Puff = .6f; }), ("alerte", b => { b.Pitch = .2f; b.TailPitch = .6f; b.Droop = .5f; b.Crouch = b.M.Hip.Y * .3f; }), ("becquete", b => { b.Pitch = -1.05f; b.HeadPitch = -.55f; b.TailPitch = .25f; }), ("tapi", b => { b.Crouch = b.M.Hip.Y * .55f; b.Puff = -.4f; }), ("vol haut", b => { Fly(b); b.Flap = 1.0f; b.Hand = .1f; b.Fold = .1f; }), ("vol milieu", b => { Fly(b); b.Flap = .1f; b.Hand = -.5f; b.Fold = .1f; }), ("vol bas", b => { Fly(b); b.Flap = -.8f; b.Hand = .1f; b.Fold = .2f; }), ("pose", b => { Fly(b); b.Fan = 1; b.Tuck = .15f; b.Pitch = 0; b.Flap = .8f; b.Fold = .15f; b.Hand = .3f; }) };
        static void Fly(Bird b) { b.Air = 1; b.Tuck = 1; b.Pitch = -.5f; b.HeadPitch = .3f; } for (int i = 0; i < poses.Length; i++) { var b = new Bird(Fauna.Birds, b0.K, skin, b0.M, false, false, b0.Home, i) { HeadYaw = 0, HeadPitch = 0, HeadRoll = 0 }; var q = c + r * ((i % 4 - 1.5f) * w) - Vector3.Up * ((i / 4 - 1) * hgt + L * .3f); b.At = new(q.N(), System.Numerics.Vector3.UnitY, default); b.Pos = q.N(); b.Up = System.Numerics.Vector3.UnitY; float turn = (i % 2 == 0 ? 1 : -1) * 2.2f; b.Fwd = (f * MathF.Cos(turn) + r * MathF.Sin(turn)).N(); b.Fold = 1; b.Size = 1; poses[i].Item2(b); var v = new BirdView(_beasts, b); _pose.Add(v); }
        _walker.P = new(p.X, p.Y); _walker.Eye = 1.55f; _walker.Speed = 0; _walker.Yaw = MathF.Atan2(-d.X, -d.Y); _walker.Pitch = 0; _cam.Fov = 2 * Mathf.RadToDeg(MathF.Atan(hgt * 1.65f / dist)); _walker.Place(0); _snap = true;
    }
    readonly List<BirdView> _pose = [];

    Stage? _stage;
    void StartCapture()
    {
        var dir = Arg("capture"); var list = Has("at") ? new List<(string, float, float, float, float, float)>() : [.. Views]; if (Has("views")) { var k = Arg("views").Split(','); list = [.. Views.Where((v, i) => k.Contains(v.Name) || k.Contains($"{i + 1}"))]; }
        if (Has("at")) foreach (var (a, i) in Arg("at").Split(';').Select((a, i) => (a, i))) { var f = a.Split(',').Select(F).ToArray(); list.Add(($"vue{i + 1}", f[0], f.Length > 1 ? f[1] : 0, f.Length > 2 ? f[2] : 0, f.Length > 3 ? f[3] : 1.66f, f.Length > 4 ? f[4] : 58)); }
        var chez = new List<object>(); if (Has("chez")) { float mn = F(Arg("matin", "240")); for (float t = 0; t < mn; t += .05f) Fauna.Step(.05f); foreach (var m in Fauna.Mammals) GD.Print($"BETE {m.Skin,-10} {m.Doing,-18} {(m.Gone ? "absente" : "")} x {m.P.X:0} z {m.P.Y:0}, sentier a {Relief.TrailAt(m.P.X, m.P.Y):0} m"); foreach (var b in Fauna.Birds.Birds) GD.Print($"OISEAU {b.Skin,-18} {b.Doing,-20} x {b.Pos.X:0} z {b.Pos.Z:0} haut {b.Pos.Y - Relief.Height(b.Pos.X, b.Pos.Z):0.0}, sentier a {Relief.TrailAt(b.Pos.X, b.Pos.Z):0} m, {b.Mind.Mood}"); list.Clear(); foreach (var a in Arg("chez").Split(';')) { var f = a.Split(':'); var g = f.Length > 1 ? f[1].Split(',').Select(F).ToArray() : []; int nth = f[0][^1] is >= '0' and <= '9' ? f[0][^1] - '0' : 0; var nom = f[0].TrimEnd('0', '1', '2', '3', '4', '5'); object? m = Fauna.Mammals.Where(x => x.Skin == nom && !x.Gone).Skip(nth).FirstOrDefault(); m ??= Fauna.Birds.Birds.Where(x => x.Skin == nom).Skip(nth).FirstOrDefault(); if (Fauna.Birds.Owl is { } ow && nom.StartsWith("hulotte")) m = nom == "hulotte" ? ow : ow.Young.ElementAtOrDefault(nth); if (nom == "nid") m = (Fauna.Birds.Nest, nth); if (nom == "eau") { int k = (nth * 2 + 1) * Relief.StreamLine.Length / 12; var q = Relief.StreamLine[k]; var q2 = Relief.StreamLine[Math.Min(k + 4, Relief.StreamLine.Length - 1)]; m = (new V3(q.X, Relief.Water(k), q.Y), V3.Normalize(new(q2.X - q.X, 0, q2.Y - q.Y))); } if (nom.StartsWith("herbe.")) { var h = Enum.Parse<Herb>(nom[6..], true); var (o, _) = Relief.OnTrail(20 + nth * 47); (float D, V3 P) best = (999, default); int ci = (int)(o.X / 4), cj = (int)(o.Y / 4); for (int i = -5; i < 5; i++) for (int j = -5; j < 5; j++) foreach (var q in _herbs.Map.Fill(h, ci + i, cj + j, 6)) { float d = System.Numerics.Vector2.Distance(o, new(q.X, q.Z)); if (d < best.D) best = (d, new(q.X, Relief.Height(q.X, q.Z), q.Z)); } if (best.D < 99) m = (best.P, V3.Normalize(new(o.X - best.P.X, 0, o.Y - best.P.Z))); } if (nom == "terrier") m = (new V3(Fauna.Den.P.X, Relief.Height(Fauna.Den.P.X, Fauna.Den.P.Y), Fauna.Den.P.Y), new V3(MathF.Sin(Fauna.Den.Yaw), 0, MathF.Cos(Fauna.Den.Yaw))); if (m == null) continue; chez.Add(m); list.Add(($"{a.Replace(':', '_').Replace(',', '_')}", g.Length > 0 ? g[0] : 6, g.Length > 1 ? g[1] : 0, 0, g.Length > 2 ? g[2] : 1.2f, g.Length > 3 ? g[3] : 40)); } }
        if (Has("terriers")) { list.Clear(); foreach (var (sc, p, from, s) in Fauna.DenSites((int)F(Arg("terriers")))) { var (_, d) = Relief.OnTrail(s); float to = MathF.Atan2(-(p.X - from.X), -(p.Y - from.Y)), cap = MathF.Atan2(-d.X, -d.Y); float dist = System.Numerics.Vector2.Distance(p, from); list.Add(($"site{list.Count}", s, Mathf.RadToDeg(cap - to), Mathf.RadToDeg(MathF.Atan2(Relief.Height(p.X, p.Y) + .4f - Relief.Height(from.X, from.Y) - 1.6f, dist)), 1.6f, 26)); GD.Print($"SITE {list.Count - 1} score {sc:0.00} x {p.X:0.0} z {p.Y:0.0} sentier {s:0} distance {dist:0} pente {Relief.Slope(p.X, p.Y):0.00}"); } }
        if (Has("voliere")) { list.Clear(); foreach (var a in Arg("voliere").Split(',')) list.Add((a, 0, 0, 0, 0, 0)); }
        int v = -1, frame = 0, wait = (int)F(Arg("frames", "14")); double gpu = 0, cpu = 0; int n = 0; _time = F(Arg("time", "20"));
        _tool = dt =>
        {
            if (v >= 0 && frame > 4) { gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()); cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(GetViewport().GetViewportRid()); n++; }
            if (v < 0 || ++frame >= wait)
            {
                if (v >= 0) { var img = GetViewport().GetTexture().GetImage(); var f = $"{dir}{list[v].Item1}.png"; img.SavePng(f); GD.Print($"VUE {list[v].Item1,-13} gpu {gpu / Math.Max(1, n):0.0} ms cpu {cpu / Math.Max(1, n):0.0} ms, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame) / 1000} k triangles, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} appels, herbes {_herbs.Triangles / 1000} k, arbres {_trees.Triangles / 1000} k, video {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} Mo, expo {_eye:0.00}"); if (Has("detail")) GD.Print("  " + _herbs.Detail() + "\n  " + _trees.Detail()); }
                if (++v >= list.Count) { _tool = _ => { }; GetTree().Quit(); return; } var c = list[v]; if (Has("voliere")) { foreach (var x in _pose) x.Free(); _pose.Clear(); Aviary(c.Item1, 315); } else if (chez.Count > 0) { if (chez[v] is (Nest ne, int wait2)) { for (int i = 0; i < 90000 && wait2 > 0 && !(ne.Chicks.Count(q => q.Beak > .7f) >= 3 && ne.Parents.Any(q => q.Food && !q.Flying && q.Air < .04f)); i++) Fauna.Step(1 / 60f); VisitAt(ne.P, ne.P + new System.Numerics.Vector3(0, .055f, 0), new(-MathF.Cos(ne.Az), 0, -MathF.Sin(ne.Az)), System.Numerics.Vector3.UnitY, $"nid : {string.Join(", ", ne.Chicks.Select(q => q.Doing))}, {ne.Fed} becquees", c.Item2, c.Item3, c.Item5, c.Item6); } else if (chez[v] is (V3 at, V3 to)) VisitAt(at, at + V3.UnitY * .05f, to, V3.UnitY, "lieu", c.Item2, c.Item3, c.Item5, c.Item6); else if (chez[v] is Owl w) VisitAt(w.Pos, w.EyeAt, w.Fwd, w.Up, $"{w.Skin} : {w.Doing}", c.Item2, c.Item3, c.Item5, c.Item6); else if (chez[v] is Bird bird) VisitBird(bird, c.Item2, c.Item3, c.Item5, c.Item6); else Visit((Mammal)chez[v], c.Item2, c.Item3, c.Item5, c.Item6); } else Aim(c.Item2, c.Item3, c.Item4, c.Item5, c.Item6); if (Has("betes")) { _stage ??= new(this, Group("betes"), Arg("betes")); _stage.Place(); _stage.Sync(); } frame = 0; gpu = cpu = 0; n = 0;
            }
        };
    }

    /// <summary>Marche accélérée sur tout le sentier : images par seconde, 1 % les plus lentes, mémoire vidéo.</summary>
    void StartBench()
    {
        float s = 0, len = Relief.TrailLength, secs = F(Arg("bench", "40")), t = -2; var ms = new List<float>(); double gpu = 0; long top = 0; DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); ulong last = Time.GetTicksUsec(); _snap = false; if (!Has("muet")) { StartEar(false); Ear!.Volume = 0; } double fauna = 0; var sw = new System.Diagnostics.Stopwatch();
        _tool = dt =>
        {
            ulong now = Time.GetTicksUsec(); float d = (now - last) / 1000f; last = now; t += d / 1000; s = MathF.Max(0, t) / secs * len; var (p, dir) = Relief.OnTrail(s); var (p2, d2) = Relief.OnTrail(s + 3); _walker.P = new(p.X, p.Y); _walker.Yaw = Mathf.LerpAngle(_walker.Yaw, MathF.Atan2(-d2.X, -d2.Y), MathF.Min(1, d / 300)); _walker.Pitch = -.05f; _walker.Speed = 1.3f; _walker.Place(d / 1000); sw.Restart(); _fauna.Step(MathF.Min(d / 1000, .1f), _walker, 0); var bb = _cam.GlobalBasis; Ear?.Step(d / 1000, _cam.GlobalPosition, bb.X, -bb.Z); if (t > 0) fauna += sw.Elapsed.TotalMilliseconds;
            if (t > 0) { ms.Add(d); gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()); top = Math.Max(top, (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed)); }
            if (t > secs) { ms.Sort(); int k = ms.Count; float avg = ms.Average(), low = ms.Skip(k * 99 / 100).Average(); GD.Print($"PARCOURS {k} images, moyenne {1000 / avg:0} i/s, 1 % lentes {1000 / low:0} i/s, pire {ms[^1]:0.0} ms, carte {gpu / k:0.0} ms, faune {fauna / k:0.00} ms, son {(Ear?.Mix.Load ?? 0) * 100:0} % d'un coeur ({Ear?.Mix.Count} sources), video {top / 1048576} Mo, memoire {OS.GetStaticMemoryUsage() / 1048576} Mo + .NET {GC.GetTotalMemory(false) / 1048576} Mo"); _tool = _ => { }; GetTree().Quit(); }
        };
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_tool != null) return; if (e is InputEventMouseMotion m && Input.MouseMode == Input.MouseModeEnum.Captured) _walker.Look(m.Relative); else if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) _menu?.Toggle();
    }
}
