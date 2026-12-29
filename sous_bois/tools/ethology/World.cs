using System.Numerics; using System.Text; using SousBois.Sim;
/// <summary>La forêt sans image : les mêmes données que la promenade, lues sur le disque.</summary>
public sealed class World
{
    public readonly Relief Relief; public readonly Forest Forest; public readonly Ground Ground; public readonly Cover Cover; public readonly Season Season; readonly string _root; readonly Dictionary<string, BeastModel> _beasts = []; readonly Dictionary<string, BirdModel> _birds = []; readonly string _voices;
    public World(string root, Season s, float leaf, float day, float hour)
    {
        _root = root; Season = s; byte[] B(string f) => File.ReadAllBytes(Path.Combine(root, "game", f)); Relief = new(n => B("site/" + n)); var fo = new Dictionary<Species, Foliage>();
        Foliage Fo(Species k) => fo.TryGetValue(k, out var f) ? f : fo[k] = Foliage.Read(File.ReadAllText(Path.Combine(root, "game/assets/feuilles", k switch { Species.Oak => "chene", Species.Beech => "hetre", Species.Hornbeam => "charme", Species.Birch => "bouleau", Species.Pine => "pin", Species.Hazel => "noisetier", _ => "houx" } + ".json")));
        Forest = new(Relief, B("site/arbres.bin"), Fo); Ground = new(Relief, Forest); Cover = new(Relief, Forest); Cover.SetLeaves(leaf); Cover.ComputeSky(); Cover.ComputeSun(SunPosition.At(day, hour)); foreach (var f in Directory.GetFiles(Path.Combine(root, "game/assets/betes"), "*.bete")) _beasts[Path.GetFileNameWithoutExtension(f)] = new(File.ReadAllBytes(f)); foreach (var f in Directory.GetFiles(Path.Combine(root, "game/assets/oiseaux"), "*.oiseau")) _birds[Path.GetFileNameWithoutExtension(f)] = new(File.ReadAllBytes(f));
        var v = Path.Combine(root, "game/assets/voix/voix.json"); _voices = File.Exists(v) ? File.ReadAllText(v) : Fake();
        foreach (var t in Forest.TreeModels) _ = t.Roosts; foreach (var t in Forest.ShrubModels) _ = t.Roosts;
    }
    public Fauna Morning(int seed) => new(Relief, Forest, Ground, Cover, Season, n => _beasts[n], n => _birds[n], VoiceBank.Read(_voices), seed);
    /// <summary>Sans enregistrements sous la main : des durées de phrases seulement, pour que l'emploi du temps reste juste.</summary>
    static string Fake()
    {
        var b = new StringBuilder("{"); foreach (var k in new[] { "rougegorge", "merle", "grive", "troglodyte", "pinson", "fauvette", "pouillot", "charbonniere", "bleue", "nonnette", "sittelle", "epeiche", "geai", "ramier", "coucou" }) { if (b.Length > 1) b.Append(','); b.Append($"\"{k}\":["); for (int v = 0; v < 3; v++) { b.Append(v > 0 ? "," : "").Append($"{{\"id\":\"{k}{v}\",\"fichier\":\"\",\"phrases\":["); int n = 0; foreach (var c in new[] { "chant", "tambour", "cri", "alarme", "jeune" }) for (int i = 0; i < 6; i++) b.Append(n++ > 0 ? "," : "").Append($"{{\"cri\":\"{c}\",\"debut\":0,\"duree\":{(c == "chant" ? 2.4 : .6).ToString(System.Globalization.CultureInfo.InvariantCulture)},\"gain\":1,\"env\":[0,255,0]}}"); b.Append("]}"); } b.Append(']'); } return b.Append('}').ToString();
    }
}
