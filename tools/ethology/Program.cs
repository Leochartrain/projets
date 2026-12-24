using System.Diagnostics; using System.Numerics; using SousBois.Sim;
// Matinées simulées sans image, comparées aux fiches de docs/ethogrammes.
// dotnet run -c Release --project tools/ethology -- --matins=8 --minutes=20 --saison=Spring --promeneur=absent|assis|marche|court [--detail]
Console.OutputEncoding = System.Text.Encoding.UTF8; var arg = args.Select(a => a.TrimStart('-').Split('=', 2)).ToDictionary(a => a[0], a => a.Length > 1 ? a[1] : "1"); string A(string k, string d) => arg.GetValueOrDefault(k, d);
int mornings = int.Parse(A("matins", "4")); float minutes = float.Parse(A("minutes", "20")); var season = Enum.Parse<Season>(A("saison", "Spring"), true); string who = A("promeneur", "absent"); string root = Path.GetFullPath(A("racine", "."));
var (leaf, day, hour) = season switch { Season.Spring => (.74f, 125f, 8.35f), Season.Summer => (1f, 185f, 8.1f), Season.Autumn => (.66f, 298f, 9.9f), _ => (0f, 15f, 10.4f) };
var sw = Stopwatch.StartNew(); var world = new World(root, season, leaf, day, hour); Console.WriteLine($"forêt prête en {sw.Elapsed.TotalSeconds:0.0} s ; {mornings} matinées de {minutes:0} min, {season}, promeneur {who}"); sw.Restart();
if (arg.ContainsKey("carte")) { var f = world.Morning(1000); var v = new List<float>(); for (float x = -120; x < 120; x += 4) for (float z = -120; z < 120; z += 4) { float d = f.Relief.TrailAt(x, z); if (Relief.Inside(x, z, 22) && d is > 28 and < 60) v.Add(f.Vista.Around(new(x, z), 8)); } v.Sort(); Console.WriteLine($"vue à 28-60 m du sentier ({v.Count} places) : médiane {v[v.Count / 2]:0.00}, 10 % meilleures {v[v.Count * 9 / 10]:0.00}, 2 % {v[v.Count * 98 / 100]:0.00}, maximum {v[^1]:0.00}"); foreach (var m in f.Mammals) Console.WriteLine($"  {m.Skin,-12} vue {f.Vista.Around(m.P, 8):0.00}, à {f.Relief.TrailAt(m.P.X, m.P.Y):0} m du sentier"); return 0; }
var all = new Tally[mornings]; long steps = 0; double cpu = 0; Parallel.For(0, mornings, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(A("fils", "3")) }, i => { var w = Stopwatch.StartNew(); all[i] = Run(world.Morning(1000 + i * 77), i); lock (all) cpu += w.Elapsed.TotalSeconds; }); var t = new Tally(); foreach (var a in all) t.Add(a);
Console.WriteLine($"calcul : {sw.Elapsed.TotalSeconds:0} s, soit {cpu * 1000 / (mornings * minutes * 60 * 60):0.000} ms de processeur par image à 60 i/s\n"); if (!arg.ContainsKey("vus")) t.Print(mornings, minutes); t.PrintSeen(); return 0;

Tally Run(Fauna f, int seed)
{
    var t = new Tally(); f.InView = _ => false; float dt = 1 / 20f, end = minutes * 60, trail = 0; int n = 0; f.Heard += c => t.Cry(c, f); var was = new Dictionary<Bird, bool>(); var alarmed = new Dictionary<object, bool>();
    // balade : départ du jeu, pas tranquille, une halte tous les 40 à 70 m, le regard qui balaie de part et d'autre du sentier
    var rnd = new Random(seed * 13 + 5); float at = 430, halt = 0, next = 40, look = 0; const float Fov = 65; float px = 540 / MathF.Tan(Fov * MathF.PI / 360), wide = 960 / px;
    static float Size(string k) => k switch { "chevrette" or "brocard" => 1.05f, "biche" => 1.7f, "cerf" => 1.9f, "laie" => 1.25f, "marcassin" => .42f, "renarde" => .68f, "renardeau" => .36f, "faon" => .6f, "faon_biche" => .85f, _ => .5f };
    int sum = 0, some = 0, good = 0; (float S, float L, float Px) best = default; void Eyes(float step)
    {
        var (p, d) = f.Relief.OnTrail(at % f.Relief.TrailLength); var eye = new Vector3(p.X, f.Relief.Height(p.X, p.Y) + 1.65f, p.Y); float yaw = MathF.Atan2(d.Y, d.X) + look; var fw = new Vector3(MathF.Cos(yaw), 0, MathF.Sin(yaw)); var rt = new Vector3(-fw.Z, 0, fw.X);
        void One(string k, Vector3 q, float size, float min) { var v = q - eye; float z = Vector3.Dot(v, fw); if (z < .5f || MathF.Abs(Vector3.Dot(v, rt)) > z * wide || MathF.Abs(v.Y) > z * 540 / px) return; float l = v.Length(), big = size * px / l; if (big < min) return; float see = k.StartsWith("oiseau") ? f.Free(q, eye) * f.Cover.Through(q, eye) * f.Relief.Over(q, eye) : f.Vista.Clear(q, eye); if (see * big > min && see > .12f) t.See(k, step, l); if (k == A("detail", "") && l < 100) { sum++; if (see > .1f) some++; if (see > .25f) good++; if (see > best.S) best = (see, l, big); } }
        foreach (var m in f.Mammals) if (!m.Gone) One(m.Skin, m.Pos with { Y = f.Relief.Height(m.P.X, m.P.Y) + Size(m.Skin) * .62f }, Size(m.Skin), 14); foreach (var b in f.Birds.Birds) One("oiseau " + b.K.Name, b.Pos, b.K.Toe * 7.5f, 10); if (f.Birds.Owl is { } o) One("oiseau hulotte", o.Pos, .4f, 14);
    }
    for (float s = 0; s < end; s += dt)
    {
        if (who == "balade")
        {
            bool on = s > 240; float v = on && halt <= 0 ? 1.3f : 0; if (on) { halt -= dt; at += v * dt; next -= v * dt; if (next < 0) { next = 40 + 30 * rnd.NextSingle(); halt = 8 + 14 * rnd.NextSingle(); } look = .62f * MathF.Sin(s * .38f) + .28f * MathF.Sin(s * .97f + 1); } var (p, _) = f.Relief.OnTrail(at % f.Relief.TrailLength);
            f.Walker = new() { Present = on, P = new(p.X, f.Relief.Height(p.X, p.Y) + 1.65f, p.Y), Speed = v, Noise = f.StepNoise(p, v, false), Still = v == 0 && on ? 22 - MathF.Max(0, halt) : 0 }; f.Eye = f.Walker.P; if (on && n % 5 == 0) Eyes(dt * 5);
        }
        else if (who != "absent") { float v = who switch { "marche" => 1.1f, "court" => 3, _ => 0 }; bool on = s > 240; trail = on ? (s - 240) * v : -1; var (p, _) = f.Relief.OnTrail(who == "assis" ? 60 + seed * 53 % 480 : trail % f.Relief.TrailLength); f.Walker = new() { Present = on, P = new(p.X, f.Relief.Height(p.X, p.Y) + (who == "assis" ? 1.1f : 1.65f), p.Y), Speed = on ? v : 0, Low = who == "assis", Noise = f.StepNoise(p, on ? v : 0, who == "assis"), Still = v == 0 && on ? s - 240 : 0 }; f.Eye = f.Walker.P; }
        f.Step(dt); foreach (var b in f.Birds.Birds) { bool fly = b.Flying; if (fly && !was.GetValueOrDefault(b)) t.Flight(b, f); was[b] = fly; }
        foreach (var m in f.Mammals) { bool a = m.Mind.Mood >= Mood.Avoid; if (a && !alarmed.GetValueOrDefault(m)) t.Fled(m.Skin, Vector3.Distance(m.Pos, f.Walker.P)); alarmed[m] = a; }
        if (n++ % 20 == 0) { foreach (var b in f.Birds.Birds) { t.Sample(b.K.Name + (b.Child ? " (jeune)" : ""), b.Doing); if (f.Walker.Present) t.Near(b.K.Name, Vector3.Distance(b.Pos, f.Walker.P)); } foreach (var m in f.Mammals) t.Sample(m.Skin, m.Gone ? "parti chasser" : m.Doing); if (f.Birds.Owl is { } o) { t.Sample("hulotte", o.Doing); foreach (var y in o.Young) t.Sample("hulotte (jeune)", y.Doing); } t.Tick(f); }
    }
    if (who == "balade") t.EndWalk(); if (A("detail", "") != "") { var m = f.Mammals.First(q => q.Skin == A("detail", "")); Console.WriteLine($"  balade {seed,2} : à moins de 100 m et dans le champ {sum / 4f,4:0} s, vue >10 % {some / 4f,4:0} s, >25 % {good / 4f,4:0} s, au mieux {best.S:0.00} à {best.L:0} m ({best.Px:0} px), fin : {m.Doing} à {f.Relief.TrailAt(m.P.X, m.P.Y):0} m du sentier"); } return t;
}
