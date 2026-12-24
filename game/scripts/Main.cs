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
        Relief = new(n => Gfx.Bytes("site/" + n)); Lap("relief"); var fo = new Dictionary<Species, Foliage>();
        Foliage Fo(Species s) => fo.TryGetValue(s, out var f) ? f : fo[s] = Foliage.Read(FileAccess.GetFileAsString($"res://assets/feuilles/{TreesView.Nom(s)}.json"));
        Forest = new(Relief, Gfx.Bytes("site/arbres.bin"), Fo); Lap("foret"); Ground = new(Relief, Forest); Lap("sol"); Cover = new(Relief, Forest); Lap("couvert");
        Atmosphere(); Set = Has("capture") || Has("bench") ? new() : Settings.Load(); Season = Has("season") ? Enum.Parse<Season>(Arg("season"), true) : Set.Season; (Day, Hour) = Seasons.Moment(Season); if (Set.Hour > 0) Hour = Set.Hour; if (Has("day")) Day = F(Arg("day")); if (Has("hour")) Hour = F(Arg("hour")); Lap("ciel"); SetSeason(Season); Lap("lumiere");
        { var im = Gfx.Tex("bruit.png").GetImage(); if (im.IsCompressed()) im.Decompress(); im.ClearMipmaps(); im.Convert(Image.Format.R8); Wind = new(im.GetData(), im.GetWidth()); }
        Fauna = Animals(); Fauna.Dig(); Lap("faune"); Gfx.Global("g_height", ImageTexture.CreateFromImage(Image.CreateFromData(Relief.NF, Relief.NF, false, Image.Format.Rf, System.Runtime.InteropServices.MemoryMarshal.AsBytes(Relief.H.AsSpan()).ToArray()))); Gfx.Global("g_map_a", Map(Ground.A)); Gfx.Global("g_map_b", Map(Ground.B)); Gfx.Global("g_flecks", Gfx.Tex("taches.png")); Gfx.Global("g_noise", Gfx.Tex("bruit.png")); Lap("cartes");
        _ground = new(Group("sol"), Relief); Lap("dalles"); _trees = new(Group("arbres"), Forest); Lap("arbres"); var hm = new HerbMap(Relief, Ground, Cover, Forest, Fauna.Clearings); Gfx.Global("g_map_c", Map(hm.FarMap(512), 512)); _herbs = new(Group("herbes"), hm); _herbs.SetSeason(Season); Lap("herbes"); Props = new(Relief, Ground, Cover, Forest); _props = new(Group("objets"), Props); _props.SetSeason(Season); AddChild(PropsView.Stream(Relief)); Lap("objets"); _ = new AirView(Group("air"), Relief, Cover, Season); _prints = new(Group("traces"), Relief, Ground, Forest, Season); Lap("air"); _beasts = Group("faune"); _fauna = new(_beasts, Fauna, Wind); Lap("betes"); Insects = new(Relief, Forest, Cover, hm, Season, Has("graine") ? (int)F(Arg("graine")) : DateTime.Now.DayOfYear) { Sun = _toSun }; _insects = new(_beasts, Insects, Wind); Lap("insectes"); GC.Collect(2, GCCollectionMode.Forced, true, true);
        _cam = new() { Fov = 58, Near = .06f, Far = 700 }; AddChild(_cam); _cam.MakeCurrent(); _walker = new(this); if (!Has("capture") && !Has("bench") && !Has("muet")) StartEar(false); if (Has("capture") || Has("bench")) StartTools(); else { Input.MouseMode = Input.MouseModeEnum.Captured; Apply(); AddChild(_menu = new(this)); _menu.Fade(0); } _walker.Foot += side => _prints.Walk(new(_walker.P.X, _walker.P.Y), _walker.Yaw, side, _walker.Speed);
        Refresh();
    }
    /// <summary>Un groupe par famille, pour mesurer ce que chacune coûte (--sans=herbes,ombres...).</summary>
    Node3D Group(string n) { var g = new Node3D { Name = n, Visible = !Arg("sans").Split(',').Contains(n) }; AddChild(g); return g; }
    static ImageTexture Map(byte[] b, int n = 1024) { var i = Image.CreateFromData(n, n, false, Image.Format.Rgba8, b); i.GenerateMipmaps(); return ImageTexture.CreateFromImage(i); }

    void Atmosphere()
    {
        _sky = Gfx.Mat("ciel", ("noise", Gfx.Tex("bruit.png"))); _env = new() { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new() { SkyMaterial = _sky, RadianceSize = Sky.RadianceSizeEnum.Size64, ProcessMode = Sky.ProcessModeEnum.Quality }, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.Black, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled, TonemapMode = Godot.Environment.ToneMapper.Agx, GlowEnabled = true, GlowIntensity = .55f, GlowBloom = .02f, GlowHdrThreshold = 1.1f, GlowHdrScale = 1.2f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight };
        _env.TonemapAgxContrast = 1.52f; _env.AdjustmentEnabled = true; _env.AdjustmentSaturation = 1.08f; if (!Has("nofog")) { _env.VolumetricFogEnabled = true; _env.VolumetricFogDensity = 0; _env.VolumetricFogLength = 72; _env.VolumetricFogDetailSpread = 1.6f; _env.VolumetricFogAnisotropy = .72f; _env.VolumetricFogAmbientInject = 0; _env.VolumetricFogGIInject = 0; _env.VolumetricFogSkyAffect = 0; _env.VolumetricFogTemporalReprojectionEnabled = true; _env.VolumetricFogTemporalReprojectionAmount = .92f; AddChild(new FogVolume { Shape = RenderingServer.FogVolumeShape.World, Material = Gfx.Mat("brume") }); }
        AddChild(new WorldEnvironment { Environment = _env }); _sun = new() { ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits, DirectionalShadowMaxDistance = 40, DirectionalShadowSplit1 = .22f, DirectionalShadowFadeStart = .85f, DirectionalShadowBlendSplits = true, ShadowBias = .04f, ShadowNormalBias = .9f, ShadowBlur = 1.3f, LightAngularDistance = 0, ShadowOpacity = 1 }; AddChild(_sun); var no = Arg("sans").Split(','); if (no.Contains("ombres")) _sun.ShadowEnabled = false; if (no.Contains("lueur")) _env.GlowEnabled = false;
        var vp = GetViewport(); vp.Scaling3DScale = F(Arg("scale", ".84")); vp.Scaling3DMode = Arg("aa") == "fsr" ? Viewport.Scaling3DModeEnum.Fsr2 : Viewport.Scaling3DModeEnum.Fsr; vp.FsrSharpness = F(Arg("net", ".4")); switch (Arg("aa")) { case "taa": vp.UseTaa = true; break; case "fsr": vp.Scaling3DMode = Viewport.Scaling3DModeEnum.Fsr2; break; case "" or "msaa": vp.Msaa3D = Viewport.Msaa.Msaa2X; break; case "smaa": vp.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Smaa; break; case "fxaa": vp.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa; break; } if (Has("ssao")) { _env.SsaoEnabled = true; _env.SsaoRadius = .5f; _env.SsaoIntensity = 2.2f; _env.SsaoPower = 1.4f; }
    }

    public void SetSeason(Season s) { Season = s; Seasons.Look l = Seasons.Of(s); Gfx.Global("g_season", new Vector4(l.Leaf, l.Autumn, l.Snow, l.Wet)); Cover.SetLeaves(l.Leaf); Cover.ComputeSky(); SetSun(); _herbs?.SetSeason(s); _props?.SetSeason(s); }
    public void SetSun() { _job?.Wait(); _job = null; _toSun = SunPosition.At(Day, Hour); var s = _toSun; if (s.Y < .03f) s = V3.Normalize(new(s.X, .03f, s.Z)); Cover.ComputeSun(s); Upload(Cover.Pack()); Sunlight(); }
    /// <summary>Direction et couleurs de la lumière pour l'heure courante.</summary>
    void Sunlight()
    {
        _toSun = SunPosition.At(Day, Hour); if (Fauna != null) Fauna.Sun = _toSun.Y; var s = _toSun; if (s.Y < .03f) s = V3.Normalize(new(s.X, .03f, s.Z)); var l = Seasons.Of(Season);
        var x = V3.Normalize(V3.Cross(V3.UnitY, s)); var y = V3.Cross(s, x); Gfx.Global("g_to_sun", s.G()); Gfx.Global("g_sun_x", x.G()); Gfx.Global("g_sun_y", y.G()); float h = MathF.Max(_toSun.Y, 0), air = 1 / (h + .06f); var c = new Vector3(MathF.Exp(-.045f * air), MathF.Exp(-.085f * air), MathF.Exp(-.165f * air)); float power = 5.2f * Relief.Smoothstep(-.02f, .12f, _toSun.Y) * l.Sun; var sun = c * power;
        _sun.LookAtFromPosition(Vector3.Zero, -s.G()); _sun.LightColor = new Color(c.X, c.Y, c.Z); _sun.LightEnergy = power; Gfx.Global("g_sun", sun); float day = Relief.Smoothstep(-.12f, .30f, _toSun.Y); var sky = new Vector3(.74f, .88f, 1.08f).Lerp(new(1, 1, 1), l.Cloud) * (.10f + 1.05f * day);
        Gfx.Global("g_sky", sky); Gfx.Global("g_canopy", (l.Leaf * (1 - l.Autumn) * new Vector3(.040f, .064f, .016f) + l.Leaf * l.Autumn * new Vector3(.070f, .042f, .010f)) * (power * (.35f + h) + 1.0f * day)); Gfx.Global("g_floor", (l.Snow > 0 ? new Vector3(.42f, .44f, .48f) : new Vector3(.20f, .15f, .10f)) * (.6f * day)); Gfx.Global("g_fog", new Vector4(sky.X * .30f, sky.Y * .32f, sky.Z * .31f, l.Mist));
        _sky.SetShaderParameter("to_sun", s.G()); _sky.SetShaderParameter("sun_c", c * power * .5f); _sky.SetShaderParameter("level", .25f + 2.4f * day); _sky.SetShaderParameter("cloud", l.Cloud); { var (a, b, m) = Season switch { Season.Winter => (new Vector3(.21f, .21f, .22f), new Vector3(.34f, .35f, .37f), new Vector3(.70f, .73f, .78f)), Season.Autumn => (new(.16f, .11f, .06f), new(.32f, .21f, .09f), new(.27f, .29f, .12f)), Season.Summer => (new(.07f, .11f, .06f), new(.14f, .21f, .09f), new(.30f, .30f, .13f)), _ => (new(.10f, .14f, .09f), new(.20f, .27f, .13f), new(.24f, .34f, .12f)) }; _sky.SetShaderParameter("far_a", a); _sky.SetShaderParameter("far_b", b); _sky.SetShaderParameter("meadow", m); } _sky.SetShaderParameter("horizon", new Vector3(.80f, .86f, .92f).Lerp(c * 1.1f, .35f * (1 - h))); _exposure = l.Exposure;
    }
    void Upload(byte[] b)
    {
        var l = new Godot.Collections.Array<Image>(); int n = Cover.Nx * Cover.Ny * 2; for (int k = 0; k < Cover.Nz; k++) l.Add(Image.CreateFromData(Cover.Nx, Cover.Ny, false, Image.Format.Rg8, b.AsSpan(k * n, n).ToArray()));
        if (_grid == null) { _grid = new(); _grid.Create(Image.Format.Rg8, Cover.Nx, Cover.Ny, Cover.Nz, false, l); Gfx.Global("g_light", _grid); } else _grid.Update(l);
    }

    Walker _walker = null!; float _eye = 1; public Insects Insects = null!; InsectView _insects = null!; PrintsView _prints = null!;
    public override void _Process(double delta)
    {
        if (!IsInsideTree()) return; float dt = MathF.Min((float)delta, .1f); _time += dt; Wind.Force = Seasons.Of(Season).Wind; Wind.T = _time; Gfx.Global("g_wind", new Vector4(Wind.Dir.X, Wind.Dir.Y, Wind.Force, _time)); if (_tool != null) _tool(dt); else { if (Has("essai")) { Trial(dt); if (!IsInsideTree()) return; } Clock(dt); if (_menu is not { Open: true }) _walker.Step(dt); else { _walker.Speed = 0; _walker.Place(dt); } _still = _walker.Speed < .1f ? _still + dt : 0; _fauna.Step(dt, _walker, _still); Insects.Sun = _toSun; Insects.Walker = new(_walker.P.X, Relief.Height(_walker.P.X, _walker.P.Y) + _walker.Eye * .5f, _walker.P.Y); Insects.WalkerSpeed = _walker.Speed; Insects.Step(dt); _prints.Beasts(Fauna.Mammals); { var b = _cam.GlobalBasis; Ear?.Step(dt, _cam.GlobalPosition, b.X, -b.Z); } } if (IsInsideTree()) Refresh();
    }
    public Ear? Ear; public Wind Wind = null!; float _still; Fauna Animals() => new(Relief, Forest, Ground, Cover, Season, n => BeastSkin.Get(n).Model, n => BirdSkin.Get(n).Model, VoiceBank.Read(FileAccess.FileExists("res://assets/voix/voix.json") ? FileAccess.GetFileAsString("res://assets/voix/voix.json") : ""), Has("graine") ? (int)F(Arg("graine")) : (int)(Time.GetUnixTimeFromSystem() / 3600));
    public Settings Set = new(); Menu? _menu;
    /// <summary>Applique les réglages du menu.</summary>
    public void Apply()
    {
        var vp = GetViewport(); if (Ear != null) Ear.Volume = 5 * Set.Volume * Set.Volume; _cam.Fov = Set.Fov; _walker.Sway = Set.Sway; _walker.Mouse = Set.Mouse; if (!Has("scale")) vp.Scaling3DScale = Set.Scale; if (!Has("aa")) { vp.Msaa3D = Set.Edges == "msaa" ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled; vp.ScreenSpaceAA = Set.Edges == "smaa" ? Viewport.ScreenSpaceAAEnum.Smaa : Viewport.ScreenSpaceAAEnum.Disabled; vp.UseTaa = Set.Edges == "taa"; } _env.VolumetricFogEnabled = Set.Rays && !Has("nofog"); DisplayServer.WindowSetVsyncMode(Set.VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled); var mode = Set.Window ? DisplayServer.WindowMode.Maximized : DisplayServer.WindowMode.Fullscreen; if (!Has("essai") && DisplayServer.WindowGetMode() != mode) DisplayServer.WindowSetMode(mode);
    }
    /// <summary>Lever et coucher du soleil, un quart d'heure de marge.</summary>
    public (float, float) Daylight() { float a = 12, b = 12; while (a > 3 && SunPosition.At(Day, a).Y > .02f) a -= .05f; while (b < 23 && SunPosition.At(Day, b).Y > .02f) b += .05f; return (a, b); }
    /// <summary>Changer de saison, c'est changer de forêt : tout est reconstruit pendant le fondu au noir.</summary>
    public void Reload() { Ear?.Close(); Ear = null; BeastSkin.Clear(); GetTree().ReloadCurrentScene(); }
    float _tick, _regrid = 60; System.Threading.Tasks.Task<byte[]>? _job;
    /// <summary>Le temps passe à sa vraie vitesse : le soleil tourne en continu, le couvert est recalculé à part toutes les minutes.</summary>
    void Clock(float dt)
    {
        Hour += dt / 3600; _regrid -= dt; if ((_tick -= dt) < 0) { _tick = .5f; Sunlight(); } if (_job is { IsCompleted: true }) { Upload(_job.Result); _job = null; _regrid = 60; } else if (_regrid < 0 && _job == null) { var s = _toSun; if (s.Y < .03f) s = V3.Normalize(new(s.X, .03f, s.Z)); _job = System.Threading.Tasks.Task.Run(() => { Cover.ComputeSun(s); return Cover.Pack(); }); }
    }

    void StartEar(bool offline) { var l = Seasons.Of(Season); Ear = new(this, Fauna, Wind, l.Leaf * (Season == Season.Winter ? 0 : 1), l.Wet, offline); _walker.Foot = side => { float c = MathF.Cos(_walker.Yaw), s = MathF.Sin(_walker.Yaw); Ear.Foot(new(_walker.P.X, _walker.P.Y), _walker.Speed, _walker.Eye < 1.2f, side, new(c, -s)); }; }
    public override void _ExitTree() => Ear?.Close();
    /// <summary>Met à jour ce qui dépend du regard : niveaux de détail, exposition de l'œil.</summary>
    void Refresh()
    {
        var p = _cam.GlobalPosition; Gfx.Global("g_cam", p); var size = GetViewport().GetVisibleRect().Size; var v = new View(_cam, size.X / size.Y); _ground.Update(v); _trees.Update(v, _toSun.G()); _herbs.Update(v, _snap ? 100000 : 6); _props.Update(v); foreach (var x in _pose) x.Sync(v, 2, Wind, 0); _insects.Sync(v); _fauna.Sync(v, MathF.Tan(Mathf.DegToRad(29)) / MathF.Tan(Mathf.DegToRad(_cam.Fov) / 2));
        float g = 0, s = 0; for (int k = 1; k <= 4; k++) { var q = (p + v.F * k * 4).N(); q.Y = MathF.Max(q.Y, Relief.Height(q.X, q.Z) + 1); g += Cover.SkyAt(q) / 4; s += Cover.SunAt(q) / 4; } float want = _exposure * 1.34f / MathF.Pow(.10f + g * 1.0f + s * .75f + s * s * 1.3f, .62f); _eye = _snap ? want : Mathf.Lerp(_eye, want, 1 - MathF.Exp(-(float)GetProcessDeltaTime() * 1.1f)); _env.TonemapExposure = _eye;
    }
    bool _snap = true;
}
