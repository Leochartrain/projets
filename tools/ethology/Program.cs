using System.Diagnostics; using System.Numerics; using SousBois.Sim;
// Matinées simulées sans image, comparées aux fiches de docs/ethogrammes.
// dotnet run -c Release --project tools/ethology -- --matins=8 --minutes=20 --saison=Spring --promeneur=absent|assis|marche|court [--detail]
Console.OutputEncoding = System.Text.Encoding.UTF8; var arg = args.Select(a => a.TrimStart('-').Split('=', 2)).ToDictionary(a => a[0], a => a.Length > 1 ? a[1] : "1"); string A(string k, string d) => arg.GetValueOrDefault(k, d);
int mornings = int.Parse(A("matins", "4")); float minutes = float.Parse(A("minutes", "20")); var season = Enum.Parse<Season>(A("saison", "Spring"), true); string who = A("promeneur", "absent"); string root = Path.GetFullPath(A("racine", "."));
var (leaf, day, hour) = season switch { Season.Spring => (.74f, 125f, 8.35f), Season.Summer => (1f, 185f, 8.1f), Season.Autumn => (.66f, 298f, 9.9f), _ => (0f, 15f, 10.4f) };
var sw = Stopwatch.StartNew(); var world = new World(root, season, leaf, day, hour); Console.WriteLine($"forêt prête en {sw.Elapsed.TotalSeconds:0.0} s ; {mornings} matinées de {minutes:0} min, {season}, promeneur {who}"); sw.Restart();
var all = new Tally[mornings]; long steps = 0; double cpu = 0; Parallel.For(0, mornings, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(A("fils", "3")) }, i => { var w = Stopwatch.StartNew(); all[i] = Run(world.Morning(1000 + i * 77), i); lock (all) cpu += w.Elapsed.TotalSeconds; }); var t = new Tally(); foreach (var a in all) t.Add(a);
Console.WriteLine($"calcul : {sw.Elapsed.TotalSeconds:0} s, soit {cpu * 1000 / (mornings * minutes * 60 * 60):0.000} ms de processeur par image à 60 i/s\n"); t.Print(mornings, minutes); return 0;

Tally Run(Fauna f, int seed)
{
    var t = new Tally(); f.InView = _ => false; float dt = 1 / 20f, end = minutes * 60, trail = 0; int n = 0; f.Heard += c => t.Cry(c, f); var was = new Dictionary<Bird, bool>(); var alarmed = new Dictionary<object, bool>();
    for (float s = 0; s < end; s += dt)
    {
        if (who != "absent") { float v = who switch { "marche" => 1.1f, "court" => 3, _ => 0 }; bool on = s > 240; trail = on ? (s - 240) * v : -1; var (p, _) = f.Relief.OnTrail(who == "assis" ? 60 + seed * 53 % 480 : trail % f.Relief.TrailLength); f.Walker = new() { Present = on, P = new(p.X, f.Relief.Height(p.X, p.Y) + (who == "assis" ? 1.1f : 1.65f), p.Y), Speed = on ? v : 0, Low = who == "assis", Noise = f.StepNoise(p, on ? v : 0, who == "assis"), Still = v == 0 && on ? s - 240 : 0 }; f.Eye = f.Walker.P; }
        f.Step(dt); foreach (var b in f.Birds.Birds) { bool fly = b.Flying; if (fly && !was.GetValueOrDefault(b)) t.Flight(b, f); was[b] = fly; }
        foreach (var m in f.Mammals) { bool a = m.Mind.Mood >= Mood.Avoid; if (a && !alarmed.GetValueOrDefault(m)) t.Fled(m.Skin, Vector3.Distance(m.Pos, f.Walker.P)); alarmed[m] = a; }
        if (n++ % 20 == 0) { foreach (var b in f.Birds.Birds) { t.Sample(b.K.Name + (b.Child ? " (jeune)" : ""), b.Doing); if (f.Walker.Present) t.Near(b.K.Name, Vector3.Distance(b.Pos, f.Walker.P)); } foreach (var m in f.Mammals) t.Sample(m.Skin, m.Gone ? "parti chasser" : m.Doing); if (f.Birds.Owl is { } o) { t.Sample("hulotte", o.Doing); foreach (var y in o.Young) t.Sample("hulotte (jeune)", y.Doing); } t.Tick(f); }
    }
    return t;
}
