using System.Collections.Concurrent; using System.Threading;
using Godot;
using SousBois.Sim;
using V2 = System.Numerics.Vector2; using V3 = System.Numerics.Vector3;
namespace SousBois;

/// <summary>L'oreille : place dans l'espace les voix enregistrées, le vent, l'eau et les pas. Le mélange se fait sur son propre fil.</summary>
public sealed class Ear
{
    public readonly Mixer Mix = new(); readonly Fauna _f; readonly Wind _w; readonly Season _s; readonly float _leaf, _wet; readonly ConcurrentDictionary<string, float[]> _voices = []; readonly ConcurrentDictionary<string, float[][]> _fx = []; readonly List<(Emitter E, Bird? B, float Next)> _live = []; readonly Random R = new(); Thread? _th; volatile bool _quit; public float Volume = 3.4f; /* pour contrôler une seule famille : voix, vent, eau, pas, bêtes */ public static string Only = ""; static float On(string k) => Only == "" || Only.Contains(k) ? 1 : 0;
    readonly Emitter[] _air = new Emitter[12]; readonly Dictionary<int, Emitter> _brook = []; float _tick, _drop; readonly Dictionary<Mammal, (V2 P, float D)> _walk = []; readonly Dictionary<Bird, float> _rustle = [];
    static readonly string[] Grounds = ["feuilles", "terre", "mousse", "boue", "racine", "pierre", "neige", "eau"];

    public Ear(Node parent, Fauna f, Wind w, float leaf, float wet, bool offline)
    {
        _f = f; _w = w; _s = f.Season; _leaf = leaf; _wet = wet; f.Heard += OnCry; f.Hushed += who => Mix.Stop(who); var load = new Thread(Load) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal }; load.Start(); if (offline) { load.Join(); return; }
        var gen = new AudioStreamGenerator { MixRate = Mixer.Rate, BufferLength = .12f }; var p = new AudioStreamPlayer { Stream = gen }; parent.AddChild(p); p.Play(); var pb = (AudioStreamGeneratorPlayback)p.GetStreamPlayback(); _th = new Thread(() => Loop(pb)) { IsBackground = true, Priority = System.Threading.ThreadPriority.AboveNormal }; _th.Start();
    }
    public void Close() { _quit = true; _th?.Join(300); }
    void Loop(AudioStreamGeneratorPlayback pb)
    {
        var b = new float[Mixer.Block * 2]; var v = new Vector2[Mixer.Block]; var sw = new System.Diagnostics.Stopwatch(); while (!_quit)
        {
            if (!pb.CanPushBuffer(Mixer.Block)) { Thread.Sleep(3); continue; } sw.Restart(); Mix.Volume = Volume; Mix.Render(b); for (int i = 0; i < v.Length; i++) v[i] = new(b[2 * i], b[2 * i + 1]); Mix.Load += ((float)sw.Elapsed.TotalMilliseconds / (1000f * Mixer.Block / Mixer.Rate) - Mix.Load) * .02f; pb.PushBuffer(v);
        }
    }
    /// <summary>Bruits de matière, puis décodage des voix : d'abord celles des oiseaux les plus proches.</summary>
    void Load()
    {
        _fx["air"] = [.. Enumerable.Range(0, 4).Select(i => _leaf > .05f ? Synth.Leaves(i + 1, _s == Season.Autumn ? .8f : _s == Season.Summer ? .35f : .12f) : Synth.Bare(i + 1))]; _fx["ruisseau"] = [.. Enumerable.Range(0, 3).Select(i => Synth.Brook(i + 5))]; foreach (var g in Grounds) { _fx[g] = [.. Enumerable.Range(0, 14).Select(i => Synth.Step(g, i, _wet, false))]; _fx[g + "+"] = [.. Enumerable.Range(0, 14).Select(i => Synth.Step(g, i + 50, _wet, true))]; }
        _fx["brindille"] = [.. Enumerable.Range(0, 10).Select(Synth.Twig)]; _fx["tape"] = [.. Enumerable.Range(0, 10).Select(Synth.Tap)]; _fx["goutte"] = [.. Enumerable.Range(0, 14).Select(Synth.Drop)]; foreach (var k in _f.Birds.Birds.Select(b => b.K).Distinct()) _fx["ailes " + k.Name] = [.. Enumerable.Range(0, 4).Select(i => Synth.Wings(i, k.Flap, Math.Clamp(k.Toe / .06f, .1f, 1), k == BirdKind.Pigeon ? 11 : 8, k == BirdKind.Pigeon))];
        foreach (var file in _f.Birds.Birds.Where(b => b.Voice != null).OrderBy(b => V3.Distance(b.Pos, _f.Eye)).SelectMany(b => b.Voice!.Calls.Values.Select(c => c[0].File)).Concat(Owls()).Concat(_f.Birds.Bank.Files([.. _f.Birds.Birds.Select(b => b.K.Name), .. _f.Mammals.Select(m => m.Speaks ?? "")])).Distinct()) { if (_quit) return; try { _voices[file] = Decode(file); } catch (Exception e) { GD.PushWarning($"voix {file} : {e.Message}"); } }
    }
    IEnumerable<string> Owls() { if (_f.Birds.Owl is not { } o) yield break; foreach (var v in new[] { o.Voice, o.Young.FirstOrDefault()?.Voice }) if (v != null) foreach (var c in v.Calls.Values) yield return c[0].File; }
    static float[] Decode(string file)
    {
        var s = AudioStreamOggVorbis.LoadFromBuffer(Gfx.Bytes("assets/voix/" + file)); var p = s.InstantiatePlayback(); p.Start(); int n = (int)(s.GetLength() * Mixer.Rate); var o = new float[n]; float scale = AudioServer.GetMixRate() / Mixer.Rate; for (int i = 0; i < n;) { int c = Math.Min(4096, n - i); var f = p.MixAudio(scale, c); if (f.Length == 0) break; for (int k = 0; k < f.Length && i + k < n; k++) o[i + k] = f[k].X; i += f.Length; } p.Stop(); return o;
    }
    public bool Ready => _voices.Count > 0; public int Voices => _voices.Count;

    /// <summary>Force de la voix à un mètre. Une grive porte, une mésange bleue non.</summary>
    static float Level(string kind, string call) => (kind, call) switch { ("epeiche", "tambour") => .75f, ("picnoir", "tambour") => 1.3f, ("picnoir", "chant") => 1.1f, ("picnoir", _) => .85f, ("picvert", "chant") => .95f, ("cerf", _) => 1.7f, ("corneille", _) => .85f, ("longuequeue", _) => .15f, ("renard", _) => .62f, (_, "chant") => kind switch { "merle" => .48f, "grive" => .62f, "troglodyte" => .55f, "pinson" => .46f, "fauvette" => .46f, "pouillot" => .32f, "charbonniere" => .36f, "bleue" => .22f, "nonnette" => .22f, "sittelle" => .50f, "grimpereau" => .30f, "roitelet" => .17f, "coucou" => .95f, "ramier" => .52f, "hulotte" => .5f, _ => .36f }, ("geai", _) => .75f, ("epeiche", "cri") => .42f, (_, "alarme" or "houspille") => kind is "merle" ? .48f : .26f, (_, "jeune") => kind == "hulotte" ? .30f : .16f, ("hulotte", "cri") => .35f, _ => .15f };
    void OnCry(Cry c)
    {
        var me = c.P; float d = V3.Distance(me, _f.Eye); if (c.Say is { } p)
        {
            if (d > (c.Kind == "cerf" ? 420 : c.Who is Bird far ? far.K.Carry : 170) || !_voices.TryGetValue(p.File, out var data)) return; int from = (int)(p.Start * Mixer.Rate), n = Math.Min((int)(p.Length * Mixer.Rate), data.Length - from); if (n < 100) return; var e = new Emitter { D = data, From = from, Count = n, P = me, Gain = Level(c.Kind, c.Call) * (.5f + .5f * p.Gain) * 2.6f * On("voix"), Who = c.Who, Clear = Clear(me) }; Mix.Play(e); if (c.Who is Bird b) _live.Add((e, b, .3f)); return;
        }
        switch (c.Call) { case "ailes": case "envol": if (d < 45) One("ailes " + c.Kind, me, c.Call == "envol" ? .34f : c.Kind is "picnoir" ? .13f : c.Kind == "corneille" ? .10f : c.Kind is "geai" or "ramier" or "merle" or "grive" or "picvert" ? .06f : .025f, c.Who as Bird); break; case "tape": if (c.Kind == "picnoir") { if (d < 125) One("tape", me, .42f, null, .58f + .10f * R.NextSingle()); } else if (d < 50) One("tape", me, .12f); break; }
    }
    float Clear(V3 p) => _f.Cover.Through(p, _f.Eye);
    Emitter? One(string fx, V3 p, float gain, Bird? with = null, float pitch = 0, bool near = false) { if (!_fx.TryGetValue(fx, out var l)) return null; var d = l[R.Next(l.Length)]; var e = new Emitter { D = d, Count = d.Length, P = p, Gain = gain * On(near ? "pas" : "betes"), Pitch = pitch > 0 ? pitch : .94f + .12f * R.NextSingle(), Clear = near ? 1 : .8f, Send = near ? .5f : 1, Near = near }; Mix.Play(e); if (with != null) _live.Add((e, with, 9)); return e; }

    /// <summary>Un pas du promeneur : matière du sol sous le pied.</summary>
    public void Foot(V2 p, float speed, bool low, int side, V2 right)
    {
        var g = _f.Ground; var q = p + right * (side * .11f); string s = "feuilles"; if (_f.Relief.StreamAt(q.X, q.Y) < .55f) s = "eau"; else if (_s == Season.Winter) s = "neige"; else if (g.Mud(q.X, q.Y) > .45f) s = "boue"; else if (_f.Clear(q.X, q.Y, .45f) > 0) s = "racine"; else if (g.Moss(q.X, q.Y) > .5f) s = "mousse"; else if (g.Path(q.X, q.Y) > .5f) s = R.NextSingle() < .12f ? "pierre" : "terre"; bool run = speed > 2; float vol = (low ? .018f : run ? .10f : .040f) * (s is "mousse" ? .7f : 1); var at = new V3(q.X, _f.Relief.Height(q.X, q.Y), q.Y); One(run ? s + "+" : s, at, vol, null, 0, true);
        if (s is "terre" && R.NextSingle() < .55f) One("feuilles", at, vol * .35f, null, 0, true); if (s == "feuilles" && !low && R.NextSingle() < (run ? .09f : .035f)) One("brindille", at, vol * 1.1f, null, 0, true);
    }
    /// <summary>Bonds d'un écureuil : un froissement léger à chaque réception dans les feuilles, un grattage serré quand il creuse. Rien sur l'écorce, faute d'un vrai enregistrement de griffes.</summary>
    void Hops(Squirrel m, float d, float dt)
    {
        var w = _walk.GetValueOrDefault(m, (m.P, 0)); float go = V2.Distance(w.Item1, m.P), total = w.Item2 + go; if (m.On != Squirrel.Where.Ground || d > 34 || go > 1) { _walk[m] = (m.P, .2f); return; } bool fast = m.Speed > 2.6f; string g = _s == Season.Winter ? "neige" : "feuilles"; float k = m.Kit ? .5f : 1;
        if (m.Q.Dig > .5f) { total += dt * 2.2f; if (total > .34f) { total = 0; One(g, m.Pos, .0030f * k, null, 1.75f); } } else if (total > (fast ? .62f : .34f)) { total = 0; One(g, m.Pos, (fast ? .0095f : .0050f) * k, null, 1.55f); } _walk[m] = (m.P, total);
    }
    public void Step(float dt, Vector3 cam, Vector3 right, Vector3 fwd)
    {
        var eye = cam.N(); Mix.Listen(eye, right.N(), fwd.N()); for (int i = _live.Count - 1; i >= 0; i--) { var (e, b, t) = _live[i]; if (e.Done) { _live.RemoveAt(i); continue; } if (b != null) e.P = b.EyeAt; t -= dt; if (t < 0) { t = .3f; e.Clear = Clear(e.P); } _live[i] = (e, b, t); }
        if (_fx.TryGetValue("air", out var air)) for (int i = 0; i < _air.Length; i++)
            {
                float a = i * Mathf.Tau / _air.Length + (i % 2) * .2f, r = i % 3 == 0 ? 12 : i % 3 == 1 ? 24 : 38; var p = new V3(eye.X + MathF.Cos(a) * r, eye.Y + (i % 3 == 0 ? 9 : 13), eye.Z + MathF.Sin(a) * r); if (_air[i] == null) { _air[i] = new() { D = air[i % air.Length], Count = air[i % air.Length].Length, Loop = true, Pitch = .86f + .03f * i, Send = .3f, Clear = .75f, Gain = 0, P = p }; Mix.Play(_air[i], -R.NextSingle() * 6); }
                float l = _w.Local(p.X, p.Z); _air[i].P = p; _air[i].Gain = _leaf > .05f ? (.35f + .65f * _leaf) * (.010f + .95f * MathF.Pow(l, 1.75f)) * MathF.Sqrt(r / 12) * .052f * On("vent") : (.008f + .14f * MathF.Pow(l, 1.4f)) * MathF.Sqrt(r / 12) * On("vent");
            }
        if ((_tick -= dt) < 0 && _fx.TryGetValue("ruisseau", out var eau)) { _tick = .25f; var line = _f.Relief.StreamLine; for (int k = 0; k < line.Length; k += 9) { float d = V2.Distance(line[k], new(eye.X, eye.Z)); if (d < 42 && !_brook.ContainsKey(k)) { var e = new Emitter { D = eau[k / 9 % 3], Count = eau[k / 9 % 3].Length, Loop = true, Pitch = .82f + .4f * Noise.Rnd(k, 5), P = new(line[k].X, _f.Relief.StreamBed[k] + .05f, line[k].Y), Gain = (.014f + .045f * Noise.Rnd(k, 9)) * On("eau"), Clear = .8f, Send = .5f }; _brook[k] = e; Mix.Play(e, -Noise.Rnd(k, 3) * 8); } else if (d > 48 && _brook.Remove(k, out var x)) x.Fading = true; } }
        if ((_drop -= dt) < 0) { float rate = _s switch { Season.Spring => .9f, Season.Autumn => 1.1f, Season.Winter => .12f, _ => .12f }; _drop = -MathF.Log(1 - R.NextSingle() * .999f) / rate; float a = R.NextSingle() * Mathf.Tau, r = 1.5f + 9 * R.NextSingle(); var p = new V2(eye.X + MathF.Cos(a) * r, eye.Z + MathF.Sin(a) * r); One("goutte", new(p.X, _f.Relief.Height(p.X, p.Y) + .1f, p.Y), .012f + .035f * MathF.Pow(R.NextSingle(), 3), null, .8f + .5f * R.NextSingle()); }
        foreach (var m in _f.Mammals)
        {
            if (m.Gone) { _walk.Remove(m); continue; } float d = V3.Distance(m.Pos, eye); if (d > 60) continue; if (m is Squirrel sq) { Hops(sq, d, dt); continue; } var w = _walk.GetValueOrDefault(m, (m.P, 0)); float go = V2.Distance(w.Item1, m.P), sp = go / MathF.Max(dt, .001f), total = w.Item2 + go, leg = m.Q.Leg; float stride = leg * (sp > 3 ? 1.5f : .62f); if (go < 2 && total > stride) { total = 0; float mass = leg * leg; One(_s == Season.Winter ? "neige" : sp > 3 ? "feuilles+" : "feuilles", m.Pos with { Y = _f.Relief.Height(m.P.X, m.P.Y) }, .055f * mass * (sp > 3 ? 4.5f : 1), null, 1.35f - .4f * leg); } _walk[m] = (m.P, total);
            if (m.Doing is "vermille" or "fouille" && R.NextSingle() < dt * 1.7f) One("feuilles", m.EyeAt, .05f * leg, null, 1.1f);
        }
        foreach (var b in _f.Birds.Birds) if (b.Landed && !b.Flying && b.Up.Y > .9f && b.At.Dir == V3.Zero && V3.Distance(b.Pos, eye) is < 26 and > .1f) One(_s == Season.Winter ? "neige" : "feuilles", b.Pos, b.K == BirdKind.Blackbird || b.K == BirdKind.Thrush ? .020f * (.4f + R.NextSingle()) : .005f, null, 1.5f + .3f * R.NextSingle());
    }
    /// <summary>Bourdonnement attaché à un insecte ; renvoie l'émetteur pour qu'il soit déplacé.</summary>
    public Emitter Hum(float f, float gain) { var d = Synth.Hum((int)f, f); var e = new Emitter { D = d, Count = d.Length, Loop = true, Gain = gain, Clear = 1, Send = .3f }; Mix.Play(e, -R.NextSingle() * 3); return e; }
}
