using System.Text.Json;
using Godot;
using SousBois.Sim;
namespace SousBois;

/// <summary>Réglages gardés d'une promenade à l'autre (user://reglages.json).</summary>
public sealed class Settings
{
    public Season Season { get; set; } = Season.Spring; public float Hour { get; set; } = -1; public float Volume { get; set; } = .7f; public float Mouse { get; set; } = 1; public int Invert { get; set; } public float Fov { get; set; } = 58; public bool Sway { get; set; } = true; public float Scale { get; set; } = .84f; public string Edges { get; set; } = "msaa"; public bool Rays { get; set; } = true; public bool VSync { get; set; } = true; public bool Window { get; set; }
    const string Path = "user://reglages.json";
    public static Settings? Forced; public static Settings Load() { if (Forced != null) return Forced; try { if (FileAccess.FileExists(Path)) return JsonSerializer.Deserialize<Settings>(FileAccess.GetFileAsString(Path)) ?? new(); } catch (JsonException) { } return new(); }
    /// <summary>Un essai lancé avec des options (saison forcée, capture, mesure) ne touche jamais aux réglages du joueur.</summary>
    public void Save() { if (OS.GetCmdlineUserArgs().Length > 0) return; using var f = FileAccess.Open(Path, FileAccess.ModeFlags.Write); f?.StoreString(JsonSerializer.Serialize(this)); }
}

/// <summary>Le seul écran du projet : Échap l'ouvre et le ferme, la forêt continue derrière.</summary>
public sealed partial class Menu : CanvasLayer
{
    readonly Main _m; readonly Control _root = new(); readonly VBoxContainer _box = new(); readonly ColorRect _veil = new(); readonly ColorRect _black = new(); float _in, _dark = 1, _darkTo; Action? _after; public bool Open { get; private set; } static readonly Color Ink = new(.93f, .92f, .86f), Soft = new(.93f, .92f, .86f, .58f), Leaf = new(.74f, .84f, .48f);
    public Menu(Main m)
    {
        _m = m; Layer = 10; AddChild(_root); _root.SetAnchorsPreset(Control.LayoutPreset.FullRect); _root.MouseFilter = Control.MouseFilterEnum.Ignore; _root.Theme = Look(); var g = new Gradient { Colors = [new(.015f, .025f, .015f, .90f), new(.015f, .025f, .015f, .62f), new(0, 0, 0, 0)], Offsets = [0, .5f, 1] }; var t = new TextureRect { Texture = new GradientTexture2D { Gradient = g, Width = 256, Height = 4 }, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore }; t.SetAnchorsPreset(Control.LayoutPreset.LeftWide); t.CustomMinimumSize = new(1180, 0); _root.AddChild(t);
        _box.SetAnchorsPreset(Control.LayoutPreset.CenterLeft); _box.GrowVertical = Control.GrowDirection.Both; _box.Position = new(96, 0); _box.CustomMinimumSize = new(470, 0); _box.AddThemeConstantOverride("separation", 9); _root.AddChild(_box); _black.Color = Colors.Black; _black.SetAnchorsPreset(Control.LayoutPreset.FullRect); _black.MouseFilter = Control.MouseFilterEnum.Ignore; AddChild(_black); Build(); _root.Visible = false;
    }
    static Theme Look()
    {
        var t = new Theme { DefaultFont = new SystemFont { FontNames = ["Segoe UI", "Open Sans"], FontWeight = 350 }, DefaultFontSize = 19 }; t.SetColor("font_color", "Label", Ink); foreach (var (n, c) in new[] { ("font_color", Soft), ("font_hover_color", Ink), ("font_pressed_color", Leaf), ("font_hover_pressed_color", Leaf), ("font_focus_color", Ink) }) { t.SetColor(n, "Button", c); } var empty = new StyleBoxEmpty { ContentMarginLeft = 0, ContentMarginRight = 20, ContentMarginTop = 3, ContentMarginBottom = 3 }; foreach (var n in new[] { "normal", "hover", "pressed", "focus", "hover_pressed", "disabled" }) t.SetStylebox(n, "Button", empty);
        var rail = new StyleBoxFlat { BgColor = new(.93f, .92f, .86f, .20f), ContentMarginTop = 1.5f, ContentMarginBottom = 1.5f, CornerRadiusBottomLeft = 2, CornerRadiusBottomRight = 2, CornerRadiusTopLeft = 2, CornerRadiusTopRight = 2 }; var fill = (StyleBoxFlat)rail.Duplicate(); fill.BgColor = new(Leaf, .85f); t.SetStylebox("slider", "HSlider", rail); t.SetStylebox("grabber_area", "HSlider", fill); t.SetStylebox("grabber_area_highlight", "HSlider", fill); var dot = Dot(); foreach (var n in new[] { "grabber", "grabber_highlight", "grabber_disabled" }) t.SetIcon(n, "HSlider", dot); return t;
    }
    static ImageTexture Dot() { const int n = 16; var i = Image.CreateEmpty(n, n, false, Image.Format.Rgba8); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = new Vector2(x - 7.5f, y - 7.5f).Length(); i.SetPixel(x, y, new(Ink, Math.Clamp(7.2f - d, 0, 1))); } return ImageTexture.CreateFromImage(i); }

    void Build()
    {
        var s = _m.Set; _box.AddChild(new Label { Text = "Sous-bois", LabelSettings = new() { Font = new SystemFont { FontNames = ["Georgia", "Palatino Linotype"], FontItalic = true }, FontSize = 46, FontColor = Ink } }); Gap(14); string[] names = ["Printemps", "Été", "Automne", "Hiver"]; Row([.. names.Select((n, i) => (n, (Action)(() => Change((Season)i)), (Func<bool>)(() => _m.Season == (Season)i)))], 23);
        var (rise, set) = _m.Daylight(); Slide("Heure", rise, set, .05f, _m.Hour, v => $"{(int)v} h {(int)(v % 1 * 60):00}", null, v => { s.Hour = v; _m.Hour = v; _m.SetSun(); }); Gap(12);
        Slide("Volume", 0, 1, .01f, s.Volume, v => $"{v * 100:0} %", v => { s.Volume = v; _m.Apply(); }); _cut = Row([("Windows a coupé le son du jeu · le rétablir", () => { Speaker.Restore(); _cut!.Visible = Speaker.Cut; }, () => false)], 17); _cut.Visible = false; foreach (var n in new[] { "font_color", "font_hover_color" }) _cut.GetChild<Button>(0).AddThemeColorOverride(n, new(.96f, .74f, .42f, n == "font_color" ? .9f : 1)); Slide("Sensibilité de la souris", .2f, 2.5f, .05f, s.Mouse, v => $"{v:0.00}", v => { s.Mouse = v; _m.Apply(); }); Pair("Souris inversée", ("non", () => s.Invert = 0, () => s.Invert == 0), ("haut et bas", () => s.Invert = 1, () => s.Invert == 1), ("les deux axes", () => s.Invert = 2, () => s.Invert == 2)); Slide("Champ de vision", 45, 80, 1, s.Fov, v => $"{v:0}°", v => { s.Fov = v; _m.Apply(); }); Pair("Balancement de la marche", ("oui", () => s.Sway = true, () => s.Sway), ("non", () => s.Sway = false, () => !s.Sway)); Gap(12);
        Slide("Finesse de l'image", .6f, 1, .02f, s.Scale, v => $"{v * 100:0} %", v => { s.Scale = v; _m.Apply(); }); Pair("Lissage des contours", ("précis", () => s.Edges = "msaa", () => s.Edges == "msaa"), ("léger", () => s.Edges = "smaa", () => s.Edges == "smaa"), ("doux", () => s.Edges = "taa", () => s.Edges == "taa")); Pair("Rayons et brume", ("oui", () => s.Rays = true, () => s.Rays), ("non", () => s.Rays = false, () => !s.Rays)); Pair("Synchronisation verticale", ("oui", () => s.VSync = true, () => s.VSync), ("non", () => s.VSync = false, () => !s.VSync)); Pair("Affichage", ("plein écran", () => s.Window = false, () => !s.Window), ("fenêtre", () => s.Window = true, () => s.Window)); Gap(20);
        Row([("Reprendre", Toggle, () => false), ("Quitter", () => Fade(1, () => GetTree().Quit()), () => false)], 23); Gap(10); _box.AddChild(new Label { Text = "Marcher : ZQSD ou flèches · courir : Maj · s'accroupir : Ctrl · regarder de près : clic droit", LabelSettings = new() { FontSize = 15, FontColor = new(Ink, .42f) } });
    }
    HBoxContainer? _cut;
    void Gap(float h) => _box.AddChild(new Control { CustomMinimumSize = new(0, h) });
    readonly List<Action> _refresh = [];
    HBoxContainer Row((string, Action, Func<bool>)[] l, int size) { var h = new HBoxContainer(); foreach (var (n, a, on) in l) { var b = new Button { Text = n, ToggleMode = true, FocusMode = Control.FocusModeEnum.None }; b.AddThemeFontSizeOverride("font_size", size); b.Pressed += () => { a(); foreach (var r in _refresh) r(); }; _refresh.Add(() => b.SetPressedNoSignal(on())); h.AddChild(b); } _box.AddChild(h); foreach (var r in _refresh) r(); return h; }
    void Pair(string name, params (string, Action, Func<bool>)[] l) { var h = Row([.. l.Select(x => (x.Item1, (Action)(() => { x.Item2(); _m.Apply(); }), x.Item3))], 19); var t = new Label { Text = name, CustomMinimumSize = new(238, 0) }; h.AddChild(t); h.MoveChild(t, 0); }
    void Slide(string name, float a, float b, float step, float v, Func<float, string> show, Action<float>? live, Action<float>? done = null) { var h = new HBoxContainer(); h.AddChild(new Label { Text = name, CustomMinimumSize = new(238, 0) }); var s = new HSlider { MinValue = a, MaxValue = b, Step = step, Value = v, CustomMinimumSize = new(190, 0), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, FocusMode = Control.FocusModeEnum.None }; var t = new Label { Text = show(v), CustomMinimumSize = new(76, 0), HorizontalAlignment = HorizontalAlignment.Right }; s.ValueChanged += x => { t.Text = show((float)x); live?.Invoke((float)x); }; if (done != null) s.DragEnded += c => { if (c) done((float)s.Value); }; h.AddChild(s); h.AddChild(t); _box.AddChild(h); }

    void Change(Season s) { if (s == _m.Season || _m.Leaving) return; _m.Set.Season = s; _m.Set.Hour = -1; _m.Set.Save(); if (Open) Toggle(); _m.Travel(s); }
    public bool Shown => _in > 0; /// <summary>Pas de fondu au noir : on arrive d'une autre saison.</summary>
    public void Clear() => _dark = _darkTo = 0;
    public void Fade(float to, Action? then = null) { _darkTo = to; _after = then; }
    public void Toggle() { Open = !Open; Input.MouseMode = Open ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured; if (!Open) _m.Set.Save(); else if (_cut != null) _cut.Visible = Speaker.Cut || OS.GetCmdlineUserArgs().Contains("--coupe"); _root.Visible = true; }
    public override void _Process(double delta)
    {
        float dt = MathF.Min((float)delta, .05f); _in = Mathf.MoveToward(_in, Open ? 1 : 0, dt * 5); _root.Modulate = new(1, 1, 1, _in * _in * (3 - 2 * _in)); _root.Visible = _in > 0; _box.Position = new(96 - 24 * (1 - _in), _box.Position.Y); _dark = Mathf.MoveToward(_dark, _darkTo, dt * (_darkTo > .5f ? 2.5f : .55f)); _black.Color = new(0, 0, 0, _dark); _black.Visible = _dark > 0; if (_dark >= 1 && _after is { } a) { _after = null; a(); }
    }
}
