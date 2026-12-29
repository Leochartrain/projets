using Godot;
using SousBois.Sim;
using V2 = System.Numerics.Vector2; using V3 = System.Numerics.Vector3;
namespace SousBois;

/// <summary>Banc d'essai des bêtes devant l'objectif : --betes="faon:3,10,90,l=1,c=1;chevrette:8,-5,90,v=1.2"
/// (distance, écart en degrés, cap par rapport au regard ; v vitesse, g brouter, l couché, c en rond, a vigilant, s assis, h mains à la bouche, q queue relevée, j coups de queue, d gratte, t secondes simulées, r regarde l'objectif).</summary>
public sealed class Stage
{
    readonly Main _m; readonly List<(BeastView V, Dictionary<string, float> P, float D, float A, float Y)> _l = []; readonly Node3D _root; int _n = -1;
    public static Gait GaitOf(string n) => n switch { "faon" => Species4.Fawn, "renard" or "renarde" => Species4.Fox, "renardeau" => Species4.Cub, "laie" or "sanglier" => Species4.Boar, "marcassin" => Species4.Piglet, "ecureuil" or "ecureuil_hiver" or "ecureuillon" => Species4.Squirrel, _ => Species4.Roe };
    public Stage(Main m, Node3D root, string spec) { _m = m; _root = root; int k = 0; foreach (var a in spec.Split(';')) { var n = a.Split(':'); var f = n[1].Split(','); var p = f.Skip(3).Select(x => x.Split('=')).ToDictionary(x => x[0], x => float.Parse(x[1], System.Globalization.CultureInfo.InvariantCulture)); float F(int i) => float.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture); _l.Add((new(root, n[0], new(BeastSkin.Get(n[0]).Model, GaitOf(n[0]), m.Relief.Height, ++k)), p, F(0), Mathf.DegToRad(F(1)), Mathf.DegToRad(F(2)))); } }
    /// <summary>Met chaque bête en place pour la vue courante et simule quelques secondes.</summary>
    public void Place()
    {
        _n++;
        var c = _m.Camera; float yaw = c.Rotation.Y; foreach (var (v, p, d, a, y) in _l)
        {
            float G(string k, float def = 0) => p.GetValueOrDefault(k, def); var at = new V2(c.Position.X, c.Position.Z) + Quadruped.Dir(yaw - a) * d; float cap = yaw - y, t = G("t", 4) + G("e") * _n, sp = G("v"); var q = v.Q; q.Graze = G("g"); q.Lie = G("l"); q.Curl = G("c"); q.Alert = G("a"); q.Crouch = G("k"); q.Chew = G("m") > 0; q.Sit = G("s"); q.Hands = G("h"); q.Plume = G("q"); q.Jerk = G("j"); q.Dig = G("d"); q.Look = G("r") > 0 ? c.Position.N() : null; var dir = Quadruped.Dir(cap); q.Teleport(at - dir * sp * G("t", 4), cap); for (float s = 0; s < t; s += 1 / 60f) { q.At += dir * sp / 60; q.Update(1 / 60f); }
        }
    }
    public void Sync() { foreach (var b in _l) b.V.Sync(_m.Camera.Position, true); }
}
