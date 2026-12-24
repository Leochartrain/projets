using System.Numerics;
using SousBois.Sim;
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]

/// <summary>La vraie forêt, chargée une seule fois par saison pour tous les tests.</summary>
public static class Site
{
    public static readonly string Root = Find(); static readonly Dictionary<Season, World> _w = [];
    static string Find() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (d != null && !Directory.Exists(Path.Combine(d.FullName, "game", "site"))) d = d.Parent; return d?.FullName ?? throw new DirectoryNotFoundException("racine du projet introuvable"); }
    public static World Of(Season s)
    {
        lock (_w) { if (_w.TryGetValue(s, out var w)) return w; var (leaf, day, hour) = s switch { Season.Spring => (.74f, 125f, 8.35f), Season.Summer => (1f, 185f, 8.1f), Season.Autumn => (.66f, 298f, 9.9f), _ => (0f, 15f, 10.4f) }; return _w[s] = new(Root, s, leaf, day, hour); }
    }
    /// <summary>Fait vivre la forêt ; le promeneur suit le sentier à la vitesse donnée, ou reste assis si elle est nulle.</summary>
    public static void Live(Fauna f, float seconds, float from = 60, float? speed = null, float still = 0, Action<float>? each = null)
    {
        const float dt = 1 / 30f; for (float t = 0; t < seconds; t += dt)
        {
            if (speed is { } v) { var (p, _) = f.Relief.OnTrail(from + v * t); bool low = v == 0; f.Walker = new() { Present = true, P = new(p.X, f.Relief.Height(p.X, p.Y) + (low ? 1.1f : 1.65f), p.Y), Speed = v, Low = low, Noise = f.StepNoise(p, v, low), Still = low ? still + t : 0 }; } else f.Walker = default;
            f.Step(dt); each?.Invoke(t);
        }
    }
    public static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
}
