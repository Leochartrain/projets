using System.Numerics; using System.Text.Json;
namespace SousBois.Sim;

/// <summary>Une phrase découpée dans un enregistrement de terrain : fichier, début, durée, enveloppe (ouverture du bec).</summary>
public sealed class Phrase { public string File = "", Call = ""; public float Start, Length, Gain = 1; public float[] Env = []; public float Open(float t) { if (t < 0 || t >= Length || Env.Length == 0) return 0; float u = t / Length * (Env.Length - 1); int i = (int)u; float a = Env[i], b = Env[Math.Min(i + 1, Env.Length - 1)]; return a + (b - a) * (u - i); } }
/// <summary>La voix d'un seul individu : toutes ses phrases viennent du même oiseau enregistré.</summary>
public sealed class Voice { public string Id = "", Season = ""; public readonly Dictionary<string, Phrase[]> Calls = []; readonly Dictionary<string, int> _next = []; public bool Has(string c) => Calls.ContainsKey(c); public Phrase? Next(string c, Random r) { if (!Calls.TryGetValue(c, out var l) || l.Length == 0) return null; int k = _next.TryGetValue(c, out var i) ? i + 1 + (l.Length > 4 && r.NextSingle() < .25f ? 1 : 0) : r.Next(l.Length); _next[c] = k % l.Length; return l[k % l.Length]; } }
/// <summary>Toutes les voix disponibles, par espèce ; chacune n'est donnée qu'une fois.</summary>
public sealed class VoiceBank
{
    readonly Dictionary<string, List<Voice>> _all = []; readonly HashSet<Voice> _used = [];
    public static VoiceBank Read(string json)
    {
        var b = new VoiceBank(); if (json.Length == 0) return b; using var d = JsonDocument.Parse(json); foreach (var k in d.RootElement.EnumerateObject()) { var l = b._all[k.Name] = []; foreach (var v in k.Value.EnumerateArray()) { var o = new Voice { Id = v.GetProperty("id").GetString()!, Season = v.TryGetProperty("saison", out var sa) ? sa.GetString()! : "" }; foreach (var g in v.GetProperty("phrases").EnumerateArray().GroupBy(p => p.GetProperty("cri").GetString()!)) o.Calls[g.Key] = [.. g.Select(p => new Phrase { File = v.GetProperty("fichier").GetString()!, Call = g.Key, Start = p.GetProperty("debut").GetSingle(), Length = p.GetProperty("duree").GetSingle(), Gain = p.GetProperty("gain").GetSingle(), Env = [.. p.GetProperty("env").EnumerateArray().Select(e => e.GetSingle() / 255f)] })]; l.Add(o); } } return b;
    }
    /// <summary>Une voix encore libre qui possède ce cri.</summary>
    public Voice? Take(string kind, string call) { if (!_all.TryGetValue(kind, out var l)) return null; var v = l.FirstOrDefault(v => v.Has(call) && !_used.Contains(v) && Fits(v)); if (v != null) _used.Add(v); return v; }
    /// <summary>Un chant d'automne ne s'entend qu'à l'automne et en hiver ; les chants de printemps, l'inverse.</summary>
    public bool Late; bool Fits(Voice v) => v.Season == "" ? !Late || !_all.Values.Any(l => l.Contains(v) && l.Any(o => o.Season == "automne")) : Late; /* cris de secours des espèces présentes */ public IEnumerable<string> Files(HashSet<string> here) => _all.Where(k => here.Contains(k.Key)).SelectMany(k => k.Value).SelectMany(v => v.Calls.Where(c => c.Key is not "chant" and not "tambour").Select(c => c.Value[0].File));
    /// <summary>Reste-t-il pour ce cri un enregistrement que personne ne porte ? Un oiseau enregistré ne devient jamais la voix de deux individus : quand il n'y en a plus, les suivants se taisent.</summary>
    public bool Free(string kind, string call) => _all.TryGetValue(kind, out var l) && l.Any(v => v.Has(call) && !_used.Contains(v));
    /// <summary>Donne pour toute la matinée un enregistrement encore libre à un individu qui n'a pas lui-même ce cri.</summary>
    public Voice? Lend(string kind, string call) { var v = _all.TryGetValue(kind, out var l) ? l.FirstOrDefault(v => v.Has(call) && !_used.Contains(v)) : null; if (v != null) _used.Add(v); return v; }
}
