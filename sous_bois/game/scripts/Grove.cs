using System.Collections.Concurrent; using System.Diagnostics;
using Godot;
using SousBois.Sim;
using V3 = System.Numerics.Vector3;
namespace SousBois;

/// <summary>Une saison entière, calculée sans toucher à l'écran : relief, arbres, lumière, bêtes, plantes. Se prépare en arrière-plan pendant que l'on se promène encore dans la précédente.</summary>
public sealed class Grove
{
    public readonly Season Season; public readonly float Day, Hour; public readonly Relief Relief; public readonly Forest Forest; public readonly Ground Ground; public readonly Cover Cover; public readonly Fauna Fauna; public readonly HerbMap Herbs; public readonly Props Props; public readonly Insects Insects; public readonly Webs Webs; public readonly Colony Ants; public readonly byte[] Light, Far, HeightMap; public readonly V3 ToSun; public readonly string Log;
    /// <summary>Ce qui ne change pas d'une saison à l'autre : relief, arbres, nature du sol, couronnes.</summary>
    public sealed class Land
    {
        public readonly Relief Relief; public readonly Forest Forest; public readonly Ground Ground; public readonly Cover.Crowns Crowns; public readonly string Log;
        public Land()
        {
            var sw = Stopwatch.StartNew(); Relief = new(n => Gfx.Bytes("site/" + n)); long a = sw.ElapsedMilliseconds; var fo = new Dictionary<Species, Foliage>(); Foliage Fo(Species k) => fo.TryGetValue(k, out var f) ? f : fo[k] = Foliage.Read(FileAccess.GetFileAsString($"res://assets/feuilles/{TreesView.Nom(k)}.json"));
            Forest = new(Relief, Gfx.Bytes("site/arbres.bin"), Fo); long b = sw.ElapsedMilliseconds; Ground = new(Relief, Forest); long c = sw.ElapsedMilliseconds; Crowns = new(Relief, Forest); Log = $"relief {a}, foret {b - a}, sol {c - b}, couronnes {sw.ElapsedMilliseconds - c}";
        }
    }
    public static readonly Lazy<Land> Common = new(() => new Land()); static readonly ConcurrentDictionary<string, BeastModel> Beasts = []; static readonly ConcurrentDictionary<string, BirdModel> Birds = [];
    public static BeastModel Beast(string n) => Beasts.GetOrAdd(n, k => new(Gfx.Bytes($"assets/betes/{k}.bete"))); public static BirdModel Bird(string n) => Birds.GetOrAdd(n, k => new(Gfx.Bytes($"assets/oiseaux/{k}.oiseau")));
    public readonly Dictionary<(int, int), float[][][]> Cells;
    /// <param name="at">Là où se tient le promeneur : l'herbe y est déjà semée.</param>
    public Grove(Season s, float day, float hour, int seed, int insects, System.Numerics.Vector2? at)
    {
        var sw = Stopwatch.StartNew(); var log = new System.Text.StringBuilder(); void Lap(string n) { log.Append($"{n} {sw.ElapsedMilliseconds}, "); sw.Restart(); } (Season, Day, Hour) = (s, day, hour); var l = Seasons.Of(s);
        var w = Common.Value; Lap($"terrain ({w.Log})"); (Relief, Forest) = (w.Relief.Copy(), w.Forest); Ground = new(w.Ground, Relief); Cover = new(w.Crowns); Lap("copie"); Cover.SetLeaves(l.Leaf); Cover.ComputeSky(); Lap("ciel"); ToSun = SunPosition.At(day, hour); Cover.ComputeSun(Low(ToSun)); Light = Cover.Pack(); Lap("soleil");
        Fauna = new(Relief, Forest, Ground, Cover, s, Beast, Bird, VoiceBank.Read(FileAccess.FileExists("res://assets/voix/voix.json") ? FileAccess.GetFileAsString("res://assets/voix/voix.json") : ""), seed); Fauna.Dig(); Lap("faune"); Props = new(Relief, Ground, Cover, Forest); Lap("objets"); Ants = new(Relief, Forest, Props.Solid.Select(p => (new System.Numerics.Vector2(p.X, p.Z), p.Radius)), s, ToSun, seed); Props.Yield(Ants, Relief); Ants.Clear(Relief, Ground, Fauna.Clearings); HeightMap = System.Runtime.InteropServices.MemoryMarshal.AsBytes(Relief.H.AsSpan()).ToArray(); Lap("fourmis");
        Herbs = new(Relief, Ground, Cover, Forest, Fauna.Clearings, Ants); Far = Herbs.FarMap(512); Lap("herbes"); Cells = HerbView.Around(Herbs, at ?? Relief.OnTrail(Walker.Start).Item1); Lap("semis"); Insects = new(Relief, Forest, Cover, Herbs, s, insects) { Sun = ToSun }; Lap("insectes"); Webs = new(Relief, Forest, Cover, s, ToSun, seed); Lap("toiles"); Log = log.ToString();
    }
    /// <summary>Le soleil éclaire encore un peu quand il touche l'horizon.</summary>
    public static V3 Low(V3 s) => s.Y < .03f ? V3.Normalize(new(s.X, .03f, s.Z)) : s;
}

/// <summary>Le même endroit, une autre saison : l'image d'avant s'efface par le sol, comme si la nouvelle saison poussait dessous.</summary>
public sealed partial class Passage : CanvasLayer
{
    readonly ShaderMaterial _m; float _t; const float Hold = .7f, Length = 4.2f; public bool Blind => _t < Hold + Length * .45f;
    public Passage(Texture2D old) { Layer = 5; _m = Gfx.Mat("passage", ("old", old), ("noise", Gfx.Tex("bruit.png")), ("t", 0f)); var r = new ColorRect { Material = _m, MouseFilter = Control.MouseFilterEnum.Ignore }; r.SetAnchorsPreset(Control.LayoutPreset.FullRect); AddChild(r); }
    public override void _Process(double delta) { _t += MathF.Min((float)delta, .05f); float k = Math.Clamp((_t - Hold) / Length, 0, 1); _m.SetShaderParameter("t", k * k * (3 - 2 * k)); if (k >= 1) QueueFree(); }
}
