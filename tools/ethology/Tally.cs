using System.Numerics; using SousBois.Sim;
/// <summary>Ce qu'on compte pendant une matinée.</summary>
public sealed class Tally
{
    readonly SortedDictionary<string, SortedDictionary<string, int>> _doing = []; readonly SortedDictionary<string, SortedDictionary<string, int>> _cries = []; readonly SortedDictionary<string, int> _flights = [], _count = []; readonly SortedDictionary<string, List<float>> _fled = [], _near = []; int _raids, _quiet, _ticks, _songs; float _last = -999; readonly List<float> _hush = [];
    static void Inc(SortedDictionary<string, int> d, string k, int n = 1) => d[k] = d.GetValueOrDefault(k) + n; static SortedDictionary<string, int> At(SortedDictionary<string, SortedDictionary<string, int>> d, string k) => d.TryGetValue(k, out var v) ? v : d[k] = [];
    public void Sample(string who, string doing) => Inc(At(_doing, who), doing); public void Near(string k, float d) { if (d < 60) { if (!_near.TryGetValue(k, out var l)) _near[k] = l = []; l.Add(d); } }
    public void Cry(Cry c, Fauna f) { if (c.Call == "epervier") { if (f.T - _last > 60) _raids++; _last = f.T; return; } Inc(At(_cries, c.Kind), c.Call); if (c.Call == "chant") _songs++; }
    public void Flight(Bird b, Fauna f) { Inc(_flights, b.K.Name); if (b.Doing == "s'enfuit" && f.Walker.Present) Fled(b.K.Name, Vector3.Distance(b.Pos, f.Walker.P)); }
    // ---- ce qu'aperçoit un promeneur (--promeneur=balade)
    readonly SortedDictionary<string, List<(float T, float D)>> _seen = []; readonly Dictionary<string, (float T, float D)> _now = []; int _walks;
    public void See(string k, float dt, float d) { var (t, m) = _now.GetValueOrDefault(k, (0, 999)); _now[k] = (t + dt, MathF.Min(m, d)); }
    public void EndWalk() { _walks++; foreach (var (k, v) in _now) { if (!_seen.TryGetValue(k, out var l)) _seen[k] = l = []; l.Add(v); } _now.Clear(); }
    public void PrintSeen()
    {
        if (_walks == 0) return; Console.WriteLine($"\nAPERÇU PENDANT LA BALADE ({_walks} balades ; part des balades où l'animal est visible au moins 1,5 s ; durée médiane ; distance médiane au plus près)"); foreach (var (k, l) in _seen.OrderByDescending(p => p.Value.Count(v => v.T >= 1.5f))) { var g = l.Where(v => v.T >= 1.5f).ToList(); if (g.Count == 0) continue; Console.WriteLine($"  {k,-22} {100f * g.Count / _walks,4:0} %   {g.Select(v => v.T).Order().ElementAt(g.Count / 2),5:0.0} s   {g.Select(v => v.D).Order().ElementAt(g.Count / 2),4:0} m"); }
    }
    public void Fled(string k, float d) { if (!_fled.TryGetValue(k, out var l)) _fled[k] = l = []; l.Add(d); }
    public void Tick(Fauna f) { _ticks++; int n = f.Birds.Birds.Count(b => b.Singing); if (n == 0) _quiet++; if (_ticks == 1) foreach (var g in f.Birds.Birds.GroupBy(b => b.K.Name)) Inc(_count, g.Key, g.Count()); }
    public void Add(Tally o) { foreach (var (k, v) in o._doing) foreach (var (a, n) in v) Inc(At(_doing, k), a, n); foreach (var (k, v) in o._cries) foreach (var (a, n) in v) Inc(At(_cries, k), a, n); foreach (var (k, n) in o._flights) Inc(_flights, k, n); foreach (var (k, n) in o._count) Inc(_count, k, n); foreach (var (k, l) in o._fled) foreach (var d in l) Fled(k, d); _walks += o._walks; foreach (var (k, l) in o._seen) { if (!_seen.TryGetValue(k, out var q)) _seen[k] = q = []; q.AddRange(l); } foreach (var (k, l) in o._near) foreach (var d in l) Near(k, d); _raids += o._raids; _quiet += o._quiet; _ticks += o._ticks; _songs += o._songs; }
    public void Print(int mornings, float minutes)
    {
        Console.WriteLine("EMPLOI DU TEMPS (% du temps)"); foreach (var (k, v) in _doing) { float s = v.Values.Sum(); Console.WriteLine($"  {k,-22} {string.Join(", ", v.OrderByDescending(a => a.Value).Where(a => a.Value > s * .004f).Select(a => $"{a.Key} {a.Value / s * 100:0}"))}"); }
        Console.WriteLine("\nVOIX ET VOLS (par individu et par heure)"); foreach (var (k, n) in _count) { float h = n * minutes / 60f; Console.WriteLine($"  {k,-14} {n / (float)mornings:0.0} ind., vols {_flights.GetValueOrDefault(k) / h:0}, {string.Join(", ", At(_cries, k).Select(c => $"{c.Key} {c.Value / h:0}"))}"); }
        Console.WriteLine($"\nENSEMBLE : passages d'épervier {_raids / (mornings * minutes / 60f):0.0} par heure, sans aucun chant {100f * _quiet / _ticks:0} % du temps, chants {_songs / (mornings * minutes):0.0} par minute"); foreach (var (k, v) in _cries.Where(c => !_count.ContainsKey(c.Key))) Console.WriteLine($"  {k,-14} {string.Join(", ", v.Select(c => $"{c.Key} {c.Value / (mornings * minutes / 60f):0.0}/h"))}");
        if (_fled.Count > 0) { Console.WriteLine("\nDISTANCE DE FUITE (médiane, 10 % les plus confiants ; nombre)"); foreach (var (k, l) in _fled) { l.Sort(); Console.WriteLine($"  {k,-14} {l[l.Count / 2]:0.0} m, {l[l.Count / 10]:0.0} m ; {l.Count}"); } }
        if (_near.Count > 0) { Console.WriteLine("\nPROXIMITÉ (distance moyenne du plus proche dixième)"); Console.WriteLine("  " + string.Join(", ", _near.Select(p => { p.Value.Sort(); return $"{p.Key} {p.Value.Take(Math.Max(1, p.Value.Count / 10)).Average():0.0}"; }))); }
    }
}
