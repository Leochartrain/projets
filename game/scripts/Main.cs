using System.Diagnostics;
using Godot;
using SousBois.Sim;
using V2 = System.Numerics.Vector2; using V3 = System.Numerics.Vector3;
namespace SousBois;

public sealed partial class Main : Node3D
{
    public Relief Relief = null!; public Forest Forest = null!; public Cover Cover = null!; public Ground Ground = null!; public Fauna Fauna = null!; FaunaView _fauna = null!; Node3D _beasts = null!; TreesView _trees = null!; GroundView _ground = null!; HerbView _herbs = null!; PropsView _props = null!; public Props Props = null!;
    Camera3D _cam = null!; DirectionalLight3D _sun = null!; Godot.Environment _env = null!; ShaderMaterial _sky = null!; ImageTexture3D _grid = null!; readonly Dictionary<string, string> _arg = []; float _time;
    /// <summary>Jour de l'année et heure légale.</summary>
    public float Day = 125, Hour = 8.35f; public Season Season = Season.Spring; V3 _toSun; float _exposure = 1;

    string Arg(string k, string d = "") => _arg.GetValueOrDefault(k, d); bool Has(string k) => _arg.ContainsKey(k); static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    public override void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) { var p = a.TrimStart('-').Split('=', 2); _arg[p[0]] = p.Length > 1 ? p[1] : "1"; }
        var sw = Stopwatch.StartNew(); void Lap(string n) { GD.Print($"CHARGE {n} {sw.ElapsedMilliseconds} ms"); sw.Restart(); }
        Atmosphere(); Set = Has("capture") || Has("bench") || Has("vus") ? new() : Settings.Load(); var trip = _trip; _trip = null; var g = trip?.Grove; if (g == null) { var se = Has("season") ? Enum.Parse<Season>(Arg("season"), true) : Set.Season; var (day, hour) = Seasons.Moment(se); if (Set.Hour > 0) hour = Set.Hour; if (Has("day")) day = F(Arg("day")); if (Has("hour")) hour = F(Arg("hour")); var job = System.Threading.Tasks.Task.Run(() => Make(se, day, hour, null)); Lap("ciel"); GroundView.Warm(); Lap("sols"); HerbView.Warm(); Lap("plantes"); PropsView.Warm(); Lap("bois mort"); g = job.GetAwaiter().GetResult(); }
        (Season, Day, Hour, Relief, Forest, Ground, Cover, Fauna, Props, Insects, Webs, Ants, _toSun) = (g.Season, g.Day, g.Hour, g.Relief, g.Forest, g.Ground, g.Cover, g.Fauna, g.Props, g.Insects, g.Webs, g.Ants, g.ToSun); Lap($"foret ({g.Log})"); { var l = Seasons.Of(Season); Gfx.Global("g_season", new Vector4(l.Leaf, l.Autumn, l.Snow, l.Wet)); } Upload(g.Light); Sunlight();
        { var im = Gfx.Tex("bruit.png").GetImage(); if (im.IsCompressed()) im.Decompress(); im.ClearMipmaps(); im.Convert(Image.Format.R8); Wind = new(im.GetData(), im.GetWidth()); }
        Gfx.Global("g_height", Gfx.Texture(Image.CreateFromData(Relief.NF, Relief.NF, false, Image.Format.Rf, g.HeightMap))); Gfx.Global("g_map_a", Map(Ground.A)); Gfx.Global("g_map_b", Map(Ground.B)); Gfx.Global("g_map_c", Map(g.Far, 512)); Gfx.Global("g_flecks", Gfx.Tex("taches.png")); Gfx.Global("g_noise", Gfx.Tex("bruit.png")); Lap("cartes");
        _ground = new(Group("sol"), Relief, Ground, Ants); Lap("dalles"); _trees = new(Group("arbres"), Forest); Lap("arbres"); _herbs = new(Group("herbes"), g.Herbs, g.Cells); _herbs.SetSeason(Season); Lap("herbes"); _props = new(Group("objets"), Props); _props.SetSeason(Season); AddChild(PropsView.Stream(Relief)); Lap("objets"); _ = new AirView(Group("air"), Relief, Cover, Season); _prints = new(Group("traces"), Relief, Ground, Forest, Season); Lap("air"); _beasts = Group("faune"); _fauna = new(_beasts, Fauna, Wind); Lap("betes"); _insects = new(_beasts, Insects, Wind); _webs = new(_beasts, Webs, Wind); Lap("insectes"); _ants = new(_beasts, Ants); Lap("fourmis");
        _cam = new() { Fov = 58, Near = .06f, Far = 700 }; AddChild(_cam); _cam.MakeCurrent(); _walker = new(this); if (!Has("capture") && !Has("bench") && !Has("vus") && !Has("muet")) StartEar(false); if (Has("capture") || Has("bench") || Has("vus")) StartTools(); else { if (!Has("temoin")) Input.MouseMode = Input.MouseModeEnum.Captured; Apply(); AddChild(_menu = new(this)); _menu.Fade(0); } if (trip != null) { (_walker.P, _walker.Yaw, _walker.Pitch, _time, _gust, _sound) = (trip.P, trip.Yaw, trip.Pitch, trip.Time, 1, 0); _walker.Place(0); AddChild(_passage = new(trip.Old)); _menu?.Clear(); } _walker.Foot += side => _prints.Walk(new(_walker.P.X, _walker.P.Y), _walker.Yaw, side, _walker.Speed);
        Refresh();
    }
    /// <summary>Un groupe par famille, pour mesurer ce que chacune coûte (--sans=herbes,ombres...).</summary>
    Node3D Group(string n) { var g = new Node3D { Name = n, Visible = !Arg("sans").Split(',').Contains(n) }; AddChild(g); return g; }
    static ImageTexture Map(byte[] b, int n = 1024) { var i = Image.CreateFromData(n, n, false, Image.Format.Rgba8, b); i.GenerateMipmaps(); return Gfx.Texture(i); }

    void Atmosphere()
    {
        _sky = Gfx.Mat("ciel", ("noise", Gfx.Tex("bruit.png"))); _env = new() { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new() { SkyMaterial = _sky, RadianceSize = Sky.RadianceSizeEnum.Size64, ProcessMode = Sky.ProcessModeEnum.Quality }, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.Black, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled, TonemapMode = Godot.Environment.ToneMapper.Agx, GlowEnabled = true, GlowIntensity = .55f, GlowBloom = .02f, GlowHdrThreshold = 1.1f, GlowHdrScale = 1.2f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight };
        _env.TonemapAgxContrast = 1.6f; _env.AdjustmentEnabled = true; _env.AdjustmentSaturation = 1.08f; if (!Has("nofog")) { _env.VolumetricFogEnabled = true; _env.VolumetricFogDensity = 0; _env.VolumetricFogLength = 72; _env.VolumetricFogDetailSpread = 1.6f; _env.VolumetricFogAnisotropy = .72f; _env.VolumetricFogAmbientInject = 0; _env.VolumetricFogGIInject = 0; _env.VolumetricFogSkyAffect = 0; _env.VolumetricFogTemporalReprojectionEnabled = true; _env.VolumetricFogTemporalReprojectionAmount = .92f; AddChild(new FogVolume { Shape = RenderingServer.FogVolumeShape.World, Material = Gfx.Mat("brume") }); }
        AddChild(new WorldEnvironment { Environment = _env }); _sun = new() { ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits, DirectionalShadowMaxDistance = 36, DirectionalShadowSplit1 = .28f, DirectionalShadowFadeStart = .85f, DirectionalShadowBlendSplits = true, ShadowBias = .04f, ShadowNormalBias = .9f, ShadowBlur = 2.2f, LightAngularDistance = 0, ShadowOpacity = 1 }; AddChild(_sun); if (Arg("ombre") is { Length: > 0 } es) { var e = es.Split(',').Select(F).ToArray(); _sun.DirectionalShadowMaxDistance = e[0]; _sun.DirectionalShadowSplit1 = e[1]; _sun.ShadowBlur = e[2]; } /* essai : portée, coupure, flou ; la taille se règle dans project.godot, Godot l'arrondit à une puissance de deux quand on la change en marche */ var no = Arg("sans").Split(','); if (no.Contains("ombres")) _sun.ShadowEnabled = false; if (no.Contains("lueur")) _env.GlowEnabled = false;
        var vp = GetViewport(); vp.Scaling3DScale = F(Arg("scale", ".80")); vp.Scaling3DMode = Arg("aa") == "fsr" ? Viewport.Scaling3DModeEnum.Fsr2 : Viewport.Scaling3DModeEnum.Fsr; vp.FsrSharpness = F(Arg("net", ".4")); switch (Arg("aa")) { case "taa": vp.UseTaa = true; break; case "fsr": vp.Scaling3DMode = Viewport.Scaling3DModeEnum.Fsr2; break; case "" or "msaa": vp.Msaa3D = Viewport.Msaa.Msaa2X; break; case "smaa": vp.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Smaa; break; case "fxaa": vp.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa; break; } if (Has("ssao")) { _env.SsaoEnabled = true; _env.SsaoRadius = .5f; _env.SsaoIntensity = 2.2f; _env.SsaoPower = 1.4f; }
    }

    public void SetSun() { _job?.Wait(); _job = null; _toSun = SunPosition.At(Day, Hour); var s = _toSun; if (s.Y < .03f) s = V3.Normalize(new(s.X, .03f, s.Z)); Cover.ComputeSun(s); Upload(Cover.Pack()); Sunlight(); }
    /// <summary>Direction et couleurs de la lumière pour l'heure courante.</summary>
    void Sunlight()
    {
        _toSun = SunPosition.At(Day, Hour); if (Fauna != null) Fauna.Sun = _toSun.Y; var s = _toSun; if (s.Y < .03f) s = V3.Normalize(new(s.X, .03f, s.Z)); var l = Seasons.Of(Season);
        var x = V3.Normalize(V3.Cross(V3.UnitY, s)); var y = V3.Cross(s, x); Gfx.Global("g_to_sun", s.G()); Gfx.Global("g_sun_x", x.G()); Gfx.Global("g_sun_y", y.G()); float h = MathF.Max(_toSun.Y, 0), air = 1 / (h + .06f); var c = new Vector3(MathF.Exp(-.045f * air), MathF.Exp(-.085f * air), MathF.Exp(-.165f * air)); float power = 5.2f * Relief.Smoothstep(-.02f, .12f, _toSun.Y) * l.Sun; var sun = c * power;
        _sun.LookAtFromPosition(Vector3.Zero, -s.G()); _sun.LightColor = new Color(c.X, c.Y, c.Z); _sun.LightEnergy = power; Gfx.Global("g_sun", sun); float day = Relief.Smoothstep(-.12f, .30f, _toSun.Y); var sky = new Vector3(.74f, .88f, 1.08f).Lerp(new(1, 1, 1), l.Cloud) * (.10f + 1.05f * day);
        Gfx.Global("g_sky", sky); Gfx.Global("g_canopy", (l.Leaf * (1 - l.Autumn) * new Vector3(.040f, .064f, .016f) + l.Leaf * l.Autumn * new Vector3(.070f, .042f, .010f)) * (power * (.35f + h) + 1.0f * day)); Gfx.Global("g_floor", (l.Snow > 0 ? new Vector3(.42f, .44f, .48f) : new Vector3(.20f, .15f, .10f)) * (.6f * day)); Gfx.Global("g_fog", new Vector4(sky.X * .30f, sky.Y * .32f, sky.Z * .31f, l.Mist));
        _sky.SetShaderParameter("to_sun", s.G()); _sky.SetShaderParameter("sun_c", c * power * .5f); _env.TonemapAgxContrast = Has("contraste") ? F(Arg("contraste")) : l.Contrast; _sky.SetShaderParameter("level", (.25f + 2.4f * day) * MathF.Pow(l.Exposure, -.8f) * F(Arg("ciel", "1"))); _sky.SetShaderParameter("cloud", l.Cloud); { var (a, b, m) = Season switch { Season.Winter => (new Vector3(.21f, .21f, .22f), new Vector3(.34f, .35f, .37f), new Vector3(.70f, .73f, .78f)), Season.Autumn => (new(.16f, .11f, .06f), new(.32f, .21f, .09f), new(.27f, .29f, .12f)), Season.Summer => (new(.07f, .11f, .06f), new(.14f, .21f, .09f), new(.30f, .30f, .13f)), _ => (new(.10f, .14f, .09f), new(.20f, .27f, .13f), new(.24f, .34f, .12f)) }; _sky.SetShaderParameter("far_a", a); _sky.SetShaderParameter("far_b", b); _sky.SetShaderParameter("meadow", m); } _sky.SetShaderParameter("horizon", new Vector3(.80f, .86f, .92f).Lerp(c * 1.1f, .35f * (1 - h))); _exposure = l.Exposure;
    }
    void Upload(byte[] b)
    {
        var l = new Godot.Collections.Array<Image>(); int n = Cover.Nx * Cover.Ny * 2; for (int k = 0; k < Cover.Nz; k++) l.Add(Image.CreateFromData(Cover.Nx, Cover.Ny, false, Image.Format.Rg8, b.AsSpan(k * n, n).ToArray()));
        if (_grid == null) { _grid = new(); _grid.Create(Image.Format.Rg8, Cover.Nx, Cover.Ny, Cover.Nz, false, l); Gfx.Global("g_light", _grid); } else _grid.Update(l);
    }

    Walker _walker = null!; float _eye = 1; public Insects Insects = null!; InsectView _insects = null!; public Webs Webs = null!; WebView _webs = null!; public Colony Ants = null!; AntView _ants = null!; PrintsView _prints = null!;
    bool _heard;
    public override void _Process(double delta)
    {
        if (!IsInsideTree()) return; if (_frozen.IsRunning) { GD.Print($"PASSAGE image figée {_frozen.ElapsedMilliseconds} ms"); _frozen.Reset(); GC.Collect(2, GCCollectionMode.Forced, false); /* les calculs de la saison sont rendus, en arrière-plan */ } float dt = MathF.Min((float)delta, .1f); _time += dt; Wind.Force = Seasons.Of(Season).Wind * (1 + 1.5f * _gust * _gust); Wind.T = _time; Gfx.Global("g_wind", new Vector4(Wind.Dir.X, Wind.Dir.Y, Wind.Force, _time)); if (_tool != null) _tool(dt); else { if (!_heard && _time > 3 && Ear != null) { _heard = true; if (Speaker.Cut && _menu is { Open: false } && !Has("essai")) _menu.Toggle(); } /* son coupé par Windows : le menu s'ouvre sur la ligne qui le dit */ if (Has("temoin")) Probe(dt); if (Has("essai")) { Trial(dt); if (!IsInsideTree()) return; } Clock(dt); Season_(dt); if (!IsInsideTree()) return; if (_menu is not { Open: true } && !Blind) { _walker.Step(dt); _cam.Fov = _walker.Field(Set.Fov); } else { _walker.Speed = 0; _walker.Place(dt); } _still = _walker.Speed < .1f ? _still + dt : 0; _fauna.Step(dt, _walker, _still); Insects.Sun = _toSun; Insects.Walker = new(_walker.P.X, Relief.Height(_walker.P.X, _walker.P.Y) + _walker.Eye * .5f, _walker.P.Y); Insects.WalkerSpeed = Webs.WalkerSpeed = _walker.Speed; Insects.Step(dt); Webs.Walker = _cam.GlobalPosition.N(); Webs.Step(dt); Ants.Walker = new(_walker.P.X, 0, _walker.P.Y); Ants.WalkerSpeed = _walker.Speed; Ants.Step(dt); _prints.Beasts(Fauna.Mammals); { var b = _cam.GlobalBasis; Ear?.Step(dt, _cam.GlobalPosition, b.X, -b.Z); } } if (IsInsideTree()) Refresh();
    }
    public Ear? Ear; public Wind Wind = null!; float _still;
    public Settings Set = new(); Menu? _menu;
    /// <summary>Applique les réglages du menu.</summary>
    public void Apply()
    {
        var vp = GetViewport(); _cam.Fov = _walker.Field(Set.Fov); _walker.Sway = Set.Sway; _walker.Mouse = Set.Mouse; _walker.Invert = Set.Invert; if (!Has("scale")) vp.Scaling3DScale = Set.Scale; if (!Has("aa")) { vp.Msaa3D = Set.Edges == "msaa" ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled; vp.ScreenSpaceAA = Set.Edges == "smaa" ? Viewport.ScreenSpaceAAEnum.Smaa : Viewport.ScreenSpaceAAEnum.Disabled; vp.UseTaa = Set.Edges == "taa"; } _env.VolumetricFogEnabled = Set.Rays && !Has("nofog"); DisplayServer.WindowSetVsyncMode(Set.VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled); var mode = Set.Window ? DisplayServer.WindowMode.Maximized : DisplayServer.WindowMode.Fullscreen; if (!Has("essai") && !Has("temoin") && DisplayServer.WindowGetMode() != mode) DisplayServer.WindowSetMode(mode);
    }
    /// <summary>Lever et coucher du soleil, un quart d'heure de marge.</summary>
    public (float, float) Daylight() { float a = 12, b = 12; while (a > 3 && SunPosition.At(Day, a).Y > .02f) a -= .05f; while (b < 23 && SunPosition.At(Day, b).Y > .02f) b += .05f; return (a, b); }
    // ---- passage d'une saison à l'autre, sans bouger : la suivante se calcule pendant que le vent se lève, puis l'image d'avant s'efface
    sealed record Trip(Grove Grove, Texture2D Old, Vector2 P, float Yaw, float Pitch, float Time); static Trip? _trip; static readonly Stopwatch _frozen = new(); System.Threading.Tasks.Task<Grove>? _next; float _gust, _sound = 1; Passage? _passage;
    bool Blind => _passage != null && IsInstanceValid(_passage) && _passage.Blind; public bool Leaving => _next != null;
    Grove Make(Season s, float day, float hour, V2? at) => new(s, day, hour, Has("graine") ? (int)F(Arg("graine")) : (int)(Time.GetUnixTimeFromSystem() / 3600), Has("graine") ? (int)F(Arg("graine")) : DateTime.Now.DayOfYear, at);
    public void Travel(Season s)
    {
        if (_next != null || s == Season) return; var (day, hour) = Seasons.Moment(s); var at = new V2(_walker.P.X, _walker.P.Y); var calm = new System.Threading.Tasks.ConcurrentExclusiveSchedulerPair(System.Threading.Tasks.TaskScheduler.Default, 3).ConcurrentScheduler;
        _next = System.Threading.Tasks.Task.Factory.StartNew(() => Make(s, day, hour, at), System.Threading.CancellationToken.None, System.Threading.Tasks.TaskCreationOptions.None, calm);
    }
    void Season_(float dt)
    {
        _gust = Mathf.MoveToward(_gust, _next != null ? 1 : 0, dt * (_next != null ? .35f : .16f)); bool ready = _next is { IsCompleted: true } && _gust > .9f && _menu is not { Shown: true }; _sound = Mathf.MoveToward(_sound, ready ? 0 : 1, dt * (ready ? 4 : .45f)); if (Ear != null && !Has("essai")) Ear.Volume = 5 * Set.Volume * Set.Volume * _sound; if (!ready || _sound > 0) return;
        if (_next!.IsFaulted) { GD.PushError($"saison : {_next.Exception}"); _next = null; return; } _frozen.Restart(); GD.Print($"PASSAGE calcul {_next.Result.Log}"); _trip = new(_next.Result, Gfx.Texture(GetViewport().GetTexture().GetImage()), _walker.P, _walker.Yaw, _walker.Pitch, _time); Ear?.Close(); Ear = null; GetTree().ReloadCurrentScene();
    }
    float _tick, _regrid = 60; System.Threading.Tasks.Task<byte[]>? _job;
    /// <summary>Le temps passe à sa vraie vitesse : le soleil tourne en continu, le couvert est recalculé à part toutes les minutes.</summary>
    void Clock(float dt)
    {
        Hour += dt / 3600; _regrid -= dt; if ((_tick -= dt) < 0) { _tick = .5f; Sunlight(); } if (_job is { IsCompleted: true }) { Upload(_job.Result); _job = null; _regrid = 60; } else if (_regrid < 0 && _job == null) { var s = _toSun; if (s.Y < .03f) s = V3.Normalize(new(s.X, .03f, s.Z)); _job = System.Threading.Tasks.Task.Run(() => { Cover.ComputeSun(s); return Cover.Pack(); }); }
    }

    void StartEar(bool offline) { var l = Seasons.Of(Season); Ear = new(this, Fauna, Wind, l.Leaf * (Season == Season.Winter ? 0 : 1), l.Wet, offline); _walker.Foot = side => { float c = MathF.Cos(_walker.Yaw), s = MathF.Sin(_walker.Yaw); Ear.Foot(new(_walker.P.X, _walker.P.Y), _walker.Speed, _walker.Eye < 1.2f, side, new(c, -s)); }; }
    public override void _ExitTree() => Ear?.Close();
    float _dazzle; (float Sky, float Sun) _seen; float _gain => 1.34f * F(Arg("expo", "1"));
    /// <summary>Éblouissement de la brume éclairée par le soleil, dans la direction du regard : mêmes densités que brume.gdshader, sans les volutes.</summary>
    float Glare(Vector3 eye, V3 dir)
    {
        float c = Math.Clamp(V3.Dot(dir, _toSun), -1, 1), phase = .1204f / MathF.Pow(1.518f - 1.44f * c, 1.5f), sum = 0, power = 4.4f * Relief.Smoothstep(-.02f, .12f, _toSun.Y); const float step = 4; var o = eye.N();
        for (int k = 1; k <= 12; k++) { var q = o + dir * (k * step); float h = q.Y - Relief.Height(q.X, q.Z); if (h < 0) break; float low = MathF.Exp(-MathF.Max(0, q.Y - .8f) * .42f) * .5f; sum += (.0045f + .019f * low * MathF.Exp(-h * .35f)) * step * Cover.SunAt(q) * MathF.Exp(-k * .06f); }
        return sum * phase * power;
    }
    /// <summary>Au regard rapproché, l'ombre douce se resserre : large, sa trame se verrait sur les pelages et les feuilles.</summary>
    void Shade(float fov) { if (!Has("ombre")) _sun.ShadowBlur = Mathf.Lerp(1.3f, 2.2f, Relief.Smoothstep(20, 44, fov)); }
    /// <summary>Met à jour ce qui dépend du regard : niveaux de détail, exposition de l'œil.</summary>
    void Refresh()
    {
        Shade(_cam.Fov); var p = _cam.GlobalPosition; Gfx.Global("g_cam", p); var size = GetViewport().GetVisibleRect().Size; var v = new View(_cam, size.X / size.Y); _ground.Update(v); _trees.Bare = Season == Season.Winter; _trees.Update(v, _toSun.G()); float near = Math.Clamp(MathF.Sqrt(MathF.Tan(Mathf.DegToRad(32.5f)) / MathF.Tan(Mathf.DegToRad(_cam.Fov) / 2)), 1, 1.7f); Gfx.Global("g_zoom", near); _herbs.Update(v, _snap ? 100000 : 6, Cover, _toSun, near); _props.Update(v); foreach (var x in _pose) x.Sync(v, 2, Wind, 0); _insects.Sync(v); if (_snap) _webs.Ready(_cam.GlobalPosition); _webs.Sync(v, 58 / _cam.Fov); _ants.Sync(v, 58 / _cam.Fov); _fauna.Sync(v, MathF.Tan(Mathf.DegToRad(29)) / MathF.Tan(Mathf.DegToRad(_cam.Fov) / 2));
        float g = 0, s = 0; for (int k = 1; k <= 4; k++) { var q = (p + v.F * k * 4).N(); q.Y = MathF.Max(q.Y, Relief.Height(q.X, q.Z) + 1); g += Cover.SkyAt(q) / 4; s += Cover.SunAt(q) / 4; } float want = _exposure * _gain / MathF.Pow(.10f + g * 1.0f + s * .75f + s * s * 1.3f + (_dazzle = Glare(p, v.F.N())) * 2.4f, .62f); _seen = (g, s); _eye = _snap ? want : Mathf.Lerp(_eye, want, 1 - MathF.Exp(-(float)GetProcessDeltaTime() * 1.1f)); _env.TonemapExposure = Has("vus") ? 1 : _eye;
    }
    bool _snap = true;
}
